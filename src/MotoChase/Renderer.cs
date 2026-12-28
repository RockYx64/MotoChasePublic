using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// Draws meshes with one shared shader. The world always sits around the origin with "forward" along -Z;
/// the shader bends everything far away, which turns the straight road into curves and hills. Light is
/// calculated before the bending, so the beam of the headlight follows the road.
/// </summary>
sealed unsafe class Renderer
{
    const string VertexShader = """
        #version 330
        in vec3 vertexPosition;
        in vec2 vertexTexCoord;
        in vec3 vertexNormal;
        in vec4 vertexColor;
        uniform mat4 matModel;
        uniform mat4 matView;
        uniform mat4 matProjection;
        uniform vec2 bend;
        out vec3 worldPos;
        out vec3 flatPos;
        out vec3 normal;
        out vec4 color;
        out vec2 flags;
        void main()
        {
            vec4 world = matModel * vec4(vertexPosition, 1.0);
            flatPos = world.xyz;
            world.xy += bend * world.z * world.z * (1.0 - vertexTexCoord.y);
            worldPos = world.xyz;
            normal = mat3(matModel) * vertexNormal;
            color = vertexColor;
            flags = vertexTexCoord;
            gl_Position = matProjection * matView * world;
        }
        """;

    const string FragmentShader = """
        #version 330
        in vec3 worldPos;
        in vec3 flatPos;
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
            vec3 ray = flatPos - lampPos;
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
    readonly Mesh halo, lightPool;
    Material material, texturedMaterial;
    Vector3 cameraPosition;
    Lighting? lighting;
    float sight = 1f;

    /// <summary>Unit cube that glows in the tint colour, used for lamps and sparks.</summary>
    public readonly Mesh GlowCube;

    /// <summary>Unit ball, softly shaded, used for smoke.</summary>
    public readonly Mesh Puff;

    /// <summary>The same ball glowing, used for fire.</summary>
    public readonly Mesh Flame;

    public Renderer()
    {
        shader = Raylib.LoadShaderFromMemory(VertexShader, FragmentShader);
        foreach (string name in (string[])["bend", "cameraPos", "fogColor", "ambientLow", "ambientHigh", "sunColor", "sunDirection",
            "softGlow", "sight", "lampColor", "lampPos", "lampForward", "lampRight"])
            uniforms[name] = Raylib.GetShaderLocation(shader, name);
        material = Raylib.LoadMaterialDefault();
        material.Shader = shader;
        texturedMaterial = Raylib.LoadMaterialDefault();
        Rlgl.SetClipPlanes(0.1, 1600);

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

    /// <summary>A disc of radius 1 facing +Z, bright in the middle and invisible at the edge.</summary>
    static Mesh BuildHalo()
    {
        var b = new MeshBuilder { Glow = true };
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

    /// <param name="headlight">The lamp that lights up the scene, usually the motorcycle's headlight if it is switched on.</param>
    /// <param name="sight">How much further than usual one can see before everything disappears in the haze.</param>
    public void Begin(Camera3D camera, Vector2 bend, Lighting light, Headlight? headlight, float sight = 1f)
    {
        this.sight = sight;
        Raylib.BeginMode3D(camera);
        cameraPosition = camera.Position;
        Set("bend", bend);
        Set("cameraPos", camera.Position);
        Raylib.SetShaderValue(shader, uniforms["sight"], sight, ShaderUniformDataType.Float);
        if (light != lighting)
        {
            lighting = light;
            Set("fogColor", new Vector3(light.Haze.R, light.Haze.G, light.Haze.B) / 255f);
            Set("ambientLow", light.AmbientLow);
            Set("ambientHigh", light.AmbientHigh);
            Set("sunColor", light.Sun);
            Set("sunDirection", light.SunDirection);
            Raylib.SetShaderValue(shader, uniforms["softGlow"], light.SoftGlow, ShaderUniformDataType.Float);
        }
        Set("lampColor", light.Headlight * (headlight?.Strength ?? 0f));
        if (headlight is not Headlight lamp) return;
        Set("lampPos", lamp.Position);
        Set("lampForward", lamp.Forward);
        Set("lampRight", lamp.Right);
    }

    void Set(string name, Vector2 value) => Raylib.SetShaderValue(shader, uniforms[name], value, ShaderUniformDataType.Vec2);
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
        Vector3 toCamera = cameraPosition - position;
        float distance = toCamera.Length();
        if (distance < 0.5f) return;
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
    }

    /// <param name="front">Places the origin on the road between the headlights.</param>
    public void LightPool(Matrix4x4 front, Color color) =>
        Draw(lightPool, front, Util.Fade(color, Visibility(Vector3.Distance(front.Translation, cameraPosition))));

    /// <summary>Added light has to vanish in the haze instead of taking on its colour.</summary>
    float Visibility(float distance) => 1f - Util.SmoothStep((distance / sight - 150f) / 280f);

    /// <summary>Draws a mesh with a picture on it, without light or fog.</summary>
    public void DrawTextured(Mesh mesh, Matrix4x4 transform, Texture2D texture)
    {
        texturedMaterial.Maps[(int)MaterialMapIndex.Albedo].Texture = texture;
        Raylib.DrawMesh(mesh, texturedMaterial, Matrix4x4.Transpose(transform));
    }

    public void Draw(Mesh mesh, Matrix4x4 transform) => Draw(mesh, transform, Palette.White);

    public void Draw(Mesh mesh, Matrix4x4 transform, Color tint)
    {
        material.Maps[(int)MaterialMapIndex.Albedo].Color = tint;
        // System.Numerics stores matrices the other way round than raylib.
        Raylib.DrawMesh(mesh, material, Matrix4x4.Transpose(transform));
    }
}
