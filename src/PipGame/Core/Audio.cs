using Microsoft.Xna.Framework.Audio;

namespace PipGame.Core;

/// <summary>
/// All sound is synthesised at start-up: sound effects from oscillators and noise, and the music
/// from a tiny step sequencer with square, triangle and noise voices.
/// </summary>
public sealed class Audio
{
    public const int Rate = 22050;
    private readonly Dictionary<string, SoundEffect> _sfx = new();
    private readonly Dictionary<string, SoundEffect> _music = new();
    private SoundEffectInstance _musicInst;
    private string _musicName;
    public bool Enabled = true;
    public float MusicVolume = 0.55f;
    public float SfxVolume = 0.8f;
    private readonly Random _rng = new(7);
    private readonly Dictionary<string, double> _lastPlayed = new();
    private double _clock;

    public Audio(bool enabled)
    {
        Enabled = enabled;
        if (!Enabled) return;
        try
        {
            BuildSfx();
            BuildMusic();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Audio disabled: " + ex.Message);
            Enabled = false;
        }
    }

    public void Tick(double dt) => _clock += dt;

    public void Play(string name, float vol = 1f, float pitch = 0f)
    {
        if (!Enabled || !_sfx.TryGetValue(name, out var s)) return;
        // avoid machine-gunning the same sound in one frame
        if (_lastPlayed.TryGetValue(name, out var last) && _clock - last < 0.04) return;
        _lastPlayed[name] = _clock;
        try
        {
            s.Play(MathF.Min(1, vol * SfxVolume), pitch, 0);
        }
        catch
        {
            // too many voices; ignore
        }
    }

    public void PlayMusic(string name)
    {
        if (!Enabled || _musicName == name) return;
        StopMusic();
        if (!_music.TryGetValue(name, out var m)) return;
        try
        {
            _musicInst = m.CreateInstance();
            _musicInst.IsLooped = name != "fanfare";
            _musicInst.Volume = MusicVolume;
            _musicInst.Play();
            _musicName = name;
        }
        catch
        {
            _musicInst = null;
        }
    }

    public void StopMusic()
    {
        _musicInst?.Stop();
        _musicInst?.Dispose();
        _musicInst = null;
        _musicName = null;
    }

    public void SetMusicVolume(float v)
    {
        MusicVolume = v;
        if (_musicInst != null) _musicInst.Volume = v;
    }

    public string CurrentMusic => _musicName;

