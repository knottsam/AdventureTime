using System;
using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// Shared helpers for building a dungeon out of 16x12 rooms. Every dungeon uses the same
/// ten-room layout: three rows of three, with the boss room alone at the top, (1,0).
/// Coordinates are (cx, cy) for the room and (lx, ly) for a tile or point inside it.
/// </summary>
public sealed class RoomBuilder
{
    public static readonly (int cx, int cy)[] StandardRooms =
    {
        (0, 3), (1, 3), (2, 3),
        (0, 2), (1, 2), (2, 2),
        (0, 1), (1, 1), (2, 1),
        (1, 0),
    };

    public readonly Map M;
    public readonly MapDef Def;

    /// <summary>Starts a dungeon map: every room (the standard ten unless others are given) gets walls, a low south wall and a floor.</summary>
    public RoomBuilder(Map m, (int cx, int cy)[] rooms = null)
    {
        M = m;
        Def = new MapDef { Map = m };
        foreach (var (cx, cy) in rooms ?? StandardRooms)
        {
            Fill(cx, cy, 0, 0, 15, 11, Tile.Wall);
            Fill(cx, cy, 0, 11, 15, 11, Tile.WallLow);
            Fill(cx, cy, 1, 1, 14, 10, Tile.Floor);
        }
    }

    /// <summary>The world position of a room's top-left corner.</summary>
    public Vector2 O(int cx, int cy) => new(cx * Map.RoomW, cy * Map.RoomH);
    /// <summary>A point inside a room.</summary>
    public Vector2 L(int cx, int cy, float lx, float ly) => O(cx, cy) + new Vector2(lx, ly);
    /// <summary>The centre of a tile inside a room.</summary>
    public Vector2 LT(int cx, int cy, int lx, int ly) => O(cx, cy) + new Vector2(lx + 0.5f, ly + 0.5f);
    public void T(int cx, int cy, int lx, int ly, Tile t) => M[cx * Map.RoomW + lx, cy * Map.RoomH + ly] = t;

    public void Fill(int cx, int cy, int x0, int y0, int x1, int y1, Tile t)
    {
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            T(cx, cy, x, y, t);
    }

    public void Add(Entity e) => Def.Entities.Add(e);

    /// <summary>Opens the doorway between (cx, cyTop) and the room below it.</summary>
    public void OpenNS(int cx, int cyTop)
    {
        Fill(cx, cyTop, 7, 11, 8, 11, Tile.Floor);
        Fill(cx, cyTop + 1, 7, 0, 8, 0, Tile.Floor);
    }

    /// <summary>Opens the doorway between (cxLeft, cy) and the room to its east.</summary>
    public void OpenEW(int cxLeft, int cy)
    {
        Fill(cxLeft, cy, 15, 5, 15, 6, Tile.Floor);
        Fill(cxLeft + 1, cy, 0, 5, 0, 6, Tile.Floor);
    }

    /// <summary>
    /// Joins w by h cells, from (cx, cy), into one big room: the walls between them come down and
    /// the camera scrolls across it with Pip. It is named by (cx, cy) from then on.
    /// </summary>
    public void BigRoom(int cx, int cy, int w, int h)
    {
        M.BigRooms.Add(new Rectangle(cx, cy, w, h));
        for (int y = cy; y < cy + h; y++)
        for (int x = cx; x < cx + w; x++)
        {
            if (x + 1 < cx + w) { Fill(x, y, 15, 1, 15, 10, Tile.Floor); Fill(x + 1, y, 0, 1, 0, 10, Tile.Floor); }
            if (y + 1 < cy + h) { Fill(x, y, 1, 11, 14, 11, Tile.Floor); Fill(x, y + 1, 1, 0, 14, 0, Tile.Floor); }
        }
    }

    /// <summary>True once every enemy that counts towards clearing the room is gone.</summary>
    public bool RoomClear(GameWorld w, int cx, int cy)
    {
        var r = new Point(cx, cy);
        foreach (var e in w.All<Enemy>())
            if (e.CountsForClear && w.Map.RoomOf(e.Pos) == r) return false;
        return true;
    }

    /// <summary>A floor gear decoration (the Windmill Spire).</summary>
    public void Gear(int cx, int cy, float lx, float ly, float rot = 0)
    {
        var p = L(cx, cy, lx, ly);
        M.AddProp(Models.Gear, Matrix.CreateRotationY(rot) * Matrix.CreateTranslation(p.X, 0.02f, p.Y), null, true);
    }

    /// <summary>
    /// The parts every boss room (1,0) shares: the south shutter that closes once the boss wakes,
    /// the trigger that wakes it (after a speech, if there is one), the wake-up banner, and the
    /// reward of a Heart Container plus the land's stone. Returns the part of OnLoad that
    /// restores a beaten boss's room: call it from the map's OnLoad.
    /// </summary>
    public Action<GameWorld> BossLair<TBoss>(TBoss boss, string flag, string shutterId, string subtitle, string music,
        ItemKind stone, string stoneId, Vector2 heartPos, string heartId,
        string speaker = null, string[] speech = null) where TBoss : Enemy, IBoss
    {
        Add(new Door(DoorKind.Shutter, shutterId, L(1, 0, 8, 11.5f), false)
        {
            Low = true,
            StartsOpen = true,
            OpenCondition = w => w.Save.Has(flag) || !boss.Awake,
        });
        boss.OnDefeated = w =>
        {
            w.Save.Set(flag);
            w.Add(new Pickup(ItemKind.HeartContainer, heartPos, heartId));
            w.Add(new Pickup(stone, boss.Pos, stoneId));
            w.App.Audio.PlayMusic(music);
            w.App.Audio.Play("secret");
        };
        boss.OnAwake = w => w.App.Play.Banner(boss.BossName, subtitle, true);
        Add(new Trigger(L(1, 0, 8, 6), null, w => w.CurrentRoom == new Point(1, 0) && !w.Save.Has(flag) && w.Player.Pos.Y < 9.2f, w =>
        {
            if (speech == null) boss.Wake();
            else w.App.Play.Say(speaker, speech, () => boss.Wake());
        }));
        return w =>
        {
            if (!w.Save.Has(flag)) return;
            boss.Dead = true;
            if (!w.Save.Has("got:" + stoneId)) w.Add(new Pickup(stone, boss.Pos, stoneId));
            if (!w.Save.Has("got:" + heartId)) w.Add(new Pickup(ItemKind.HeartContainer, heartPos, heartId));
        };
    }
}
