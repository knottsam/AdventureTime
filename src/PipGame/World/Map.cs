using Microsoft.Xna.Framework;
using PipGame.Core;

namespace PipGame.World;

public enum Tile : byte
{
    Void,
    Grass,
    Flowers,
    Path,
    RuinFloor,
    Cliff,
    Water,
    Tree,
    Pine,
    Boulder,
    Fence,
    Solid,      // invisible blocker under props (houses, arches, wells)
    Floor,
    Wall,
    WallLow,
    Pit,
    Carpet,
    Snow,
    Ice,        // slippery
}

public sealed class Warp
{
    public Rectangle Area;      // in tiles
    public string TargetMap;
    public Vector2 TargetPos;   // world XZ
    public float TargetFacing;
}

public sealed class PropInstance
{
    public Mesh Mesh;
    public Matrix World;
    public Color? Tint;
    public bool Outline = true;
}

/// <summary>A tile grid plus static decoration. One tile is one world unit; tile (x, y) covers X [x, x+1], Z [y, y+1].</summary>
public sealed class Map
{
    public readonly string Name;
    public readonly int W, H;
    public readonly Tile[] Tiles;
    public bool IsDungeon;
    public Color Sky = new(150, 210, 245);
    public Color Ambient = Color.White;
    public readonly List<Warp> Warps = new();
    public readonly List<PropInstance> Props = new();
    public string Music = "overworld";
    public string DisplayName = "";
    public bool Snowy;     // overworld ground is snow
    public bool IceTheme;  // dungeon in icy stone

    // Dungeon rooms: the map is a grid of RoomW x RoomH rooms.
    public const int RoomW = 16, RoomH = 12;

    public Map(string name, int w, int h, Tile fill)
    {
        Name = name;
        W = w;
        H = h;
        Tiles = new Tile[w * h];
        Array.Fill(Tiles, fill);
    }

    public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;

    public Tile this[int x, int y]
    {
        get => In(x, y) ? Tiles[y * W + x] : (IsDungeon ? Tile.Void : Tile.Tree);
        set
        {
            if (In(x, y)) Tiles[y * W + x] = value;
        }
    }

    public static bool IsSolid(Tile t) => t switch
    {
        Tile.Void or Tile.Cliff or Tile.Water or Tile.Tree or Tile.Pine or Tile.Boulder or Tile.Fence or Tile.Solid or Tile.Wall or Tile.WallLow => true,
        _ => false,
    };

    /// <summary>Solid for flying things (arrows): low obstacles and water don't stop them.</summary>
    public static bool BlocksProjectiles(Tile t) => t switch
    {
        Tile.Cliff or Tile.Tree or Tile.Pine or Tile.Solid or Tile.Wall or Tile.Void or Tile.Boulder => true,
        _ => false,
    };

    public bool SolidAt(int x, int y) => IsSolid(this[x, y]);

    public Point RoomOf(Vector2 pos) => new((int)MathF.Floor(pos.X / RoomW), (int)MathF.Floor(pos.Y / RoomH));

    public Rectangle RoomRect(Point room) => new(room.X * RoomW, room.Y * RoomH, RoomW, RoomH);

    public Vector2 RoomCentre(Point room) => new(room.X * RoomW + RoomW / 2f, room.Y * RoomH + RoomH / 2f);

    public void Fill(int x0, int y0, int x1, int y1, Tile t)
    {
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            this[x, y] = t;
    }

    public void AddProp(Mesh m, Matrix world, Color? tint = null, bool outline = true) =>
        Props.Add(new PropInstance { Mesh = m, World = world, Tint = tint, Outline = outline });

