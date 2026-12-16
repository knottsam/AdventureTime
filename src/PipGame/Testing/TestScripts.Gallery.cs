using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The gallery script: each rigged creature stood in an empty vault room and held in each of its
/// poses in turn, seen side on and from the front, with a screenshot of each, so a model or pose can
/// be checked by eye without fighting through a dungeon. It also shows every pose draws without errors.
/// </summary>
public static partial class TestScripts
{
    /// <summary>The creatures on show: a name for the screenshots, and how to make one at a spot.</summary>
    private static readonly (string name, Func<Vector2, Enemy> make)[] GalleryModels =
    {
        ("rimefang", p => new Rimefang(p)),
        ("hollowhat", p => new Hollowhat(p)),
        ("snapjaw", p => new Snapjaw(p)),
        ("gulper", p => new Toad(p)),
        ("mole", p => new FieldMole(p, Rectangle.Empty)),
        ("snowwolf", p => new SnowWolf(p)),
        ("crawler", p => new RockCrawler(p)),
        ("sprite", p => new StormSprite(p)),
        ("marsh light", p => new MarshLight(p)),
        ("great cave snail", p => new Gravelback(p)),
        ("shade", p => new Shade(p)),
        ("hound", p => new StoneHound(p)),
        ("greatmole", p => new GreatMole(p)),
        ("serpent", p => new IceSerpent(p, new Rectangle((int)p.X - 4, (int)p.Y - 3, 8, 6))),
        ("salamander", p => new MagmaSalamander(p, new Rectangle((int)p.X - 4, (int)p.Y - 3, 8, 6))),
        ("kestrel", p => new GreatKestrel(p, new Rectangle((int)p.X - 4, (int)p.Y - 3, 8, 6), p.X - 6, p.X + 6)),
        ("crayfish", p => new Crayfish(p, new Rectangle((int)p.X - 4, (int)p.Y - 3, 8, 6))),
    };

    private static List<Step> Gallery()
    {
        var spot = G(2, 4, 8, 6.2f); // the middle of the room, where the camera looks
        var steps = new List<Step>
        {
            Wait(45),
            Chapter6Start("vault", G(2, 4, 3, 10), North),
            Wait(60),
            Do(a => { foreach (var e in W(a).All<Enemy>()) e.Dead = true; }),
            Do(a => W(a).Camera.Distance = 6.5f), // close up
            Wait(200), // till the area banner has gone
        };
        foreach (var (name, make) in GalleryModels)
        {
            Enemy shown = null;
            IPosable Posed() => (IPosable)shown;
            steps.Add(Note("== " + name));
            steps.Add(Do(a => { shown = make(spot); W(a).Add(shown); }));
            steps.Add(Wait(2));
            steps.Add(Check(a => Posed().Poses.Count > 0, name + " has poses"));
            foreach (var (view, facing) in new[] { ("side", East), ("front", South) })
                steps.Add(new GalleryPoses { Shown = Posed, Name = name, View = view, Facing = () => facing, Who = () => shown });
            steps.Add(Do(a => { shown.Dead = true; }));
            steps.Add(Wait(2));
        }
        return steps;
    }

    /// <summary>Holds one creature in each of its poses in turn and takes a screenshot of each.</summary>
    private sealed class GalleryPoses : Step
    {
        public Func<IPosable> Shown;
        public Func<Entity> Who;
        public Func<float> Facing;
        public string Name, View;
        private int _i, _wait;

        public override bool Run(TestRunner t, int f)
        {
            var posed = Shown();
            if (f == 0) { _i = 0; _wait = 0; }
            if (_i >= posed.Poses.Count)
            {
                posed.GalleryPose = null;
                return true;
            }
            var pose = posed.Poses[_i];
            if (_wait == 0)
            {
                posed.GalleryPose = pose;
                Who().Facing = Facing();
            }
            // let it settle, take the picture, and move on once it is saved
            _wait++;
            if (_wait == 3) t.RequestShot($"{Name}_{View}_{pose}");
            else if (_wait > 3 && !t.ShotPending) { _i++; _wait = 0; }
            return false;
        }
    }
}
