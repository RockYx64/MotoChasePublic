using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// Draws meshes with one shared shader. The world always sits around the origin with "forward" along -Z, as if the road
/// was straight. The shader then puts everything to its place along the <see cref="RoadPath"/>, which turns the straight
/// road into curves and hills.
/// </summary>
sealed unsafe class Renderer
{
    const string VertexShader = """
        #version 330
        in vec3 vertexPosition;
        in vec2 vertexTexCoord;
        in vec2 vertexTexCoord2;
        in vec3 vertexNormal;
        in vec4 vertexColor;
        uniform mat4 matModel;
        uniform mat4 matView;
        uniform mat4 matProjection;
        uniform sampler2D road;
        uniform vec4 roadGrid;
        uniform vec3 roadUp;
        uniform float rigid;
        uniform vec2 wheels;
        out vec3 worldPos;
        out vec3 normal;
        out vec4 color;
        out vec2 flags;
        void main()
        {
            vec3 position = vertexPosition, facing = vertexNormal;
            color = vertexColor;
            // See MeshBuilder.Axle.
            float radius = abs(vertexTexCoord2.x);
            if (radius > 0.0)
            {
                float turned = wheels.x / radius;
                mat2 turn = mat2(cos(turned), -sin(turned), sin(turned), cos(turned));
                vec2 axle = vec2(radius, vertexTexCoord2.y);
                position.yz = axle + turn * (position.yz - axle);
                facing.yz = turn * facing.yz;
                if (vertexTexCoord2.x < 0.0) color.rgb = mix(color.rgb, vec3(0.44, 0.45, 0.48), wheels.y);
            }
            vec4 world = matModel * vec4(position, 1.0);
            normal = mat3(matModel) * facing;
            // The sky does not follow the road, and rigid things are already where they belong.
            if (vertexTexCoord.y < 0.5 && rigid < 0.5)
            {
                // The same as RoadPath.Frame.
                float step = roadGrid.y, along = -world.z - roadGrid.x, at = clamp(along / step, 0.0, roadGrid.z - 1.0);
                int i = min(int(at), int(roadGrid.z) - 2);
                float t = at - float(i), t2 = t * t, t3 = t2 * t;
                vec3 a = texelFetch(road, ivec2(i, 0), 0).xyz, b = texelFetch(road, ivec2(i + 1, 0), 0).xyz;
                vec3 da = texelFetch(road, ivec2(i, 1), 0).xyz, db = texelFetch(road, ivec2(i + 1, 1), 0).xyz;
                vec3 forward = normalize(mix(da, db, t));
                vec3 place = a * (2.0 * t3 - 3.0 * t2 + 1.0) + da * (step * (t3 - 2.0 * t2 + t)) + b * (3.0 * t2 - 2.0 * t3) + db * (step * (t3 - t2))
                    + forward * (along - at * step);
                vec3 right = normalize(cross(forward, roadUp)), up = cross(right, forward);
                world.xyz = place + right * world.x + up * world.y;
                normal = right * normal.x + up * normal.y - forward * normal.z;
            }
            worldPos = world.xyz;
            flags = vertexTexCoord;
            gl_Position = matProjection * matView * world;
        }
        """;

    const string FragmentShader = """
        #version 330
        in vec3 worldPos;
        in vec3 normal;
        in vec4 color;
        in vec2 flags;
        uniform vec4 colDiffuse;
        uniform vec3 cameraPos;
        uniform vec3 fogColor;
        uniform vec3 ambientLow;
        uniform vec3 ambientHigh;
        uniform vec3 sunColor;
        uniform vec3 sunDirection;
        uniform float softGlow;
        uniform float sight;
        uniform vec3 lampColor;
        uniform vec3 lampPos;
        uniform vec3 lampForward;
        uniform vec3 lampRight;
        out vec4 finalColor;

        vec3 headlight(vec3 n)
        {
            vec3 ray = worldPos - lampPos;
            float ahead = dot(ray, lampForward);
            if (lampColor.r <= 0.0 || ahead <= 0.0) return vec3(0.0);
            float side = dot(ray, lampRight) / ahead, up = dot(ray, cross(lampRight, lampForward)) / ahead;
            float beam = exp(-side * side * 4.5) * exp(-up * up * (up > 0.0 ? 20.0 : 5.0));
            float reach = smoothstep(0.0, 2.0, ahead) * (1.0 - smoothstep(25.0, 160.0, ahead));
            return lampColor * beam * reach * (0.42 + 0.58 * max(dot(n, -normalize(ray)), 0.0));
        }

        void main()
        {
            vec3 n = normalize(normal);
            vec3 ambient = mix(ambientLow, ambientHigh, n.y * 0.5 + 0.5);
            vec3 light = ambient + sunColor * max(dot(n, sunDirection), 0.0) + headlight(n);
            vec4 base = color * colDiffuse;
            vec3 lit = base.rgb * mix(light, vec3(1.0), flags.x > 0.99 ? 1.0 : flags.x * softGlow);
            float fog = smoothstep(150.0 * sight, 450.0 * sight, distance(worldPos, cameraPos)) * (1.0 - flags.y);
            finalColor = vec4(mix(lit, fogColor, fog), base.a);
        }
        """;

