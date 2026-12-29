using System.Runtime.InteropServices;
using Raylib_cs;

namespace MotoChase;

/// <summary>All sounds are calculated when the game starts; engine and wind are synthesised continuously.</summary>
sealed unsafe class Audio
{
    const int Rate = 44100;
    const int BlockSize = 2048;

    /// <summary>The same sound several times, so it can overlap with itself.</summary>
    sealed class Pool
    {
        readonly Sound[] voices;
        int next;

        public Pool(Sound sound, int count = 3)
        {
            voices = new Sound[count];
            voices[0] = sound;
            for (int i = 1; i < count; i++) voices[i] = Raylib.LoadSoundAlias(sound);
        }

        public void Play(float volume = 1f, float pitch = 1f, float pan = 0f)
        {
            Sound s = voices[next];
            next = (next + 1) % voices.Length;
            Raylib.SetSoundVolume(s, volume);
            Raylib.SetSoundPitch(s, pitch);
            Raylib.SetSoundPan(s, Math.Clamp(pan, -1f, 1f));
            Raylib.PlaySound(s);
        }
    }

    readonly bool available;
    readonly AudioStream stream;
    readonly float[] block = new float[BlockSize];
    readonly Random noise = new(1);
    readonly Pool? whoosh, scrape, crash, whistle, boing, blip, comboLost, start, click, purchase, shift, cannon, explosion, reload, bang, lockTick, lockedOn, launch, deflate;
    readonly Dictionary<HornSound, Pool> horns = [];

    float rpm, load, wind, volume;
    float rpmTarget, loadTarget, windTarget, volumeTarget;
    EngineTone tone = new(1f, 0.7f, 1f), toneTarget = new(1f, 0.7f, 1f);
    float phase, subPhase, whine, roar1, roar2, low1, low2, rumble;
    float squeal, squealTarget, squealPhase, squealDrift;
    float master = 1f, engineGain = 1f, effectsGain = 1f;

