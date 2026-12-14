using Microsoft.Xna.Framework;

namespace PipGame.Core;

/// <summary>
/// A model built of separate parts that turn about their own pivots: body → head → jaw, body → leg →
/// paw. Each part's mesh is built in model space in its rest pose, exactly where it sits on the whole
/// model, and given a pivot point (also in model space) and a parent. A <see cref="Pose"/> turns and
/// shifts parts; children follow their parents.
/// </summary>
public sealed class RigModel
{
    public readonly List<string> Names = new();
    public readonly List<Mesh> Meshes = new();
    public readonly List<int> Parents = new();
    public readonly List<Vector3> Pivots = new();
    public int Count => Names.Count;

    /// <summary>Adds a part. Parents must be added before their children. Returns the part's index.</summary>
    public int Add(string name, Mesh mesh, Vector3 pivot, string parent = null)
    {
        int p = parent == null ? -1 : IndexOf(parent);
        if (parent != null && p < 0) throw new ArgumentException($"rig part {name}: no parent {parent}");
        Names.Add(name);
        Meshes.Add(mesh);
        Parents.Add(p);
        Pivots.Add(pivot);
        return Names.Count - 1;
    }

    public int IndexOf(string name) => Names.IndexOf(name);

    public int this[string name] => IndexOf(name) is var i and >= 0 ? i : throw new ArgumentException("no rig part " + name);
}

/// <summary>
/// How each part of a rig is turned (radians about X, Y and Z: pitch, yaw, roll) and shifted (in model
/// space). On a model whose front is +Z, a positive X turn swings a hanging leg's foot backwards and
/// tips a head down.
/// </summary>
public sealed class Pose
{
    public readonly Vector3[] Turn, Shift, Size;

    public Pose(RigModel model)
    {
        Turn = new Vector3[model.Count];
        Shift = new Vector3[model.Count];
        Size = new Vector3[model.Count];
        Array.Fill(Size, Vector3.One);
    }

    public Pose Clear()
    {
        Array.Clear(Turn);
        Array.Clear(Shift);
        Array.Fill(Size, Vector3.One);
        return this;
    }

    public Pose Set(int part, float x = 0, float y = 0, float z = 0)
    {
        Turn[part] = new Vector3(x, y, z);
        return this;
    }

    public Pose Add(int part, float x = 0, float y = 0, float z = 0)
    {
        Turn[part] += new Vector3(x, y, z);
        return this;
    }

    public Pose Move(int part, float x = 0, float y = 0, float z = 0)
    {
        Shift[part] += new Vector3(x, y, z);
        return this;
    }

    /// <summary>Stretches a part about its pivot (children stretch with it); a part shrunk to nothing is not drawn.</summary>
    public Pose Scale(int part, float x, float y, float z)
    {
        Size[part] = new Vector3(x, y, z);
        return this;
    }

    public Pose Scale(int part, float all) => Scale(part, all, all, all);

    public void CopyFrom(Pose o)
    {
        Array.Copy(o.Turn, Turn, Turn.Length);
        Array.Copy(o.Shift, Shift, Shift.Length);
        Array.Copy(o.Size, Size, Size.Length);
    }
}

/// <summary>
/// One creature's rig: the pose it is in now and the pose it is heading for. Each frame the owner
/// clears <see cref="Target"/>, sets the pose its state wants, then calls <see cref="Ease"/>, so the
/// creature eases from one pose into the next over a few frames instead of snapping.
/// </summary>
public sealed class Rig
{
    public readonly RigModel Model;
    public readonly Pose Now, Target;
    private readonly Matrix[] _world;
    private bool _started;

    public Rig(RigModel model)
    {
        Model = model;
        Now = new Pose(model);
        Target = new Pose(model);
        _world = new Matrix[model.Count];
    }

    /// <summary>Moves the pose towards the target. 'rate' is roughly how many times a second it closes
    /// the gap: 10 settles in about a quarter of a second, 30 is nearly a snap. The first call jumps.</summary>
    public void Ease(float dt, float rate = 12)
    {
        if (!_started)
        {
            Now.CopyFrom(Target);
            _started = true;
            return;
        }
        float k = 1 - MathF.Exp(-rate * dt);
        for (int i = 0; i < Model.Count; i++)
        {
            Now.Turn[i] += (Target.Turn[i] - Now.Turn[i]) * k;
            Now.Shift[i] += (Target.Shift[i] - Now.Shift[i]) * k;
            Now.Size[i] += (Target.Size[i] - Now.Size[i]) * k;
        }
    }

    /// <summary>Jumps straight to the target pose.</summary>
    public void Snap()
    {
        Now.CopyFrom(Target);
        _started = true;
    }

    /// <summary>Where a part is in model space this frame (call after <see cref="Draw"/> or <see cref="Solve"/>).</summary>
    public Matrix PartMatrix(int part) => _world[part];

    public void Solve()
    {
        for (int i = 0; i < Model.Count; i++)
        {
            var pv = Model.Pivots[i];
            var t = Now.Turn[i];
            var m = Matrix.CreateTranslation(-pv) * Matrix.CreateScale(Now.Size[i]) * Matrix.CreateFromYawPitchRoll(t.Y, t.X, t.Z) * Matrix.CreateTranslation(pv + Now.Shift[i]);
            int p = Model.Parents[i];
            _world[i] = p >= 0 ? m * _world[p] : m;
        }
    }

    public void Draw(Renderer3D r, Matrix root, float flash = 0, Color? tint = null)
    {
        Solve();
        for (int i = 0; i < Model.Count; i++)
        {
            var s = Now.Size[i];
            if (MathF.Min(s.X, MathF.Min(s.Y, s.Z)) < 0.03f) continue;
            r.Draw(Model.Meshes[i], _world[i] * root, tint, flash);
        }
    }
}