    // ------------------------------------------------------------ static geometry
    private static float Hash(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return (h & 0xFFFF) / 65535f;
        }
    }

    public StaticBatch BuildStatic(Renderer3D r)
    {
        var prevAmbient = r.Ambient;
        r.Ambient = Ambient;
        var batch = new StaticBatch(r);
        if (IsDungeon)
        {
            // one chunk per room so only the rooms on screen are drawn
            for (int ry = 0; ry < H / RoomH; ry++)
            for (int rx = 0; rx < W / RoomW; rx++)
            {
                var tb = new MeshBuilder();
                for (int y = ry * RoomH; y < (ry + 1) * RoomH; y++)
                for (int x = rx * RoomW; x < (rx + 1) * RoomW; x++)
                    AddTile(tb, x, y);
                batch.Add(tb.Build(), Matrix.Identity, outline: false);
                var room = new Point(rx, ry);
                foreach (var p in Props)
                    if (RoomOf(new Vector2(p.World.Translation.X, p.World.Translation.Z)) == room)
                        batch.Add(p.Mesh, p.World, p.Tint, p.Outline);
                batch.Flush(room);
            }
        }
        else
        {
            var tb = new MeshBuilder();
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                AddTile(tb, x, y);
            batch.Add(tb.Build(), Matrix.Identity, outline: false);
            foreach (var p in Props)
                batch.Add(p.Mesh, p.World, p.Tint, p.Outline);
            batch.Flush();
        }
        r.Ambient = prevAmbient;
        return batch;
    }

    private void AddTile(MeshBuilder tb, int x, int y)
    {
        var t = this[x, y];
        float v = Hash(x, y);
        Color ground;
        switch (t)
        {
            case Tile.Void:
                return;
            case Tile.Grass:
            case Tile.Flowers:
            case Tile.Tree:
            case Tile.Pine:
            case Tile.Boulder:
            case Tile.Fence:
            case Tile.Snow:
            case Tile.Solid when !IsDungeon:
                if (Snowy || t == Tile.Snow)
                {
                    ground = ((x + y) & 1) == 0 ? new Color(240, 246, 252) : new Color(226, 236, 248);
                    ground = Lerp(ground, new Color(214, 226, 244), v * 0.4f);
                }
                else
                {
                    ground = ((x + y) & 1) == 0 ? Pal.Grass : Lerp(Pal.Grass, Pal.GrassDark, 0.3f);
                    ground = Lerp(ground, Pal.GrassDark, v * 0.35f);
                }
                TopQuad(tb, x, y, 0, ground);
                break;
            case Tile.Ice:
                ground = ((x + y) & 1) == 0 ? new Color(176, 222, 248) : new Color(162, 212, 244);
                ground = Lerp(ground, new Color(210, 240, 255), (Hash(x * 3, y) > 0.8f ? 0.8f : 0.1f));
                TopQuad(tb, x, y, 0.004f, ground);
                break;
            case Tile.Path:
                ground = Snowy ? Lerp(new Color(206, 200, 196), new Color(190, 186, 186), v * 0.6f) : Lerp(Pal.Dirt, new Color(200, 160, 105), v * 0.6f);
                TopQuad(tb, x, y, 0.005f, ground);
                break;
            case Tile.RuinFloor:
                ground = Lerp(new Color(196, 186, 160), new Color(170, 160, 140), ((x + y) & 1) * 0.5f + v * 0.3f);
                TopQuad(tb, x, y, 0.005f, ground);
                break;
            case Tile.Floor:
            case Tile.Solid:
                if (IceTheme)
                {
                    ground = ((x + y) & 1) == 0 ? new Color(120, 150, 190) : new Color(108, 138, 178);
                    ground = Lerp(ground, new Color(96, 126, 166), v * 0.4f);
                }
                else
                {
                    ground = ((x + y) & 1) == 0 ? new Color(98, 102, 128) : new Color(86, 90, 114);
                    ground = Lerp(ground, new Color(76, 80, 100), v * 0.4f);
                }
                TopQuad(tb, x, y, 0, ground);
                break;
            case Tile.Carpet:
                ground = IceTheme ? ((x + y) % 2 == 0 ? new Color(70, 90, 170) : new Color(62, 82, 160)) : (x + y) % 2 == 0 ? new Color(150, 50, 70) : new Color(140, 44, 64);
                TopQuad(tb, x, y, 0.005f, ground);
                break;
            case Tile.Water:
                ground = Snowy ? Lerp(new Color(70, 130, 190), new Color(60, 115, 175), v * 0.5f) : Lerp(Pal.Water, new Color(70, 150, 220), v * 0.5f);
                TopQuad(tb, x, y, -0.28f, ground);
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    if (this[x + dx, y + dy] != Tile.Water) SideFace(tb, x, y, d, -0.3f, 0.0f, new Color(150, 120, 80));
                }
                break;
            case Tile.Pit:
                TopQuad(tb, x, y, -2.5f, new Color(14, 10, 18));
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    if (this[x + dx, y + dy] != Tile.Pit) SideFace(tb, x, y, d, -2.5f, 0.0f, new Color(50, 46, 60));
                }
                break;
            case Tile.Cliff:
            {
                float h = 1.3f;
                TopQuad(tb, x, y, h, Snowy ? new Color(244, 248, 252) : Lerp(Pal.Grass, Pal.GrassDark, v * 0.4f));
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    if (this[x + dx, y + dy] != Tile.Cliff)
                    {
                        SideFace(tb, x, y, d, 0, h - 0.18f, Snowy ? Lerp(new Color(130, 140, 170), new Color(110, 120, 150), (x * 3 + y) % 3 * 0.3f) : Lerp(Pal.Rock, Pal.RockDark, (x * 3 + y) % 3 * 0.3f));
                        SideFace(tb, x, y, d, h - 0.18f, h, Snowy ? new Color(225, 235, 248) : Pal.GrassDark);
                    }
                }
                break;
            }
            case Tile.Wall:
            case Tile.WallLow:
            {
                float h = t == Tile.Wall ? 1.25f : 0.35f;
                var top = IceTheme ? Lerp(new Color(226, 240, 252), new Color(206, 226, 246), v) : Lerp(new Color(206, 186, 152), new Color(188, 168, 136), v);
                TopQuad(tb, x, y, h, top);
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    var n = this[x + dx, y + dy];
                    if (n != Tile.Wall && n != Tile.WallLow && n != Tile.Void || (n == Tile.WallLow && t == Tile.Wall))
                    {
                        var side = IceTheme ? Lerp(new Color(150, 186, 222), new Color(126, 164, 206), ((x * 7 + y * 3) % 4) / 4f) : Lerp(new Color(160, 132, 108), new Color(136, 110, 92), ((x * 7 + y * 3) % 4) / 4f);
                        SideFace(tb, x, y, d, 0, h, side);
                        // dark trim along the top edge and a mortar line gives the blocks some definition
                        SideFace(tb, x, y, d, h - 0.06f, h, new Color(70, 52, 50), 0.004f);
                        if (t == Tile.Wall) SideFace(tb, x, y, d, h * 0.48f, h * 0.52f, new Color(110, 88, 76), 0.003f);
                        SideFace(tb, x, y, d, 0, 0.08f, new Color(60, 48, 52), 0.004f);
                    }
                }
                break;
            }
        }
    }

    public static (int dx, int dy) Dir4(int d) => d switch
    {
        0 => (0, -1), // north
        1 => (1, 0),  // east
        2 => (0, 1),  // south
        _ => (-1, 0), // west
    };

    private static Color Lerp(Color a, Color b, float t) => Color.Lerp(a, b, MathHelper.Clamp(t, 0, 1));

    private static void TopQuad(MeshBuilder b, int x, int y, float h, Color c)
    {
        b.SetColor(c);
        b.Quad(new Vector3(x, h, y), new Vector3(x + 1, h, y), new Vector3(x + 1, h, y + 1), new Vector3(x, h, y + 1), Vector3.Up);
    }

    private static void SideFace(MeshBuilder b, int x, int y, int dir, float y0, float y1, Color c, float inset = 0)
    {
        b.SetColor(c);
        Vector3 a, bb, cc, d, n;
        switch (dir)
        {
            case 0: // north face at z = y
                a = new Vector3(x, y0, y - inset); bb = new Vector3(x + 1, y0, y - inset); cc = new Vector3(x + 1, y1, y - inset); d = new Vector3(x, y1, y - inset); n = Vector3.Forward; break;
            case 1: // east face x = x+1
                a = new Vector3(x + 1 + inset, y0, y); bb = new Vector3(x + 1 + inset, y0, y + 1); cc = new Vector3(x + 1 + inset, y1, y + 1); d = new Vector3(x + 1 + inset, y1, y); n = Vector3.Right; break;
            case 2: // south face z = y+1
                a = new Vector3(x, y0, y + 1 + inset); bb = new Vector3(x + 1, y0, y + 1 + inset); cc = new Vector3(x + 1, y1, y + 1 + inset); d = new Vector3(x, y1, y + 1 + inset); n = Vector3.Backward; break;
            default: // west face x = x
                a = new Vector3(x - inset, y0, y); bb = new Vector3(x - inset, y0, y + 1); cc = new Vector3(x - inset, y1, y + 1); d = new Vector3(x - inset, y1, y); n = Vector3.Left; break;
        }
        // For pits and water the visible face points into the hole, so flip when the face sits below ground.
        if (y1 <= 0.001f) n = -n;
        b.Quad(a, bb, cc, d, n);
    }
}