    public Audio()
    {
        Raylib.InitAudioDevice();
        available = Raylib.IsAudioDeviceReady();
        if (!available) return;

        Raylib.SetAudioStreamBufferSizeDefault(BlockSize);
        stream = Raylib.LoadAudioStream(Rate, 32, 1);
        Raylib.PlayAudioStream(stream);

        var rng = new Random(7);
        float White() => rng.NextSingle() * 2f - 1f;
        static float Sin(float cycles) => MathF.Sin(cycles * MathF.Tau);
        static float Square(float cycles) => MathF.Tanh(4f * Sin(cycles));

        float filter = 0f, phaseOfDuck = 0f, phaseOfCow = 0f;
        whoosh = Make(0.45f, t =>
        {
            float shape = MathF.Sin(MathF.PI * MathF.Min(1f, t / 0.45f));
            filter += (White() - filter) * (0.05f + 0.25f * shape);
            return filter * shape * shape * 1.6f;
        }, 6);
        horns[HornSound.Car] = Make(0.42f, t => (Square(t * 415) + Square(t * 523)) * 0.24f * Envelope(t, 0.42f, 0.01f, 0.06f));
        horns[HornSound.Truck] = Make(0.8f, t => (Square(t * 147) + Square(t * 185) + 0.6f * Square(t * 220)) * 0.24f * Envelope(t, 0.8f, 0.03f, 0.14f));
        horns[HornSound.Jingle] = Make(1.0f, t =>
        {
            float bell = 0f;
            float[] notes = [784f, 988f, 1175f, 1568f];
            for (int i = 0; i < notes.Length; i++)
            {
                float age = t - i * 0.13f;
                if (age > 0f) bell += (Sin(age * notes[i]) + 0.35f * Sin(age * notes[i] * 2.76f)) * MathF.Exp(-age * 6f);
            }
            return bell * 0.3f * Envelope(t, 1.0f, 0.004f, 0.2f);
        }, 2);
        horns[HornSound.Duck] = Make(0.5f, t =>
        {
            float beat = t % 0.24f / 0.24f, pitch = 620f + 520f * MathF.Sin(MathF.PI * MathF.Min(1f, beat * 1.5f));
            phaseOfDuck = (phaseOfDuck + pitch / Rate) % 1f;
            return (Square(phaseOfDuck) * 0.6f + 0.4f * Sin(phaseOfDuck * 3f)) * 0.42f * MathF.Pow(MathF.Max(0f, 1f - beat * 1.35f), 0.6f) * MathF.Min(1f, beat * 14f);
        }, 2);
        horns[HornSound.Moo] = Make(1.3f, t =>
        {
            float pitch = 118f + 34f * Util.SmoothStep(t / 0.35f) - 48f * Util.SmoothStep((t - 0.6f) / 0.7f) + 2.5f * Sin(t * 6f);
            phaseOfCow = (phaseOfCow + pitch / Rate) % 1f;
            float open = Util.SmoothStep((t - 0.15f) / 0.35f), voice = 0f;
            for (int k = 1; k <= 9; k++)
                voice += Sin(phaseOfCow * k) / k * (k <= 2 ? 1f : open * (k is >= 4 and <= 6 ? 1.5f : 0.6f));
            return MathF.Tanh(voice * 1.3f) * 0.6f * Envelope(t, 1.3f, 0.09f, 0.3f);
        }, 2);
        // La Cucaracha, the traditional tune no granny should be without.
        horns[HornSound.Cucaracha] = Make(1.25f, t =>
        {
            (float Start, float Length, float Note)[] tune =
                [(0f, 0.1f, 392f), (0.13f, 0.1f, 392f), (0.26f, 0.1f, 392f), (0.39f, 0.3f, 523f), (0.76f, 0.36f, 659f)];
            foreach (var (begin, length, note) in tune)
            {
                float age = t - begin;
                if (age >= 0f && age < length)
                    return (Square(age * note) + 0.7f * Square(age * note * 1.26f)) * 0.26f * Envelope(age, length, 0.006f, 0.03f);
            }
            return 0f;
        }, 2);
        scrape = Make(0.4f, t => (White() * 0.5f + Square(t * 1870 + 3f * Sin(t * 31)) * 0.22f) * Envelope(t, 0.4f, 0.005f, 0.3f));
        float rubble = 0f;
        crash = Make(1.3f, t =>
        {
            rubble += (White() - rubble) * 0.35f;
            float bang = rubble * MathF.Exp(-t * 7f) * 1.9f;
            float thud = Sin(70f * t - 22f * t * t) * MathF.Exp(-t * 9f);
            float clatter = White() * MathF.Exp(-(t % 0.17f) * 45f) * MathF.Exp(-t * 2.6f) * 0.5f;
            float hubcap = Sin(t * 1240) * MathF.Exp(-(t % 0.11f) * 26f) * MathF.Exp(-t * 2.2f) * 0.14f;
            return bang + thud * 0.9f + clatter + hubcap;
        }, 1);
        // Slide whistle for the flight: up first, then a long way down.
        whistle = Make(1.5f, t =>
        {
            float cycles = t < 0.35f ? 700f * t + 900f * t * t : 355.25f + 1330f * (t - 0.35f) - 440f * (t - 0.35f) * (t - 0.35f);
            return (Sin(cycles) + 0.2f * Sin(cycles * 2)) * 0.3f * Envelope(t, 1.5f, 0.03f, 0.3f);
        }, 1);
        boing = Make(0.4f, t => Sin(150f * t + 5f * Sin(t * 17f) * MathF.Exp(-t * 6f)) * MathF.Exp(-t * 8f) * 0.8f, 4);
        blip = Make(0.16f, t => (Sin(t * 660) + 0.4f * Sin(t * 1320)) * 0.35f * MathF.Exp(-t * 18f), 4);
        // Two dry clacks: pushing the switch and the contact snapping over.
        click = Make(0.07f, t => (White() * 0.7f + Sin(t * 2300) * 0.5f) * (MathF.Exp(-t * 420f) + (t > 0.022f ? 0.8f * MathF.Exp(-(t - 0.022f) * 300f) : 0f)), 4);
        // A gear going in: a dull knock with a short rattle.
        shift = Make(0.12f, t => (Sin(t * 170) * 0.7f * MathF.Exp(-t * 55f) + White() * 0.3f * MathF.Exp(-t * 130f)
            + (t > 0.035f ? 0.3f * Sin(t * 1150) * MathF.Exp(-(t - 0.035f) * 110f) : 0f)) * Envelope(t, 0.12f, 0.001f, 0.03f), 4);
        // The drawer of a cash register: a clack, then two bells.
        purchase = Make(0.95f, t =>
        {
            float bells = 0f;
            foreach (var (begin, note) in new[] { (0.05f, 1568f), (0.16f, 2093f) })
                if (t > begin) bells += (Sin((t - begin) * note) + 0.4f * Sin((t - begin) * note * 2.41f)) * MathF.Exp(-(t - begin) * 6.5f);
            return (White() * MathF.Exp(-t * 90f) * 0.7f + bells * 0.34f) * Envelope(t, 0.95f, 0.002f, 0.2f);
        }, 2);
        // A deep bang that drops, with a bit of hissing powder.
        float powder = 0f;
        cannon = Make(0.75f, t =>
        {
            powder += (White() - powder) * (0.12f + 0.6f * MathF.Exp(-t * 30f));
            return MathF.Tanh((Sin(118f * t - 62f * t * t) * MathF.Exp(-t * 7f) * 1.5f + powder * MathF.Exp(-t * 11f) * 2.2f) * 1.5f) * 0.85f * Envelope(t, 0.75f, 0.001f, 0.2f);
        }, 2);
        // Longer and rougher, with rumbling at the end and parts that come down one after the other.
        float blast = 0f, rolling = 0f;
        explosion = Make(1.9f, t =>
        {
            blast += (White() - blast) * (0.06f + 0.5f * MathF.Exp(-t * 9f));
            rolling += (White() - rolling) * 0.02f;
            float bang = blast * MathF.Exp(-t * 3.6f) * 2.6f + Sin(64f * t - 14f * t * t) * MathF.Exp(-t * 4.5f);
            float parts = t > 0.55f ? Sin(t * (900f + 130f * MathF.Floor(t / 0.19f))) * MathF.Exp(-(t % 0.19f) * 34f) * MathF.Exp(-(t - 0.55f) * 2.4f) * 0.16f : 0f;
            return (MathF.Tanh(bang * 1.4f) * 0.85f + rolling * MathF.Exp(-t * 1.8f) * 2.4f + parts) * Envelope(t, 1.9f, 0.002f, 0.4f);
        }, 4);
        // Faster than sound: two dry bangs right after each other, then thunder that rolls away over the fields.
        float crack = 0f, thunder = 0f;
        bang = Make(2.4f, t =>
        {
            crack += (White() - crack) * 0.55f;
            thunder += (White() - thunder) * 0.018f;
            float knock = 0f;
            foreach (float begin in (float[])[0f, 0.13f])
                if (t >= begin) knock += (Sin(58f * (t - begin)) * 1.4f + crack * 1.3f) * MathF.Exp(-(t - begin) * 17f);
            return (MathF.Tanh(knock * 1.3f) * 0.9f + thunder * 3.4f * MathF.Exp(-t * 1.7f) * Math.Clamp(t * 9f, 0f, 1f)) * Envelope(t, 2.4f, 0.001f, 0.7f);
        }, 2);
        // The next shell slides in and the lock closes.
        reload = Make(0.2f, t => (Sin(t * 640) * 0.35f * MathF.Exp(-t * 60f) + (t > 0.08f ? (Sin(t * 210) * 0.6f + White() * 0.25f) * MathF.Exp(-(t - 0.08f) * 60f) : 0f))
            * Envelope(t, 0.2f, 0.001f, 0.04f), 2);
        // The jet looks for somebody, and has found somebody.
        lockTick = Make(0.05f, t => Sin(t * 1180) * 0.4f * Envelope(t, 0.05f, 0.004f, 0.03f), 4);
        lockedOn = Make(0.24f, t => (t < 0.08f ? Sin(t * 1318) : Sin(t * 1760) + 0.25f * Sin(t * 3520)) * 0.36f
            * Envelope(t < 0.08f ? t : t - 0.08f, t < 0.08f ? 0.08f : 0.16f, 0.003f, 0.05f), 3);
        // The locks of a suitcase snap shut, then its rocket starts and is gone.
        float hiss = 0f, push = 0f;
        launch = Make(1.1f, t =>
        {
            float rocket = MathF.Max(0f, t - 0.1f), loud = Math.Clamp(rocket * 14f, 0f, 1f) * MathF.Exp(-rocket * 3.4f);
            hiss += (White() - hiss) * (0.1f + 0.42f * MathF.Exp(-rocket * 4f));
            push += (White() - push) * 0.03f;
            float snap = (White() * 0.6f + Sin(t * 1900) * 0.5f) * (MathF.Exp(-t * 300f) + (t > 0.05f ? MathF.Exp(-(t - 0.05f) * 260f) : 0f));
            return MathF.Tanh(snap * 0.7f + (hiss * 1.5f + push * 4.5f) * loud) * 0.8f * Envelope(t, 1.1f, 0.001f, 0.3f);
        }, 3);
        // A balloon that nobody has tied up. Children know this sound.
        float lips = 0f;
        deflate = Make(1.5f, t =>
        {
            float pitch = 210f - 95f * t + 38f * Sin(t * 5.3f);
            lips = (lips + pitch / Rate) % 1f;
            return MathF.Tanh((Square(lips) * 0.8f + White() * 0.35f) * (0.6f + 0.4f * Sin(t * 23f))) * 0.42f * Envelope(t, 1.5f, 0.02f, 0.5f);
        }, 2);
        comboLost = Make(0.4f, t => Square(320f * t - 260f * t * t) * 0.22f * Envelope(t, 0.4f, 0.01f, 0.2f));
        start = Make(0.5f, t => (Sin((t < 0.12f ? 440 : t < 0.24f ? 554 : 659) * t) + 0.3f * Sin((t < 0.12f ? 880 : t < 0.24f ? 1108 : 1318) * t)) * 0.3f * Envelope(t, 0.5f, 0.01f, 0.25f), 1);
    }

