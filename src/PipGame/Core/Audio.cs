using Microsoft.Xna.Framework.Audio;

namespace PipGame.Core;

/// <summary>
/// All sound is synthesised at start-up: mono sound effects from oscillators and noise, and stereo
/// music from a small step sequencer (rendered in the background; see the music section).
/// </summary>
public sealed class Audio
{
    public const int Rate = 44100;
    private readonly Dictionary<string, SoundEffect> _sfx = new();
    private readonly Dictionary<string, SoundEffect> _music = new();
    private SoundEffectInstance _musicInst;
    private string _musicName;
    private float _musicLevel;    // the current track's fade, 0 to 1 (times MusicVolume)
    private float _musicFadeIn;   // seconds to fade in from silence
    private float _musicDelay;    // seconds left before the current track starts
    private readonly List<(SoundEffectInstance inst, float level, float rate)> _fadingOut = new();
    public bool Enabled = true;
    public float MusicVolume = 0.55f;
    public float SfxVolume = 0.8f;
    private readonly Random _rng = new(7);
    private readonly Dictionary<string, double> _lastPlayed = new();
    private double _clock;

    /// <summary>Every music track there is. BuildMusic makes exactly these; asking for any other is recorded in <see cref="UnknownRequests"/>.</summary>
    public static readonly string[] Tracks =
    {
        "title", "overworld", "dungeon", "boss", "frostpeak", "icetemple", "cinder", "emberkeep",
        "finalboss", "galeisles", "windspire", "stormwing", "fanfare", "mossbrook", "burrow", "sanctum", "dredgemaw",
        "seasonbound", "finale", "farm", "lodge",
    };

    /// <summary>Music names asked for that aren't tracks (a typo plays silence); the test runner fails on any. Recorded even when muted.</summary>
    public static readonly HashSet<string> UnknownRequests = new();

    /// <summary>Everything plays as normal but at zero volume: for tests that exercise real playback without noise.</summary>
    public bool Silent;
    private float MusicVol => Silent ? 0 : MusicVolume;

    /// <summary>Set when built offline (to dump or analyse) rather than to play: sounds are handed over here instead of loaded.</summary>
    private readonly bool _offline;
    private readonly string _dumpDir;
    private readonly List<(string name, bool music, float[] data)> _collected;

    /// <summary>Music tracks rendered on the background thread, waiting to be loaded on the main thread.</summary>
    private readonly System.Collections.Concurrent.ConcurrentQueue<(string name, byte[] pcm)> _built = new();

