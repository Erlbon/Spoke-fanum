// Roda addition (new file). Licensed under the Apache License 2.0.
// Compressed PNG encoding for clipboard grabs and PNG saves, built on Sdcb.SimdCodecs.Png (MIT, pure C# .NET 10).
// Clipboard grabs default to lossy perceptual palette quantization (pngquant-style, up to 256 colours) so pasting
// into browsers, chat apps and AI tools sends a fraction of GDI+'s uncompressed PNG; saved PNG files use lossless
// reduction so every saved pixel stays exact while still shrinking UI and text grabs.

using Sdcb.SimdCodecs.Png;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;

namespace Fanum.Engine
{
    public static class PngCodec
    {
        private static readonly PngWriteOptions ClipboardOptions = new PngWriteOptions
        {
            Quantize = new PngQuantizeOptions(),
            CompressionLevel = CompressionLevel.SmallestSize
        };

        private static readonly PngWriteOptions LosslessOptions = new PngWriteOptions
        {
            LosslessReduction = true,
            CompressionLevel = CompressionLevel.SmallestSize
        };

        /// <summary>
        /// Encodes <paramref name="image"/> to PNG bytes. With <paramref name="lossy"/> true (the clipboard default),
        /// uses perceptual 256-colour palette quantization and smallest deflate; with false, writes the smallest exact
        /// lossless PNG layout.
        /// </summary>
        public static byte[] Encode(Bitmap image, bool lossy = true)
        {
            if (image == null) throw new ArgumentNullException(nameof(image));
            int w = image.Width, h = image.Height;
            if (w <= 0 || h <= 0) throw new ArgumentException("Image must have positive dimensions.", nameof(image));

            var options = lossy ? ClipboardOptions : LosslessOptions;
            bool hasAlpha = Image.IsAlphaPixelFormat(image.PixelFormat);

            if (hasAlpha)
            {
                byte[] rgba = ExtractRgba(image, w, h);
                return PngWriter.Encode(rgba, w, h, options);
            }

            byte[] rgb = ExtractRgb(image, w, h);
            return PngWriter.EncodeRgb8(rgb, w, h, options);
        }

        /// <summary>
        /// Encodes <paramref name="image"/> to PNG bytes, falling back to GDI+'s PNG encoder if compression fails.
        /// </summary>
        public static byte[] EncodeOrFallback(Bitmap image, bool lossy = true, Action<string> log = null)
        {
            try
            {
                return Encode(image, lossy);
            }
            catch (Exception ex)
            {
                log?.Invoke($"Screen grabber: PNG compression fell back to GDI+: {ex.Message}");
                using var ms = new MemoryStream();
                image.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }

        /// <summary>Writes <paramref name="image"/> as a PNG file, using lossless reduction by default.</summary>
        public static void SavePng(Bitmap image, string path, bool lossy = false, Action<string> log = null)
        {
            byte[] bytes = EncodeOrFallback(image, lossy, log);
            File.WriteAllBytes(path, bytes);
        }

        // GDI+ Format24bppRgb stores B, G, R in memory with 4-byte row padding; PngWriter.EncodeRgb8 wants packed R, G, B.
        private static byte[] ExtractRgb(Bitmap image, int width, int height)
        {
            var rect = new Rectangle(0, 0, width, height);
            BitmapData data = image.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                int rowBytes = width * 3;
                byte[] rgb = new byte[rowBytes * height];
                byte[] rowBuf = new byte[rowBytes];

                for (int y = 0; y < height; y++)
                {
                    IntPtr rowPtr = IntPtr.Add(data.Scan0, y * data.Stride);
                    Marshal.Copy(rowPtr, rowBuf, 0, rowBytes);
                    int dstOffset = y * rowBytes;
                    for (int x = 0; x < rowBytes; x += 3)
                    {
                        rgb[dstOffset + x] = rowBuf[x + 2];
                        rgb[dstOffset + x + 1] = rowBuf[x + 1];
                        rgb[dstOffset + x + 2] = rowBuf[x];
                    }
                }
                return rgb;
            }
            finally
            {
                image.UnlockBits(data);
            }
        }

        // GDI+ Format32bppArgb stores B, G, R, A in memory; PngWriter.Encode wants packed R, G, B, A.
        private static byte[] ExtractRgba(Bitmap image, int width, int height)
        {
            var rect = new Rectangle(0, 0, width, height);
            BitmapData data = image.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int rowBytes = width * 4;
                byte[] rgba = new byte[rowBytes * height];
                byte[] rowBuf = new byte[rowBytes];

                for (int y = 0; y < height; y++)
                {
                    IntPtr rowPtr = IntPtr.Add(data.Scan0, y * data.Stride);
                    Marshal.Copy(rowPtr, rowBuf, 0, rowBytes);
                    int dstOffset = y * rowBytes;
                    for (int x = 0; x < rowBytes; x += 4)
                    {
                        rgba[dstOffset + x] = rowBuf[x + 2];
                        rgba[dstOffset + x + 1] = rowBuf[x + 1];
                        rgba[dstOffset + x + 2] = rowBuf[x];
                        rgba[dstOffset + x + 3] = rowBuf[x + 3];
                    }
                }
                return rgba;
            }
            finally
            {
                image.UnlockBits(data);
            }
        }
    }
}
