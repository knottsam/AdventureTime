using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PipGame.Core;

/// <summary>
/// Cartoon renderer that needs no compiled shaders: lighting is quantised into flat
/// cel-shade bands on the CPU and written into vertex colours, and dark outlines are
/// drawn with the "inverted hull" trick (back faces of a slightly inflated copy).
/// </summary>
public sealed class Renderer3D
{
    public readonly GraphicsDevice Device;
    private readonly BasicEffect _fx;
    private VertexPositionColor[] _scratch = new VertexPositionColor[4096];

    public Matrix View;
    public Matrix Projection;
    public Vector3 CameraPosition;
    public Vector3 LightDir = Vector3.Normalize(new Vector3(-0.45f, -1f, -0.55f));
    public Color OutlineColor = new Color(28, 22, 30);
    public float OutlineWidth = 0.035f;
    public Color Ambient = Color.White; // tint applied to everything (darker in dungeons)
    /// <summary>How far colours are drained towards grey, 0 to 1 (the lands while the stones are stolen).</summary>
    public float Grey;

    /// <summary>How much light reaches what is drawn next, (1,1,1) for full: a dark room is drawn dim and blue (the Sunken Ruin's east wing until its shutters open).</summary>
    public Vector3 Light = Vector3.One;

    /// <summary>A colour drained towards a cool grey of the same brightness.</summary>
    public static Color Desaturate(Color c, float amount)
    {
        var v = new Vector3(c.R, c.G, c.B) / 255f;
        return new Color(Desaturate(v, amount)) { A = c.A };
    }

    private static Vector3 Desaturate(Vector3 c, float amount)
    {
        float l = Vector3.Dot(c, new Vector3(0.3f, 0.59f, 0.11f));
        return Vector3.Lerp(c, new Vector3(l * 0.97f, l * 0.98f, l * 1.04f), amount);
    }

    private static readonly RasterizerState CullBack = new() { CullMode = CullMode.CullCounterClockwiseFace };
    private static readonly RasterizerState CullFront = new() { CullMode = CullMode.CullClockwiseFace };
    private static readonly RasterizerState CullNone = new() { CullMode = CullMode.None };
    private static readonly DepthStencilState DepthReadOnly = new() { DepthBufferEnable = true, DepthBufferWriteEnable = false };

    private readonly VertexPositionColor[] _shadowVerts;

    public Renderer3D(GraphicsDevice device)
    {
        Device = device;
        _fx = new BasicEffect(device) { VertexColorEnabled = true, LightingEnabled = false, TextureEnabled = false };
        // Blob shadow disc
        const int seg = 16;
        _shadowVerts = new VertexPositionColor[seg * 3];
        for (int i = 0; i < seg; i++)
        {
            float a0 = MathHelper.TwoPi * i / seg, a1 = MathHelper.TwoPi * (i + 1) / seg;
            _shadowVerts[i * 3] = new VertexPositionColor(Vector3.Zero, new Color(0, 0, 0, 90));
            _shadowVerts[i * 3 + 1] = new VertexPositionColor(new Vector3(MathF.Cos(a0), 0, MathF.Sin(a0)), new Color(0, 0, 0, 70));
            _shadowVerts[i * 3 + 2] = new VertexPositionColor(new Vector3(MathF.Cos(a1), 0, MathF.Sin(a1)), new Color(0, 0, 0, 70));
        }
    }

    public void BeginFrame()
    {
        Light = Vector3.One;
        _fx.DiffuseColor = Light;
        Device.DepthStencilState = DepthStencilState.Default;
        Device.BlendState = BlendState.Opaque;
        Device.RasterizerState = CullBack;
        _fx.View = View;
        _fx.Projection = Projection;
    }

    /// <summary>Three-band cel shading.</summary>
    public float Shade(Vector3 normal)
    {
        float d = Vector3.Dot(normal, -LightDir);
        if (d > 0.55f) return 1.0f;
        if (d > 0.05f) return 0.84f;
        return 0.68f;
    }

    public Color ShadeColor(Color baseColor, Vector3 normal, Color tint, float flash)
    {
        float s = Shade(normal);
        var c = new Vector3(baseColor.R, baseColor.G, baseColor.B) / 255f * s;
        c *= new Vector3(tint.R, tint.G, tint.B) / 255f;
        c *= new Vector3(Ambient.R, Ambient.G, Ambient.B) / 255f;
        if (Grey > 0) c = Desaturate(c, Grey);
        if (flash > 0) c = Vector3.Lerp(c, Vector3.One, MathHelper.Clamp(flash, 0, 1));
        return new Color(c);
    }

