// Roda addition (new file). Licensed under the Apache License 2.0.
// Tests for compressed PNG encoding (PngCodec) in Fanum.Engine.

using Fanum.Engine;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Xunit;

namespace Fanum.Tests
{
    public class PngCodecTests
    {
        private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        [Fact]
        public void GrabOptions_CompressClipboard_DefaultsToTrue()
        {
            Assert.True(new GrabOptions().CompressClipboard);
        }

        [Fact]
        public void Encode_NullBitmap_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => PngCodec.Encode(null));
        }

        [Fact]
        public void Encode_Lossless_RoundTripsExactPixels_OnOddWidthRgb24()
        {
            // Width 37 forces non-zero 4-byte row padding in Format24bppRgb (37 * 3 = 111 -> stride 112).
            using var src = new Bitmap(37, 29, PixelFormat.Format24bppRgb);
            for (int y = 0; y < src.Height; y++)
                for (int x = 0; x < src.Width; x++)
                    src.SetPixel(x, y, Color.FromArgb((x * 7) % 256, (y * 9) % 256, ((x + y) * 5) % 256));

            byte[] png = PngCodec.Encode(src, lossy: false);
            Assert.Equal(PngSignature, png[..8]);

            using var ms = new MemoryStream(png);
            using var decoded = new Bitmap(ms);
            Assert.Equal(src.Width, decoded.Width);
            Assert.Equal(src.Height, decoded.Height);

            for (int y = 0; y < src.Height; y++)
                for (int x = 0; x < src.Width; x++)
                    Assert.Equal(src.GetPixel(x, y).ToArgb(), decoded.GetPixel(x, y).ToArgb());
        }

        [Fact]
        public void Encode_Lossless_RoundTripsExactPixels_OnArgb32WithAlpha()
        {
            using var src = new Bitmap(24, 18, PixelFormat.Format32bppArgb);
            for (int y = 0; y < src.Height; y++)
                for (int x = 0; x < src.Width; x++)
                    src.SetPixel(x, y, Color.FromArgb((x * 11) % 256, (y * 13) % 256, 120, 200));

            byte[] png = PngCodec.Encode(src, lossy: false);
            using var ms = new MemoryStream(png);
            using var decoded = new Bitmap(ms);

            Assert.Equal(src.Width, decoded.Width);
            Assert.Equal(src.Height, decoded.Height);
            for (int y = 0; y < src.Height; y++)
                for (int x = 0; x < src.Width; x++)
                    Assert.Equal(src.GetPixel(x, y).ToArgb(), decoded.GetPixel(x, y).ToArgb());
        }

        [Fact]
        public void Encode_LossyClipboardDefault_IsMuchSmallerThanGdiPlus_OnRichScreenshot()
        {
            // Synthetic desktop grab: smooth wallpaper gradient + noisy photo block + crisp UI panels.
            using var src = new Bitmap(480, 320, PixelFormat.Format24bppRgb);
            var rng = new Random(42);
            for (int y = 0; y < src.Height; y++)
            {
                for (int x = 0; x < src.Width; x++)
                {
                    if (x >= 20 && x < 220 && y >= 20 && y < 300)
                    {
                        // Flat UI window with a dark titlebar
                        src.SetPixel(x, y, y < 48 ? Color.FromArgb(34, 38, 44) : Color.FromArgb(245, 244, 240));
                    }
                    else
                    {
                        // Photo-like smooth colour gradient with subtle texture (> 10,000 unique colours)
                        int r = Math.Clamp(x * 255 / src.Width + rng.Next(-6, 7), 0, 255);
                        int g = Math.Clamp(y * 255 / src.Height + rng.Next(-6, 7), 0, 255);
                        int b = Math.Clamp((x + y) * 128 / (src.Width + src.Height) + rng.Next(-6, 7), 0, 255);
                        src.SetPixel(x, y, Color.FromArgb(r, g, b));
                    }
                }
            }

            byte[] gdiPng = EncodeWithGdiPlus(src);
            byte[] compressedPng = PngCodec.Encode(src, lossy: true);

            Assert.Equal(PngSignature, compressedPng[..8]);
            // Quantized 8-bit PNG should be well under half of GDI+'s uncompressed truecolour PNG.
            Assert.True(compressedPng.Length < gdiPng.Length * 0.5,
                $"Expected compressed PNG ({compressedPng.Length} B) to be < 50% of GDI+ PNG ({gdiPng.Length} B).");

            using var ms = new MemoryStream(compressedPng);
            using var decoded = new Bitmap(ms);
            Assert.Equal(src.Width, decoded.Width);
            Assert.Equal(src.Height, decoded.Height);
        }

        [Fact]
        public void Encode_Lossless_IsSmallerThanGdiPlus_OnUiScreenshot()
        {
            using var src = new Bitmap(320, 200, PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(src))
            {
                g.Clear(Color.FromArgb(242, 240, 234));
                using var bar = new SolidBrush(Color.FromArgb(32, 36, 42));
                using var accent = new SolidBrush(Color.FromArgb(196, 146, 62));
                g.FillRectangle(bar, 0, 0, 320, 28);
                g.FillRectangle(accent, 16, 48, 120, 32);
                g.FillRectangle(bar, 16, 96, 288, 84);
            }

            byte[] gdiPng = EncodeWithGdiPlus(src);
            byte[] losslessPng = PngCodec.Encode(src, lossy: false);

            Assert.True(losslessPng.Length < gdiPng.Length,
                $"Expected lossless PNG ({losslessPng.Length} B) to beat GDI+ PNG ({gdiPng.Length} B).");
        }

        [Fact]
        public void SavePng_WritesReadableFile()
        {
            string path = Path.Combine(Path.GetTempPath(), $"fanum-test-{Guid.NewGuid():N}.png");
            try
            {
                using var src = new Bitmap(16, 12, PixelFormat.Format24bppRgb);
                src.SetPixel(5, 6, Color.FromArgb(12, 34, 56));
                PngCodec.SavePng(src, path);

                Assert.True(File.Exists(path));
                using var loaded = new Bitmap(path);
                Assert.Equal(16, loaded.Width);
                Assert.Equal(12, loaded.Height);
                Assert.Equal(Color.FromArgb(12, 34, 56).ToArgb(), loaded.GetPixel(5, 6).ToArgb());
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static byte[] EncodeWithGdiPlus(Bitmap image)
        {
            using var ms = new MemoryStream();
            image.Save(ms, ImageFormat.Png);
            return ms.ToArray();
        }
    }
}
