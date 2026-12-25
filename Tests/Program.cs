using System;
using System.Drawing;
using System.Drawing.Imaging;
using ToolbarCooldown;

internal static class Program
{
    private static int _failed;

    private static int Main(string[] args)
    {
        Check("step at 0", CircleTexture.GetStep(0f) == 0);
        Check("step below 0", CircleTexture.GetStep(-1f) == 0);
        Check("step of NaN", CircleTexture.GetStep(float.NaN) == 0);
        Check("step at 0.5", CircleTexture.GetStep(0.5f) == CircleTexture.Steps / 2);
        Check("step at 1", CircleTexture.GetStep(1f) == CircleTexture.Steps - 1);

        byte[] data = CircleTexture.Create();
        Check("size", data.Length == CircleTexture.Width * CircleTexture.Height * 4);

        // Points of the ring at 1:30, 4:30, 7:30 and 10:30 o'clock.
        const int c = CircleTexture.CellSize / 2, d = 28;
        int[][] points = { new[] { c + d, c - d }, new[] { c + d, c + d }, new[] { c - d, c + d }, new[] { c - d, c - d } };
        for (int quarter = 0; quarter < 4; quarter++)
        {
            for (int point = 0; point < 4; point++)
            {
                int blue = Pixel(data, quarter * CircleTexture.Steps / 4, points[point][0], points[point][1])[2];
                Check($"clockwise, {quarter}/4 full, point {point}", point < quarter ? blue > 200 : blue == 0);
            }
        }

        // The neighbouring steps must not shine through at the border.
        bool clean = true;
        for (int step = 0; step < CircleTexture.Steps; step++)
        {
            for (int i = 0; i < CircleTexture.CellSize; i++)
            {
                clean &= Pixel(data, step, i, 0)[3] == 0 && Pixel(data, step, i, CircleTexture.CellSize - 1)[3] == 0 &&
                         Pixel(data, step, 0, i)[3] == 0 && Pixel(data, step, CircleTexture.CellSize - 1, i)[3] == 0;
            }
        }
        Check("empty border", clean);

        if (args.Length > 0)
            SavePreview(data, args[0]);

        Console.WriteLine(_failed == 0 ? "All tests passed" : _failed + " tests failed");
        return _failed == 0 ? 0 : 1;
    }

    private static byte[] Pixel(byte[] data, int step, int x, int y)
    {
        int offset = ((step / CircleTexture.Columns * CircleTexture.CellSize + y) * CircleTexture.Width +
                      step % CircleTexture.Columns * CircleTexture.CellSize + x) * 4;
        return new[] { data[offset], data[offset + 1], data[offset + 2], data[offset + 3] };
    }

    /// <summary>Some steps on a grey slot, blended like the game does it.</summary>
    private static void SavePreview(byte[] data, string path)
    {
        const int size = CircleTexture.CellSize, shown = 9;
        using (var bitmap = new Bitmap(size * shown, size))
        {
            for (int i = 0; i < shown; i++)
            {
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        byte[] p = Pixel(data, Math.Min(CircleTexture.Steps - 1, i * CircleTexture.Steps / 8), x, y);
                        bool icon = Math.Abs(x - 48) < 10 && Math.Abs(y - 48) < 26;
                        double back = Linear(icon ? 200 : 75);
                        bitmap.SetPixel(i * size + x, y, Color.FromArgb(Blend(p[0], p[3], back), Blend(p[1], p[3], back), Blend(p[2], p[3], back)));
                    }
                }
            }
            bitmap.Save(path, ImageFormat.Png);
        }
    }

    private static double Linear(int value) => Math.Pow(value / 255.0, 2.2);

    private static int Blend(byte color, byte alpha, double back) =>
        Math.Min(255, (int)Math.Round(255 * Math.Pow(Linear(color) + back * (1 - alpha / 255.0), 1 / 2.2)));

    private static void Check(string name, bool ok)
    {
        if (ok)
            return;
        _failed++;
        Console.WriteLine("FAILED: " + name);
    }
}
