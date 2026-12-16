using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace LumaPane
{
    internal sealed class PortraitArt : IDisposable
    {
        private const int Size = 512;
        private const int Steps = 512;
        private const double ColorStart = .7;
        private readonly Image portrait, sketch;
        private readonly Bitmap mixed;
        private readonly int[] inkPixels, colorPixels, frame = new int[Size * Size];
        private readonly ushort[] distance = new ushort[Size * Size];
        private readonly int[] weights = new int[Steps + 1];
        private double previous = -1;

        public PortraitArt(Image portrait, Image sketch)
        {
            this.portrait = portrait;
            this.sketch = sketch;
            inkPixels = ReadPixels(sketch);
            colorPixels = ReadPixels(portrait);
            for (int y = 0, i = 0; y < Size; y++)
            for (int x = 0; x < Size; x++, i++)
            {
                double dx = x / (double)Size - .57, dy = (y / (double)Size - .41) * .88;
                double r = Math.Sqrt(dx * dx + dy * dy) / .83;
                r += .021 * Math.Sin(x * .026 + y * .016) + .013 * Math.Sin(y * .046);
                distance[i] = (ushort)Math.Max(0, Math.Min(Steps, (int)(r * Steps)));
            }
            mixed = new Bitmap(Size, Size, PixelFormat.Format32bppPArgb);
        }

        public static double ColorProgress(double seconds)
        {
            return Scene.Ease((seconds - ColorStart) / (Scene.ColorComplete - ColorStart));
        }

        public Image Frame(double time)
        {
            double progress = ColorProgress(time);
            if (progress <= 0) return sketch;
            if (progress >= 1) return portrait;
            if (progress == previous) return mixed;

            // Build one soft edge for the entire frame; the distance field stays registered to the portrait.
            double front = progress * 1.40;
            for (int i = 0; i <= Steps; i++)
                weights[i] = (int)Math.Round(Scene.Ease((front - i / (double)Steps) / .40) * 256);
            for (int i = 0; i < frame.Length; i++)
            {
                int alpha = weights[distance[i]], ink = inkPixels[i], color = colorPixels[i];
                if (alpha == 0) { frame[i] = ink; continue; }
                if (alpha == 256) { frame[i] = color; continue; }
                int inverse = 256 - alpha;
                int r = (((ink >> 16) & 255) * inverse + ((color >> 16) & 255) * alpha) >> 8;
                int g = (((ink >> 8) & 255) * inverse + ((color >> 8) & 255) * alpha) >> 8;
                int b = ((ink & 255) * inverse + (color & 255) * alpha) >> 8;
                frame[i] = unchecked((int)0xff000000) | (r << 16) | (g << 8) | b;
            }
            BitmapData bits = mixed.LockBits(new Rectangle(0, 0, Size, Size), ImageLockMode.WriteOnly, mixed.PixelFormat);
            try { Marshal.Copy(frame, 0, bits.Scan0, frame.Length); }
            finally { mixed.UnlockBits(bits); }
            previous = progress;
            return mixed;
        }

        private static int[] ReadPixels(Image source)
        {
            var pixels = new int[Size * Size];
            using (var raster = new Bitmap(Size, Size, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(raster))
                using (var bounds = new ImageAttributes())
                {
                    bounds.SetWrapMode(WrapMode.TileFlipXY);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.Clear(Color.Black);
                    g.DrawImage(source, new Rectangle(0, 0, Size, Size), 0, 0, source.Width, source.Height, GraphicsUnit.Pixel, bounds);
                }
                BitmapData bits = raster.LockBits(new Rectangle(0, 0, Size, Size), ImageLockMode.ReadOnly, raster.PixelFormat);
                try { Marshal.Copy(bits.Scan0, pixels, 0, pixels.Length); }
                finally { raster.UnlockBits(bits); }
            }
            return pixels;
        }

        public void Dispose() { mixed.Dispose(); }
    }
}
