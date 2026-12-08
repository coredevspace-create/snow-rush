using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using SnowRush.Simulation;

/// <summary>
/// Usage : <c>dotnet run --project Tools/CoursePreview -- carte.png 0 1500 [pixels/m] [graine | alpes | foret | nuit] [descente]</c>.
/// Carte d'une portion de la piste générée, redressée le long de son axe (la descente va vers le bas de l'image) :
/// relief ombré (zone praticable, berges, bord du maillage), axe (rouge), couloir toujours libre (bleu),
/// tremplins (orange) et leur élan/réception dégagés, sapins (vert), rochers (gris), pièces (jaune),
/// mâts d'éclairage (violet) et, avec « descente », la ligne d'arrivée de la carte (rouge).
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length < 3)
        {
            Console.WriteLine("Usage : dotnet run --project Tools/CoursePreview -- carte.png <début m> <fin m> [pixels/m] [graine | alpes | foret | nuit] [descente]");
            return 1;
        }
        var inv = CultureInfo.InvariantCulture;
        string outPath = args[0];
        float z0 = float.Parse(args[1], inv), z1 = float.Parse(args[2], inv);
        float ppm = args.Length > 3 ? float.Parse(args[3], inv) : 2f;
        int seed = 20261208;
        EndlessCourseConfig config = null;
        if (args.Length > 4 && !int.TryParse(args[4], NumberStyles.Integer, inv, out seed))
        {
            MapDef map = null;
            foreach (var m in MapCatalog.All)
                if (m.Available && Plain(m.Name) == Plain(args[4])) map = m;
            if (map == null)
            {
                Console.WriteLine("Carte inconnue : " + args[4] + " (alpes, foret, nuit)");
                return 1;
            }
            seed = map.Seed;
            config = map.Course();
            if (args.Length > 5 && args[5] == "descente" && map.GeneratedDescente) config.FinishZ = 8f + map.DescenteLength;
        }

        var course = new EndlessCourse(seed, config);
        var c = course.Config;
        float half = c.MeshHalfWidth + 10f;
        var img = new Image((int)(2f * half * ppm), (int)((z1 - z0) * ppm));

        for (int py = 0; py < img.H; py++)
        {
            float z = z0 + py / ppm;
            float center = course.CenterX(z);
            float corridor = course.CorridorX(z), corridorHalf = course.CorridorHalfWidth(z);
            for (int px = 0; px < img.W; px++)
            {
                float u = -half + px / ppm;
                float x = center + u;
                var n = course.Normal(x, z);
                float shade = Math.Clamp(0.15f + 0.9f * (-n.X * 0.6f + n.Y * 0.5f - n.Z * 0.2f), 0f, 1f);
                float d = Math.Abs(u);
                float r = 235, g = 240, b = 250;
                if (d > c.RideHalfWidth) { r = 205; g = 215; b = 235; }
                if (d > c.TrackHalfWidth) { r = 180; g = 190; b = 215; }
                if (d > c.MeshHalfWidth) { r = 90; g = 90; b = 100; }
                if (Math.Abs(x - corridor) < corridorHalf) { r *= 0.85f; g *= 0.95f; }
                img.Set(px, py, r * shade, g * shade, b * shade);
            }
        }

        float Px(float x, float z) => (x - course.CenterX(z) + half) * ppm;
        float Py(float z) => (z - z0) * ppm;

        var seg = new EndlessSegment();
        int kickers = 0, obstacles = 0, coins = 0;
        for (int k = EndlessCourse.SegmentIndex(z0, c.SegmentLength); k <= EndlessCourse.SegmentIndex(z1, c.SegmentLength); k++)
        {
            course.Generate(k, seg);
            for (int px = 0; px < img.W; px += 3) img.Disc(px, Py(seg.StartZ), 0.5f, 120, 120, 140);
            if (seg.HasKicker)
            {
                kickers++;
                var kk = seg.Kicker;
                for (float z = kk.ZoneStart; z <= kk.ZoneEnd; z += 0.5f)
                {
                    img.Disc(Px(kk.LaneX(z) - kk.LaneHalfWidth, z), Py(z), 0.6f, 255, 170, 60);
                    img.Disc(Px(kk.LaneX(z) + kk.LaneHalfWidth, z), Py(z), 0.6f, 255, 170, 60);
                }
                for (float z = kk.Z; z <= kk.Z + kk.Length; z += 0.25f)
                    for (float w = -kk.Width * 0.5f; w <= kk.Width * 0.5f; w += 0.25f)
                        img.Disc(Px(kk.LaneX(z) + w, z), Py(z), 0.6f, 240, 120, 20);
            }
            foreach (var o in seg.Obstacles)
            {
                if (!o.OnBank) obstacles++;
                if (o.Kind == EndlessObstacleKind.Tree) img.Disc(Px(o.X, o.Z), Py(o.Z), o.Radius * ppm, 30, o.OnBank ? 110 : 160, 50);
                else img.Disc(Px(o.X, o.Z), Py(o.Z), o.Radius * ppm, 110, 100, 95);
            }
            foreach (var coin in seg.Coins)
            {
                coins++;
                img.Disc(Px(coin.X, coin.Z), Py(coin.Z), MathF.Max(1f, 0.6f * ppm), 255, 200, 0);
            }
            foreach (var l in seg.Lights) img.Disc(Px(l.X, l.Z), Py(l.Z), MathF.Max(1.5f, 0.8f * ppm), 170, 60, 220);
        }
        if (course.HasFinish && c.FinishZ >= z0 && c.FinishZ <= z1)
            for (float u = -c.RideHalfWidth - 4f; u <= c.RideHalfWidth + 4f; u += 0.25f)
                img.Disc(Px(course.CenterX(c.FinishZ) + u, c.FinishZ), Py(c.FinishZ), 1.2f, 230, 20, 30);
        for (float z = z0; z < z1; z += 0.5f)
        {
            img.Disc(Px(course.CenterX(z), z), Py(z), 0.5f, 200, 60, 60);
            img.Disc(Px(course.CorridorX(z), z), Py(z), 0.5f, 40, 90, 230);
        }

        img.SavePng(outPath);
        Console.WriteLine($"{outPath} ({img.W}×{img.H}) : {kickers} tremplins, {obstacles} obstacles sur la piste, {coins} pièces ; " +
                          $"niveau {course.Level(z0)} → {course.Level(z1)}, plafond {course.SpeedCapKmh(z0):0} → {course.SpeedCapKmh(z1):0} km/h, " +
                          $"pente {Deg(-course.BaseSlope(z0)):0.0}° → {Deg(-course.BaseSlope(z1)):0.0}°");
        return 0;
    }

    private static float Deg(float slope) => MathF.Atan(slope) * 180f / MathF.PI;

    /// <summary>Nom sans accents ni majuscules (« FORÊT » → « foret »).</summary>
    private static string Plain(string s)
        => s.ToLowerInvariant().Replace('ê', 'e').Replace('é', 'e').Replace('è', 'e').Replace(' ', '_');

    /// <summary>Image RGB avec écriture PNG minimale (zlib de .NET, CRC32 calculé ici).</summary>
    private sealed class Image
    {
        public readonly int W, H;
        private readonly byte[] _rgb;

        public Image(int w, int h)
        {
            W = Math.Max(1, w);
            H = Math.Max(1, h);
            _rgb = new byte[W * H * 3];
        }

        public void Set(int x, int y, float r, float g, float b)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            int i = (y * W + x) * 3;
            _rgb[i] = (byte)Math.Clamp(r, 0f, 255f);
            _rgb[i + 1] = (byte)Math.Clamp(g, 0f, 255f);
            _rgb[i + 2] = (byte)Math.Clamp(b, 0f, 255f);
        }

        public void Disc(float cx, float cy, float radius, float r, float g, float b)
        {
            float r2 = MathF.Max(radius * radius, 0.3f);
            for (int y = (int)(cy - radius - 1); y <= (int)(cy + radius + 1); y++)
                for (int x = (int)(cx - radius - 1); x <= (int)(cx + radius + 1); x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r2) Set(x, y, r, g, b);
        }

        public void SavePng(string path)
        {
            var raw = new byte[(W * 3 + 1) * H];
            for (int y = 0; y < H; y++) Buffer.BlockCopy(_rgb, y * W * 3, raw, y * (W * 3 + 1) + 1, W * 3);
            byte[] idat;
            using (var ms = new MemoryStream())
            {
                using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true)) z.Write(raw, 0, raw.Length);
                idat = ms.ToArray();
            }
            using var f = File.Create(path);
            f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var ihdr = new byte[13];
            WriteBigEndian(ihdr, 0, W);
            WriteBigEndian(ihdr, 4, H);
            ihdr[8] = 8; // 8 bits par canal
            ihdr[9] = 2; // RGB
            Chunk(f, "IHDR", ihdr);
            Chunk(f, "IDAT", idat);
            Chunk(f, "IEND", Array.Empty<byte>());
        }

        private static void Chunk(Stream s, string type, byte[] data)
        {
            var head = new byte[8];
            WriteBigEndian(head, 0, data.Length);
            for (int i = 0; i < 4; i++) head[4 + i] = (byte)type[i];
            s.Write(head, 0, 8);
            s.Write(data, 0, data.Length);
            uint crc = Crc(head, 4, 4, 0xFFFFFFFFu);
            crc = Crc(data, 0, data.Length, crc) ^ 0xFFFFFFFFu;
            var tail = new byte[4];
            WriteBigEndian(tail, 0, (int)crc);
            s.Write(tail, 0, 4);
        }

        private static uint Crc(byte[] data, int offset, int count, uint crc)
        {
            for (int i = offset; i < offset + count; i++)
            {
                crc ^= data[i];
                for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
            }
            return crc;
        }

        private static void WriteBigEndian(byte[] b, int offset, int v)
        {
            b[offset] = (byte)(v >> 24);
            b[offset + 1] = (byte)(v >> 16);
            b[offset + 2] = (byte)(v >> 8);
            b[offset + 3] = (byte)v;
        }
    }
}