    readonly Shader shader;
    readonly Dictionary<string, int> uniforms = [];
    readonly Texture2D roadTexture;
    readonly Mesh halo, lightPool;
    Material material, texturedMaterial;
    Vector3 cameraPosition, cameraForward, cameraRight, cameraUp;
    /// <summary>How wide and how high the picture is, as the tangent of half its angle.</summary>
    float viewX, viewY;
    /// <summary>See <see cref="BeginRigid"/>. The shader only hears about it when something is drawn.</summary>
    Matrix4x4? stand;
    bool shaderIsRigid;
    Lighting? lighting;
    float sight = 1f;

    /// <summary>Where the road goes from the place of the current picture.</summary>
    public RoadPath Path { get; } = new();

    /// <summary>Unit cube that glows in the tint colour, used for lamps and sparks.</summary>
    public readonly Mesh GlowCube;

    /// <summary>Unit ball, softly shaded, used for smoke.</summary>
    public readonly Mesh Puff;

    /// <summary>The same ball glowing, used for fire.</summary>
    public readonly Mesh Flame;

    public Renderer()
    {
        shader = Raylib.LoadShaderFromMemory(VertexShader, FragmentShader);
        foreach (string name in (string[])["road", "roadGrid", "roadUp", "rigid", "wheels", "cameraPos", "fogColor", "ambientLow", "ambientHigh", "sunColor", "sunDirection",
            "softGlow", "sight", "lampColor", "lampPos", "lampForward", "lampRight"])
            uniforms[name] = Raylib.GetShaderLocation(shader, name);
        material = Raylib.LoadMaterialDefault();
        material.Shader = shader;
        // Raylib takes care of the textures in a material, so the road travels along in one that nobody else needs.
        shader.Locs[(int)ShaderLocationIndex.MapHeight] = uniforms["road"];
        roadTexture = LoadRoadTexture();
        material.Maps[(int)MaterialMapIndex.Height].Texture = roadTexture;
        texturedMaterial = Raylib.LoadMaterialDefault();

        var cube = new MeshBuilder { Glow = true };
        cube.Box(Vector3.Zero, Vector3.One, Palette.White);
        GlowCube = cube.Build();

        var ball = new MeshBuilder { SoftGlow = 0.5f };
        ball.Ellipsoid(Vector3.Zero, new Vector3(0.5f), 6, 9, Palette.White);
        Puff = ball.Build();

        var flame = new MeshBuilder { Glow = true };
        flame.Ellipsoid(Vector3.Zero, new Vector3(0.5f), 6, 9, Palette.White);
        Flame = flame.Build();

        halo = BuildHalo();
        lightPool = BuildLightPool();
    }

    static Texture2D LoadRoadTexture()
    {
        var empty = new Vector4[2 * RoadPath.Points];
        fixed (Vector4* pixels = empty)
        {
            var image = new Image { Data = pixels, Width = RoadPath.Points, Height = 2, Mipmaps = 1, Format = PixelFormat.UncompressedR32G32B32A32 };
            return Raylib.LoadTextureFromImage(image);
        }
    }