    public Audio(bool enabled)
    {
        Enabled = enabled;
        if (!Enabled) return;
        try
        {
            BuildSfx();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Audio disabled: " + ex.Message);
            Enabled = false;
            return;
        }
        // The music takes a few seconds to render, so it's done in the background; each track can be
        // played as soon as it's ready, and one asked for before then starts when it arrives.
        var thread = new Thread(() =>
        {
            try { BuildMusic(); }
            catch (Exception ex) { Console.WriteLine("Music disabled: " + ex.Message); }
        }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Music synthesis" };
        thread.Start();
    }

    /// <summary>
    /// Called once a frame: loads any newly rendered music, starts the wanted track once it's ready and
    /// its delay is over, and moves the fades along.
    /// </summary>
    public void Update(float dt)
    {
        while (_built.TryDequeue(out var b))
        {
            try { _music[b.name] = new SoundEffect(b.pcm, Rate, AudioChannels.Stereo); }
            catch { continue; }
        }

        for (int i = _fadingOut.Count - 1; i >= 0; i--)
        {
            var (inst, level, rate) = _fadingOut[i];
            level -= rate * dt;
            if (level <= 0)
            {
                inst.Stop();
                inst.Dispose();
                _fadingOut.RemoveAt(i);
                continue;
            }
            inst.Volume = level * MusicVol;
            _fadingOut[i] = (inst, level, rate);
        }

        if (_musicName == null) return;
        if (_musicDelay > 0) { _musicDelay -= dt; return; }
        if (_musicInst == null) StartMusic();
        if (_musicInst != null && _musicLevel < 1)
        {
            _musicLevel = Math.Min(1, _musicLevel + dt / _musicFadeIn);
            _musicInst.Volume = _musicLevel * MusicVol;
        }
    }

    private Audio(string dumpDir, List<(string name, bool music, float[] data)> collect)
    {
        _offline = true;
        _dumpDir = dumpDir;
        _collected = collect;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        if (dumpDir != null)
        {
            Directory.CreateDirectory(dumpDir);
            Console.WriteLine($"{"name",-12} {"secs",6} {"peak",6} {"rms",6} {"bright",7} {"width",6}");
        }
        BuildSfx();
        BuildMusic();
        if (dumpDir != null) Console.WriteLine($"(built and written in {sw.ElapsedMilliseconds} ms)");
    }

    /// <summary>
    /// Builds every sound effect (mono) and music track (interleaved stereo) and returns the samples
    /// exactly as they'd be loaded, for the audio test to examine.
    /// </summary>
    public static List<(string name, bool music, float[] data)> Analyse()
    {
        var list = new List<(string name, bool music, float[] data)>();
        _ = new Audio(null, list);
        return list;
    }

    /// <summary>
    /// Writes every sound effect and music track to WAV files (for listening outside the game) and
    /// prints each one's length, peak, RMS and "brightness": the share of its level above about 4 kHz;
    /// for music also its stereo width, the level of left-minus-right against the middle.
    /// </summary>
    public static void Dump(string dir) => _ = new Audio(dir, null);

    private void Store(Dictionary<string, SoundEffect> into, string name, float[] data)
    {
        if (!_offline)
        {
            if (into == _music) _built.Enqueue((name, ToPcm(data)));
            else into[name] = ToSound(data);
            return;
        }
        _collected?.Add((name, into == _music, data));
        if (_dumpDir == null) return;
        short ch = (short)(into == _music ? 2 : 1); // music is interleaved stereo
        var bytes = ToPcm(data);
        using (var f = File.Create(Path.Combine(_dumpDir, (into == _music ? "music-" : "sfx-") + name + ".wav")))
        using (var w = new BinaryWriter(f))
        {
            w.Write("RIFF"u8); w.Write(36 + bytes.Length); w.Write("WAVEfmt "u8);
            w.Write(16); w.Write((short)1); w.Write(ch); w.Write(Rate); w.Write(Rate * 2 * ch); w.Write((short)(2 * ch)); w.Write((short)16);
            w.Write("data"u8); w.Write(bytes.Length); w.Write(bytes);
        }
        double sum = 0, sumHi = 0, side = 0, peak = 0, lp = 0, a = 1 - Math.Exp(-2 * Math.PI * 4000 / Rate);
        for (int i = 0; i < data.Length; i += ch)
        {
            double x = ch == 2 ? (data[i] + data[i + 1]) * 0.5 : data[i]; // measured on the mono mix
            if (ch == 2) side += (data[i] - data[i + 1]) * (data[i] - data[i + 1]) * 0.25;
            lp += a * (x - lp);
            sum += x * x;
            sumHi += (x - lp) * (x - lp);
            peak = Math.Max(peak, Math.Abs(x));
        }
        int frames = data.Length / ch;
        double rms = Math.Sqrt(sum / frames);
        Console.WriteLine($"{name,-12} {frames / (double)Rate,6:0.00} {peak,6:0.000} {rms,6:0.000} {Math.Sqrt(sumHi / Math.Max(sum, 1e-12)),7:0.000}"
            + (ch == 2 ? $" {Math.Sqrt(side / Math.Max(sum, 1e-12)),6:0.000}" : ""));
    }

    public void Tick(double dt) => _clock += dt;

    // ------------------------------------------------------------ where sounds are
    private Microsoft.Xna.Framework.Vector2 _view;
    private Microsoft.Xna.Framework.Vector2 _viewHalf = new(9, 6);

    /// <summary>
    /// Where the camera is looking on the ground (world X, Z) and half the width and height of what's
    /// on screen there, in world units. The world sets this every frame; placed sounds pan and fade by it.
    /// </summary>
    public void SetView(Microsoft.Xna.Framework.Vector2 centre, Microsoft.Xna.Framework.Vector2 halfSize)
    {
        _view = centre;
        _viewHalf = halfSize;
    }

    /// <summary>Tunes and interface sounds: about the game rather than a place, so they always play in the middle.</summary>
    private static readonly HashSet<string> Unplaced = new()
    {
        "secret", "clear", "itemget", "save", "talk", "text", "menu", "select", "pause", "error", "lowhp",
    };

    /// <summary>
    /// How loud (0 to 1) and where (-1 left to 1 right) a sound at a world point plays. Pan follows its
    /// place across the screen, never quite to one side; it fades a little towards the edge of the
    /// screen and more beyond it, to no less than a third. Tunes and interface sounds stay put.
    /// </summary>
    public (float vol, float pan) Placement(string name, Microsoft.Xna.Framework.Vector2? at)
    {
        if (at == null || Unplaced.Contains(name)) return (1, 0);
        float x = (at.Value.X - _view.X) / _viewHalf.X, y = (at.Value.Y - _view.Y) / _viewHalf.Y;
        float pan = Math.Clamp(x, -1, 1) * 0.75f;
        float off = MathF.Sqrt(x * x + y * y); // 1 at the edge of the screen
        float vol = off <= 1 ? 1 - 0.2f * off : MathF.Max(0.35f, 0.8f - 0.45f * (off - 1));
        return (vol, pan);
    }

    /// <summary>Plays a sound effect; given a world point, it pans and fades by where that is on screen (see <see cref="Placement"/>).</summary>
    public void Play(string name, float vol = 1f, float pitch = 0f, Microsoft.Xna.Framework.Vector2? at = null)
    {
        if (!Enabled || !_sfx.TryGetValue(name, out var s)) return;
        // avoid machine-gunning the same sound in one frame
        if (_lastPlayed.TryGetValue(name, out var last) && _clock - last < 0.04) return;
        _lastPlayed[name] = _clock;
        var (placeVol, pan) = Placement(name, at);
        try
        {
            s.Play(Silent ? 0 : MathF.Min(1, vol * placeVol * SfxVolume), pitch, pan);
        }
        catch
        {
            // too many voices; ignore
        }
    }

    /// <summary>Battle themes and the fanfare start at once; everything else eases in after the old track fades.</summary>
    private static bool Urgent(string name) => name is "boss" or "finalboss" or "stormwing" or "dredgemaw" or "seasonbound" or "fanfare";

    /// <summary>
    /// Switches track. The old one fades out (quickly under a battle theme or the fanfare, which start
    /// at full volume straight away); any other new track starts a moment later and fades in.
    /// </summary>
    public void PlayMusic(string name)
    {
        if (Array.IndexOf(Tracks, name) < 0 && UnknownRequests.Add(name)) Console.WriteLine($"Music \"{name}\" doesn't exist");
        if (!Enabled || _musicName == name) return;
        bool urgent = Urgent(name);
        bool wasPlaying = _musicInst != null;
        StopMusic(urgent ? 0.4f : 0.8f);
        _musicName = name;
        _musicLevel = 0;
        _musicFadeIn = urgent ? 0.03f : 1.2f;
        _musicDelay = urgent || !wasPlaying ? 0 : 0.3f;
        if (_musicDelay <= 0) StartMusic();
    }

    private void StartMusic()
    {
        if (!_music.TryGetValue(_musicName, out var m)) return; // still rendering: Update starts it
        try
        {
            _musicInst = m.CreateInstance();
            _musicInst.IsLooped = _musicName != "fanfare";
            _musicInst.Volume = _musicLevel * MusicVol;
            _musicInst.Play();
        }
        catch
        {
            _musicInst = null;
            _musicName = null; // don't retry every frame
        }
    }

    /// <summary>Fades the music out over the given number of seconds.</summary>
    public void StopMusic(float fade = 0.8f)
    {
        if (_musicInst != null)
        {
            if (_musicLevel > 0) _fadingOut.Add((_musicInst, _musicLevel, 1 / fade));
            else { _musicInst.Stop(); _musicInst.Dispose(); }
        }
        _musicInst = null;
        _musicName = null;
    }

    public void SetMusicVolume(float v)
    {
        MusicVolume = v;
        if (_musicInst != null) _musicInst.Volume = _musicLevel * MusicVol;
    }

    public string CurrentMusic => _musicName;

    /// <summary>Whether the current track is actually playing (not waiting to load, or on its start delay).</summary>
    public bool MusicPlaying => _musicInst?.State == SoundState.Playing;
    /// <summary>How many music tracks have finished rendering and loaded.</summary>
    public int TracksLoaded => _music.Count;
    /// <summary>How many old tracks are still fading out.</summary>
    public int TracksFading => _fadingOut.Count;

    // ------------------------------------------------------------ helpers
    private static SoundEffect ToSound(float[] data) => new(ToPcm(data), Rate, AudioChannels.Mono);

    private static byte[] ToPcm(float[] data)
    {
        float peak = 0.0001f;
        foreach (var f in data) peak = MathF.Max(peak, MathF.Abs(f));
        float gain = peak > 0.95f ? 0.95f / peak : 1f;
        var bytes = new byte[data.Length * 2];
        for (int i = 0; i < data.Length; i++)
        {
            short s = (short)Math.Clamp(data[i] * gain * 32767f, -32768, 32767);
            bytes[i * 2] = (byte)(s & 0xFF);
            bytes[i * 2 + 1] = (byte)((s >> 8) & 0xFF);
        }
        return bytes;
    }

    // Square and saw are band-limited with PolyBLEP, which rounds off each jump in the wave so it
    // doesn't alias into the harsh, buzzy overtones that made everything sound tinny. dt is the
    // phase step per sample (frequency / Rate).
    private static double Blep(double t, double dt)
    {
        if (t < dt) { t /= dt; return t + t - t * t - 1; }
        if (t > 1 - dt) { t = (t - 1) / dt; return t * t + t + t + 1; }
        return 0;
    }

    private static float Square(double phase, double dt, double duty = 0.5)
    {
        double p = phase % 1.0;
        double v = p < duty ? 1 : -1;
        v += Blep(p, dt);
        v -= Blep((p + 1 - duty) % 1.0, dt);
        return (float)v;
    }

    private static float Tri(double phase)
    {
        double p = phase % 1.0;
        return (float)(p < 0.5 ? p * 4 - 1 : 3 - p * 4);
    }

    private static float Saw(double phase, double dt)
    {
        double p = phase % 1.0;
        return (float)(p * 2 - 1 - Blep(p, dt));
    }

    /// <summary>The coefficient of a one-pole low-pass filter with the given cut-off.</summary>
    private static double LowPass(double hz) => 1 - Math.Exp(-2 * Math.PI * hz / Rate);

    private float Noise() => (float)(_rng.NextDouble() * 2 - 1);

    public static double NoteFreq(string n)
    {
        // e.g. C5, F#4, Bb3
        int i = 0;
        char letter = char.ToUpperInvariant(n[i++]);
        int semis = letter switch { 'C' => 0, 'D' => 2, 'E' => 4, 'F' => 5, 'G' => 7, 'A' => 9, 'B' => 11, _ => 0 };
        if (i < n.Length && n[i] == '#') { semis++; i++; }
        else if (i < n.Length && n[i] == 'b') { semis--; i++; }
        int octave = int.Parse(n.Substring(i));
        int midi = (octave + 1) * 12 + semis;
        return 440.0 * Math.Pow(2, (midi - 69) / 12.0);
    }

    /// <summary>Sweeping tone. wave: 0 square, 1 triangle, 2 saw, 3 sine.</summary>
    private float[] Tone(double f0, double f1, double dur, int wave = 0, double duty = 0.5, double attack = 0.005, double vol = 0.5, double vibrato = 0)
    {
        int n = (int)(dur * Rate);
        var d = new float[n];
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)n;
            double f = f0 + (f1 - f0) * t;
            if (vibrato > 0) f *= 1 + Math.Sin(i / (double)Rate * 30) * vibrato;
            double dt = f / Rate;
            phase += dt;
            float s = wave switch
            {
                0 => Square(phase, dt, duty),
                1 => Tri(phase),
                2 => Saw(phase, dt),
                _ => (float)Math.Sin(phase * Math.PI * 2),
            };
            double env = Math.Min(1, i / (attack * Rate + 1)) * (1 - t);
            d[i] = (float)(s * env * vol);
        }
        return d;
    }

    private float[] NoiseBurst(double dur, double vol = 0.5, double lowpass = 0.5, double decay = 1)
    {
        int n = (int)(dur * Rate);
        var d = new float[n];
        float lp = 0;
        // lowpass was tuned per sample at 22050 Hz; keep the same cut-off at the current rate
        float a = (float)(1 - Math.Pow(1 - Math.Min(lowpass, 1), 22050.0 / Rate));
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)n;
            lp += a * (Noise() - lp);
            d[i] = (float)(lp * vol * Math.Pow(1 - t, decay));
        }
        return d;
    }

    private float[] Notes(string[] notes, double each, int wave = 0, double vol = 0.4, double duty = 0.5, double lastHold = 1)
    {
        var parts = new List<float[]>();
        for (int k = 0; k < notes.Length; k++)
        {
            double f = NoteFreq(notes[k]);
            double dur = k == notes.Length - 1 ? each * lastHold : each;
            parts.Add(Tone(f, f, dur, wave, duty, 0.003, vol));
        }
        return Concat(parts.ToArray());
    }

    private static float[] Concat(params float[][] parts)
    {
        var d = new float[parts.Sum(p => p.Length)];
        int o = 0;
        foreach (var p in parts)
        {
            Array.Copy(p, 0, d, o, p.Length);
            o += p.Length;
        }
        return d;
    }

    private static float[] Mix(params float[][] parts)
    {
        var d = new float[parts.Max(p => p.Length)];
        foreach (var p in parts)
            for (int i = 0; i < p.Length; i++)
                d[i] += p[i];
        return d;
    }

    /// <summary>Stores a sound effect, smoothed by a gentle two-pole low-pass at about 6 kHz to take the fizz off it.</summary>
    private void Add(string name, float[] data) => Store(_sfx, name, Smooth(data, 6000));

    /// <summary>A two-pole low-pass. For a loop, the filter runs through it once first to warm up, so its start follows on from its end.</summary>
    private static float[] Smooth(float[] data, double hz, bool loop = false)
    {
        double a = LowPass(hz), l1 = 0, l2 = 0;
        var d = new float[data.Length];
        for (int pass = loop ? 0 : 1; pass < 2; pass++)
            for (int i = 0; i < data.Length; i++)
            {
                l1 += a * (data[i] - l1);
                l2 += a * (l1 - l2);
                d[i] = (float)l2;
            }
        return d;
    }

    // ------------------------------------------------------------ sound effects
    private void BuildSfx()
    {
        Add("swing", Mix(NoiseBurst(0.16, 0.5, 0.35, 1.5), Tone(900, 300, 0.14, 3, vol: 0.15)));
        Add("roll", NoiseBurst(0.22, 0.35, 0.15, 1));
        Add("jump", Mix(Tone(300, 620, 0.16, 2, vol: 0.16), NoiseBurst(0.12, 0.2, 0.3, 1)));
        Add("land", Mix(Tone(140, 90, 0.08, 1, vol: 0.22), NoiseBurst(0.07, 0.25, 0.2, 0.8)));
        Add("splash", Mix(NoiseBurst(0.4, 0.4, 0.25, 1), Tone(500, 180, 0.25, 2, vol: 0.12)));
        Add("croak", Concat(Tone(150, 110, 0.12, 2, vol: 0.3, vibrato: 0.12), Tone(130, 90, 0.18, 2, vol: 0.3, vibrato: 0.12)));
        Add("ripple", Mix(Tone(90, 50, 0.4, 1, vol: 0.45), NoiseBurst(0.35, 0.35, 0.1, 1)));
        Add("hit", Mix(Tone(320, 120, 0.12, 0, 0.5, vol: 0.35), NoiseBurst(0.08, 0.4, 0.6)));
        Add("hurt", Concat(Tone(600, 300, 0.08, 0, 0.25, vol: 0.4), Tone(400, 150, 0.15, 0, 0.25, vol: 0.4)));
        Add("die", Concat(Tone(500, 400, 0.15, 1, vol: 0.5), Tone(400, 300, 0.15, 1, vol: 0.5), Tone(300, 120, 0.5, 1, vol: 0.5)));
        Add("block", Mix(Tone(1400, 1300, 0.12, 0, 0.5, vol: 0.25), Tone(2100, 2000, 0.1, 3, vol: 0.2)));
        Add("clink", Mix(Tone(1800, 1700, 0.09, 3, vol: 0.3), Tone(2700, 2600, 0.07, 3, vol: 0.2)));
        Add("enemydie", Mix(NoiseBurst(0.3, 0.5, 0.3, 2), Tone(500, 900, 0.18, 0, 0.5, vol: 0.2)));
        Add("gem", Notes(new[] { "E6", "B6" }, 0.06, 0, 0.25, 0.5, 2));
        Add("heart", Notes(new[] { "C6", "E6", "G6" }, 0.05, 1, 0.45, 0.5, 2));
        Add("shell", Notes(new[] { "A5", "E6", "A6", "C#7" }, 0.07, 1, 0.35, 0.5, 3));
        Add("arrow", Mix(NoiseBurst(0.12, 0.35, 0.5, 2), Tone(1200, 600, 0.1, 3, vol: 0.15)));
        Add("draw", Tone(200, 400, 0.25, 2, vol: 0.1));
        Add("thunk", Mix(Tone(180, 90, 0.08, 1, vol: 0.5), NoiseBurst(0.05, 0.3, 0.3)));
        Add("talk", Tone(660, 660, 0.04, 0, 0.25, vol: 0.2));
        Add("text", Tone(880, 880, 0.02, 0, 0.5, vol: 0.08));
        Add("menu", Tone(700, 700, 0.05, 0, 0.25, vol: 0.2));
        Add("select", Notes(new[] { "G5", "D6" }, 0.06, 0, 0.25, 0.25, 1.5));
        Add("pause", Notes(new[] { "C6", "G5" }, 0.06, 0, 0.25, 0.25));
        Add("chest", Concat(Tone(150, 220, 0.25, 1, vol: 0.4), Tone(220, 220, 0.05, 1, vol: 0.0)));
        Add("itemget", Mix(Notes(new[] { "C5", "E5", "G5", "C6", "G5", "C6" }, 0.1, 0, 0.3, 0.5, 5),
            Notes(new[] { "C4", "C4", "E4", "G4", "E4", "G4" }, 0.1, 1, 0.4, 0.5, 5)));
        Add("secret", Notes(new[] { "D6", "F#6", "A6", "D7", "A6", "D7" }, 0.075, 1, 0.45, 0.5, 4));
        Add("door", Mix(NoiseBurst(0.45, 0.3, 0.08, 0.6), Tone(90, 60, 0.45, 0, 0.5, vol: 0.2)));
        Add("shut", Mix(NoiseBurst(0.2, 0.45, 0.2, 1), Tone(120, 60, 0.2, 0, 0.5, vol: 0.3)));
        Add("unlock", Concat(Tone(1200, 1200, 0.05, 0, 0.5, vol: 0.2), Tone(1600, 1600, 0.08, 0, 0.5, vol: 0.2)));
        Add("push", NoiseBurst(0.4, 0.35, 0.05, 0.5));
        Add("switch", Concat(Tone(300, 300, 0.05, 0, 0.5, vol: 0.3), Tone(450, 450, 0.1, 0, 0.5, vol: 0.3)));
        Add("eye", Notes(new[] { "A5", "E6" }, 0.08, 1, 0.5, 0.5, 2));
        Add("tick", Tone(1000, 1000, 0.03, 0, 0.5, vol: 0.2));
        Add("smash", Mix(NoiseBurst(0.25, 0.6, 0.5, 2), Tone(400, 200, 0.1, 0, 0.5, vol: 0.15)));
        Add("cut", Mix(NoiseBurst(0.18, 0.5, 0.7, 2), Tone(1500, 900, 0.06, 3, vol: 0.1)));
        Add("fall", Tone(800, 100, 0.6, 1, vol: 0.4));
        Add("error", Tone(150, 150, 0.15, 0, 0.5, vol: 0.25));
        Add("growl", Tone(110, 80, 0.25, 2, vol: 0.25, vibrato: 0.05));
        Add("bonk", Mix(Tone(500, 250, 0.15, 3, vol: 0.4), NoiseBurst(0.1, 0.3, 0.4)));
        Add("bosshurt", Concat(Tone(220, 110, 0.2, 2, vol: 0.4), Tone(180, 80, 0.3, 2, vol: 0.4)));
        Add("roar", Mix(Tone(90, 60, 0.9, 2, vol: 0.4, vibrato: 0.08), NoiseBurst(0.9, 0.3, 0.1, 1)));
        Add("rumble", NoiseBurst(1.6, 0.5, 0.03, 0.4));
        Add("tide", Mix(NoiseBurst(1.4, 0.35, 0.04, 0.6), Tone(110, 70, 1.2, 1, vol: 0.3), Tone(220, 140, 0.9, 1, vol: 0.12)));
        Add("stomp", Mix(Tone(70, 40, 0.18, 1, vol: 0.6), NoiseBurst(0.12, 0.3, 0.1)));
        Add("slam", Mix(Tone(80, 30, 0.45, 1, vol: 0.8), NoiseBurst(0.45, 0.7, 0.15, 1.5)));
        Add("throw", NoiseBurst(0.25, 0.4, 0.2, 1));
        Add("eyeopen", Tone(300, 900, 0.3, 3, vol: 0.25, vibrato: 0.03));
        Add("lowhp", Concat(Tone(1300, 1300, 0.05, 0, 0.5, vol: 0.12), Tone(1, 1, 0.05, 0, 0.5, vol: 0), Tone(1300, 1300, 0.05, 0, 0.5, vol: 0.12)));
        Add("hookshot", Concat(Enumerable.Range(0, 6).Select(i => Mix(Tone(1600 + i * 80, 1500 + i * 80, 0.035, 0, 0.3, vol: 0.12), NoiseBurst(0.035, 0.15, 0.8, 2))).ToArray()));
        Add("latch", Mix(Tone(900, 700, 0.12, 0, 0.5, vol: 0.25), Tone(1800, 1700, 0.1, 3, vol: 0.2), NoiseBurst(0.06, 0.3, 0.6)));
        Add("shard", Mix(Tone(2400, 1200, 0.18, 3, vol: 0.18), NoiseBurst(0.12, 0.25, 0.8, 2)));
        Add("boom", Mix(Tone(120, 30, 0.6, 1, vol: 0.8), NoiseBurst(0.7, 0.9, 0.25, 1.4), NoiseBurst(0.25, 0.5, 0.8, 2)));
        Add("fuse", NoiseBurst(0.3, 0.2, 0.9, 0.5));
        Add("burn", Mix(NoiseBurst(0.5, 0.5, 0.3, 1), Tone(400, 150, 0.4, 2, vol: 0.2)));
        Add("flame", Mix(NoiseBurst(0.45, 0.45, 0.15, 1), Tone(160, 90, 0.4, 2, vol: 0.15)));
        Add("reflect", Mix(Tone(500, 1400, 0.15, 0, 0.3, vol: 0.3), Tone(1800, 2200, 0.12, 3, vol: 0.2)));
        Add("gust", Mix(NoiseBurst(0.45, 0.45, 0.12, 0.8), NoiseBurst(0.3, 0.25, 0.5, 1.5), Tone(500, 900, 0.3, 2, vol: 0.06)));
        Add("charge", Tone(200, 900, 0.7, 2, vol: 0.18, vibrato: 0.06));
        Add("charge2", Notes(new[] { "E6", "B6" }, 0.05, 1, 0.35, 0.5, 2));
        Add("spin", Mix(NoiseBurst(0.35, 0.55, 0.35, 1.2), Tone(600, 1400, 0.3, 3, vol: 0.18)));
        Add("clear", Notes(new[] { "C6", "E6", "G6", "C7" }, 0.06, 0, 0.3, 0.25, 3));
        Add("save", Notes(new[] { "G5", "B5", "D6", "G6" }, 0.07, 1, 0.45, 0.5, 3));
    }

    // ------------------------------------------------------------ music
    /// <summary>
    /// Flute: a soft, breathy sine lead for exploring. Lead: a warm, low-passed pulse for battles.
    /// Soft: a mellow lead for quiet places. Bass: round and low. Arp: a ringing music-box pluck.
    /// </summary>
    private enum Voice { Lead, Flute, Soft, Bass, Arp, Drums }

    /// <summary>
    /// Renders a pattern to interleaved stereo (left, right, left, ...). Each token is NOTE[:steps]
    /// (e.g. "E5:2"), "." for a rest, ".:4" for a long rest. Drum tokens: k (kick), s (brush snare),
    /// h (shaker). The result has room after the last bar for notes still ringing; see <see cref="Section"/>.
    /// </summary>
    private Section Render(double bpm, int totalSteps, params (Voice v, string pattern)[] tracks)
    {
        double step = 60.0 / bpm / 2.0; // eighth notes
        int n = (int)(totalSteps * step * Rate);
        var mix = new float[(n + TailFrames) * 2];
        foreach (var (v, pat) in tracks)
        {
            int pos = 0, count = 0;
            foreach (var tokRaw in pat.Split(new[] { ' ', '\n', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = tokRaw.Split(':');
                int len = parts.Length > 1 ? int.Parse(parts[1]) : 1;
                var tok = parts[0];
                int start = (int)(pos * step * Rate);
                int dur = (int)(len * step * Rate);
                pos += len;
                if (tok == ".") continue;
                if (v == Voice.Drums)
                {
                    RenderDrum(mix, start, tok);
                    continue;
                }
                // the arpeggio sways gently from side to side, note by note
                double pan = v == Voice.Arp ? (count++ % 2 == 0 ? -0.35 : 0.35) : 0;
                RenderNote(mix, start, dur, NoteFreq(tok), v, pan);
            }
        }
        return new Section(mix, n);
    }

    /// <summary>How long a section keeps after its last bar for notes and drums still ringing.</summary>
    private const int TailFrames = (int)(1.2 * Rate);

    /// <summary>
    /// A stretch of music: Frames frames long, with TailFrames more after it (in Data, interleaved
    /// stereo) where the last notes ring on. Sections join by overlapping that tail with the next one.
    /// </summary>
    private sealed record Section(float[] Data, int Frames);

    /// <summary>Joins sections end to end, each one's ringing tail laid over the start of the next.</summary>
    private static Section Join(params Section[] parts)
    {
        int frames = parts.Sum(p => p.Frames);
        var d = new float[(frames + TailFrames) * 2];
        int at = 0;
        foreach (var p in parts)
        {
            for (int i = 0; i < p.Data.Length && at * 2 + i < d.Length; i++) d[at * 2 + i] += p.Data[i];
            at += p.Frames;
        }
        return new Section(d, frames);
    }

    /// <summary>Adds a sample at a frame of an interleaved stereo mix, panned -1 (left) to 1 (right); past the end is dropped.</summary>
    private static void Put(float[] mix, int frame, double x, double pan)
    {
        int i = frame * 2;
        if (i + 1 >= mix.Length) return;
        double a = (pan + 1) * Math.PI / 4; // equal power: both sides at 1 in the middle
        mix[i] += (float)(x * Math.Cos(a) * Math.Sqrt(2));
        mix[i + 1] += (float)(x * Math.Sin(a) * Math.Sqrt(2));
    }

    private static void RenderNote(float[] mix, int start, int dur, double f, Voice v, double pan)
    {
        double hold = dur * 0.95 / Rate; // seconds
        double attack = v switch { Voice.Flute => 0.035, Voice.Soft => 0.05, Voice.Lead => 0.015, _ => 0.004 };
        double release = v switch { Voice.Bass => 0.08, Voice.Lead => 0.12, _ => 0.2 };
        double length = v == Voice.Arp ? 1.0 : hold + release;
        int total = (int)(length * Rate);
        double cut = LowPass(Math.Min(f * 4, 3500)); // the battle lead's filter
        double phase = 0, phase2 = 0, l1 = 0, l2 = 0, r1 = 0, r2 = 0;
        for (int i = 0; i < total; i++)
        {
            double t = i / (double)Rate;
            double env = Math.Min(1, t / attack);
            if (v == Voice.Arp) env *= Math.Exp(-t * 4.5);
            else
            {
                env *= v switch
                {
                    Voice.Bass => 0.75 + 0.25 * Math.Exp(-t * 6),
                    Voice.Lead => 0.8 + 0.2 * Math.Exp(-t * 6),
                    _ => 0.82 + 0.18 * Math.Exp(-t * 4),
                };
                if (t > hold) env *= Math.Max(0, 1 - (t - hold) / release);
            }
            // a gentle vibrato that eases in on held notes
            double vib = v is Voice.Flute or Voice.Soft or Voice.Lead
                ? 1 + Math.Sin(t * 2 * Math.PI * 5) * 0.0035 * Math.Clamp((t - 0.25) / 0.3, 0, 1)
                : 1;
            double dt = f * vib / Rate;
            phase += dt;
            phase2 += dt * 1.004; // a slightly detuned twin, for warmth
            double x = phase % 1.0 * 2 * Math.PI;
            double s = Math.Sin(x), s2 = 2 * s * Math.Cos(x), s3 = s * (3 - 4 * s * s);
            double twin = Math.Sin(phase2 % 1.0 * 2 * Math.PI);
            // The leads put the tone a little left and its detuned twin a little right, which
            // widens them; the bass and arpeggio are single voices.
            switch (v)
            {
                case Voice.Flute:
                    Put(mix, start + i, (s + 0.2 * s2 + 0.06 * s3) * 0.6 * 0.16 * env, -0.25);
                    Put(mix, start + i, twin * 0.4 * 0.16 * env, 0.35);
                    break;
                case Voice.Soft:
                    Put(mix, start + i, (s + 0.12 * s2) * 0.6 * 0.17 * env, -0.25);
                    Put(mix, start + i, twin * 0.4 * 0.17 * env, 0.35);
                    break;
                case Voice.Bass:
                    Put(mix, start + i, (s + 0.3 * s2 + 0.1 * s3) * 0.26 * env, 0);
                    break;
                case Voice.Arp:
                    Put(mix, start + i, (s + 0.4 * s2 * Math.Exp(-t * 6) + 0.15 * s3 * Math.Exp(-t * 12)) * 0.065 * env, pan);
                    break;
                default:
                    l1 += cut * (Square(phase, dt) - l1);
                    l2 += cut * (l1 - l2);
                    r1 += cut * (Saw(phase2, dt) - r1);
                    r2 += cut * (r1 - r2);
                    Put(mix, start + i, l2 * 0.6 * 0.13 * env, -0.25);
                    Put(mix, start + i, r2 * 0.4 * 0.13 * env, 0.3);
                    break;
            }
        }
    }

    private void RenderDrum(float[] mix, int start, string tok)
    {
        switch (tok)
        {
            case "k": // a soft, round kick, in the middle
            {
                int n = (int)(0.25 * Rate);
                double phase = 0;
                for (int i = 0; i < n; i++)
                {
                    double t = i / (double)Rate;
                    phase += (45 + 55 * Math.Exp(-t * 30)) / Rate;
                    double env = Math.Min(1, t / 0.002) * Math.Exp(-t * 16);
                    Put(mix, start + i, Math.Sin(phase * Math.PI * 2) * env * 0.36, 0);
                }
                break;
            }
            case "s": // a brushed snare: band-passed noise, a touch left
            {
                int n = (int)(0.2 * Rate);
                double a1 = LowPass(2500), a2 = LowPass(300), l1 = 0, l2 = 0;
                for (int i = 0; i < n; i++)
                {
                    double t = i / (double)Rate;
                    l1 += a1 * (Noise() - l1);
                    l2 += a2 * (l1 - l2);
                    Put(mix, start + i, (l1 - l2) * Math.Exp(-t * 20) * 0.3, -0.15);
                }
                break;
            }
            case "h": // a light shaker, off to the right
            {
                int n = (int)(0.07 * Rate);
                double a1 = LowPass(9000), a2 = LowPass(4000), l1 = 0, l2 = 0;
                for (int i = 0; i < n; i++)
                {
                    double t = i / (double)Rate;
                    l1 += a1 * (Noise() - l1);
                    l2 += a2 * (l1 - l2);
                    double env = Math.Min(1, t / 0.008) * Math.Exp(-t * 55);
                    Put(mix, start + i, (l1 - l2) * env * 0.1, 0.4);
                }
                break;
            }
        }
    }

    /// <summary>
    /// The music bus, on interleaved stereo: a low-pass to soften the top, a small room reverb (a
    /// slightly different one on each side, which makes the room sound wide), then a level to a
    /// common loudness. A looping track lays its ringing tail over its own start and runs through the
    /// filter and reverb twice, keeping the second pass, so it carries on over the loop point without
    /// a click; the audio test checks the join.
    /// </summary>
    private void Music(string name, Section song, bool loop = true)
    {
        if (Array.IndexOf(Tracks, name) < 0) throw new InvalidOperationException($"Music \"{name}\" isn't in Audio.Tracks");
        var dry = song.Data;
        // a one-off keeps its tail, and a second more for the reverb to die away
        int n = loop ? song.Frames : dry.Length / 2 + Rate;
        var l = new float[n];
        var r = new float[n];
        for (int j = 0; j < dry.Length / 2; j++)
        {
            l[j % n] += dry[j * 2];
            r[j % n] += dry[j * 2 + 1];
        }
        l = Smooth(l, 5000, loop);
        r = Smooth(r, 5000, loop);
        var verbL = new Reverb(0);
        var verbR = new Reverb(23);
        var d = new float[n * 2];
        for (int pass = loop ? 0 : 1; pass < 2; pass++)
            for (int i = 0; i < n; i++)
            {
                float mono = (l[i] + r[i]) * 0.5f;
                d[i * 2] = l[i] + verbL.Process(mono) * 0.22f;
                d[i * 2 + 1] = r[i] + verbR.Process(mono) * 0.22f;
            }
        double sum = 0, peak = 1e-6;
        foreach (var x in d) { sum += x * x; peak = Math.Max(peak, Math.Abs(x)); }
        float gain = (float)Math.Min(0.17 / Math.Sqrt(sum / d.Length + 1e-12), 0.93 / peak);
        for (int i = 0; i < d.Length; i++) d[i] *= gain;
        Store(_music, name, d);
    }

    /// <summary>
    /// A small Schroeder reverb: four damped combs in parallel, then two all-passes. spread lengthens
    /// every delay a little, so two of them (one per side) echo differently.
    /// </summary>
    private sealed class Reverb
    {
        private readonly float[][] _comb;
        private readonly float[] _combLp = new float[4];
        private readonly int[] _combPos = new int[4];
        private readonly float[][] _ap;
        private readonly int[] _apPos = new int[2];

        public Reverb(int spread)
        {
            _comb = new[] { 1116, 1188, 1277, 1356 }.Select(k => new float[k + spread]).ToArray();
            _ap = new[] { 556, 441 }.Select(k => new float[k + spread]).ToArray();
        }

        public float Process(float x)
        {
            float o = 0;
            for (int k = 0; k < 4; k++)
            {
                var b = _comb[k];
                float y = b[_combPos[k]];
                _combLp[k] = y * 0.65f + _combLp[k] * 0.35f; // damping: echoes lose their highs
                b[_combPos[k]] = x * 0.25f + _combLp[k] * 0.8f;
                _combPos[k] = (_combPos[k] + 1) % b.Length;
                o += y;
            }
            for (int k = 0; k < 2; k++)
            {
                var b = _ap[k];
                float y = b[_apPos[k]];
                b[_apPos[k]] = o + y * 0.5f;
                o = y - o * 0.5f;
                _apPos[k] = (_apPos[k] + 1) % b.Length;
            }
            return o;
        }
    }

    private static string Repeat(string s, int n) => string.Join(" ", Enumerable.Repeat(s, n));

    private void BuildMusic()
    {
        // The title theme comes first: it's the one wanted straight away.
        // --- Title / village: G major, gentle, 92 BPM
        string ttLead =
            "B4:2 D5:2 G5:4 | F#5:2 E5:2 B4:4 | C5:2 E5:2 A5:3 G5:1 | F#5:6 .:2 |" +
            "B4:2 D5:2 G5:3 A5:1 | B5:2 A5:2 G5:2 E5:2 | E5:2 G5:2 F#5:2 A5:2 | G5:6 .:2";
        string ttBass = "G2:4 D3:4 | E2:4 B2:4 | C3:4 G2:4 | D3:4 A2:4 | G2:4 D3:4 | E2:4 B2:4 | C3:4 D3:4 | G2:8";
        string ttArp = string.Join(" | ", "G3 B3 D4 B3 G3 B3 D4 B3", "E3 G3 B3 G3 E3 G3 B3 G3", "C4 E4 G4 E4 C4 E4 G4 E4", "D4 F#4 A4 F#4 D4 F#4 A4 F#4",
            "G3 B3 D4 B3 G3 B3 D4 B3", "E3 G3 B3 G3 E3 G3 B3 G3", "C4 E4 G4 E4 D4 F#4 A4 F#4", "G3 B3 D4 G4 D4 B3 G3 .");
        Music("title", Render(92, 64, (Voice.Soft, ttLead), (Voice.Bass, ttBass), (Voice.Arp, ttArp)));

        // --- Meadow theme (overworld): sunny and easy-going, C major, 112 BPM
        string owLead =
            "E5:2 G5:2 C6:3 B5:1 | A5:2 G5:2 E5:4 | F5:2 A5:2 G5:2 E5:2 | D5:6 .:2 |" +
            "E5:2 G5:2 C6:3 D6:1 | E6:2 D6:2 C6:2 A5:2 | G5:2 E5:2 F5:2 D5:2 | C5:6 .:2 |" +
            "A5:3 G5:1 F5:2 A5:2 | G5:3 F5:1 E5:2 D5:2 | E5:2 G5:2 B5:2 G5:2 | A5:6 .:2 |" +
            "F5:2 A5:2 C6:2 A5:2 | B5:2 D6:2 B5:2 G5:2 | C6:4 G5:2 E5:2 | C5:4 .:4";
        string owBass =
            "C3:2 G3:2 C3:2 G3:2 | A2:2 E3:2 A2:2 E3:2 | F2:2 C3:2 G2:2 D3:2 | G2:2 D3:2 G2:2 B2:2 |" +
            "C3:2 G3:2 C3:2 G3:2 | A2:2 E3:2 A2:2 E3:2 | F2:2 C3:2 G2:2 D3:2 | C3:2 G3:2 C3:4 |" +
            "F2:2 C3:2 F2:2 C3:2 | G2:2 D3:2 G2:2 D3:2 | E2:2 B2:2 E2:2 B2:2 | A2:2 E3:2 A2:2 E3:2 |" +
            "F2:2 C3:2 F2:2 C3:2 | G2:2 D3:2 G2:2 D3:2 | C3:2 G3:2 E3:2 G3:2 | C3:2 G2:2 C3:4";
        string arpC = "C4 E4 G4 E4 C4 E4 G4 E4", arpAm = "A3 C4 E4 C4 A3 C4 E4 C4", arpFG = "F3 A3 C4 A3 G3 B3 D4 B3", arpG = "G3 B3 D4 B3 G3 B3 D4 B3";
        string arpF = "F3 A3 C4 A3 F3 A3 C4 A3", arpEm = "E3 G3 B3 G3 E3 G3 B3 G3";
        string owArp = string.Join(" | ", arpC, arpAm, arpFG, arpG, arpC, arpAm, arpFG, arpC, arpF, arpG, arpEm, arpAm, arpF, arpG, arpC, arpC);
        string owDrums = Repeat("k . h . s . h .", 16);
        Music("overworld", Render(112, 128, (Voice.Flute, owLead), (Voice.Bass, owBass), (Voice.Arp, owArp), (Voice.Drums, owDrums)));

        // --- Sunken Ruin (dungeon): A minor, slow and mysterious
        string dnLead =
            ".:2 E5:2 A5:2 B5:2 | C6:3 B5:1 A5:4 | .:2 F5:2 A5:2 C6:2 | B5:6 G#5:2 |" +
            ".:2 E5:2 A5:2 B5:2 | C6:2 D6:2 E6:4 | F6:2 E6:2 D6:2 C6:2 | B5:4 G#5:4";
        string amB = "A2 A2 E3 A2 C3 A2 E3 A2", fB = "F2 F2 C3 F2 A2 F2 C3 F2", eB = "E2 E2 B2 E2 G#2 E2 B2 E2", dmB = "D2 D2 A2 D2 F2 D2 A2 D2";
        string dnBass = string.Join(" | ", amB, amB, fB, eB, amB, amB, dmB, eB);
        string dnDrums = Repeat("k . . h . . s .", 8);
        var dn = Render(92, 64, (Voice.Soft, dnLead), (Voice.Bass, dnBass), (Voice.Drums, dnDrums));
        var dn2 = Render(92, 64, (Voice.Bass, dnBass), (Voice.Arp, string.Join(" | ", "A4 C5 E5 C5 A4 C5 E5 C5", "A4 C5 E5 C5 A4 C5 E5 C5", "F4 A4 C5 A4 F4 A4 C5 A4", "E4 G#4 B4 G#4 E4 G#4 B4 G#4",
            "A4 C5 E5 C5 A4 C5 E5 C5", "A4 C5 E5 C5 A4 C5 E5 C5", "D4 F4 A4 F4 D4 F4 A4 F4", "E4 G#4 B4 G#4 E4 G#4 B4 G#4")), (Voice.Drums, dnDrums));
        Music("dungeon", Join(dn, dn2));

        // --- Guardian battle: D minor, fast and driving
        string bsLead =
            "D5 D5 F5:2 A5:2 D6:2 | C6:2 A5:2 F5:2 E5:2 | F5:2 D5:2 Bb4:2 D5:2 | E5:2 G5:2 C6:2 Bb5:2 |" +
            "A5 A5 D6:2 C6:2 A5:2 | Bb5:2 A5:2 G5:2 F5:2 | G5:2 F5:2 D5:2 Bb4:2 | A4:2 C#5:2 E5:2 A5:2";
        string bsBass = string.Join(" | ",
            "D2 D3 D2 D3 D2 D3 D2 D3", "D2 D3 D2 D3 D2 D3 D2 D3", "Bb1 Bb2 Bb1 Bb2 Bb1 Bb2 Bb1 Bb2", "C2 C3 C2 C3 C2 C3 C2 C3",
            "D2 D3 D2 D3 D2 D3 D2 D3", "D2 D3 D2 D3 D2 D3 D2 D3", "Bb1 Bb2 Bb1 Bb2 Bb1 Bb2 Bb1 Bb2", "A1 A2 A1 A2 A1 A2 A1 A2");
        string bsDrums = Repeat("k h s h k k s h", 8);
        Music("boss", Render(150, 64, (Voice.Lead, bsLead), (Voice.Bass, bsBass), (Voice.Drums, bsDrums)));


        // --- Frostpeak Pass: E minor, airy and wistful, 112 BPM
        string fpLead =
            "B4:2 E5:2 G5:2 F#5:2 | E5:3 D5:1 B4:4 | C5:2 E5:2 A5:2 G5:2 | F#5:6 .:2 |" +
            "B4:2 E5:2 G5:2 B5:2 | A5:3 G5:1 F#5:4 | E5:2 G5:2 F#5:2 D5:2 | E5:6 .:2";
        string emB = "E2:2 B2:2 G3:2 B2:2", cB = "C3:2 G3:2 E3:2 G3:2", amB2 = "A2:2 E3:2 C3:2 E3:2", bB = "B2:2 F#3:2 D#3:2 F#3:2";
        string fpBass = string.Join(" | ", emB, emB, amB2, bB, emB, cB, amB2, emB);
        string fpArp = string.Join(" | ",
            "E5 G5 B5 G5 E5 G5 B5 G5", "E5 G5 B5 G5 E5 G5 B5 G5", "A4 C5 E5 C5 A4 C5 E5 C5", "B4 D#5 F#5 D#5 B4 D#5 F#5 D#5",
            "E5 G5 B5 G5 E5 G5 B5 G5", "C5 E5 G5 E5 C5 E5 G5 E5", "A4 C5 E5 C5 A4 C5 E5 C5", "E5 G5 B5 G5 E5 . . .");
        var fp1 = Render(112, 64, (Voice.Soft, fpLead), (Voice.Bass, fpBass), (Voice.Arp, fpArp));
        var fp2 = Render(112, 64, (Voice.Bass, fpBass), (Voice.Arp, fpArp), (Voice.Drums, Repeat("k . h . . . h .", 8)));
        Music("frostpeak", Join(fp1, fp2));

        // --- Glacier Temple: D minor, cold and sparse, 84 BPM
        string itLead =
            ".:2 A4:2 D5:2 E5:2 | F5:4 E5:2 D5:2 | .:2 C5:2 F5:2 A5:2 | G5:6 E5:2 |" +
            ".:2 A4:2 D5:2 E5:2 | F5:2 G5:2 A5:4 | Bb5:2 A5:2 G5:2 F5:2 | E5:4 C#5:4";
        string d1 = "D2 . A2 . D3 . A2 .", bb1 = "Bb1 . F2 . Bb2 . F2 .", c1 = "C2 . G2 . C3 . G2 .", a1 = "A1 . E2 . A2 . C#3 .", g1 = "G1 . D2 . G2 . D2 .";
        string itBass = string.Join(" | ", d1, d1, bb1, c1, d1, d1, g1, a1);
        Music("icetemple", Join(
            Render(84, 64, (Voice.Soft, itLead), (Voice.Bass, itBass), (Voice.Drums, Repeat("k . . . . . h .", 8))),
            Render(84, 64, (Voice.Bass, itBass), (Voice.Arp, string.Join(" | ", "D5 F5 A5 F5 D5 F5 A5 F5", "D5 F5 A5 F5 D5 F5 A5 F5", "Bb4 D5 F5 D5 Bb4 D5 F5 D5", "C5 E5 G5 E5 C5 E5 G5 E5",
                "D5 F5 A5 F5 D5 F5 A5 F5", "D5 F5 A5 F5 D5 F5 A5 F5", "G4 Bb4 D5 Bb4 G4 Bb4 D5 Bb4", "A4 C#5 E5 C#5 A4 C#5 E5 C#5")), (Voice.Drums, Repeat("k . . . . . h .", 8)))));

        // --- Cinder Peak: A minor, heavy and stomping, 104 BPM
        string cpLead =
            "A4:2 C5:2 E5:3 D5:1 | C5:2 B4:2 A4:4 | F5:2 E5:2 D5:2 C5:2 | B4:2 G#4:2 E4:4 |" +
            "A4:2 C5:2 E5:3 F5:1 | G5:2 F5:2 E5:4 | F5:2 D5:2 E5:2 C5:2 | A4:6 .:2";
        string cpBass = string.Join(" | ",
            "A1 A1 A2 A1 E2 A1 G2 A1", "A1 A1 A2 A1 E2 A1 G2 A1", "F1 F1 F2 F1 C2 F1 E2 F1", "E1 E1 E2 E1 B1 E1 G#1 E1",
            "A1 A1 A2 A1 E2 A1 G2 A1", "C2 C2 C3 C2 G2 C2 B1 C2", "D2 D2 D3 D2 E2 E2 E3 E2", "A1 A1 A2 A1 E2 A1 A2 .");
        Music("cinder", Render(104, 64, (Voice.Lead, cpLead), (Voice.Bass, cpBass), (Voice.Drums, Repeat("k . h k s . h .", 8))));

        // --- Ember Keep: E phrygian, tense, 96 BPM
        string ekLead =
            ".:2 E5:2 F5:2 E5:2 | B4:4 C5:2 B4:2 | .:2 E5:2 G5:2 F5:2 | E5:6 .:2 |" +
            ".:2 A5:2 G5:2 F5:2 | E5:2 F5:2 G5:4 | A5:2 G5:2 F5:2 E5:2 | F5:4 E5:4";
        string ekBass = string.Join(" | ", Repeat("E2 . E2 F2 E2 . B1 .", 4), Repeat("A1 . A1 Bb1 A1 . E2 .", 2), "D2 . D2 E2 F2 . E2 .", "E2 . E2 F2 E2 . E2 .");
        Music("emberkeep", Join(
            Render(96, 64, (Voice.Soft, ekLead), (Voice.Bass, ekBass), (Voice.Drums, Repeat("k . . h s . h .", 8))),
            Render(96, 64, (Voice.Bass, ekBass), (Voice.Arp, Repeat("E4 G4 B4 G4 F4 A4 C5 A4", 8)), (Voice.Drums, Repeat("k . . h s . h .", 8)))));

        // --- Corvin: C minor, frantic, 160 BPM
        string fbLead =
            "C5 Eb5 G5 C6 B5:2 G5:2 | Ab5:2 G5:2 F5:2 Eb5:2 | F5 G5 Ab5 C6 D6:2 B5:2 | C6:6 .:2 |" +
            "Eb6:2 D6:2 C6:2 G5:2 | Ab5:2 Bb5:2 C6:4 | D6:2 C6:2 B5:2 G5:2 | C6:4 G5:4";
        string fbBass = string.Join(" | ",
            "C2 C3 C2 C3 C2 C3 C2 C3", "Ab1 Ab2 Ab1 Ab2 Ab1 Ab2 Ab1 Ab2", "F1 F2 F1 F2 G1 G2 G1 G2", "C2 C3 C2 C3 C2 C3 C2 C3",
            "Eb2 Eb3 Eb2 Eb3 Eb2 Eb3 Eb2 Eb3", "Ab1 Ab2 Ab1 Ab2 Ab1 Ab2 Ab1 Ab2", "G1 G2 G1 G2 G1 G2 G1 G2", "C2 C3 C2 C3 G1 G2 G1 G2");
        Music("finalboss", Render(160, 64, (Voice.Lead, fbLead), (Voice.Bass, fbBass), (Voice.Drums, Repeat("k h s h k k s h", 8))));

        // --- Corvin, Seasonbound: A minor, the title's opening turned dark, 140 BPM; the second half turns through the year's chords
        string sbLead =
            "A4 C5 E5:2 A5:2 G5:2 | F5:2 E5:2 D5:2 C5:2 | D5 E5 F5:2 A5:2 C6:2 | B5:6 .:2 |" +
            "A4 C5 E5:2 A5:2 B5:2 | C6:2 B5:2 A5:2 G5:2 | F5:2 A5:2 G5:2 B5:2 | A5:4 E5:4";
        string sbBass = string.Join(" | ",
            "A1 A2 A1 A2 A1 A2 A1 A2", "F1 F2 F1 F2 F1 F2 F1 F2", "D2 D3 D2 D3 D2 D3 D2 D3", "E1 E2 E1 E2 E1 E2 E1 E2",
            "A1 A2 A1 A2 A1 A2 A1 A2", "C2 C3 C2 C3 C2 C3 C2 C3", "F1 F2 F1 F2 G1 G2 G1 G2", "A1 A2 A1 A2 E1 E2 E1 E2");
        string sbArp = string.Join(" | ", "A4 C5 E5 C5 A4 C5 E5 C5", "F4 A4 C5 A4 F4 A4 C5 A4", "D4 F4 A4 F4 D4 F4 A4 F4", "E4 G#4 B4 G#4 E4 G#4 B4 G#4",
            "A4 C5 E5 C5 A4 C5 E5 C5", "C5 E5 G5 E5 C5 E5 G5 E5", "F4 A4 C5 A4 G4 B4 D5 B4", "A4 C5 E5 C5 E4 G#4 B4 G#4");
        Music("seasonbound", Join(
            Render(140, 64, (Voice.Lead, sbLead), (Voice.Bass, sbBass), (Voice.Drums, Repeat("k h s h k k s h", 8))),
            Render(140, 64, (Voice.Bass, sbBass), (Voice.Arp, sbArp), (Voice.Drums, Repeat("k h s h k k s h", 8)))));

        // --- The last ending: G major, the title theme on the flute, then a new phrase that comes home, 84 BPM
        string fnLead2 =
            "D5:2 G5:2 B5:4 | A5:2 G5:2 E5:4 | C5:2 E5:2 G5:2 C6:2 | B5:6 .:2 |" +
            "A5:2 B5:2 C6:3 B5:1 | A5:2 G5:2 E5:2 D5:2 | C5:2 E5:2 D5:2 F#5:2 | G5:8";
        string fnBass2 = "G2:4 D3:4 | E2:4 B2:4 | C3:4 G2:4 | G2:4 D3:4 | A2:4 E3:4 | E2:4 B2:4 | C3:4 D3:4 | G2:8";
        string fnArp2 = string.Join(" | ", "G3 B3 D4 B3 G3 B3 D4 B3", "E3 G3 B3 G3 E3 G3 B3 G3", "C4 E4 G4 E4 C4 E4 G4 E4", "G3 B3 D4 B3 G3 B3 D4 B3",
            "A3 C4 E4 C4 A3 C4 E4 C4", "E3 G3 B3 G3 E3 G3 B3 G3", "C4 E4 G4 E4 D4 F#4 A4 F#4", "G3 B3 D4 G4 D4 B3 G3 .");
        string fnDrums = Repeat("k . . . . . h .", 8);
        Music("finale", Join(
            Render(84, 64, (Voice.Flute, ttLead), (Voice.Bass, ttBass), (Voice.Arp, ttArp), (Voice.Drums, fnDrums)),
            Render(84, 64, (Voice.Flute, fnLead2), (Voice.Bass, fnBass2), (Voice.Arp, fnArp2), (Voice.Drums, fnDrums))));

        // --- Gale Isles: D major, breezy and soaring, 112 BPM
        string giLead =
            "D5:2 F#5:2 A5:3 B5:1 | A5:2 F#5:2 E5:4 | G5:2 B5:2 D6:3 C#6:1 | B5:2 A5:2 F#5:4 |" +
            "E5:2 G5:2 B5:3 A5:1 | G5:2 F#5:2 E5:2 D5:2 | E5:2 F#5:2 G5:2 A5:2 | D5:6 .:2";
        string giBass = string.Join(" | ",
            "D2 . A2 . D3 . A2 .", "D2 . A2 . C#3 . A2 .", "G1 . D2 . G2 . D2 .", "D2 . A2 . F#2 . A2 .",
            "E2 . B2 . E3 . B2 .", "G1 . D2 . G2 . D2 .", "A1 . E2 . A2 . C#3 .", "D2 . A2 . D3 . . .");
        string giArp = string.Join(" | ", "D5 F#5 A5 F#5 D5 F#5 A5 F#5", "C#5 E5 A5 E5 C#5 E5 A5 E5", "B4 D5 G5 D5 B4 D5 G5 D5", "D5 F#5 A5 F#5 D5 F#5 A5 F#5",
            "E5 G5 B5 G5 E5 G5 B5 G5", "D5 G5 B5 G5 D5 G5 B5 G5", "C#5 E5 A5 E5 C#5 E5 A5 E5", "D5 F#5 A5 D6 A5 F#5 D5 .");
        Music("galeisles", Join(
            Render(112, 64, (Voice.Flute, giLead), (Voice.Bass, giBass), (Voice.Drums, Repeat("k . h . s . h .", 8))),
            Render(112, 64, (Voice.Bass, giBass), (Voice.Arp, giArp), (Voice.Drums, Repeat("k . h . s . h .", 8)))));

        // --- Windmill Spire: B dorian, clockwork and airy, 100 BPM
        string wsLead =
            ".:2 B4:2 C#5:2 D5:2 | E5:4 D5:2 C#5:2 | .:2 F#5:2 E5:2 D5:2 | C#5:6 .:2 |" +
            ".:2 D5:2 E5:2 F#5:2 | G#5:4 F#5:2 E5:2 | F#5:2 E5:2 D5:2 C#5:2 | B4:6 .:2";
        string wsBass = string.Join(" | ", Repeat("B1 . F#2 . B1 . F#2 .", 2), "A1 . E2 . A1 . E2 .", "F#1 . C#2 . F#1 . C#2 .",
            "B1 . F#2 . B1 . F#2 .", "E2 . B2 . E2 . B2 .", "F#1 . C#2 . F#1 . C#2 .", "B1 . F#2 . B1 . . .");
        Music("windspire", Join(
            Render(100, 64, (Voice.Soft, wsLead), (Voice.Bass, wsBass), (Voice.Drums, Repeat("k . h h s . h .", 8))),
            Render(100, 64, (Voice.Bass, wsBass), (Voice.Arp, Repeat("B4 D5 F#5 D5 A4 C#5 E5 C#5", 8)), (Voice.Drums, Repeat("k . h h s . h .", 8)))));

        // --- Stormwing: E minor, driving and gusty, 152 BPM
        string swLead =
            "E5 G5 B5 E6 D6:2 B5:2 | C6:2 B5:2 A5:2 G5:2 | A5 B5 C6 E6 F#6:2 D6:2 | E6:6 .:2 |" +
            "G6:2 F#6:2 E6:2 B5:2 | C6:2 D6:2 E6:4 | F#6:2 E6:2 D#6:2 B5:2 | E6:4 B5:4";
        string swBass = string.Join(" | ",
            "E2 E3 E2 E3 E2 E3 E2 E3", "C2 C3 C2 C3 C2 C3 C2 C3", "A1 A2 A1 A2 B1 B2 B1 B2", "E2 E3 E2 E3 E2 E3 E2 E3",
            "G1 G2 G1 G2 G1 G2 G1 G2", "C2 C3 C2 C3 C2 C3 C2 C3", "B1 B2 B1 B2 B1 B2 B1 B2", "E2 E3 E2 E3 B1 B2 B1 B2");
        Music("stormwing", Join(
            Render(152, 64, (Voice.Lead, swLead), (Voice.Bass, swBass), (Voice.Drums, Repeat("k h s h k k s h", 8))),
            Render(152, 64, (Voice.Bass, swBass), (Voice.Arp, Repeat("E5 G5 B5 G5 E5 G5 B5 G5", 4) + " " + Repeat("G5 B5 D6 B5 F#5 A5 B5 A5", 4)), (Voice.Drums, Repeat("k h s h k k s h", 8)))));

        // --- Mossbrook Vale: F major, gentle and pastoral, 96 BPM
        string mvLead =
            "C5:2 F5:2 A5:3 G5:1 | F5:2 D5:2 C5:4 | Bb4:2 D5:2 F5:3 E5:1 | D5:2 C5:2 A4:4 |" +
            "C5:2 F5:2 A5:2 C6:2 | Bb5:3 A5:1 G5:4 | A5:2 G5:2 F5:2 E5:2 | F5:6 .:2";
        string mvF = "F2 . C3 . F2 . C3 .", mvDm = "D2 . A2 . D3 . A2 .", mvBb = "Bb1 . F2 . Bb2 . F2 .", mvGm = "G1 . D2 . G2 . D2 .", mvC = "C2 . G2 . C3 . G2 .";
        string mvBass = string.Join(" | ", mvF, mvDm, mvBb, mvF, mvF, mvGm, mvC, "F2 . C3 . F2 . . .");
        string mvArp = string.Join(" | ", "F4 A4 C5 A4 F4 A4 C5 A4", "D4 F4 A4 F4 D4 F4 A4 F4", "Bb3 D4 F4 D4 Bb3 D4 F4 D4", "F4 A4 C5 A4 F4 A4 C5 A4",
            "F4 A4 C5 A4 F4 A4 C5 A4", "G4 Bb4 D5 Bb4 G4 Bb4 D5 Bb4", "C4 E4 G4 E4 C4 E4 G4 E4", "F4 A4 C5 F5 C5 A4 F4 .");
        Music("mossbrook", Join(
            Render(96, 64, (Voice.Flute, mvLead), (Voice.Bass, mvBass), (Voice.Arp, mvArp)),
            Render(96, 64, (Voice.Bass, mvBass), (Voice.Arp, mvArp), (Voice.Drums, Repeat("k . . . . . h .", 8)))));

        // --- Bramble Farm: Bb major, homely and skipping, 104 BPM; an oom-pah bass, then a second tune over the music box
        string bfLead =
            "F5:2 D5:1 F5:1 Bb5:3 A5:1 | G5:2 Eb5:2 Bb4:4 | C5:1 D5:1 Eb5:2 F5:2 A5:2 | Bb5:6 .:2 |" +
            "D5:2 G5:2 Bb5:3 A5:1 | G5:2 F5:2 Eb5:2 G5:2 | F5:2 Eb5:1 D5:1 C5:2 A4:2 | Bb4:6 .:2";
        string bfLead2 =
            "Eb5:2 G5:2 Bb5:2 G5:2 | F5:3 D5:1 Bb4:4 | C5:2 Eb5:2 G5:3 F5:1 | F5:4 A4:2 C5:2 |" +
            "Bb4:2 Eb5:2 G5:2 Bb5:2 | A5:1 Bb5:1 F5:2 D5:4 | Eb5:2 D5:2 C5:2 A4:2 | Bb4:6 .:2";
        string bfBb = "Bb1:2 F2:2 Bb1:2 F2:2", bfEb = "Eb2:2 Bb2:2 Eb2:2 Bb2:2", bfF = "F1:2 C2:2 F1:2 C2:2", bfGm = "G1:2 D2:2 G1:2 D2:2", bfCm = "C2:2 G2:2 C2:2 G2:2";
        string bfEnd = "Bb1:2 F2:2 Bb1:4";
        string bfBass = string.Join(" | ", bfBb, bfEb, bfF, bfBb, bfGm, bfEb, bfF, bfEnd);
        string bfBass2 = string.Join(" | ", bfEb, bfBb, bfCm, bfF, bfEb, bfBb, bfF, bfEnd);
        string bfArp2 = string.Join(" | ", "Eb4 G4 Bb4 G4 Eb4 G4 Bb4 G4", "Bb3 D4 F4 D4 Bb3 D4 F4 D4", "C4 Eb4 G4 Eb4 C4 Eb4 G4 Eb4", "C4 F4 A4 F4 C4 F4 A4 F4",
            "Eb4 G4 Bb4 G4 Eb4 G4 Bb4 G4", "Bb3 D4 F4 D4 Bb3 D4 F4 D4", "C4 F4 A4 F4 C4 F4 A4 F4", "Bb3 D4 F4 Bb4 F4 D4 Bb3 .");
        Music("farm", Join(
            Render(104, 64, (Voice.Flute, bfLead), (Voice.Bass, bfBass), (Voice.Drums, Repeat("k . h . s . h .", 8))),
            Render(104, 64, (Voice.Flute, bfLead2), (Voice.Bass, bfBass2), (Voice.Arp, bfArp2), (Voice.Drums, Repeat("k . h . s . h h", 8)))));

        // --- Hoarfrost Lodge: A major, a slow fireside waltz (six eighths to the bar), 90 BPM
        string hlLead =
            "E5:4 C#5:2 | D5:2 F#5:2 A5:2 | A5:4 G#5:1 F#5:1 | E5:6 |" +
            "C#5:2 F#5:2 A5:2 | B5:3 A5:1 F#5:2 | E5:2 G#5:2 B5:2 | A5:4 .:2";
        string hlLead2 =
            "F#5:2 A5:2 D6:2 | C#6:3 B5:1 A5:2 | B5:2 D5:2 F#5:2 | E5:4 .:2 |" +
            "D5:2 F#5:2 A5:2 | C#5:2 E5:2 A5:2 | G#5:3 F#5:1 E5:1 D5:1 | A4:4 .:2";
        string hlA = "A1:4 E2:2", hlD = "D2:4 A2:2", hlE = "E1:4 B1:2", hlFm = "F#1:4 C#2:2", hlBm = "B1:4 F#2:2";
        string hlBass = string.Join(" | ", hlA, hlD, hlA, hlE, hlFm, hlD, hlE, hlA);
        string hlBass2 = string.Join(" | ", hlD, hlA, hlBm, hlE, hlD, hlA, hlE, hlA);
        string hlArpA = "A3 C#4 E4 A4 E4 C#4", hlArpD = "D4 F#4 A4 D5 A4 F#4", hlArpE = "E3 G#3 B3 E4 B3 G#3", hlArpFm = "F#3 A3 C#4 F#4 C#4 A3", hlArpBm = "B3 D4 F#4 B4 F#4 D4";
        string hlArp = string.Join(" | ", hlArpA, hlArpD, hlArpA, hlArpE, hlArpFm, hlArpD, hlArpE, hlArpA);
        string hlArp2 = string.Join(" | ", hlArpD, hlArpA, hlArpBm, hlArpE, hlArpD, hlArpA, hlArpE, "A3 C#4 E4 A4 . .");
        Music("lodge", Join(
            Render(90, 48, (Voice.Soft, hlLead), (Voice.Bass, hlBass), (Voice.Arp, hlArp)),
            Render(90, 48, (Voice.Flute, hlLead2), (Voice.Bass, hlBass2), (Voice.Arp, hlArp2), (Voice.Drums, Repeat("k . . . h .", 8)))));

        // --- Rootwood Burrow: G dorian, earthy and hushed, 88 BPM
        string rbLead =
            ".:2 G4:2 Bb4:2 C5:2 | D5:4 C5:2 Bb4:2 | .:2 F4:2 A4:2 C5:2 | E5:6 .:2 |" +
            ".:2 D5:2 E5:2 F5:2 | G5:4 F5:2 E5:2 | D5:2 C5:2 Bb4:2 A4:2 | G4:6 .:2";
        string rbGm = "G1 . D2 . G1 . D2 .", rbF = "F1 . C2 . F1 . C2 .", rbC = "C2 . G2 . C2 . G2 .", rbDm = "D2 . A2 . D2 . A2 .";
        string rbBass = string.Join(" | ", rbGm, rbGm, rbF, rbC, rbGm, rbC, rbDm, rbGm);
        string rbArp = string.Join(" | ", "G4 Bb4 D5 Bb4 G4 Bb4 D5 Bb4", "G4 Bb4 D5 Bb4 G4 Bb4 D5 Bb4", "F4 A4 C5 A4 F4 A4 C5 A4", "C4 E4 G4 E4 C4 E4 G4 E4",
            "G4 Bb4 D5 Bb4 G4 Bb4 D5 Bb4", "C4 E4 G4 E4 C4 E4 G4 E4", "D4 F4 A4 F4 D4 F4 A4 F4", "G4 Bb4 D5 Bb4 G4 . . .");
        Music("burrow", Join(
            Render(88, 64, (Voice.Soft, rbLead), (Voice.Bass, rbBass), (Voice.Drums, Repeat("k . . . . . h .", 8))),
            Render(88, 64, (Voice.Bass, rbBass), (Voice.Arp, rbArp), (Voice.Drums, Repeat("k . . . . . h .", 8)))));

        // --- Mirewood Sanctum: D minor, slow and watery, 84 BPM
        string msLead =
            "A4:3 F4:1 D5:4 | C5:2 A4:2 G4:4 | Bb4:3 G4:1 D5:4 | C#5:6 .:2 |" +
            "D5:3 E5:1 F5:4 | E5:2 D5:2 C5:4 | Bb4:2 A4:2 G4:2 E4:2 | D4:6 .:2";
        string msDm = "D2 . A2 . D2 . A2 .", msC = "C2 . G2 . C2 . G2 .", msBb = "Bb1 . F2 . Bb1 . F2 .", msA = "A1 . E2 . A1 . E2 .", msGm = "G1 . D2 . G1 . D2 .";
        string msBass = string.Join(" | ", msDm, msC, msBb, msA, msDm, msC, msGm, "D2 . A2 . D2 . . .");
        string msArp = string.Join(" | ", "D4 F4 A4 F4 D4 F4 A4 F4", "C4 E4 G4 E4 C4 E4 G4 E4", "Bb3 D4 F4 D4 Bb3 D4 F4 D4", "A3 C#4 E4 C#4 A3 C#4 E4 C#4",
            "D4 F4 A4 F4 D4 F4 A4 F4", "C4 E4 G4 E4 C4 E4 G4 E4", "G3 Bb3 D4 Bb3 G3 Bb3 D4 Bb3", "D4 F4 A4 F4 D4 . . .");
        Music("sanctum", Join(
            Render(84, 64, (Voice.Soft, msLead), (Voice.Bass, msBass), (Voice.Arp, msArp)),
            Render(84, 64, (Voice.Bass, msBass), (Voice.Arp, msArp), (Voice.Drums, Repeat("k . . . . . h .", 8)))));

        // --- Dredgemaw: C minor, heavy and rolling, 144 BPM
        string dmLead =
            "C5 Eb5 G5 C6 Bb5:2 G5:2 | Ab5:2 G5:2 F5:2 Eb5:2 | F5 G5 Ab5 C6 D6:2 B5:2 | C6:6 .:2 |" +
            "Eb6:2 D6:2 C6:2 G5:2 | Ab5:2 Bb5:2 C6:4 | D6:2 C6:2 B5:2 G5:2 | C6:4 G5:4";
        string dmBass = string.Join(" | ",
            "C2 C3 C2 C3 C2 C3 C2 C3", "Ab1 Ab2 Ab1 Ab2 Ab1 Ab2 Ab1 Ab2", "F1 F2 F1 F2 G1 G2 G1 G2", "C2 C3 C2 C3 C2 C3 C2 C3",
            "Eb2 Eb3 Eb2 Eb3 Eb2 Eb3 Eb2 Eb3", "Ab1 Ab2 Ab1 Ab2 Ab1 Ab2 Ab1 Ab2", "G1 G2 G1 G2 G1 G2 G1 G2", "C2 C3 C2 C3 G1 G2 G1 G2");
        Music("dredgemaw", Join(
            Render(144, 64, (Voice.Lead, dmLead), (Voice.Bass, dmBass), (Voice.Drums, Repeat("k h s h k k s h", 8))),
            Render(144, 64, (Voice.Bass, dmBass), (Voice.Arp, Repeat("C5 Eb5 G5 Eb5 C5 Eb5 G5 Eb5", 4) + " " + Repeat("Eb5 G5 C6 G5 D5 G5 B5 G5", 4)), (Voice.Drums, Repeat("k h s h k k s h", 8)))));

        // --- Victory fanfare (not looped)
        string fLead = "G5 G5 G5 C6:3 .:1 A5 A5 A5 D6:3 .:1 B5 C6 D6 E6:2 D6 E6 G6:6 .:2";
        string fBass = "C3:4 C3:4 F2:4 F2:4 G2:4 G2:4 C3:6 .:2";
        Music("fanfare", Render(132, 32, (Voice.Lead, fLead), (Voice.Bass, fBass), (Voice.Drums, "k . . . k . . . k . . . k . . . k . k . k . k . k . . . . . . .")), loop: false);
    }
}
