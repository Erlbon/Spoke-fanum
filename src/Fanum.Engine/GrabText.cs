// Roda addition (new file, 9 Dec 2026). Licensed under the Apache License 2.0.
// Moved to Spoke-Fanum on 11 Dec 2026 from Roda (src/Roda.ScreenGrab/GrabText.cs); the dates and cards below are Roda's.
// The text extractor. Since 28 Dec 2026 (4252A) Fanum reads itself, with PaddleOCR's PP-OCRv6 small model run by
// Sdcb.SimdPaddleOCR: offline, with no language to choose. "Read as" still offers Windows' own readers
// (Windows.Media.Ocr, in the languages installed in Windows), read the way PowerToys Text Extractor does
// (src/modules/PowerOCR/PowerOCR/Helpers/OcrExtensions.cs and ImageMethods.cs, Copyright (c) Microsoft Corporation, MIT
// licence; the notices are in THIRD-PARTY-NOTICES.md). The rules (scaling, joining words) are in GrabLogic and tested.
// Built with -p:RodaPE=true or -p:FanumNoText=true, Fanum.Engine.csproj leaves both ways out and defines FANUM_NO_TEXT;
// then GrabText is the stub at the end: Available is false, the camera menu hides the item and Win+Shift+T is not
// registered.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
#if !FANUM_NO_TEXT
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Sdcb.SimdPaddleOCR;
using Sdcb.SimdPaddleOCR.Models.ChineseV6Small;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
#endif

namespace Fanum.Engine
{
#if !FANUM_NO_TEXT
    // Windows' readers need Windows 10 or later; Languages checks that first, so the rest may call WinRT freely (CA1416).
#pragma warning disable CA1416
    public static class GrabText
    {
        /// <summary>False only in a build without text reading (Windows PE).</summary>
        public static bool Available => true;

        /// <summary>The "language" of Windows' own choice among its readers.</summary>
        public const string WindowsReader = "windows";

        /// <summary>
        /// 9 Dec 2026 ("Read as"): the readers installed in Windows, as (language tag, name), e.g. ("fr-FR", "French
        /// (France)"). Read fresh each time, so a reader installed while Roda runs shows at the next menu.
        /// </summary>
        public static IReadOnlyList<(string Tag, string Name)> Languages
        {
            get
            {
                try
                {
                    if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 10240)) return Array.Empty<(string, string)>();
                    return OcrEngine.AvailableRecognizerLanguages.Select(l => (l.LanguageTag, l.DisplayName)).ToList();
                }
                catch (Exception) { return Array.Empty<(string, string)>(); }
            }
        }

        /// <summary>The language Windows picks by itself (the first in the user's language list that has a reader), or "".</summary>
        public static string WindowsChoice
        {
            get
            {
                try { return OcrEngine.TryCreateFromUserProfileLanguages()?.RecognizerLanguage?.LanguageTag ?? ""; }
                catch (Exception) { return ""; }
            }
        }

        /// <summary>The text in <paramref name="picture"/>, line by line; "" when there is none.
        /// <paramref name="language"/>: "" for Fanum's own reader, <see cref="WindowsReader"/>, or the tag of one of
        /// Windows' readers ("Read as"). Fanum reads itself when Windows no longer has the chosen one.</summary>
        public static async Task<string> Read(Bitmap picture, string language = "")
        {
            string tag = GrabLogic.ReaderFor(language, Languages.Select(l => l.Tag).ToList());
            var engine = language == WindowsReader ? OcrEngine.TryCreateFromUserProfileLanguages()
                         : tag.Length > 0 ? OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language(tag))
                         : null;
            if (engine == null)
                return await Task.Run(() =>
                {
                    try { return ReadItself(picture); }
                    finally { GiveMemoryBack(); }
                });

            double scale = GrabLogic.OcrScale(picture.Size, (int)OcrEngine.MaxImageDimension);
            using var scaled = Scaled(picture, scale);

            using var bmp = new MemoryStream();
            scaled.Save(bmp, ImageFormat.Bmp);
            bmp.Position = 0;
            using var stream = bmp.AsRandomAccessStream();
            var decoder = await BitmapDecoder.CreateAsync(stream);
            using var software = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);

            var result = await engine.RecognizeAsync(software);
            bool withoutSpaces = GrabLogic.WritesWithoutSpaces(engine.RecognizerLanguage?.LanguageTag);
            return GrabLogic.JoinOcrLines(result.Lines.Select(l => l.Words.Select(w => w.Text)), withoutSpaces);
        }

        private static string ReadItself(Bitmap picture)
        {
            using var scaled = Scaled(picture, GrabLogic.OcrScale(picture.Size, int.MaxValue));

            // The processor, not the graphics card: a game or a video keeps its own, and starting the card takes longer
            // than most grabs. The lines are looked for in a picture shrunk to 4000 pixels a side.
            var options = new PaddleOcrOptions
            {
                UseDirectionClassification = false,   // text on a screen is not upside down
                Detector = new PaddleOcrDetectorOptions { Backend = OcrBackend.Cpu, MinSideLength = 736, LimitSideLength = 4000 },
                Recognizer = new PaddleOcrRecognizerOptions { Backend = OcrBackend.Cpu },
            };
            using var reader = PaddleOcrAll.Load(ChineseV6SmallModels.Default, options);
            var texts = GrabLogic.ReadingParts(scaled.Size, System.Windows.Forms.Screen.AllScreens.Length).Select(part => ReadPart(reader, scaled, part));
            return string.Join(Environment.NewLine, texts.Where(t => t.Length > 0));
        }

        private static string ReadPart(PaddleOcrAll reader, Bitmap picture, Rectangle part)
        {
            BitmapData data = picture.LockBits(part, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            int stride = part.Width * 3;
            var pixels = new byte[stride * part.Height];
            for (int y = 0; y < part.Height; y++) Marshal.Copy(data.Scan0 + y * data.Stride, pixels, y * stride, stride);
            picture.UnlockBits(data);
            return GrabLogic.JoinPieces(reader.Run(pixels, part.Width, part.Height, stride).Lines.Select(l => (l.Text, Around(l.Box))));
        }

        // Fanum runs as long as Roda does, and a read takes hundreds of MB. Most of it is let go only once the reader's
        // finalizers have run, so one collection is not enough.
        private static void GiveMemoryBack()
        {
            for (int i = 0; i < 2; i++)
            {
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
                GC.WaitForPendingFinalizers();
            }
        }

        private static RectangleF Around(PaddleOcrDetectionBox b)
        {
            float left = Math.Min(b.X1, b.X4), top = Math.Min(b.Y1, b.Y2);
            return RectangleF.FromLTRB(left, top, Math.Max(b.X2, b.X3), Math.Max(b.Y3, b.Y4));
        }

        private static Bitmap Scaled(Bitmap picture, double scale)
        {
            if (Math.Abs(scale - 1.0) < 0.001) return new Bitmap(picture);
            int w = Math.Max(1, (int)Math.Round(picture.Width * scale));
            int h = Math.Max(1, (int)Math.Round(picture.Height * scale));
            var result = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(result);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(picture, 0, 0, w, h);
            return result;
        }
    }
#pragma warning restore CA1416
#else
    public static class GrabText
    {
        public static bool Available => false;

        public const string WindowsReader = "windows";

        public static IReadOnlyList<(string Tag, string Name)> Languages => Array.Empty<(string, string)>();

        public static string WindowsChoice => "";

        public static Task<string> Read(Bitmap picture, string language = "") =>
            throw new PlatformNotSupportedException("Windows PE has no text reader");
    }
#endif
}