    /// <summary>
    /// A disc of radius 1 facing +Z, bright in the middle and invisible at the edge. <see cref="Halo"/> knows where the road
    /// goes, so the shader leaves it alone.
    /// </summary>
    static Mesh BuildHalo()
    {
        var b = new MeshBuilder { Glow = true, Sky = true };
        (float Radius, float Alpha)[] rings = [(0f, 1f), (0.12f, 0.8f), (0.3f, 0.3f), (0.6f, 0.08f), (1f, 0f)];
        const int segments = 16;
        for (int ring = 0; ring + 1 < rings.Length; ring++)
            for (int i = 0; i < segments; i++)
                b.Quad(Point(ring, i + 1), Point(ring, i), Point(ring + 1, i), Point(ring + 1, i + 1),
                    Util.Fade(Palette.White, rings[ring].Alpha), Util.Fade(Palette.White, rings[ring + 1].Alpha));
        return b.Build();

        Vector3 Point(int ring, int i)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * i / segments);
            return new Vector3(cos, sin, 0f) * rings[ring].Radius;
        }
    }

    /// <summary>What the headlights of a car draw on the road in front of it, along -Z.</summary>
    static Mesh BuildLightPool()
    {
        var b = new MeshBuilder { Glow = true };
        const int across = 10, along = 9;
        const float length = 24f;
        for (int j = 0; j < along; j++)
            for (int i = 0; i < across; i++)
                b.Quad(Point(i, j), Point(i + 1, j), Point(i + 1, j + 1), Point(i, j + 1),
                    Shade(i, j), Shade(i + 1, j), Shade(i + 1, j + 1), Shade(i, j + 1));
        return b.Build();

        static Vector3 Point(int i, int j)
        {
            float t = (float)j / along;
            return new Vector3((i * 2f / across - 1f) * Util.Lerp(1.1f, 3.6f, t), 0f, -length * t);
        }

        static Color Shade(int i, int j)
        {
            float x = i * 2f / across - 1f, t = (float)j / along;
            return Util.Fade(Palette.White, (1f - x * x) * (1f - x * x) * MathF.Min(1f, t * 5f) * MathF.Pow(1f - t, 1.4f));
        }
    }

    /// <param name="camera">Already at its real place, see <see cref="RoadPath.Place(Camera3D, float)"/>.</param>
    /// <param name="origin">The place on the road that is at zero in this picture.</param>
    /// <param name="headlight">The lamp that lights up the scene, usually the motorcycle's headlight if it is switched on.</param>
    /// <param name="sight">How much further than usual one can see before everything disappears in the haze.</param>
    public void Begin(Camera3D camera, Track track, double origin, Lighting light, Headlight? headlight, float sight = 1f)
    {
        this.sight = sight *= light.Clearness;
        Follow(track, origin);
        // From above one can see for miles. The cockpit is a bit further away than a handlebar, which keeps the depth precise.
        if (track.FromAbove) Rlgl.SetClipPlanes(0.2, 5400); else Rlgl.SetClipPlanes(0.1, 1600);
        Raylib.BeginMode3D(camera);
        cameraPosition = camera.Position;
        cameraForward = Vector3.Normalize(camera.Target - camera.Position);
        cameraRight = Vector3.Normalize(Vector3.Cross(cameraForward, camera.Up));
        cameraUp = Vector3.Cross(cameraRight, cameraForward);
        Matrix4x4 projection = Rlgl.GetMatrixProjection();
        (viewX, viewY) = (1f / projection.M11, 1f / projection.M22);
        Raylib.SetShaderValue(shader, uniforms["roadGrid"], new Vector4(Path.First, Path.Step, RoadPath.Points, 0f), ShaderUniformDataType.Vec4);
        Set("roadUp", Path.Up);
        Set("cameraPos", camera.Position);
        Raylib.SetShaderValue(shader, uniforms["sight"], sight, ShaderUniformDataType.Float);
        if (light != lighting)
        {
            lighting = light;
            Set("fogColor", new Vector3(light.Haze.R, light.Haze.G, light.Haze.B) / 255f);
            Set("ambientLow", light.AmbientLow);
            Set("ambientHigh", light.AmbientHigh);
            Set("sunColor", light.Sun);
            Raylib.SetShaderValue(shader, uniforms["softGlow"], light.SoftGlow, ShaderUniformDataType.Float);
        }
        Set("sunDirection", Vector3.TransformNormal(light.SunDirection, SunTurn(track, origin)));
        Set("lampColor", light.Headlight * (headlight?.Strength ?? 0f));
        if (headlight is not Headlight lamp) return;
        Set("lampPos", lamp.Position);
        Set("lampForward", lamp.Forward);
        Set("lampRight", lamp.Right);
    }

    /// <summary>
    /// How the sun and the moon are turned. On most roads they keep their place in the picture, where they show everything in
    /// the best light. Between hairpins they have to stay where they are in the sky.
    /// </summary>
    public Matrix4x4 SunTurn(Track track, double origin) =>
        track.Heading == null ? Matrix4x4.Identity : Matrix4x4.CreateRotationY(track.Heading(origin)) * Path.Tilt;

    /// <summary>
    /// Until <see cref="EndRigid"/> everything keeps its shape instead of being bent along the road, such as a long truck in
    /// a hairpin.
    /// </summary>
    /// <param name="stand">Puts it to its real place, see <see cref="RoadPath.Stand"/>.</param>
    public void BeginRigid(Matrix4x4 stand) => this.stand = stand;

    public void EndRigid() => stand = null;

    /// <summary>Turns the wheels of what is drawn next, if they are made like those of the traffic, see <see cref="MeshBuilder.Axle"/>.</summary>
    /// <param name="rolled">How many metres they have rolled forward.</param>
    /// <param name="blur">How much of their spokes cannot be seen any more, from 0 to 1.</param>
    public void Wheels(float rolled, float blur) => Raylib.SetShaderValue(shader, uniforms["wheels"], new Vector2(rolled, blur), ShaderUniformDataType.Vec2);

    /// <summary>False if the camera cannot see anything of a ball.</summary>
    /// <param name="middle">Its real place.</param>
    public bool Sees(Vector3 middle, float radius)
    {
        Vector3 way = middle - cameraPosition;
        float ahead = Vector3.Dot(way, cameraForward);
        // A bit less than the length of the slanted edges of the picture, which is always on the safe side.
        return ahead > -radius && MathF.Abs(Vector3.Dot(way, cameraRight)) < ahead * viewX + radius * (1f + viewX)
            && MathF.Abs(Vector3.Dot(way, cameraUp)) < ahead * viewY + radius * (1f + viewY) && way.LengthSquared() < Far(radius) * Far(radius);

        float Far(float radius) => 460f * sight + radius;
    }

    /// <summary>Where the camera really is.</summary>
    public Vector3 Eye => cameraPosition;

    /// <summary>Tells <see cref="Path"/> which place of which road is at zero. <see cref="Begin"/> does it, too.</summary>
    public void Follow(Track track, double origin)
    {
        if (!Path.Follow(track, origin, track.Grid)) return;
        fixed (Vector4* points = Path.Data) Raylib.UpdateTexture(roadTexture, points);
    }

    void Set(string name, Vector3 value) => Raylib.SetShaderValue(shader, uniforms[name], value, ShaderUniformDataType.Vec3);

    public void End() => Raylib.EndMode3D();

    /// <summary>
    /// From here to <see cref="EndGlow"/> everything adds light to the picture instead of covering it. Only for
    /// <see cref="Halo"/> and <see cref="LightPool"/>, after all solid things have been drawn.
    /// </summary>
    public void BeginGlow()
    {
        Raylib.BeginBlendMode(BlendMode.Additive);
        Rlgl.DisableDepthMask();
    }

    public void EndGlow()
    {
        Rlgl.DrawRenderBatchActive();
        Rlgl.EnableDepthMask();
        Raylib.EndBlendMode();
    }

    /// <summary>The glare around a lamp. Always faces the camera and stays visible from far away.</summary>
    public void Halo(Vector3 position, float radius, Color color)
    {
        Matrix4x4? usual = stand;
        position = stand is Matrix4x4 there ? Vector3.Transform(position, there) : Path.Place(position);
        Vector3 toCamera = cameraPosition - position;
        float distance = toCamera.Length();
        if (distance < 0.5f) return;
        stand = null;
        toCamera /= distance;
        Vector3 right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, toCamera)), up = Vector3.Cross(toCamera, right);
        float size = radius * (1f + distance / 70f);
        // In front of the lamp, so the car does not cover half of it.
        Vector3 p = position + toCamera * 0.25f;
        right *= size;
        up *= size;
        Draw(halo, new Matrix4x4(
            right.X, right.Y, right.Z, 0,
            up.X, up.Y, up.Z, 0,
            toCamera.X, toCamera.Y, toCamera.Z, 0,
            p.X, p.Y, p.Z, 1), Util.Fade(color, Visibility(distance)));
        stand = usual;
    }

    /// <param name="front">Places the origin on the road between the headlights.</param>
    public void LightPool(Matrix4x4 front, Color color) =>
        Draw(lightPool, front, Util.Fade(color, Visibility(Vector3.Distance(Path.Place(front.Translation), cameraPosition))));

    /// <summary>Added light has to vanish in the haze instead of taking on its colour.</summary>
    float Visibility(float distance) => 1f - Util.SmoothStep((distance / sight - 150f) / 280f);

    /// <summary>Draws a mesh with a picture on it, without light or fog.</summary>
    public void DrawTextured(Mesh mesh, Matrix4x4 transform, Texture2D texture)
    {
        texturedMaterial.Maps[(int)MaterialMapIndex.Albedo].Texture = texture;
        // Pictures have no shader that knows the road. High up in the jet, even the smallest bend moves the mirror out of its frame.
        if (stand == null) transform = transform with { M43 = 0f } * Path.Frame(transform.M43);
        Raylib.DrawMesh(mesh, texturedMaterial, Matrix4x4.Transpose(transform));
    }

    public void Draw(Mesh mesh, Matrix4x4 transform) => Draw(mesh, transform, Palette.White);

    public void Draw(Mesh mesh, Matrix4x4 transform, Color tint)
    {
        material.Maps[(int)MaterialMapIndex.Albedo].Color = tint;
        if (stand is Matrix4x4 place) transform *= place;
        if (shaderIsRigid != stand.HasValue)
        {
            shaderIsRigid = stand.HasValue;
            Raylib.SetShaderValue(shader, uniforms["rigid"], shaderIsRigid ? 1f : 0f, ShaderUniformDataType.Float);
        }
        // System.Numerics stores matrices the other way round than raylib.
        Raylib.DrawMesh(mesh, material, Matrix4x4.Transpose(transform));
    }
}
