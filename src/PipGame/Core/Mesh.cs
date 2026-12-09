using Microsoft.Xna.Framework;

namespace PipGame.Core;

/// <summary>A flat-shaded triangle mesh with per-face colours, built in code.</summary>
public sealed class Mesh
{
    public Vector3[] Positions;
    public Vector3[] Normals;        // flat face normal per vertex
    public Vector3[] OutlineNormals; // smoothed normal per vertex, used to push the outline hull out
    public Color[] Colors;
    public int VertexCount => Positions.Length;
    public BoundingSphere Bounds;
}

/// <summary>
/// Builds meshes from simple primitives. Every triangle is given an outward direction,
/// and the builder fixes its winding so front faces always face outward.
/// </summary>
public sealed class MeshBuilder
{
    private readonly List<Vector3> _pos = new();
    private readonly List<Vector3> _nrm = new();
    private readonly List<Color> _col = new();
    private readonly Stack<Matrix> _stack = new();
    private Matrix _xf = Matrix.Identity;

    public Color Color = Color.White;

    public MeshBuilder Push(Matrix m)
    {
        _stack.Push(_xf);
        _xf = m * _xf;
        return this;
    }

    public MeshBuilder Pop()
    {
        _xf = _stack.Pop();
        return this;
    }

    public MeshBuilder SetColor(Color c)
    {
        Color = c;
        return this;
    }

    /// <summary>Adds a triangle; 'outward' is any point inside the solid (used to orient the face).</summary>
    public void TriInside(Vector3 a, Vector3 b, Vector3 c, Vector3 insidePoint)
    {
        a = Vector3.Transform(a, _xf);
        b = Vector3.Transform(b, _xf);
        c = Vector3.Transform(c, _xf);
        var ins = Vector3.Transform(insidePoint, _xf);
        var centre = (a + b + c) / 3f;
        AddWorldTri(a, b, c, centre - ins);
    }

    /// <summary>Adds a triangle with an explicit outward direction (in local space).</summary>
    public void TriDir(Vector3 a, Vector3 b, Vector3 c, Vector3 outwardLocal)
    {
        a = Vector3.Transform(a, _xf);
        b = Vector3.Transform(b, _xf);
        c = Vector3.Transform(c, _xf);
        var o = Vector3.TransformNormal(outwardLocal, _xf);
        AddWorldTri(a, b, c, o);
    }