    // ------------------------------------------------------------ helpers
    private static SoundEffect ToSound(float[] data)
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
        return new SoundEffect(bytes, Rate, AudioChannels.Mono);
    }

    private static float Square(double phase, double duty = 0.5) => (phase % 1.0) < duty ? 1f : -1f;
    private static float Tri(double phase)
    {
        double p = phase % 1.0;
        return (float)(p < 0.5 ? p * 4 - 1 : 3 - p * 4);
    }
    private static float Saw(double phase) => (float)((phase % 1.0) * 2 - 1);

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
            phase += f / Rate;
            float s = wave switch
            {
                0 => Square(phase, duty),
                1 => Tri(phase),
                2 => Saw(phase),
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
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)n;
            lp += (float)lowpass * (Noise() - lp);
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

    private void Add(string name, float[] data) => _sfx[name] = ToSound(data);

    // ------------------------------------------------------------ sound effects
    private void BuildSfx()
    {
        Add("swing", Mix(NoiseBurst(0.16, 0.5, 0.35, 1.5), Tone(900, 300, 0.14, 3, vol: 0.15)));
        Add("roll", NoiseBurst(0.22, 0.35, 0.15, 1));
        Add("hit", Mix(Tone(320, 120, 0.12, 0, 0.5, vol: 0.35), NoiseBurst(0.08, 0.4, 0.6)));
        Add("hurt", Concat(Tone(600, 300, 0.08, 0, 0.25, vol: 0.4), Tone(400, 150, 0.15, 0, 0.25, vol: 0.4)));
        Add("die", Concat(Tone(500, 400, 0.15, 1, vol: 0.5), Tone(400, 300, 0.15, 1, vol: 0.5), Tone(300, 120, 0.5, 1, vol: 0.5)));
        Add("block", Mix(Tone(1400, 1300, 0.12, 0, 0.5, vol: 0.25), Tone(2100, 2000, 0.1, 3, vol: 0.2)));
        Add("clink", Mix(Tone(1800, 1700, 0.09, 3, vol: 0.3), Tone(2700, 2600, 0.07, 3, vol: 0.2)));
        Add("enemydie", Mix(NoiseBurst(0.3, 0.5, 0.3, 2), Tone(500, 900, 0.18, 0, 0.5, vol: 0.2)));
        Add("gem", Notes(new[] { "E6", "B6" }, 0.06, 0, 0.25, 0.5, 2));
        Add("heart", Notes(new[] { "C6", "E6", "G6" }, 0.05, 1, 0.45, 0.5, 2));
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
    private enum Voice { Lead, Soft, Bass, Arp, Drums }

    /// <summary>
    /// Renders a pattern. Each token is NOTE[:steps] (e.g. "E5:2"), "." for a rest, ".:4" for a long rest.
    /// Drum tokens: k (kick), s (snare), h (hat).
    /// </summary>
    private float[] Render(double bpm, int totalSteps, params (Voice v, string pattern)[] tracks)
    {
        double step = 60.0 / bpm / 2.0; // eighth notes
        int n = (int)(totalSteps * step * Rate);
        var mix = new float[n];
        foreach (var (v, pat) in tracks)
        {
            int pos = 0;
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
                double f = NoteFreq(tok);
                RenderNote(mix, start, dur, f, v);
            }
        }
        return mix;
    }

    private void RenderNote(float[] mix, int start, int dur, double f, Voice v)
    {
        int len = (int)(dur * (v == Voice.Arp ? 0.6 : 0.92));
        int rel = (int)(0.03 * Rate);
        double phase = 0;
        for (int i = 0; i < len + rel && start + i < mix.Length; i++)
        {
            double t = i / (double)Rate;
            double env;
            if (i < 0.01 * Rate) env = i / (0.01 * Rate);
            else if (i < len) env = v switch
            {
                Voice.Lead => 0.75 + 0.25 * Math.Exp(-t * 6),
                Voice.Soft => 0.6 + 0.4 * Math.Exp(-t * 3),
                Voice.Bass => 0.8 + 0.2 * Math.Exp(-t * 8),
                _ => Math.Exp(-t * 10),
            };
            else env = (v == Voice.Arp ? Math.Exp(-t * 10) : 0.75) * (1 - (i - len) / (double)rel);
            double vib = v == Voice.Lead && t > 0.2 ? 1 + Math.Sin(t * 34) * 0.004 : 1;
            phase += f * vib / Rate;
            float s = v switch
            {
                Voice.Lead => Square(phase, 0.5) * 0.11f + Square(phase * 1.003, 0.25) * 0.05f,
                Voice.Soft => Tri(phase) * 0.22f + Square(phase, 0.125) * 0.03f,
                Voice.Bass => Tri(phase) * 0.34f,
                Voice.Arp => Square(phase, 0.25) * 0.06f,
                _ => 0,
            };
            mix[start + i] += (float)(s * env);
        }
    }

    private void RenderDrum(float[] mix, int start, string tok)
    {
        switch (tok)
        {
            case "k":
            {
                int n = (int)(0.15 * Rate);
                double phase = 0;
                for (int i = 0; i < n && start + i < mix.Length; i++)
                {
                    double t = i / (double)n;
                    phase += (110 - 70 * t) / Rate;
                    mix[start + i] += (float)(Math.Sin(phase * Math.PI * 2) * (1 - t) * (1 - t) * 0.4);
                }
                break;
            }
            case "s":
            {
                int n = (int)(0.12 * Rate);
                float lp = 0;
                for (int i = 0; i < n && start + i < mix.Length; i++)
                {
                    double t = i / (double)n;
                    lp += 0.6f * (Noise() - lp);
                    mix[start + i] += (float)(lp * (1 - t) * (1 - t) * 0.22);
                }
                break;
            }
            case "h":
            {
                int n = (int)(0.04 * Rate);
                float prev = 0;
                for (int i = 0; i < n && start + i < mix.Length; i++)
                {
                    double t = i / (double)n;
                    float x = Noise();
                    float hp = x - prev; // crude high-pass
                    prev = x;
                    mix[start + i] += (float)(hp * (1 - t) * 0.05);
                }
                break;
            }
        }
    }

    private static string Repeat(string s, int n) => string.Join(" ", Enumerable.Repeat(s, n));

    private void BuildMusic()
    {
        // --- Meadow theme (overworld): bright, C major, 126 BPM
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
        string owDrums = Repeat("k h s h k k s h", 16);
        _music["overworld"] = ToSound(Render(126, 128, (Voice.Lead, owLead), (Voice.Bass, owBass), (Voice.Arp, owArp), (Voice.Drums, owDrums)));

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
        _music["dungeon"] = ToSound(Concat(dn, dn2));

        // --- Guardian battle: D minor, fast and driving
        string bsLead =
            "D5 D5 F5:2 A5:2 D6:2 | C6:2 A5:2 F5:2 E5:2 | F5:2 D5:2 Bb4:2 D5:2 | E5:2 G5:2 C6:2 Bb5:2 |" +
            "A5 A5 D6:2 C6:2 A5:2 | Bb5:2 A5:2 G5:2 F5:2 | G5:2 F5:2 D5:2 Bb4:2 | A4:2 C#5:2 E5:2 A5:2";
        string bsBass = string.Join(" | ",
            "D2 D3 D2 D3 D2 D3 D2 D3", "D2 D3 D2 D3 D2 D3 D2 D3", "Bb1 Bb2 Bb1 Bb2 Bb1 Bb2 Bb1 Bb2", "C2 C3 C2 C3 C2 C3 C2 C3",
            "D2 D3 D2 D3 D2 D3 D2 D3", "D2 D3 D2 D3 D2 D3 D2 D3", "Bb1 Bb2 Bb1 Bb2 Bb1 Bb2 Bb1 Bb2", "A1 A2 A1 A2 A1 A2 A1 A2");
        string bsDrums = Repeat("k h s h k k s h", 8);
        _music["boss"] = ToSound(Render(150, 64, (Voice.Lead, bsLead), (Voice.Bass, bsBass), (Voice.Drums, bsDrums)));

        // --- Title / village: G major, gentle
        string ttLead =
            "B4:2 D5:2 G5:4 | F#5:2 E5:2 B4:4 | C5:2 E5:2 A5:3 G5:1 | F#5:6 .:2 |" +
            "B4:2 D5:2 G5:3 A5:1 | B5:2 A5:2 G5:2 E5:2 | E5:2 G5:2 F#5:2 A5:2 | G5:6 .:2";
        string ttBass = "G2:4 D3:4 | E2:4 B2:4 | C3:4 G2:4 | D3:4 A2:4 | G2:4 D3:4 | E2:4 B2:4 | C3:4 D3:4 | G2:8";
        string ttArp = string.Join(" | ", "G3 B3 D4 B3 G3 B3 D4 B3", "E3 G3 B3 G3 E3 G3 B3 G3", "C4 E4 G4 E4 C4 E4 G4 E4", "D4 F#4 A4 F#4 D4 F#4 A4 F#4",
            "G3 B3 D4 B3 G3 B3 D4 B3", "E3 G3 B3 G3 E3 G3 B3 G3", "C4 E4 G4 E4 D4 F#4 A4 F#4", "G3 B3 D4 G4 D4 B3 G3 .");
        _music["title"] = ToSound(Render(100, 64, (Voice.Soft, ttLead), (Voice.Bass, ttBass), (Voice.Arp, ttArp)));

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
        _music["frostpeak"] = ToSound(Concat(fp1, fp2));

        // --- Glacier Temple: D minor, cold and sparse, 84 BPM
        string itLead =
            ".:2 A5:2 D6:2 E6:2 | F6:4 E6:2 D6:2 | .:2 C6:2 F6:2 A6:2 | G6:6 E6:2 |" +
            ".:2 A5:2 D6:2 E6:2 | F6:2 G6:2 A6:4 | Bb6:2 A6:2 G6:2 F6:2 | E6:4 C#6:4";
        string d1 = "D2 . A2 . D3 . A2 .", bb1 = "Bb1 . F2 . Bb2 . F2 .", c1 = "C2 . G2 . C3 . G2 .", a1 = "A1 . E2 . A2 . C#3 .", g1 = "G1 . D2 . G2 . D2 .";
        string itBass = string.Join(" | ", d1, d1, bb1, c1, d1, d1, g1, a1);
        _music["icetemple"] = ToSound(Concat(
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
        _music["cinder"] = ToSound(Render(104, 64, (Voice.Lead, cpLead), (Voice.Bass, cpBass), (Voice.Drums, Repeat("k . h k s . h .", 8))));

        // --- Ember Keep: E phrygian, tense, 96 BPM
        string ekLead =
            ".:2 E5:2 F5:2 E5:2 | B4:4 C5:2 B4:2 | .:2 E5:2 G5:2 F5:2 | E5:6 .:2 |" +
            ".:2 A5:2 G5:2 F5:2 | E5:2 F5:2 G5:4 | A5:2 G5:2 F5:2 E5:2 | F5:4 E5:4";
        string ekBass = string.Join(" | ", Repeat("E2 . E2 F2 E2 . B1 .", 4), Repeat("A1 . A1 Bb1 A1 . E2 .", 2), "D2 . D2 E2 F2 . E2 .", "E2 . E2 F2 E2 . E2 .");
        _music["emberkeep"] = ToSound(Concat(
            Render(96, 64, (Voice.Soft, ekLead), (Voice.Bass, ekBass), (Voice.Drums, Repeat("k . . h s . h .", 8))),
            Render(96, 64, (Voice.Bass, ekBass), (Voice.Arp, Repeat("E4 G4 B4 G4 F4 A4 C5 A4", 8)), (Voice.Drums, Repeat("k . . h s . h .", 8)))));

        // --- Corvin: C minor, frantic, 160 BPM
        string fbLead =
            "C5 Eb5 G5 C6 B5:2 G5:2 | Ab5:2 G5:2 F5:2 Eb5:2 | F5 G5 Ab5 C6 D6:2 B5:2 | C6:6 .:2 |" +
            "Eb6:2 D6:2 C6:2 G5:2 | Ab5:2 Bb5:2 C6:4 | D6:2 C6:2 B5:2 G5:2 | C6:4 G5:4";
        string fbBass = string.Join(" | ",
            "C2 C3 C2 C3 C2 C3 C2 C3", "Ab1 Ab2 Ab1 Ab2 Ab1 Ab2 Ab1 Ab2", "F1 F2 F1 F2 G1 G2 G1 G2", "C2 C3 C2 C3 C2 C3 C2 C3",
            "Eb2 Eb3 Eb2 Eb3 Eb2 Eb3 Eb2 Eb3", "Ab1 Ab2 Ab1 Ab2 Ab1 Ab2 Ab1 Ab2", "G1 G2 G1 G2 G1 G2 G1 G2", "C2 C3 C2 C3 G1 G2 G1 G2");
        _music["finalboss"] = ToSound(Render(160, 64, (Voice.Lead, fbLead), (Voice.Bass, fbBass), (Voice.Drums, Repeat("k h s h k k s h", 8))));

        // --- Gale Isles: D major, breezy and soaring, 120 BPM
        string giLead =
            "D5:2 F#5:2 A5:3 B5:1 | A5:2 F#5:2 E5:4 | G5:2 B5:2 D6:3 C#6:1 | B5:2 A5:2 F#5:4 |" +
            "E5:2 G5:2 B5:3 A5:1 | G5:2 F#5:2 E5:2 D5:2 | E5:2 F#5:2 G5:2 A5:2 | D5:6 .:2";
        string giBass = string.Join(" | ",
            "D2 . A2 . D3 . A2 .", "D2 . A2 . C#3 . A2 .", "G1 . D2 . G2 . D2 .", "D2 . A2 . F#2 . A2 .",
            "E2 . B2 . E3 . B2 .", "G1 . D2 . G2 . D2 .", "A1 . E2 . A2 . C#3 .", "D2 . A2 . D3 . . .");
        string giArp = string.Join(" | ", "D5 F#5 A5 F#5 D5 F#5 A5 F#5", "C#5 E5 A5 E5 C#5 E5 A5 E5", "B4 D5 G5 D5 B4 D5 G5 D5", "D5 F#5 A5 F#5 D5 F#5 A5 F#5",
            "E5 G5 B5 G5 E5 G5 B5 G5", "D5 G5 B5 G5 D5 G5 B5 G5", "C#5 E5 A5 E5 C#5 E5 A5 E5", "D5 F#5 A5 D6 A5 F#5 D5 .");
        _music["galeisles"] = ToSound(Concat(
            Render(120, 64, (Voice.Lead, giLead), (Voice.Bass, giBass), (Voice.Drums, Repeat("k . h . s . h h", 8))),
            Render(120, 64, (Voice.Bass, giBass), (Voice.Arp, giArp), (Voice.Drums, Repeat("k . h . s . h .", 8)))));

        // --- Windmill Spire: B dorian, clockwork and airy, 100 BPM
        string wsLead =
            ".:2 B4:2 C#5:2 D5:2 | E5:4 D5:2 C#5:2 | .:2 F#5:2 E5:2 D5:2 | C#5:6 .:2 |" +
            ".:2 D5:2 E5:2 F#5:2 | G#5:4 F#5:2 E5:2 | F#5:2 E5:2 D5:2 C#5:2 | B4:6 .:2";
        string wsBass = string.Join(" | ", Repeat("B1 . F#2 . B1 . F#2 .", 2), "A1 . E2 . A1 . E2 .", "F#1 . C#2 . F#1 . C#2 .",
            "B1 . F#2 . B1 . F#2 .", "E2 . B2 . E2 . B2 .", "F#1 . C#2 . F#1 . C#2 .", "B1 . F#2 . B1 . . .");
        _music["windspire"] = ToSound(Concat(
            Render(100, 64, (Voice.Soft, wsLead), (Voice.Bass, wsBass), (Voice.Drums, Repeat("k . h h s . h .", 8))),
            Render(100, 64, (Voice.Bass, wsBass), (Voice.Arp, Repeat("B4 D5 F#5 D5 A4 C#5 E5 C#5", 8)), (Voice.Drums, Repeat("k . h h s . h .", 8)))));

        // --- Stormwing: E minor, driving and gusty, 152 BPM
        string swLead =
            "E5 G5 B5 E6 D6:2 B5:2 | C6:2 B5:2 A5:2 G5:2 | A5 B5 C6 E6 F#6:2 D6:2 | E6:6 .:2 |" +
            "G6:2 F#6:2 E6:2 B5:2 | C6:2 D6:2 E6:4 | F#6:2 E6:2 D#6:2 B5:2 | E6:4 B5:4";
        string swBass = string.Join(" | ",
            "E2 E3 E2 E3 E2 E3 E2 E3", "C2 C3 C2 C3 C2 C3 C2 C3", "A1 A2 A1 A2 B1 B2 B1 B2", "E2 E3 E2 E3 E2 E3 E2 E3",
            "G1 G2 G1 G2 G1 G2 G1 G2", "C2 C3 C2 C3 C2 C3 C2 C3", "B1 B2 B1 B2 B1 B2 B1 B2", "E2 E3 E2 E3 B1 B2 B1 B2");
        _music["stormwing"] = ToSound(Concat(
            Render(152, 64, (Voice.Lead, swLead), (Voice.Bass, swBass), (Voice.Drums, Repeat("k h s h k k s h", 8))),
            Render(152, 64, (Voice.Bass, swBass), (Voice.Arp, Repeat("E5 G5 B5 G5 E5 G5 B5 G5", 4) + " " + Repeat("G5 B5 D6 B5 F#5 A5 B5 A5", 4)), (Voice.Drums, Repeat("k h s h k k s h", 8)))));

        // --- Victory fanfare (not looped)
        string fLead = "G5 G5 G5 C6:3 .:1 A5 A5 A5 D6:3 .:1 B5 C6 D6 E6:2 D6 E6 G6:6 .:2";
        string fBass = "C3:4 C3:4 F2:4 F2:4 G2:4 G2:4 C3:6 .:2";
        _music["fanfare"] = ToSound(Render(132, 32, (Voice.Lead, fLead), (Voice.Bass, fBass), (Voice.Drums, "k . . . k . . . k . . . k . . . k . k . k . k . k . . . . . . .")));
    }
}
