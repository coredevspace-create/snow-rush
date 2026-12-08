using System;
using System.Diagnostics;
using System.IO;
using SnowRush.Simulation;

/// <summary>
/// Usage : <c>dotnet run --project Tools/SoundPreview -- dossier</c>. Écrit chaque son du jeu
/// (<see cref="SoundSynth"/>) en WAV 16 bits mono, 44,1 kHz. Les boucles (glisse, carre, vent) sont écrites trois fois
/// de suite : on doit les entendre tourner sans raccord.
/// </summary>
static class Program
{
    static int Main(string[] args)
    {
        string dir = args.Length > 0 ? args[0] : "sons";
        Directory.CreateDirectory(dir);
        foreach (var id in SoundSynth.All)
        {
            var watch = Stopwatch.StartNew();
            float[] s = SoundSynth.Generate(id);
            double ms = watch.Elapsed.TotalMilliseconds;
            int repeat = SoundSynth.IsLoop(id) ? 3 : 1;
            string path = Path.Combine(dir, id.ToString().ToLowerInvariant() + ".wav");
            Write(path, s, repeat);
            Console.WriteLine($"{id,-10} {s.Length / (float)SoundSynth.SampleRate,6:0.000} s  calcul {ms,6:0.0} ms  → {path}");
        }
        return 0;
    }

    static void Write(string path, float[] s, int repeat)
    {
        int count = s.Length * repeat;
        using var w = new BinaryWriter(File.Create(path));
        w.Write("RIFF"u8.ToArray());
        w.Write(36 + count * 2);
        w.Write("WAVE"u8.ToArray());
        w.Write("fmt "u8.ToArray());
        w.Write(16);
        w.Write((short)1);
        w.Write((short)1);
        w.Write(SoundSynth.SampleRate);
        w.Write(SoundSynth.SampleRate * 2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write("data"u8.ToArray());
        w.Write(count * 2);
        for (int r = 0; r < repeat; r++)
            foreach (float x in s)
                w.Write((short)Math.Clamp((int)Math.Round(x * 32767f), -32768, 32767));
    }
}