    static float Envelope(float t, float length, float attack, float release) =>
        Math.Clamp(t / attack, 0f, 1f) * Math.Clamp((length - t) / release, 0f, 1f);

    static Pool Make(float seconds, Func<float, float> sample, int voices = 3)
    {
        int count = (int)(seconds * Rate);
        short* data = (short*)NativeMemory.Alloc((nuint)count, sizeof(short));
        for (int i = 0; i < count; i++)
            data[i] = (short)(Math.Clamp(sample(i / (float)Rate), -1f, 1f) * 32000f);
        var wave = new Wave { FrameCount = (uint)count, SampleRate = Rate, SampleSize = 16, Channels = 1, Data = data };
        Sound sound = Raylib.LoadSoundFromWave(wave);
        NativeMemory.Free(data);
        return new Pool(sound, voices);
    }

    /// <summary>Takes over the volumes from the settings. Can be called all the time.</summary>
    public void Apply(Settings settings)
    {
        engineGain = Loudness(settings.EngineVolume);
        effectsGain = Loudness(settings.EffectsVolume);
        float wanted = settings.Muted ? 0f : Loudness(settings.MasterVolume);
        if (!available || wanted == master) return;
        master = wanted;
        Raylib.SetMasterVolume(master);

        // Ears do not hear in a straight line: this way half the slider also sounds about half as loud.
        static float Loudness(float volume) => volume * volume;
    }