    private void Ensure(int n)
    {
        if (_scratch.Length < n) _scratch = new VertexPositionColor[Math.Max(n, _scratch.Length * 2)];
    }

    /// <summary>Draws a mesh with cel shading and an outline.</summary>
    public void Draw(Mesh mesh, Matrix world, Color? tint = null, float flash = 0, bool outline = true, float alpha = 1f)
    {
        int n = mesh.VertexCount;
        if (n == 0) return;
        Ensure(n);
        var t = tint ?? Color.White;
        for (int i = 0; i < n; i++)
        {
            var wn = Vector3.Normalize(Vector3.TransformNormal(mesh.Normals[i], world));
            var col = ShadeColor(mesh.Colors[i], wn, t, flash);
            if (alpha < 1f) col *= alpha;
            _scratch[i] = new VertexPositionColor(mesh.Positions[i], col);
        }
        _fx.World = world;
        _fx.DiffuseColor = Light;
        // a mirrored transform flips triangle winding, so swap which side gets culled
        bool mirrored = world.Determinant() < 0;
        var front = mirrored ? CullFront : CullBack;
        var back = mirrored ? CullBack : CullFront;
        if (alpha < 1f)
        {
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthReadOnly;
        }
        Device.RasterizerState = front;
        _fx.CurrentTechnique.Passes[0].Apply();
        Device.DrawUserPrimitives(PrimitiveType.TriangleList, _scratch, 0, n / 3);

        if (outline && alpha >= 1f)
        {
            float scale = world.Right.Length();
            float w = OutlineWidth / Math.Max(scale, 0.0001f);
            var oc = flash > 0.5f ? Color.White : OutlineColor;
            for (int i = 0; i < n; i++)
                _scratch[i] = new VertexPositionColor(mesh.Positions[i] + mesh.OutlineNormals[i] * w, oc);
            Device.RasterizerState = back;
            _fx.CurrentTechnique.Passes[0].Apply();
            Device.DrawUserPrimitives(PrimitiveType.TriangleList, _scratch, 0, n / 3);
        }
        Device.RasterizerState = CullBack;
        if (alpha < 1f)
        {
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
        }
    }

    public void DrawShadow(Vector3 groundPos, float radius, float strength = 1f)
    {
        _fx.World = Matrix.CreateScale(radius, 1, radius) * Matrix.CreateTranslation(groundPos + new Vector3(0, 0.02f, 0));
        _fx.DiffuseColor = Light;
        Device.BlendState = BlendState.AlphaBlend;
        Device.DepthStencilState = DepthReadOnly;
        Device.RasterizerState = CullNone;
        if (strength < 1f)
        {
            var tmp = new VertexPositionColor[_shadowVerts.Length];
            for (int i = 0; i < tmp.Length; i++) tmp[i] = new VertexPositionColor(_shadowVerts[i].Position, _shadowVerts[i].Color * strength);
            _fx.CurrentTechnique.Passes[0].Apply();
            Device.DrawUserPrimitives(PrimitiveType.TriangleList, tmp, 0, tmp.Length / 3);
        }
        else
        {
            _fx.CurrentTechnique.Passes[0].Apply();
            Device.DrawUserPrimitives(PrimitiveType.TriangleList, _shadowVerts, 0, _shadowVerts.Length / 3);
        }
        Device.BlendState = BlendState.Opaque;
        Device.DepthStencilState = DepthStencilState.Default;
        Device.RasterizerState = CullBack;
    }

    /// <summary>Draws raw coloured triangles (already in world space) with alpha blending, e.g. effects.</summary>
    public void DrawTransparent(VertexPositionColor[] verts, int triCount)
    {
        _fx.World = Matrix.Identity;
        _fx.DiffuseColor = Light;
        Device.BlendState = BlendState.AlphaBlend;
        Device.DepthStencilState = DepthReadOnly;
        Device.RasterizerState = CullNone;
        _fx.CurrentTechnique.Passes[0].Apply();
        Device.DrawUserPrimitives(PrimitiveType.TriangleList, verts, 0, triCount);
        Device.BlendState = BlendState.Opaque;
        Device.DepthStencilState = DepthStencilState.Default;
        Device.RasterizerState = CullBack;
    }

    /// <summary>How many static chunks, and how many of their vertices, the last DrawStatic drew (tests check the culling with these).</summary>
    public int StaticChunksDrawn, StaticVertsDrawn;

