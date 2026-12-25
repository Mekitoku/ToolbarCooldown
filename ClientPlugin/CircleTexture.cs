using System;

namespace ToolbarCooldown
{
    /// <summary>
    /// Creates the picture sheet with all steps of the circle. Each step shows a bright ring
    /// that fills clockwise from the top and a dark area over the part that is still missing.
    /// </summary>
    public static class CircleTexture
    {
        public const int Columns = 16;
        public const int Rows = 8;
        public const int Steps = Columns * Rows;
        public const int CellSize = 96;
        public const int Width = Columns * CellSize;
        public const int Height = Rows * CellSize;

        // The empty border keeps neighbouring steps apart when the picture is scaled down.
        private const double Radius = CellSize / 2.0 - 4;
        private const double RingWidth = 8;

        private const double ShadeAlpha = 0.62;
        private const double TrackAlpha = 0.80;

        // Light blue like the rest of the HUD.
        private const double Red = 0.55, Green = 0.85, Blue = 1.0;

        /// <summary>Returns the step for a progress between 0 (just fired) and 1 (ready).</summary>
        public static int GetStep(float progress)
        {
            if (!(progress > 0f))
                return 0;
            return Math.Min(Steps - 1, (int)(progress * Steps));
        }

        /// <summary>RGBA, sRGB, with premultiplied alpha as the sprite renderer of the game expects it.</summary>
        public static byte[] Create()
        {
            var data = new byte[Width * Height * 4];
            for (int step = 0; step < Steps; step++)
            {
                int left = step % Columns * CellSize;
                int top = step / Columns * CellSize;
                double progress = (double)step / Steps;
                for (int y = 0; y < CellSize; y++)
                {
                    for (int x = 0; x < CellSize; x++)
                        SetPixel(data, ((top + y) * Width + left + x) * 4, x, y, progress);
                }
            }
            return data;
        }

        private static void SetPixel(byte[] data, int offset, int x, int y, double progress)
        {
            double dx = x + 0.5 - CellSize / 2.0;
            double dy = y + 0.5 - CellSize / 2.0;
            double distance = Math.Sqrt(dx * dx + dy * dy);

            double disc = Clamp(Radius - distance + 0.5);
            if (disc <= 0)
                return;

            // Clockwise from the top, 0 to 1.
            double angle = Math.Atan2(dx, -dy) / (2 * Math.PI);
            if (angle < 0)
                angle += 1;

            // Distance to the moving edge in pixels for a smooth transition.
            double filled = progress <= 0 ? 0 : Clamp((progress - angle) * 2 * Math.PI * distance + 0.5);
            double ring = Clamp(distance - (Radius - RingWidth) + 0.5);

            double bright = ring * filled;
            double dark = (1 - filled) * (ShadeAlpha + (TrackAlpha - ShadeAlpha) * ring);

            data[offset] = ToSrgb(Red * bright * disc);
            data[offset + 1] = ToSrgb(Green * bright * disc);
            data[offset + 2] = ToSrgb(Blue * bright * disc);
            data[offset + 3] = (byte)Math.Round(255 * disc * Math.Min(1, bright + dark));
        }

        private static byte ToSrgb(double linear)
        {
            double value = linear <= 0.0031308 ? linear * 12.92 : 1.055 * Math.Pow(linear, 1 / 2.4) - 0.055;
            return (byte)Math.Round(255 * Clamp(value));
        }

        private static double Clamp(double value)
        {
            return value < 0 ? 0 : value > 1 ? 1 : value;
        }
    }
}
