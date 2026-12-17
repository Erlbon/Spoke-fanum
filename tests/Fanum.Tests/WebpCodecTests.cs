// Roda addition (new file). Licensed under the Apache License 2.0.
// Tests for WebP encoding (WebpCodec) in Fanum.Engine.

using Fanum.Engine;
using Sdcb.SimdCodecs.Webp;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using Xunit;

namespace Fanum.Tests
{
    public class WebpCodecTests
    {
        [Fact]
        public void Encode_NullBitmap_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => WebpCodec.Encode(null));
        }

        [Fact]
        public void Encode_Lossy_ProducesValidWebpWithMatchingDimensions()
        {
            // Width 37 exercises non-zero 4-byte row stride padding in Format24bppRgb.
            using var src = new Bitmap(37, 29, PixelFormat.Format24bppRgb);
            for (int y = 0; y < src.Height; y++)
                for (int x = 0; x < src.Width; x++)
                    src.SetPixel(x, y, Color.FromArgb((x * 7) % 256, (y * 9) % 256, ((x + y) * 5) % 256));

            byte[] webp = WebpCodec.Encode(src);
            AssertWebpHeader(webp, 37, 29);
        }

        [Fact]
        public void Encode_Lossless_RoundTripsExactPixels_OnArgb32()
        {
            using var src = new Bitmap(24, 18, PixelFormat.Format32bppArgb);
            for (int y = 0; y < src.Height; y++)
                for (int x = 0; x < src.Width; x++)
                    src.SetPixel(x, y, Color.FromArgb((x * 11) % 256, (y * 13) % 256, 120, 200));

            byte[] webp = WebpCodec.Encode(src, lossless: true);
            AssertWebpHeader(webp, 24, 18);

            byte[] rgba = new byte[24 * 18 * 4];
            WebpDecoder.DecodeTo(webp, rgba, 24 * 4);
            for (int y = 0; y < src.Height; y++)
            {
                for (int x = 0; x < src.Width; x++)
                {
                    Color expected = src.GetPixel(x, y);
                    int i = (y * 24 + x) * 4;
                    Assert.Equal(expected.A, rgba[i + 3]);
                    if (expected.A > 0)
                    {
                        Assert.Equal(expected.R, rgba[i]);
                        Assert.Equal(expected.G, rgba[i + 1]);
                        Assert.Equal(expected.B, rgba[i + 2]);
                    }
                }
            }
        }

        [Fact]
        public void Encode_Lossy_KeepsRedRedAndBlueBlue_OnPictureWithoutAlpha()
        {
            // the Bgr24 branch: a swapped red/blue order would pass the header and size tests
            using var src = new Bitmap(64, 32, PixelFormat.Format24bppRgb);
            for (int y = 0; y < src.Height; y++)
                for (int x = 0; x < src.Width; x++)
                    src.SetPixel(x, y, x < 32 ? Color.FromArgb(255, 0, 0) : Color.FromArgb(0, 0, 255));

            byte[] webp = WebpCodec.Encode(src);
            byte[] rgba = new byte[64 * 32 * 4];
            WebpDecoder.DecodeTo(webp, rgba, 64 * 4);

            AssertNear(rgba, 64, 8, 16, 255, 0, 0);
            AssertNear(rgba, 64, 56, 16, 0, 0, 255);
        }

        private static void AssertNear(byte[] rgba, int width, int x, int y, int r, int g, int b)
        {
            int i = (y * width + x) * 4;
            const int tolerance = 40;
            Assert.InRange(rgba[i], r - tolerance, r + tolerance);
            Assert.InRange(rgba[i + 1], g - tolerance, g + tolerance);
            Assert.InRange(rgba[i + 2], b - tolerance, b + tolerance);
        }

        [Fact]
        public void Encode_Lossy_IsMuchSmallerThanGdiPng_OnRichScreenshot()
        {
            using var src = new Bitmap(480, 320, PixelFormat.Format24bppRgb);
            var rng = new Random(99);
            for (int y = 0; y < src.Height; y++)
                for (int x = 0; x < src.Width; x++)
                    src.SetPixel(x, y, Color.FromArgb(
                        Math.Clamp(x * 255 / src.Width + rng.Next(-6, 7), 0, 255),
                        Math.Clamp(y * 255 / src.Height + rng.Next(-6, 7), 0, 255),
                        Math.Clamp((x + y) * 128 / (src.Width + src.Height) + rng.Next(-6, 7), 0, 255)));

            using var gdiMs = new MemoryStream();
            src.Save(gdiMs, ImageFormat.Png);
            byte[] webp = WebpCodec.Encode(src);

            AssertWebpHeader(webp, 480, 320);
            Assert.True(webp.Length < gdiMs.Length * 0.25,
                $"Expected WebP ({webp.Length} B) to be < 25% of GDI+ PNG ({gdiMs.Length} B).");
        }

        [Fact]
        public void SaveWebp_WritesValidFile()
        {
            string path = Path.Combine(Path.GetTempPath(), $"fanum-test-{Guid.NewGuid():N}.webp");
            try
            {
                using var src = new Bitmap(32, 20, PixelFormat.Format24bppRgb);
                src.SetPixel(4, 5, Color.FromArgb(40, 80, 120));
                WebpCodec.SaveWebp(src, path);

                Assert.True(File.Exists(path));
                AssertWebpHeader(File.ReadAllBytes(path), 32, 20);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static void AssertWebpHeader(byte[] bytes, int expectedWidth, int expectedHeight)
        {
            Assert.True(bytes.Length >= 12);
            Assert.Equal("RIFF", Encoding.ASCII.GetString(bytes, 0, 4));
            Assert.Equal("WEBP", Encoding.ASCII.GetString(bytes, 8, 4));
            Assert.True(WebpDecoder.TryReadInfo(bytes, out WebpInfo info));
            Assert.Equal(expectedWidth, info.Width);
            Assert.Equal(expectedHeight, info.Height);
        }
    }
}