    public void DrawStatic(StaticBatch batch, Func<Point, bool> roomVisible = null, Func<Point, Vector3> roomLight = null)
    {
        _fx.World = Matrix.Identity;
        // only what the camera can see: a big land is drawn a few chunks at a time
        var view = new BoundingFrustum(View * Projection);
        StaticChunksDrawn = StaticVertsDrawn = 0;
        foreach (var chunk in batch.Chunks)
        {
            if (chunk.Key.HasValue && roomVisible != null && !roomVisible(chunk.Key.Value)) continue;
            if (view.Contains(chunk.Bounds) == ContainmentType.Disjoint) continue;
            StaticChunksDrawn++;
            StaticVertsDrawn += (chunk.Main?.VertexCount ?? 0) + (chunk.Outline?.VertexCount ?? 0);
            _fx.DiffuseColor = chunk.Key.HasValue && roomLight != null ? roomLight(chunk.Key.Value) : Vector3.One;
            if (chunk.Main != null)
            {
                Device.RasterizerState = CullBack;
                Device.SetVertexBuffer(chunk.Main);
                _fx.CurrentTechnique.Passes[0].Apply();
                Device.DrawPrimitives(PrimitiveType.TriangleList, 0, chunk.Main.VertexCount / 3);
            }
            if (chunk.Outline != null)
            {
                Device.RasterizerState = CullFront;
                Device.SetVertexBuffer(chunk.Outline);
                _fx.CurrentTechnique.Passes[0].Apply();
                Device.DrawPrimitives(PrimitiveType.TriangleList, 0, chunk.Outline.VertexCount / 3);
            }
        }
        Device.SetVertexBuffer(null);
        _fx.DiffuseColor = Light;
        Device.RasterizerState = CullBack;
    }
}

/// <summary>Pre-lit, pre-transformed geometry for things that never move (terrain, trees, walls).</summary>
public sealed class StaticBatch : IDisposable
{
    public sealed class Chunk
    {
        public VertexBuffer Main;
        public VertexBuffer Outline;
        public Point? Key; // dungeon room this chunk belongs to (null = drawn whenever it's in view)
        public BoundingBox Bounds; // everything in it, outlines included: a chunk out of view isn't drawn
    }

    public readonly List<Chunk> Chunks = new();
    private Point? _pendingKey = null;
    private readonly List<VertexPositionColor> _main = new();
    private readonly List<VertexPositionColor> _outline = new();
    private readonly Renderer3D _r;
    private readonly GraphicsDevice _device;

    public StaticBatch(Renderer3D r)
    {
        _r = r;
        _device = r.Device;
    }

    public void Add(Mesh mesh, Matrix world, Color? tint = null, bool outline = true, float outlineWidth = -1)
    {
        var t = tint ?? Color.White;
        float scale = world.Right.Length();
        float w = (outlineWidth < 0 ? _r.OutlineWidth : outlineWidth) / Math.Max(scale, 0.0001f);
        for (int i = 0; i < mesh.VertexCount; i++)
        {
            var wn = Vector3.Normalize(Vector3.TransformNormal(mesh.Normals[i], world));
            _main.Add(new VertexPositionColor(Vector3.Transform(mesh.Positions[i], world), _r.ShadeColor(mesh.Colors[i], wn, t, 0)));
            if (outline)
                _outline.Add(new VertexPositionColor(Vector3.Transform(mesh.Positions[i] + mesh.OutlineNormals[i] * w, world), _r.OutlineColor));
        }
        if (_main.Count > 60000) Flush(_pendingKey);
    }

    public void Flush(Point? key = null)
    {
        if (_main.Count == 0 && _outline.Count == 0) return;
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        foreach (var v in _main) { min = Vector3.Min(min, v.Position); max = Vector3.Max(max, v.Position); }
        foreach (var v in _outline) { min = Vector3.Min(min, v.Position); max = Vector3.Max(max, v.Position); }
        var c = new Chunk { Key = key, Bounds = new BoundingBox(min, max) };
        if (_main.Count > 0)
        {
            c.Main = new VertexBuffer(_device, typeof(VertexPositionColor), _main.Count, BufferUsage.WriteOnly);
            c.Main.SetData(_main.ToArray());
        }
        if (_outline.Count > 0)
        {
            c.Outline = new VertexBuffer(_device, typeof(VertexPositionColor), _outline.Count, BufferUsage.WriteOnly);
            c.Outline.SetData(_outline.ToArray());
        }
        Chunks.Add(c);
        _main.Clear();
        _outline.Clear();
    }

    public void Dispose()
    {
        foreach (var c in Chunks)
        {
            c.Main?.Dispose();
            c.Outline?.Dispose();
        }
        Chunks.Clear();
    }
}
