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
    Ash,        // volcanic ground
    Lava,       // like a pit, but it burns
    Sky,        // the edge of a floating island: a long drop to the clouds (a pit)
    Bridge,     // rope-bridge planks over the sky
    Stone,      // a stepping stone standing in water
    Boardwalk,  // wooden planks over water
    Silt,       // the wet floor of a drained basin (the Mirewood Sanctum)
    Vines,      // a living vine bridge over a pit (the Vault of Seasons, in spring)
    Sunway,     // a walkway of sun-glass over a pit, shown once its room is lit (the Sunken Ruin's east wing)
    Roots,      // a bridge of living root over a pit, grown while the lower burrow is watered (the Rootwood Burrow)
    RootWall,   // a tangle of grown root filling a doorway, while the lower burrow is watered
    Icefall,    // a frozen fall of water filling a gap, solid; it thaws to water (the Glacier Temple's Undercroft)
    Crust,      // cooled lava rock, walkable, left where a basin of lava drained (Ember Keep's lava works)
    Pumice,     // a slab of stone afloat on a shaft of lava, walkable while the lava is high (Ember Keep's lava works)
    Windway,    // a bridge of wind over the sky, so strong across the gap it holds Pip up, while the wind blows its way (the Windmill Spire's loft)
    Drowned,    // a low archway flooded to its roof, solid until the water drops (the Mirewood Sanctum's sunken wing)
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
    /// <summary>Set on a dungeon built for swimming (the Mirewood Sanctum): Pip may swim in its water. Outdoors he always may; the older dungeons' water stays out of bounds.</summary>
    public bool SwimDungeon;
    public bool Swimmable => !IsDungeon || SwimDungeon;
    public Color Sky = new(150, 210, 245);
    public Color Ambient = Color.White;
    public readonly List<Warp> Warps = new();
    /// <summary>Tiles with mine-cart track on them (Dagny's mine): a cart rolls along them, over drops too.</summary>
    public readonly HashSet<Point> Rails = new();
    public readonly List<PropInstance> Props = new();
    public string Music = "overworld";
    /// <summary>Parts of a land with a track of their own (Bramble Farm, Hoarfrost Lodge), in tiles; everywhere else plays <see cref="Music"/>.</summary>
    public readonly List<(Rectangle Area, string Track)> MusicAreas = new();
    /// <summary>How far, in tiles, Pip must go out of a music area before its track gives way, so walking along the edge doesn't swap tracks back and forth.</summary>
    public const float MusicAreaMargin = 2f;

    /// <summary>The track for a place: its music area's, or the map's own. The track already playing holds on a little past its area's edge.</summary>
    public string MusicAt(Vector2 pos, string playing = null)
    {
        static bool Inside(Rectangle r, Vector2 p, float m) => p.X >= r.Left - m && p.X < r.Right + m && p.Y >= r.Top - m && p.Y < r.Bottom + m;
        foreach (var (area, track) in MusicAreas)
            if (track == playing && Inside(area, pos, MusicAreaMargin)) return track;
        foreach (var (area, track) in MusicAreas)
            if (Inside(area, pos, 0)) return track;
        return Music;
    }

    /// <summary>Whether a track is this map's own or one of its areas' (not a battle theme or anything else played over it).</summary>
    public bool OwnsMusic(string track) => track == Music || MusicAreas.Exists(a => a.Track == track);
    public string DisplayName = "";
    public bool Snowy;     // overworld ground is snow
    public bool IceTheme;  // dungeon in icy stone
    public bool Volcanic;  // overworld ground is ash
    public bool FireTheme; // dungeon in dark basalt
    public bool Skyward;   // overworld ground is autumn grass on floating islands
    public bool WhaleBack; // ...or, with Skyward, the cloud-whale's hide: blue-grey skin above, a pale belly below
    public bool Autumnal;  // the meadow after the Galestone: grass turning golden-green
    public bool WindTheme; // dungeon in pale stone and timber
    public bool CaveTheme; // dungeon in packed earth and roots
    public bool MireTheme; // dungeon in green-grey stone, moss and weed (the Mirewood Sanctum)
    public bool VaultTheme; // dungeon in old slate and gold (the Vault of Seasons)
    /// <summary>The dungeon hides a map: until Pip finds it, the little map shows only the rooms he has been in.</summary>
    public bool MapChest;
    /// <summary>Rooms drawn in another dungeon's style: "ice", "fire", "wind", "cave", "mire" or "vault". The Vault of Seasons gives each wing its season's look.</summary>
    public readonly Dictionary<Point, string> RoomThemes = new();
    /// <summary>Drained of colour (the stolen stones, chapter six): the ground and everything fixed to it are drawn nearly grey.</summary>
    public bool Greyed;
    /// <summary>How grey a greyed land is drawn; the last ending lowers it to bring the colour back.</summary>
    public const float FullGrey = 0.8f;
    public float GreyAmount = FullGrey;
    /// <summary>The colour behind everything, greyed with the rest when the map is.</summary>
    public Color ClearColor => Greyed ? Renderer3D.Desaturate(Sky, GreyAmount) : Sky;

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

    /// <summary>A tile's colour on the pack's map page: flat and a little muted, like an inked chart.</summary>
    public static Color MapColour(Tile t) => t switch
    {
        Tile.Grass => new(122, 176, 96),
        Tile.Flowers => new(140, 186, 106),
        Tile.Path or Tile.RuinFloor or Tile.Floor or Tile.Carpet => new(214, 186, 134),
        Tile.Cliff or Tile.Wall or Tile.WallLow => new(128, 112, 104),
        Tile.Water => new(92, 150, 210),
        Tile.Tree => new(64, 118, 70),
        Tile.Pine => new(52, 102, 72),
        Tile.Boulder => new(146, 138, 128),
        Tile.Fence or Tile.Bridge or Tile.Boardwalk => new(160, 118, 76),
        Tile.Solid => new(176, 140, 104),
        Tile.Pit or Tile.Void => new(52, 46, 58),
        Tile.Snow => new(236, 240, 246),
        Tile.Ice => new(184, 220, 242),
        Tile.Ash => new(108, 96, 96),
        Tile.Lava => new(232, 112, 52),
        Tile.Sky => new(196, 222, 240),
        Tile.Stone => new(150, 150, 146),
        Tile.Silt => new(132, 118, 88),
        Tile.Vines => new(96, 150, 70),
        Tile.Sunway => new(240, 214, 130),
        Tile.Roots => new(150, 108, 70),
        Tile.RootWall => new(110, 80, 56),
        Tile.Icefall => new(196, 232, 250),
        Tile.Crust => new(84, 62, 58),
        Tile.Pumice => new(150, 128, 112),
        Tile.Windway => new(228, 240, 250),
        Tile.Drowned => new(60, 110, 130),
        _ => new(122, 176, 96),
    };

    /// <summary>Water, or something standing in it: banks are drawn where wet meets dry.</summary>
    public static bool IsWet(Tile t) => t is Tile.Water or Tile.Stone or Tile.Boardwalk or Tile.Drowned;

    public static bool IsSolid(Tile t) => t switch
    {
        Tile.Void or Tile.Cliff or Tile.Water or Tile.Tree or Tile.Pine or Tile.Boulder or Tile.Fence or Tile.Solid or Tile.Wall or Tile.WallLow or Tile.RootWall or Tile.Icefall or Tile.Drowned => true,
        _ => false,
    };

    /// <summary>Solid for flying things (arrows): low obstacles and water don't stop them.</summary>
    public static bool BlocksProjectiles(Tile t) => t switch
    {
        Tile.Cliff or Tile.Tree or Tile.Pine or Tile.Solid or Tile.Wall or Tile.Void or Tile.Boulder or Tile.RootWall or Tile.Icefall or Tile.Drowned => true,
        _ => false,
    };

    public bool SolidAt(int x, int y) => IsSolid(this[x, y]);

    /// <summary>Tiles you fall into: pits, the open sky, and (burning) lava.</summary>
    public static bool IsHole(Tile t) => t is Tile.Pit or Tile.Sky or Tile.Lava;

    /// <summary>A drop you fall down (not lava, which burns).</summary>
    public static bool IsDrop(Tile t) => t is Tile.Pit or Tile.Sky;

    /// <summary>
    /// Big dungeon rooms, in room cells: each spans more than one 16x12 cell and is one room for
    /// the camera, enemies and the map. A big room is named by its top-left cell.
    /// </summary>
    public readonly List<Rectangle> BigRooms = new();

    /// <summary>
    /// A dungeon's floors, each a block of room cells (all the same size, so the dungeon map keeps
    /// its shape). Stairs join them. A dungeon with none listed is one floor, the whole map.
    /// The first floor listed holds the boss room, in the middle of its top row.
    /// </summary>
    public readonly List<Floor> Floors = new();

    /// <summary>Holes that drop Pip to the floor below instead of hurting: a pit inside Area (in tiles) lands Pip at the same spot moved by Offset.</summary>
    public readonly List<Drop> Drops = new();

    public sealed class Floor
    {
        public string Name;
        public Rectangle Cells;
    }

    public sealed class Drop
    {
        public Rectangle Area;
        public Vector2 Offset;
    }

    /// <summary>The floor a room cell lies on, or the whole map if it has no floors.</summary>
    public Floor FloorOf(Point cell)
    {
        foreach (var f in Floors)
            if (f.Cells.Contains(cell)) return f;
        return Floors.Count > 0 ? Floors[0] : new Floor { Name = "", Cells = new Rectangle(0, 0, W / RoomW, H / RoomH) };
    }

    /// <summary>Where the boss room is when it isn't the middle of the top row (the Sunken Ruin, grown a column east).</summary>
    public Point? BossAt;

    /// <summary>The boss's room cell: the middle of the top row of the first floor.</summary>
    public Point BossCell
    {
        get
        {
            if (BossAt.HasValue) return BossAt.Value;
            var c = FloorOf(Floors.Count > 0 ? Floors[0].Cells.Location : Point.Zero).Cells;
            return new Point(c.X + c.Width / 2, c.Y);
        }
    }

    /// <summary>The drop a tile belongs to, if falling into it takes Pip to the floor below.</summary>
    public Drop DropAt(int x, int y)
    {
        foreach (var d in Drops)
            if (d.Area.Contains(x, y)) return d;
        return null;
    }

    /// <summary>The 16x12 cell a point lies in (the same as its room, unless that room is big).</summary>
    public static Point CellOf(Vector2 pos) => new((int)MathF.Floor(pos.X / RoomW), (int)MathF.Floor(pos.Y / RoomH));

    /// <summary>The room a point lies in, named by its top-left cell.</summary>
    public Point RoomOf(Vector2 pos) => RoomOfCell(CellOf(pos));

    public Point RoomOfCell(Point cell)
    {
        foreach (var b in BigRooms)
            if (b.Contains(cell)) return b.Location;
        return cell;
    }

    /// <summary>The room's size in cells (1 by 1 unless it is a big room).</summary>
    public Point RoomCells(Point room)
    {
        foreach (var b in BigRooms)
            if (b.Location == room) return b.Size;
        return new Point(1, 1);
    }

    public Rectangle RoomRect(Point room)
    {
        var s = RoomCells(room);
        return new(room.X * RoomW, room.Y * RoomH, s.X * RoomW, s.Y * RoomH);
    }

    public Vector2 RoomCentre(Point room) => RoomRect(room).Center.ToVector2();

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
        float prevGrey = r.Grey;
        r.Ambient = Ambient;
        r.Grey = Greyed ? GreyAmount : 0;
        var batch = new StaticBatch(r);
        if (IsDungeon)
        {
            // one chunk per room so only the rooms on screen are drawn
            for (int ry = 0; ry < H / RoomH; ry++)
            for (int rx = 0; rx < W / RoomW; rx++)
            {
                var tb = new MeshBuilder();
                WithTheme(new Point(rx, ry), () =>
                {
                    for (int y = ry * RoomH; y < (ry + 1) * RoomH; y++)
                    for (int x = rx * RoomW; x < (rx + 1) * RoomW; x++)
                        AddTile(tb, x, y);
                });
                batch.Add(tb.Build(), Matrix.Identity, outline: false);
                var cell = new Point(rx, ry);
                foreach (var p in Props)
                    if (CellOf(new Vector2(p.World.Translation.X, p.World.Translation.Z)) == cell)
                        batch.Add(p.Mesh, p.World, p.Tint, p.Outline);
                batch.Flush(RoomOfCell(cell)); // a big room's cells are all drawn with it
            }
        }
        else
        {
            // chunks a room's size, so only those near the camera are drawn: what lets a land grow big
            var props = Props.GroupBy(p => ChunkOf(p.World.Translation)).ToDictionary(g => g.Key, g => g.ToList());
            int cw = (W + RoomW - 1) / RoomW, ch = (H + RoomH - 1) / RoomH;
            for (int cy = 0; cy < ch; cy++)
            for (int cx = 0; cx < cw; cx++)
            {
                var tb = new MeshBuilder();
                for (int y = cy * RoomH; y < Math.Min(H, (cy + 1) * RoomH); y++)
                for (int x = cx * RoomW; x < Math.Min(W, (cx + 1) * RoomW); x++)
                    AddTile(tb, x, y);
                batch.Add(tb.Build(), Matrix.Identity, outline: false);
                if (props.Remove(new Point(cx, cy), out var here))
                    foreach (var p in here)
                        batch.Add(p.Mesh, p.World, p.Tint, p.Outline);
                batch.Flush();
            }
            // props past the map's edge (the forest rim's overhang, say) go in a chunk of their own
            foreach (var p in props.Values.SelectMany(l => l))
                batch.Add(p.Mesh, p.World, p.Tint, p.Outline);
            batch.Flush();
        }
        r.Ambient = prevAmbient;
        r.Grey = prevGrey;
        return batch;
    }

    private Point ChunkOf(Vector3 at)
    {
        var c = CellOf(new Vector2(at.X, at.Z));
        return c.X >= 0 && c.Y >= 0 && c.X * RoomW < W && c.Y * RoomH < H ? c : new Point(-1, -1);
    }

    /// <summary>Runs a piece of drawing with a room's own theme in place of the map's, if it has one.</summary>
    private void WithTheme(Point room, Action draw)
    {
        if (!RoomThemes.TryGetValue(room, out var th)) { draw(); return; }
        var saved = (IceTheme, FireTheme, WindTheme, CaveTheme, MireTheme, VaultTheme);
        (IceTheme, FireTheme, WindTheme, CaveTheme, MireTheme, VaultTheme) = (th == "ice", th == "fire", th == "wind", th == "cave", th == "mire", th == "vault");
        try { draw(); }
        finally { (IceTheme, FireTheme, WindTheme, CaveTheme, MireTheme, VaultTheme) = saved; }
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
            case Tile.Ash:
            case Tile.Solid when !IsDungeon:
                if (Volcanic || t == Tile.Ash)
                {
                    ground = ((x + y) & 1) == 0 ? new Color(96, 84, 88) : new Color(86, 76, 80);
                    ground = Lerp(ground, new Color(74, 64, 70), v * 0.5f);
                }
                else if (Snowy || t == Tile.Snow)
                {
                    ground = ((x + y) & 1) == 0 ? new Color(240, 246, 252) : new Color(226, 236, 248);
                    ground = Lerp(ground, new Color(214, 226, 244), v * 0.4f);
                }
                else if (WhaleBack)
                {
                    // the cloud-whale's back: smooth blue-grey hide, mottled paler
                    ground = ((x + y) & 1) == 0 ? new Color(142, 164, 202) : new Color(136, 158, 196);
                    ground = Lerp(ground, new Color(168, 186, 216), v * 0.45f);
                }
                else if (Skyward)
                {
                    // the isles are stuck in late summer turning to autumn: golden grass
                    ground = ((x + y) & 1) == 0 ? new Color(206, 196, 104) : new Color(194, 184, 94);
                    ground = Lerp(ground, new Color(178, 168, 84), v * 0.45f);
                }
                else if (Autumnal)
                {
                    var g0 = new Color(164, 192, 92);
                    ground = ((x + y) & 1) == 0 ? g0 : Lerp(g0, new Color(150, 170, 80), 0.3f);
                    ground = Lerp(ground, new Color(150, 170, 80), v * 0.35f);
                }
                else
                {
                    ground = ((x + y) & 1) == 0 ? Pal.Grass : Lerp(Pal.Grass, Pal.GrassDark, 0.3f);
                    ground = Lerp(ground, Pal.GrassDark, v * 0.35f);
                }
                TopQuad(tb, x, y, 0, ground);
                break;
            case Tile.Lava:
                ground = Lerp(new Color(255, 120, 30), new Color(240, 80, 30), v);
                if (Hash(x * 5, y * 3) > 0.75f) ground = new Color(255, 190, 70);
                TopQuad(tb, x, y, -0.22f, ground);
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    if (this[x + dx, y + dy] is not (Tile.Lava or Tile.Pumice)) SideFace(tb, x, y, d, -0.24f, 0.0f, new Color(50, 34, 36));
                }
                break;
            case Tile.Ice:
                ground = ((x + y) & 1) == 0 ? new Color(176, 222, 248) : new Color(162, 212, 244);
                ground = Lerp(ground, new Color(210, 240, 255), (Hash(x * 3, y) > 0.8f ? 0.8f : 0.1f));
                TopQuad(tb, x, y, 0.004f, ground);
                break;
            case Tile.Path:
                ground = Volcanic ? Lerp(new Color(130, 106, 92), new Color(116, 94, 84), v * 0.6f) : Snowy ? Lerp(new Color(206, 200, 196), new Color(190, 186, 186), v * 0.6f) : Lerp(Pal.Dirt, new Color(200, 160, 105), v * 0.6f);
                TopQuad(tb, x, y, 0.005f, ground);
                break;
            case Tile.RuinFloor:
                ground = Lerp(new Color(196, 186, 160), new Color(170, 160, 140), ((x + y) & 1) * 0.5f + v * 0.3f);
                TopQuad(tb, x, y, 0.005f, ground);
                break;
            case Tile.Floor:
            case Tile.Solid:
                if (FireTheme)
                {
                    ground = ((x + y) & 1) == 0 ? new Color(74, 60, 66) : new Color(64, 52, 58);
                    ground = Lerp(ground, new Color(54, 44, 50), v * 0.4f);
                    if (Hash(x * 7, y * 11) > 0.96f) ground = new Color(104, 58, 46);
                }
                else if (WindTheme)
                {
                    // whitewashed flagstones and boards
                    ground = ((x + y) & 1) == 0 ? new Color(196, 190, 178) : new Color(184, 178, 166);
                    ground = Lerp(ground, new Color(170, 164, 152), v * 0.4f);
                    if (Hash(x * 5, y * 9) > 0.95f) ground = new Color(150, 120, 86);
                }
                else if (MireTheme)
                {
                    ground = ((x + y) & 1) == 0 ? new Color(112, 128, 116) : new Color(102, 118, 106);
                    ground = Lerp(ground, new Color(90, 106, 96), v * 0.4f);
                    if (Hash(x * 5, y * 9) > 0.9f) ground = Lerp(ground, new Color(96, 150, 84), 0.45f); // moss in the cracks
                }
                else if (CaveTheme)
                {
                    ground = ((x + y) & 1) == 0 ? new Color(118, 92, 70) : new Color(108, 84, 64);
                    ground = Lerp(ground, new Color(96, 74, 56), v * 0.4f);
                    if (Hash(x * 5, y * 9) > 0.93f) ground = Lerp(ground, new Color(100, 112, 62), 0.5f); // a soft patch of moss
                }
                else if (VaultTheme)
                {
                    // old slate flags, with a fleck of gold here and there
                    ground = ((x + y) & 1) == 0 ? new Color(100, 96, 116) : new Color(90, 86, 106);
                    ground = Lerp(ground, new Color(80, 76, 96), v * 0.4f);
                    if (Hash(x * 5, y * 9) > 0.985f) ground = Lerp(ground, new Color(200, 170, 96), 0.22f);
                }
                else if (IceTheme)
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
                ground = VaultTheme ? ((x + y) % 2 == 0 ? new Color(104, 70, 130) : new Color(94, 62, 120)) : WindTheme ? ((x + y) % 2 == 0 ? new Color(60, 140, 150) : new Color(52, 128, 140)) : FireTheme ? ((x + y) % 2 == 0 ? new Color(170, 60, 40) : new Color(156, 52, 36)) : IceTheme ? ((x + y) % 2 == 0 ? new Color(70, 90, 170) : new Color(62, 82, 160)) : (x + y) % 2 == 0 ? new Color(150, 50, 70) : new Color(140, 44, 64);
                TopQuad(tb, x, y, 0.005f, ground);
                break;
            case Tile.Silt:
                ground = ((x + y) & 1) == 0 ? new Color(104, 100, 76) : new Color(96, 92, 70);
                ground = Lerp(ground, new Color(84, 80, 62), v * 0.5f);
                if (Hash(x * 3, y * 5) > 0.8f) ground = Lerp(ground, new Color(90, 130, 150), 0.35f); // a puddle left behind
                TopQuad(tb, x, y, -0.02f, ground);
                break;
            case Tile.Water:
                ground = Snowy ? Lerp(new Color(70, 130, 190), new Color(60, 115, 175), v * 0.5f) : Lerp(Pal.Water, new Color(70, 150, 220), v * 0.5f);
                TopQuad(tb, x, y, -0.28f, ground);
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    if (!IsWet(this[x + dx, y + dy])) SideFace(tb, x, y, d, -0.3f, 0.0f, new Color(150, 120, 80));
                }
                break;
            case Tile.Stone:
            case Tile.Boardwalk:
            {
                // water underneath, as for a water tile
                TopQuad(tb, x, y, -0.28f, Lerp(Pal.Water, new Color(70, 150, 220), v * 0.5f));
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    if (!IsWet(this[x + dx, y + dy])) SideFace(tb, x, y, d, -0.3f, 0.0f, new Color(150, 120, 80));
                }
                if (t == Tile.Stone)
                {
                    // a flat-topped mossy stone standing up out of the water
                    float r0 = 0.42f + Hash(x, y) * 0.04f;
                    tb.SetColor(Lerp(Pal.Rock, Pal.RockDark, Hash(x * 3, y) * 0.6f)).Cylinder(new Vector3(x + 0.5f, -0.3f, y + 0.5f), r0 + 0.04f, r0, 0.33f, 7, true, Hash(x, y * 7) * 3f);
                    tb.SetColor(Pal.Moss).Cylinder(new Vector3(x + 0.45f, 0.03f, y + 0.42f), r0 * 0.45f, r0 * 0.3f, 0.015f, 6);
                    break;
                }
                // planks on posts
                bool walkX = this[x - 1, y] == Tile.Boardwalk || this[x + 1, y] == Tile.Boardwalk, walkZ = this[x, y - 1] == Tile.Boardwalk || this[x, y + 1] == Tile.Boardwalk;
                bool alongX = walkX || !walkZ && (!IsWet(this[x - 1, y]) || !IsWet(this[x + 1, y]));
                var plank = Lerp(new Color(176, 124, 74), new Color(150, 102, 60), v);
                for (int i = 0; i < 3; i++)
                {
                    float a0 = i / 3f + 0.02f, a1 = (i + 1) / 3f - 0.02f;
                    tb.SetColor(i % 2 == 0 ? plank : Lerp(plank, new Color(120, 82, 50), 0.3f));
                    if (alongX)
                        tb.Box(new Vector3(x + (a0 + a1) / 2, -0.02f, y + 0.5f), new Vector3(a1 - a0, 0.08f, 0.96f));
                    else
                        tb.Box(new Vector3(x + 0.5f, -0.02f, y + (a0 + a1) / 2), new Vector3(0.96f, 0.08f, a1 - a0));
                }
                tb.SetColor(new Color(110, 74, 46));
                foreach (var (px, pz) in new[] { (0.1f, 0.1f), (0.9f, 0.1f), (0.1f, 0.9f), (0.9f, 0.9f) })
                    tb.Box(new Vector3(x + px, -0.18f, y + pz), new Vector3(0.08f, 0.3f, 0.08f));
                break;
            }
            case Tile.Sky:
                SkyBelow(tb, x, y, v);
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    var n = this[x + dx, y + dy];
                    if (n is Tile.Sky or Tile.Void or Tile.Windway) continue;
                    if (n == Tile.Bridge)
                    {
                        SideFace(tb, x, y, d, -0.12f, 0.0f, new Color(110, 72, 44));
                        continue;
                    }
                    if (WhaleBack)
                    {
                        // the whale's flank, then its pale belly
                        SideFace(tb, x, y, d, -0.9f, 0.0f, Lerp(new Color(120, 144, 186), new Color(112, 136, 178), ((x * 3 + y) % 3) * 0.3f));
                        SideFace(tb, x, y, d, -2.2f, -0.9f, Lerp(new Color(222, 228, 240), new Color(206, 214, 230), ((x + y * 5) % 3) * 0.3f));
                        continue;
                    }
                    // the island's underside: turf, then earth, then rock tapering into the cloud
                    SideFace(tb, x, y, d, -0.16f, 0.0f, Skyward ? new Color(150, 140, 60) : new Color(120, 126, 150));
                    SideFace(tb, x, y, d, -1.1f, -0.16f, Lerp(new Color(150, 110, 76), new Color(132, 96, 66), ((x * 3 + y) % 3) * 0.3f));
                    SideFace(tb, x, y, d, -2.6f, -1.1f, Lerp(new Color(120, 108, 120), new Color(100, 90, 104), ((x + y * 5) % 3) * 0.3f));
                }
                break;
            case Tile.Bridge:
            {
                SkyBelow(tb, x, y, v);
                // planks run across the direction of travel
                bool alongX = this[x - 1, y] is not Tile.Sky || this[x + 1, y] is not Tile.Sky;
                var plank = Lerp(new Color(176, 124, 74), new Color(150, 102, 60), v);
                for (int i = 0; i < 3; i++)
                {
                    float a0 = i / 3f + 0.02f, a1 = (i + 1) / 3f - 0.02f;
                    var c = i % 2 == 0 ? plank : Lerp(plank, new Color(120, 82, 50), 0.3f);
                    tb.SetColor(c);
                    if (alongX)
                        tb.Quad(new Vector3(x + a0, 0.02f, y + 0.08f), new Vector3(x + a1, 0.02f, y + 0.08f), new Vector3(x + a1, 0.02f, y + 0.92f), new Vector3(x + a0, 0.02f, y + 0.92f), Vector3.Up);
                    else
                        tb.Quad(new Vector3(x + 0.08f, 0.02f, y + a0), new Vector3(x + 0.92f, 0.02f, y + a0), new Vector3(x + 0.92f, 0.02f, y + a1), new Vector3(x + 0.08f, 0.02f, y + a1), Vector3.Up);
                }
                break;
            }
            case Tile.Pit:
                TopQuad(tb, x, y, -2.5f, new Color(14, 10, 18));
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    if (this[x + dx, y + dy] is not (Tile.Pit or Tile.Vines or Tile.Sunway or Tile.Roots)) SideFace(tb, x, y, d, -2.5f, 0.0f, new Color(50, 46, 60));
                }
                break;
            case Tile.Roots:
            {
                // the pit below, then thick roots grown across it side by side, bark-brown with paler knots
                TopQuad(tb, x, y, -2.5f, new Color(14, 10, 18));
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    if (this[x + dx, y + dy] is not (Tile.Pit or Tile.Vines or Tile.Sunway or Tile.Roots)) SideFace(tb, x, y, d, -2.5f, 0.0f, new Color(50, 46, 60));
                }
                bool alongX = this[x - 1, y] == Tile.Roots || this[x + 1, y] == Tile.Roots || !(this[x, y - 1] == Tile.Roots || this[x, y + 1] == Tile.Roots);
                for (int i = 0; i < 3; i++)
                {
                    float a = (i + 0.5f) / 3f;
                    var bark = Lerp(new Color(132, 94, 62), new Color(110, 78, 52), Hash(x * 3 + i, y * 7));
                    tb.SetColor(bark);
                    if (alongX) tb.Box(new Vector3(x + 0.5f, -0.06f, y + a), new Vector3(1.04f, 0.14f, 0.3f));
                    else tb.Box(new Vector3(x + a, -0.06f, y + 0.5f), new Vector3(0.3f, 0.14f, 1.04f));
                }
                tb.SetColor(new Color(176, 136, 92)).Box(new Vector3(x + 0.25f + v * 0.5f, 0.02f, y + 0.3f + Hash(y, x) * 0.4f), new Vector3(0.14f, 0.04f, 0.12f));
                tb.SetColor(new Color(96, 150, 70)).Box(new Vector3(x + 0.7f - v * 0.4f, 0.03f, y + 0.6f), new Vector3(0.12f, 0.03f, 0.08f)); // a new leaf
                break;
            }
            case Tile.Crust:
            {
                // lava gone hard and dark as it drained, still glowing in its cracks
                TopQuad(tb, x, y, 0.002f, Lerp(new Color(78, 58, 56), new Color(64, 48, 48), v));
                for (int i = 0; i < 2; i++)
                {
                    float px = x + 0.2f + Hash(x * 7 + i, y) * 0.6f, pz = y + 0.2f + Hash(x, y * 7 + i) * 0.6f;
                    tb.SetColor(new Color(240, 110, 40)).Box(new Vector3(px, 0.012f, pz), new Vector3(0.36f, 0.01f, 0.05f), false);
                }
                tb.SetColor(new Color(96, 72, 66)).Sphere(new Vector3(x + 0.3f + Hash(x, y) * 0.4f, 0.02f, y + 0.6f), new Vector3(0.16f, 0.06f, 0.14f), 6, 3);
                break;
            }
            case Tile.Pumice:
            {
                // the lava below, and a flat slab of pale stone riding on it
                TopQuad(tb, x, y, -0.22f, Lerp(new Color(255, 120, 30), new Color(240, 80, 30), v));
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    if (this[x + dx, y + dy] is not (Tile.Lava or Tile.Pumice)) SideFace(tb, x, y, d, -0.24f, 0.0f, new Color(50, 34, 36));
                }
                tb.SetColor(Lerp(new Color(156, 134, 118), new Color(136, 116, 104), v)).Box(new Vector3(x + 0.5f, -0.06f, y + 0.5f), new Vector3(0.9f, 0.14f, 0.9f));
                tb.SetColor(new Color(120, 100, 92)).Box(new Vector3(x + 0.3f + Hash(x, y) * 0.3f, 0.012f, y + 0.4f), new Vector3(0.12f, 0.01f, 0.1f), false);
                break;
            }
            case Tile.Icefall:
            {
                // a fall of water frozen solid: a pale block of ice, ridged, with icicles hanging off its face
                TopQuad(tb, x, y, 0.004f, new Color(176, 222, 248));
                tb.SetColor(new Color(200, 236, 252)).Box(new Vector3(x + 0.5f, 0.6f, y + 0.5f), new Vector3(0.96f, 1.2f, 0.96f));
                for (int i = 0; i < 3; i++)
                {
                    float px = x + 0.2f + i * 0.3f;
                    tb.SetColor(i % 2 == 0 ? new Color(160, 210, 240) : new Color(228, 246, 255)).Box(new Vector3(px, 0.62f, y + 0.5f), new Vector3(0.1f, 1.22f, 0.98f));
                    tb.SetColor(new Color(220, 244, 255)).Pyramid(new Vector3(px, 0.25f, y + 0.99f), new Vector2(0.08f, 0.05f), new Vector3(px, -0.02f + Hash(x + i, y) * 0.1f, y + 1.02f));
                }
                break;
            }
            case Tile.RootWall:
            {
                // the floor, and a knot of thick roots twisting up out of it to fill the doorway
                TopQuad(tb, x, y, 0, new Color(112, 88, 62));
                for (int i = 0; i < 4; i++)
                {
                    float px = x + 0.2f + Hash(x * 5 + i, y) * 0.6f, pz = y + 0.2f + Hash(x, y * 5 + i) * 0.6f;
                    tb.SetColor(i % 2 == 0 ? new Color(124, 88, 58) : new Color(104, 74, 50));
                    tb.Push(Matrix.CreateRotationZ((Hash(x + i, y + i) - 0.5f) * 0.6f) * Matrix.CreateRotationX((Hash(y + i, x) - 0.5f) * 0.6f) * Matrix.CreateTranslation(px, 0, pz));
                    tb.Cylinder(Vector3.Zero, 0.16f, 0.09f, 1.1f, 6);
                    tb.Pop();
                }
                tb.SetColor(new Color(96, 150, 70)).Box(new Vector3(x + 0.5f, 0.9f, y + 0.5f), new Vector3(0.18f, 0.06f, 0.14f));
                break;
            }
            case Tile.Drowned:
            {
                // dark water right up to a heavy stone lintel: the arch is flooded to its roof
                TopQuad(tb, x, y, -0.1f, Lerp(new Color(40, 96, 120), new Color(34, 84, 108), v));
                tb.SetColor(new Color(96, 110, 96)).Box(new Vector3(x + 0.5f, 0.95f, y + 0.5f), new Vector3(1.02f, 0.7f, 1.02f));
                tb.SetColor(new Color(70, 120, 90)).Box(new Vector3(x + 0.5f, 0.62f, y + 0.5f), new Vector3(1.04f, 0.06f, 1.04f), false); // weed at the waterline
                for (int i = 0; i < 2; i++)
                    tb.SetColor(new Color(150, 200, 214)).Box(new Vector3(x + 0.25f + i * 0.5f, -0.08f, y + 0.3f + Hash(x + i, y) * 0.4f), new Vector3(0.22f, 0.01f, 0.04f), false);
                break;
            }
            case Tile.Windway:
            {
                // the clouds far below, and a drift of wind-packed cloud across the gap, its streaks running with the wind
                SkyBelow(tb, x, y, v);
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    if (this[x + dx, y + dy] is Tile.Sky or Tile.Void or Tile.Windway or Tile.Bridge) continue;
                    SideFace(tb, x, y, d, -0.16f, 0.0f, new Color(120, 126, 150));
                    SideFace(tb, x, y, d, -1.1f, -0.16f, Lerp(new Color(150, 110, 76), new Color(132, 96, 66), ((x * 3 + y) % 3) * 0.3f));
                    SideFace(tb, x, y, d, -2.6f, -1.1f, Lerp(new Color(120, 108, 120), new Color(100, 90, 104), ((x + y * 5) % 3) * 0.3f));
                }
                tb.SetColor(Lerp(new Color(236, 244, 252), new Color(218, 232, 246), v)).Box(new Vector3(x + 0.5f, -0.08f, y + 0.5f), new Vector3(1f, 0.1f, 1f));
                for (int i = 0; i < 3; i++)
                {
                    float pz = y + 0.2f + i * 0.3f, px = x + 0.15f + Hash(x * 3 + i, y) * 0.4f;
                    tb.SetColor(new Color(252, 254, 255)).Sphere(new Vector3(px + 0.2f, -0.02f, pz), new Vector3(0.32f, 0.05f, 0.1f), 6, 3);
                }
                break;
            }
            case Tile.Sunway:
            {
                // the pit below, then a slab of warm sun-glass across it, its edges gilt and a glint in the middle
                TopQuad(tb, x, y, -2.5f, new Color(14, 10, 18));
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    if (this[x + dx, y + dy] is not (Tile.Pit or Tile.Vines or Tile.Sunway or Tile.Roots)) SideFace(tb, x, y, d, -2.5f, 0.0f, new Color(50, 46, 60));
                }
                var glass = Lerp(new Color(252, 226, 150), new Color(240, 206, 120), v);
                tb.SetColor(new Color(196, 150, 70)).Box(new Vector3(x + 0.5f, -0.06f, y + 0.5f), new Vector3(1f, 0.1f, 1f));
                tb.SetColor(glass).Box(new Vector3(x + 0.5f, -0.02f, y + 0.5f), new Vector3(0.86f, 0.06f, 0.86f));
                tb.SetColor(new Color(255, 246, 210)).Box(new Vector3(x + 0.3f + v * 0.3f, 0.012f, y + 0.3f + Hash(y, x) * 0.3f), new Vector3(0.18f, 0.02f, 0.06f));
                break;
            }
            case Tile.Vines:
            {
                // the pit below, then a mat of living vine across it, with leaves and the odd flower
                TopQuad(tb, x, y, -2.5f, new Color(14, 10, 18));
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    if (this[x + dx, y + dy] is not (Tile.Pit or Tile.Vines or Tile.Sunway or Tile.Roots)) SideFace(tb, x, y, d, -2.5f, 0.0f, new Color(50, 46, 60));
                }
                var vine = Lerp(new Color(92, 150, 66), new Color(76, 128, 56), v);
                for (int i = 0; i < 4; i++)
                {
                    float a = (i + 0.5f) / 4f;
                    tb.SetColor(i % 2 == 0 ? vine : Lerp(vine, new Color(60, 104, 46), 0.5f));
                    tb.Box(new Vector3(x + a, -0.04f, y + 0.5f), new Vector3(0.16f, 0.07f, 1f));
                    tb.Box(new Vector3(x + 0.5f, -0.02f, y + a), new Vector3(1f, 0.06f, 0.14f));
                }
                for (int k = 0; k < 5; k++)
                {
                    float lx = 0.12f + Hash(x * 3 + k, y) * 0.76f, lz = 0.12f + Hash(x, y * 3 + k) * 0.76f;
                    bool flower = Hash(x * 7 + k, y * 5) > 0.85f;
                    tb.SetColor(flower ? new Color(244, 170, 196) : new Color(120, 182, 84));
                    tb.Box(new Vector3(x + lx, 0.03f, y + lz), new Vector3(0.16f, 0.04f, 0.12f));
                }
                break;
            }
            case Tile.Cliff:
            {
                float h = 1.3f;
                // the grass on top matches the ground round about: golden on the isles, turning in an autumn meadow
                var cliffGrass = Skyward ? new Color(200, 190, 100) : Autumnal ? new Color(160, 186, 90) : Pal.Grass;
                var cliffGrassDark = Skyward ? new Color(170, 158, 80) : Autumnal ? new Color(140, 160, 76) : Pal.GrassDark;
                TopQuad(tb, x, y, h, Volcanic ? new Color(70, 60, 66) : Snowy ? new Color(244, 248, 252) : Lerp(cliffGrass, cliffGrassDark, v * 0.4f));
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    if (this[x + dx, y + dy] != Tile.Cliff)
                    {
                        SideFace(tb, x, y, d, 0, h - 0.18f, Volcanic ? Lerp(new Color(64, 50, 56), new Color(52, 40, 46), (x * 3 + y) % 3 * 0.3f) : Snowy ? Lerp(new Color(130, 140, 170), new Color(110, 120, 150), (x * 3 + y) % 3 * 0.3f) : Lerp(Pal.Rock, Pal.RockDark, (x * 3 + y) % 3 * 0.3f));
                        SideFace(tb, x, y, d, h - 0.18f, h, Volcanic ? new Color(150, 70, 40) : Snowy ? new Color(225, 235, 248) : cliffGrassDark);
                    }
                }
                break;
            }
            case Tile.Wall:
            case Tile.WallLow:
            {
                float h = t == Tile.Wall ? 1.25f : 0.35f;
                var top = VaultTheme ? Lerp(new Color(218, 206, 180), new Color(204, 192, 166), v) : MireTheme ? Lerp(new Color(108, 150, 92), new Color(94, 134, 80), v) : CaveTheme ? Lerp(new Color(98, 110, 64), new Color(86, 98, 58), v) : WindTheme ? Lerp(new Color(240, 236, 226), new Color(226, 220, 208), v) : FireTheme ? Lerp(new Color(122, 86, 80), new Color(106, 74, 70), v) : IceTheme ? Lerp(new Color(226, 240, 252), new Color(206, 226, 246), v) : Lerp(new Color(206, 186, 152), new Color(188, 168, 136), v);
                TopQuad(tb, x, y, h, top);
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Dir4(d);
                    var n = this[x + dx, y + dy];
                    if (n != Tile.Wall && n != Tile.WallLow && n != Tile.Void || (n == Tile.WallLow && t == Tile.Wall))
                    {
                        var side = VaultTheme ? Lerp(new Color(146, 134, 156), new Color(128, 118, 140), ((x * 7 + y * 3) % 4) / 4f) : MireTheme ? Lerp(new Color(110, 126, 116), new Color(94, 110, 100), ((x * 7 + y * 3) % 4) / 4f) : CaveTheme ? Lerp(new Color(132, 100, 72), new Color(116, 86, 62), ((x * 7 + y * 3) % 4) / 4f) : WindTheme ? Lerp(new Color(150, 168, 190), new Color(130, 148, 172), ((x * 7 + y * 3) % 4) / 4f) : FireTheme ? Lerp(new Color(88, 60, 60), new Color(72, 48, 50), ((x * 7 + y * 3) % 4) / 4f) : IceTheme ? Lerp(new Color(150, 186, 222), new Color(126, 164, 206), ((x * 7 + y * 3) % 4) / 4f) : Lerp(new Color(160, 132, 108), new Color(136, 110, 92), ((x * 7 + y * 3) % 4) / 4f);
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

    /// <summary>The cloud sea far below a floating island.</summary>
    private static void SkyBelow(MeshBuilder tb, int x, int y, float v)
    {
        var cloud = Lerp(new Color(236, 244, 252), new Color(200, 222, 244), v);
        if (Hash(x * 7 + 3, y * 5 + 1) > 0.7f) cloud = new Color(250, 252, 255);
        TopQuad(tb, x, y, -4f, cloud);
    }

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
