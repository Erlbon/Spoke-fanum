// Roda addition (new file). Licensed under the Apache License 2.0.
// WebP encoding for Save As grabs, built on Sdcb.SimdCodecs.Webp (MIT, pure C# .NET 10 SIMD, no native DLLs).

using Sdcb.SimdCodecs.Webp;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using CodecPixelFormat = Sdcb.SimdCodecs.Abstractions.PixelFormat;

namespace Fanum.Engine
{
    public static class WebpCodec
    {
        public const int DefaultQuality = 85;

        /// <summary>
        /// Encodes <paramref name="image"/> to WebP bytes. Lossy VP8 (quality 85) by default; pass
        /// <paramref name="lossless"/> true for VP8L lossless WebP.
        /// </summary>
        public static byte[] Encode(Bitmap image, bool lossless = false, int quality = DefaultQuality)
        {
            if (image == null) throw new ArgumentNullException(nameof(image));
            int w = image.Width, h = image.Height;
            if (w <= 0 || h <= 0) throw new ArgumentException("Image must have positive dimensions.", nameof(image));

            bool hasAlpha = Image.IsAlphaPixelFormat(image.PixelFormat);
            var gdiFormat = hasAlpha ? PixelFormat.Format32bppArgb : PixelFormat.Format24bppRgb;
            var codecFormat = hasAlpha ? CodecPixelFormat.Bgra32 : CodecPixelFormat.Bgr24;
            int rowBytes = w * (hasAlpha ? 4 : 3);

            byte[] pixels = CopyPackedRows(image, w, h, gdiFormat, rowBytes);
            if (lossless)
                return WebpEncoder.EncodeLossless(pixels, w, h, codecFormat, new WebpLosslessEncodeOptions());

            return WebpEncoder.EncodeLossy(pixels, w, h, codecFormat, new WebpLossyEncodeOptions
            {
                Quality = Math.Clamp(quality, 0, 100)
            });
        }

        /// <summary>Writes <paramref name="image"/> as a WebP file.</summary>
        public static void SaveWebp(Bitmap image, string path, bool lossless = false, int quality = DefaultQuality)
        {
            byte[] bytes = Encode(image, lossless, quality);
            File.WriteAllBytes(path, bytes);
        }

        private static byte[] CopyPackedRows(Bitmap image, int width, int height, PixelFormat gdiFormat, int rowBytes)
        {
            var rect = new Rectangle(0, 0, width, height);
            BitmapData data = image.LockBits(rect, ImageLockMode.ReadOnly, gdiFormat);
            try
            {
                byte[] pixels = new byte[rowBytes * height];
                for (int y = 0; y < height; y++)
                {
                    IntPtr rowPtr = IntPtr.Add(data.Scan0, y * data.Stride);
                    Marshal.Copy(rowPtr, pixels, y * rowBytes, rowBytes);
                }
                return pixels;
            }
            finally
            {
                image.UnlockBits(data);
            }
        }
    }
}