    /// <summary>Sets what engine and wind should sound like; the sound glides there smoothly.</summary>
    /// <param name="speedRatio">Decides how loud the wind is; 1 is the top speed of the slowest bike.</param>
    public void SetRide(float rpm, float throttle, float speedRatio, float volume, EngineTone engine)
    {
        toneTarget = engine;
        rpmTarget = rpm;
        loadTarget = throttle;
        windTarget = speedRatio * speedRatio;
        volumeTarget = volume * engineGain;
    }

    /// <summary>How loudly the tyres squeal, from 0 to 1.</summary>
    public void SetSqueal(float strength) => squealTarget = strength * effectsGain;

    /// <summary>Must be called every frame to keep the engine running.</summary>
    public void Update()
    {
        if (!available) return;
        for (int i = 0; i < 2 && Raylib.IsAudioStreamProcessed(stream); i++)
        {
            Synthesise();
            Raylib.UpdateAudioStream<float>(stream, block, BlockSize);
        }
    }

    void Synthesise()
    {
        for (int i = 0; i < block.Length; i++)
        {
            rpm += (rpmTarget - rpm) * 0.0006f;
            load += (loadTarget - load) * 0.0005f;
            wind += (windTarget - wind) * 0.0003f;
            volume += (volumeTarget - volume) * 0.0008f;

            tone = new(tone.Pitch + (toneTarget.Pitch - tone.Pitch) * 0.0004f,
                tone.Rumble + (toneTarget.Rumble - tone.Rumble) * 0.0004f, tone.Bite + (toneTarget.Bite - tone.Bite) * 0.0004f,
                tone.Roar + (toneTarget.Roar - tone.Roar) * 0.0004f);
            float frequency = (38f + 205f * rpm) * tone.Pitch;
            phase = (phase + frequency / Rate) % 1f;
            subPhase = (subPhase + frequency * 0.5f / Rate) % 1f;
            float p = phase * MathF.Tau, white = noise.NextSingle() * 2f - 1f;
            float engine = MathF.Sin(p) + 0.55f * MathF.Sin(2 * p + 0.4f) + 0.38f * MathF.Sin(3 * p + 1.1f)
                + (0.12f + 0.2f * load) * tone.Bite * MathF.Sin(5 * p) + tone.Rumble * MathF.Sin(subPhase * MathF.Tau);
            engine = MathF.Tanh(engine * (0.7f + 1.2f * load) + white * 0.1f * load);
            if (tone.Roar > 0.001f) engine += (Jet(white) - engine) * tone.Roar;

            low1 += (white - low1) * (0.03f + 0.16f * wind);
            low2 += (low1 - low2) * 0.35f;
            rumble += (white - rumble) * 0.012f;
            block[i] = volume * (engine * (0.10f + 0.13f * load) + low2 * wind * 0.95f + rumble * wind * 1.4f);

            // Rubber sings with a pitch that is never quite steady.
            squeal += (squealTarget - squeal) * 0.0009f;
            if (squeal < 0.001f) continue;
            squealDrift += (white - squealDrift) * 0.0015f;
            squealPhase = (squealPhase + (760f + 200f * squeal + 5200f * squealDrift) / Rate) % 1f;
            float sing = MathF.Sin(squealPhase * MathF.Tau);
            block[i] += squeal * (0.11f * MathF.Tanh(2.2f * sing + 0.7f * MathF.Sin(2f * squealPhase * MathF.Tau + 0.6f)) + 0.35f * (low1 - low2));
        }
    }