    private void AddWorldTri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
    {
        var n = Vector3.Cross(b - a, c - a);
        if (n.LengthSquared() < 1e-12f) return;
        // MonoGame culls counter-clockwise faces, so front faces need cross(b-a, c-a) pointing away from the viewer.
        if (Vector3.Dot(n, outward) > 0)
        {
            (b, c) = (c, b);
            n = -n;
        }
        var faceNormal = Vector3.Normalize(-n);
        _pos.Add(a); _pos.Add(b); _pos.Add(c);
        _nrm.Add(faceNormal); _nrm.Add(faceNormal); _nrm.Add(faceNormal);
        _col.Add(Color); _col.Add(Color); _col.Add(Color);
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
    {
        TriDir(a, b, c, outward);
        TriDir(a, c, d, outward);
    }

    /// <summary>Axis-aligned box centred at 'centre' with full size 'size'.</summary>
    public MeshBuilder Box(Vector3 centre, Vector3 size, bool bottom = true)
    {
        var h = size / 2f;
        Vector3 P(float x, float y, float z) => centre + new Vector3(x * h.X, y * h.Y, z * h.Z);
        Quad(P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), Vector3.Up);
        if (bottom) Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), Vector3.Down);
        Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), Vector3.Backward);
        Quad(P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), Vector3.Forward);
        Quad(P(1, -1, -1), P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), Vector3.Right);
        Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), Vector3.Left);
        return this;
    }

    /// <summary>Tapered prism along Y from y0 (radius r0) to y1 (radius r1). r1 = 0 makes a cone.</summary>
    public MeshBuilder Cylinder(Vector3 baseCentre, float r0, float r1, float height, int sides = 8, bool caps = true, float rotOffset = 0)
    {
        var inside = baseCentre + new Vector3(0, height * 0.5f, 0);
        if (r1 <= 0.0001f) inside = baseCentre + new Vector3(0, height * 0.25f, 0);
        for (int i = 0; i < sides; i++)
        {
            float a0 = rotOffset + MathHelper.TwoPi * i / sides;
            float a1 = rotOffset + MathHelper.TwoPi * (i + 1) / sides;
            var d0 = new Vector3(MathF.Cos(a0), 0, MathF.Sin(a0));
            var d1 = new Vector3(MathF.Cos(a1), 0, MathF.Sin(a1));
            var b0 = baseCentre + d0 * r0;
            var b1 = baseCentre + d1 * r0;
            var t0 = baseCentre + new Vector3(0, height, 0) + d0 * r1;
            var t1 = baseCentre + new Vector3(0, height, 0) + d1 * r1;
            TriInside(b0, b1, t1, inside);
            if (r1 > 0.0001f) TriInside(b0, t1, t0, inside);
            if (caps)
            {
                TriInside(baseCentre, b0, b1, inside);
                if (r1 > 0.0001f) TriInside(baseCentre + new Vector3(0, height, 0), t0, t1, inside);
            }
        }
        return this;
    }

    /// <summary>Low-poly ellipsoid.</summary>
    public MeshBuilder Sphere(Vector3 centre, Vector3 radii, int slices = 8, int stacks = 5)
    {
        Vector3 P(int st, int sl)
        {
            float phi = MathHelper.Pi * st / stacks;
            float th = MathHelper.TwoPi * sl / slices;
            return centre + new Vector3(MathF.Sin(phi) * MathF.Cos(th) * radii.X, MathF.Cos(phi) * radii.Y, MathF.Sin(phi) * MathF.Sin(th) * radii.Z);
        }
        for (int st = 0; st < stacks; st++)
        for (int sl = 0; sl < slices; sl++)
        {
            var a = P(st, sl);
            var b = P(st, sl + 1);
            var c = P(st + 1, sl + 1);
            var d = P(st + 1, sl);
            if (st != 0) TriInside(a, b, d, centre);
            if (st != stacks - 1) TriInside(b, c, d, centre);
        }
        return this;
    }

    public MeshBuilder Sphere(Vector3 centre, float r, int slices = 8, int stacks = 5) => Sphere(centre, new Vector3(r), slices, stacks);

    /// <summary>A pyramid/wedge shape: base quad at y0, apex point.</summary>
    public MeshBuilder Pyramid(Vector3 baseCentre, Vector2 baseSize, Vector3 apex)
    {
        var h = baseSize / 2;
        var p0 = baseCentre + new Vector3(-h.X, 0, -h.Y);
        var p1 = baseCentre + new Vector3(h.X, 0, -h.Y);
        var p2 = baseCentre + new Vector3(h.X, 0, h.Y);
        var p3 = baseCentre + new Vector3(-h.X, 0, h.Y);
        var inside = (p0 + p1 + p2 + p3 + apex) / 5f;
        TriInside(p0, p1, apex, inside);
        TriInside(p1, p2, apex, inside);
        TriInside(p2, p3, apex, inside);
        TriInside(p3, p0, apex, inside);
        TriInside(p0, p1, p2, inside);
        TriInside(p0, p2, p3, inside);
        return this;
    }

    public Mesh Build()
    {
        var m = new Mesh
        {
            Positions = _pos.ToArray(),
            Normals = _nrm.ToArray(),
            Colors = _col.ToArray(),
        };
        // Smooth normals for the outline hull: average face normals of coincident vertices.
        var acc = new Dictionary<(int, int, int), Vector3>();
        (int, int, int) Key(Vector3 p) => ((int)MathF.Round(p.X * 1000), (int)MathF.Round(p.Y * 1000), (int)MathF.Round(p.Z * 1000));
        for (int i = 0; i < m.Positions.Length; i++)
        {
            var k = Key(m.Positions[i]);
            acc[k] = acc.TryGetValue(k, out var v) ? v + m.Normals[i] : m.Normals[i];
        }
        m.OutlineNormals = new Vector3[m.Positions.Length];
        for (int i = 0; i < m.Positions.Length; i++)
        {
            var v = acc[Key(m.Positions[i])];
            m.OutlineNormals[i] = v.LengthSquared() > 1e-8f ? Vector3.Normalize(v) : m.Normals[i];
        }
        m.Bounds = m.Positions.Length > 0 ? BoundingSphere.CreateFromPoints(m.Positions) : new BoundingSphere();
        return m;
    }
}