    /// <summary>No pistons: a lot of hot air, with the high song of a turbine on top.</summary>
    float Jet(float white)
    {
        whine = (whine + (620f + 1500f * rpm) / Rate) % 1f;
        roar1 += (white - roar1) * (0.05f + 0.13f * load);
        roar2 += (roar1 - roar2) * 0.3f;
        float song = MathF.Sin(whine * MathF.Tau) + 0.5f * MathF.Sin(whine * MathF.Tau * 2f + 0.7f) + 0.25f * MathF.Sin(whine * MathF.Tau * 3f);
        return MathF.Tanh(roar2 * (3.2f + 4f * load) + rumble * 7f * (0.5f + load)) + song * 0.085f * (0.4f + 0.6f * rpm);
    }

    void Play(Pool? sound, float volume = 1f, float pitch = 1f, float pan = 0f) =>
        sound?.Play(Math.Clamp(volume, 0f, 1f) * effectsGain, pitch, pan);

    public void NearMiss(float pan, int multiplier)
    {
        Play(whoosh, 0.9f, 1.1f, pan);
        Play(blip, 0.55f, MathF.Pow(2f, (multiplier - 1) / 7f));
    }

    public void Pass(float pan, float volume) => Play(whoosh, volume, 0.8f, pan);
    public void Horn(HornSound sound, float pan, float volume, float pitch) => Play(horns.GetValueOrDefault(sound), volume, pitch, pan);
    public void Scrape(float pan) => Play(scrape, 0.7f, 1f, pan);
    public void Crash() => Play(crash);
    public void Whistle() => Play(whistle, 0.5f);
    public void Boing(float strength) => Play(boing, 0.25f + strength * 0.06f, 1.35f - MathF.Min(0.5f, strength * 0.04f));
    public void ComboLost() => Play(comboLost, 0.5f);
    public void Start() => Play(start, 0.6f);
    public void Purchase() => Play(purchase, 0.7f);
    public void Shift(bool up) => Play(shift, 0.6f, up ? 1.1f : 0.9f);
    public void Cannon() => Play(cannon, 0.85f);
    /// <param name="volume">1 right in front of the player, less further away.</param>
    public void Explosion(float pan, float volume) => Play(explosion, volume, 0.95f + 0.1f * noise.NextSingle(), pan);
    public void Reload() => Play(reload, 0.55f);
    public void SonicBoom() => Play(bang, 1f);
    /// <param name="step">1 to 3, higher each time.</param>
    public void LockTick(int step) => Play(lockTick, 0.3f, 0.9f + 0.1f * step);
    public void LockedOn() => Play(lockedOn, 0.45f);
    /// <summary>A suitcase leaves.</summary>
    public void Launch() => Play(launch, 0.95f);
    /// <summary>What is left of a balloon.</summary>
    public void Deflate(float pan) => Play(deflate, 0.5f, 1f, pan);
    /// <summary>The light switch.</summary>
    public void Click(bool on) => Play(click, 0.8f, on ? 1.15f : 0.85f);

    public void Close()
    {
        if (available) Raylib.CloseAudioDevice();
    }
}
