// Roda addition (new file, not part of Cairo Shell v0.4.434). Licensed under the Apache License 2.0.
// Moved to Spoke-Fanum on 11 Dec 2026 from Roda (src/Roda.ScreenGrab/ScreenGrabber.cs); the dates and cards below are Roda's.
// Roda's screen grabber (Erlend's answers of 4 Dec 2026, cards 919A-925B). One grab:
//   1. the delay, if set (925B), with a countdown that never takes focus;
//   2. one frozen picture of all screens (ScreenSnapshot), with the mouse pointer if set;
//   3. the area: crop picker (921A), the window in front, or the whole screen the mouse is on (920A);
//   4. copied to the clipboard, every time the setting says so (922C; Snipping Tool "only sometimes" copies);
//   5. a Save As box (923: "It asks before saving, like a good tool should"), JPG by default, named
//      "YYYY-MM-DD hhmmss - program/window name" (924), opening in the folder used last.
// 7 Dec 2026: copy only is the default (Erlend; 2219A), and then a small picture in the corner offers "Save..." (2218B);
// "All screens" grabs every screen at once (2217A).
// 9 Dec 2026 (Erlend, in chat): while the status panel is pinned open on the grab's screen, the copied grab goes into
// the panel (its last 3, with Save...) instead of the corner picture; PostToPanel is the way there.

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Fanum.Engine
{
    /// <summary>The settings one grab uses, sent by Roda with each grab.</summary>
    public sealed class GrabOptions
    {
        public AfterGrab After { get; set; } = AfterGrab.SaveAndCopy;
        public int DelaySeconds { get; set; }
        public bool IncludePointer { get; set; }
        /// <summary>"jpg", "png" or "webp": the type the Save As box starts with.</summary>
        public string Format { get; set; } = "jpg";
        public string LastFolder { get; set; } = "";
        /// <summary>Where the first Save As opens when no folder has been used yet (RodaPE: the Ianitor stick).</summary>
        public string FirstFolder { get; set; } = "";
        /// <summary>
        /// 1533A (RodaPE): save here at once, with no Save As box (WinPE has none). Empty = ask with the box.
        /// </summary>
        public string SaveFolder { get; set; } = "";
        /// <summary>
        /// Compress the clipboard PNG with perceptual palette quantization (default true); false keeps lossless PNG.
        /// </summary>
        public bool CompressClipboard { get; set; } = true;
    }

    /// <summary>Roda addition (7 Dec 2026, 1979A, 2135A): a grab for "Send to AI": the picture, never copied or saved
    /// here. The receiver owns Image and disposes it.</summary>
    public sealed class GrabbedPicture
    {
        public Bitmap Image { get; set; }
        /// <summary>The grabbed window's title (the window under a crop's centre), for the best guess (1986A).</summary>
        public string Title { get; set; }
        /// <summary>The grabbed window, or zero.</summary>
        public IntPtr Window { get; set; }
        /// <summary>The mouse when the picture was taken, in screen pixels.</summary>
        public Point Mouse { get; set; }
    }

    /// <summary>Roda addition (9 Dec 2026): a copied grab offered to the status panel (ScreenGrabber.PostToPanel).</summary>
    public sealed class PanelPost
    {
        /// <summary>A small picture for the panel's thumbnail, as PNG.</summary>
        public byte[] Thumb { get; set; }
        /// <summary>The grab itself; the grabber frees it once the offer is answered.</summary>
        public Bitmap Image { get; set; }
        /// <summary>The program or window name (924).</summary>
        public string Name { get; set; }
        public DateTime Taken { get; set; }
        /// <summary>The mouse when the picture was taken, in screen pixels: the panel must be on this screen.</summary>
        public Point Mouse { get; set; }
    }

    public sealed class ScreenGrabber
    {
        /// <summary>Thumbnail size the panel shows (device-independent pixels); the picture is made twice that.</summary>
        public static readonly Size PanelThumb = new Size(112, 63);

        /// <summary>
        /// Roda addition (9 Dec 2026): set by the host; answers true when the status panel took the grab (it is pinned
        /// open on the grab's screen). Otherwise the corner picture shows.
        /// </summary>
        public Func<PanelPost, Task<bool>> PostToPanel { get; set; }

        public const int JpegQuality = 90;

        private readonly uint _host;
        private readonly Action<string> _rememberFolder;
        private readonly Action<string> _log;
        private bool _busy;

        /// <param name="host">The process id of the program whose menu starts a grab.</param>
        /// <param name="rememberFolder">Stores the folder a grab was saved in (opened first next time).</param>
        /// <param name="log">Writes a line to the log.</param>
        public ScreenGrabber(uint host, Action<string> rememberFolder, Action<string> log)
        {
            _host = host;
            _rememberFolder = rememberFolder;
            _log = log;
        }

        /// <summary>
        /// Takes one grab. <paramref name="fromMenu"/> is true when the camera item started it: then Roda's own menu is
        /// in front, and "the window in front" means the first window of another program. Must run on the UI thread.
        /// </summary>
        /// <remarks>Roda change (7 Dec 2026, 1979A): with <paramref name="send"/>, the picture goes to it instead of the
        /// clipboard and the Save As box ("Send to AI").</remarks>
        public async void Grab(GrabKind kind, bool fromMenu, GrabOptions o, Action<GrabbedPicture> send = null)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                int delay = GrabLogic.DelayFromSetting(o.DelaySeconds);

                if (fromMenu && delay == 0)
                {
                    // Let the camera item's menu close and the screen repaint before the picture is taken.
                    await Task.Delay(250);
                }
                if (delay > 0) await Countdown(delay);

                // the last grab's corner picture must be off the screen before the screen is copied
                if (CloseCorner()) await Dispatcher.Yield(DispatcherPriority.Render);

                using var snap = ScreenSnapshot.Take(o.IncludePointer, skipOwnWindowsForFront: fromMenu, _host);

                Rectangle? area;
                string name;
                WindowInfo grabbed;
                switch (kind)
                {
                    case GrabKind.Window:
                        area = snap.Front == null ? (Rectangle?)null : GrabLogic.Clip(snap.Front.Bounds, snap.Virtual);
                        name = GrabLogic.NameFor(snap.Front);
                        grabbed = snap.Front;
                        break;
                    case GrabKind.Screen:
                        area = GrabLogic.ScreenAt(snap.Screens, snap.Mouse);
                        name = snap.Front == null ? "" : GrabLogic.NameFor(snap.Front);
                        grabbed = snap.Front;
                        break;
                    case GrabKind.AllScreens:
                        // 2217A: the frozen picture already holds every screen as they lie
                        area = snap.Virtual;
                        name = "All screens";
                        grabbed = null;   // no one window: a send goes to the AI window used last
                        break;
                    default:
                        var picker = new RegionPickerWindow(snap);
                        picker.ShowDialog();
                        area = picker.Picked;
                        name = area == null ? "" : GrabLogic.NameForArea(snap.Windows, area.Value);
                        grabbed = area == null ? null : GrabLogic.WindowAt(snap.Windows,
                            new Point(area.Value.X + area.Value.Width / 2, area.Value.Y + area.Value.Height / 2));
                        break;
                }

                if (area == null || area.Value.IsEmpty)
                {
                    if (kind == GrabKind.Window) Note(Texts.Of(Texts.NoWindow), snap.Mouse);
                    return;
                }

                using var image = snap.Cut(area.Value);
                if (image == null) return;
                Point noteAt = snap.Mouse;
                snap.Dispose();

                if (send != null)
                {
                    // 1979A: "Send to AI" takes the picture itself; nothing is copied or saved here
                    send(new GrabbedPicture { Image = new Bitmap(image), Title = name, Window = grabbed?.Handle ?? IntPtr.Zero, Mouse = noteAt });
                    return;
                }

                bool copied = false;
                if (GrabLogic.Copies(o.After))
                {
                    copied = CopyToClipboard(image, o.CompressClipboard);
                    if (!copied) Note(Texts.Of(Texts.ClipboardBusy), noteAt);
                }

                if (!GrabLogic.Saves(o.After))
                {
                    // 2218B (7 Dec 2026): with copy only (the default since 2219A), a small picture of the grab in the
                    // bottom-right corner for 5 seconds, with "Save..." (the Save As box, as 923), like macOS
                    // 9 Dec 2026: into the status panel instead, while it is pinned open on this screen
                    if (copied && !await PostedToPanel(image, name, noteAt)) ShowCorner(image, name, o, noteAt);
                    return;
                }

                string saved;
                try
                {
                    saved = AskAndSave(image, name, o);
                }
                catch (Exception ex) when (IsSaveError(ex))
                {
                    _log($"Screen grabber: save failed: {ex.Message}");
                    Note(Texts.Of(copied ? Texts.CopiedCouldNotSave : Texts.CouldNotSave), noteAt);
                    return;
                }
                if (saved != null)
                    Note(Texts.Of(copied ? Texts.SavedAndCopied : Texts.Saved, Path.GetFileName(saved)), noteAt);
                else if (copied)
                    Note(Texts.Of(Texts.CopiedNotSaved), noteAt);
            }
            catch (Exception ex)
            {
                _log($"Screen grabber: {ex.GetType().Name}: {ex.Message}");
                Note(Texts.Of(Texts.GrabFailed), null);
            }
            finally
            {
                _busy = false;
            }
        }

        // 925B: the delay counts from the key or click; the countdown sits beside the mouse, never takes focus, and is
        // gone (and the screen repainted) before the picture is taken.
        private static async Task Countdown(int seconds)
        {
            Native.GetCursorPos(out var p);
            var bubble = new Bubble(28);
            try
            {
                for (int s = seconds; s > 0; s--)
                {
                    bubble.Text = s.ToString();
                    if (!bubble.IsVisible) bubble.ShowNear(new Point(p.X, p.Y), 24, 24);
                    await Task.Delay(1000);
                }
            }
            finally
            {
                bubble.Close();
            }
            await Dispatcher.Yield(DispatcherPriority.Render);
            await Task.Delay(150);
        }

        // Clipboard: a bitmap for legacy programs plus a compressed "PNG" stream for browsers, chat and AI tools; the
        // clipboard is often held for a moment by another program, so it is tried ten times over a second.
        private bool CopyToClipboard(Bitmap image, bool compress)
        {
            try
            {
                var data = new System.Windows.Forms.DataObject();
                data.SetData(System.Windows.Forms.DataFormats.Bitmap, true, image);
                byte[] pngBytes = PngCodec.EncodeOrFallback(image, lossy: compress, _log);
                using var png = new MemoryStream(pngBytes, writable: false);
                data.SetData("PNG", false, png);
                System.Windows.Forms.Clipboard.SetDataObject(data, true, 10, 100);
                return true;
            }
            catch (Exception ex)
            {
                _log($"Screen grabber: copy failed: {ex.Message}");
                return false;
            }
        }

        private string AskAndSave(Bitmap image, string name, GrabOptions o)
        {
            string format = GrabLogic.FormatFromSetting(o.Format);
            if (!string.IsNullOrWhiteSpace(o.SaveFolder))
            {
                // 1533A: RodaPE saves straight into its folder (the stick), named by date, time and window (924)
                Directory.CreateDirectory(o.SaveFolder);
                string direct = GrabLogic.FreePath(o.SaveFolder, GrabLogic.FileName(DateTime.Now, name, format), File.Exists);
                SaveInFormat(image, direct, format);
                _rememberFolder(o.SaveFolder);
                return direct;
            }
            string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Title = Texts.Of(Texts.SaveTitle),
                Filter = $"{Texts.Of(Texts.JpegPicture)} (*.jpg)|*.jpg|{Texts.Of(Texts.PngPicture)} (*.png)|*.png|{Texts.Of(Texts.WebpPicture)} (*.webp)|*.webp",
                FilterIndex = format == "png" ? 2 : format == "webp" ? 3 : 1,
                FileName = GrabLogic.FileName(DateTime.Now, name, format),
                InitialDirectory = GrabLogic.StartFolder(o.LastFolder, o.FirstFolder, pictures, Directory.Exists),
                AddExtension = true,
                OverwritePrompt = true
            };
            Native.LetComeForward();
            if (dlg.ShowDialog() != true) return null;

            string path = dlg.FileName;
            string chosen = FormatForSavePath(path, dlg.FilterIndex);
            SaveInFormat(image, path, chosen);

            _rememberFolder(Path.GetDirectoryName(path));
            return path;
        }

        private static string FormatForSavePath(string path, int filterIndex)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".png") return "png";
            if (ext == ".webp") return "webp";
            if (ext == ".jpg" || ext == ".jpeg") return "jpg";
            return filterIndex == 2 ? "png" : filterIndex == 3 ? "webp" : "jpg";
        }

        private void SaveInFormat(Bitmap image, string path, string format)
        {
            if (format == "png") PngCodec.SavePng(image, path, lossy: false, _log);
            else if (format == "webp") WebpCodec.SaveWebp(image, path);
            else SaveJpeg(image, path);
        }

        private static void SaveJpeg(Bitmap image, string path)
        {
            var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
            using var args = new EncoderParameters(1);
            args.Param[0] = new EncoderParameter(Encoder.Quality, (long)JpegQuality);
            image.Save(path, codec, args);
        }

        private CornerPicture _corner;

        // A corner picture whose Save As box is open is left alone: it closes itself when the box does.
        private bool CloseCorner()
        {
            if (_corner == null || _corner.IsSaving) return false;
            _corner.Close();
            return true;
        }

        // 2218B: one corner picture at a time; a new grab replaces the last one. Its own copy of the picture, since the
        // grab's is disposed when Grab ends.
        private void ShowCorner(Bitmap image, string name, GrabOptions o, Point noteAt)
        {
            try
            {
                CloseCorner();
                var copy = new Bitmap(image);
                var corner = new CornerPicture(copy, noteAt);
                corner.SaveClicked += () =>
                {
                    Save(copy, name, o);
                };
                corner.Closed += (s, e) => { if (_corner == corner) _corner = null; copy.Dispose(); };
                _corner = corner;
                corner.ShowInCorner();
            }
            catch (Exception ex)
            {
                _log($"Screen grabber: corner picture failed: {ex.Message}");
                Note(Texts.Of(Texts.CopiedToClipboard), noteAt);
            }
        }

        // 9 Dec 2026: offers the grab to the status panel.
        private async Task<bool> PostedToPanel(Bitmap image, string name, Point noteAt)
        {
            if (PostToPanel == null) return false;
            return await PostToPanel(new PanelPost
            {
                Thumb = CornerPicture.Thumbnail(image, new Size(PanelThumb.Width * 2, PanelThumb.Height * 2)),
                Image = image,
                Name = name,
                Taken = DateTime.Now,
                Mouse = noteAt
            });
        }

        /// <summary>Opens the Save As box (923) for a grab taken earlier.</summary>
        public void Save(Bitmap image, string name, GrabOptions o)
        {
            try
            {
                string saved = AskAndSave(image, name, o);
                if (saved != null) Note(Texts.Of(Texts.Saved, Path.GetFileName(saved)), null);
            }
            catch (Exception ex) when (IsSaveError(ex))
            {
                _log($"Screen grabber: save failed: {ex.Message}");
                Note(Texts.Of(Texts.CouldNotSave), null);
            }
        }

        // A full disk, a folder that is read-only or gone, or GDI+ that cannot write the file.
        private static bool IsSaveError(Exception ex) =>
            ex is IOException || ex is UnauthorizedAccessException || ex is System.Runtime.InteropServices.ExternalException;

        /// <summary>Copies a grab taken earlier as a lossless PNG.</summary>
        public void CopyUncompressed(Bitmap image) =>
            Note(Texts.Of(CopyToClipboard(image, compress: false) ? Texts.CopiedUncompressed : Texts.ClipboardBusy), null);

        public static void ShowCouldNotRead(Point? at) => Note(Texts.Of(Texts.CouldNotRead), at);

        public static void ShowClipboardBusy(Point? at) => Note(Texts.Of(Texts.ClipboardBusy), at);

        /// <summary>Roda addition (7 Dec 2026): the grabber's note at the mouse, for "Send to AI" ("Sent to Claude Code").</summary>
        public static void ShowNote(string text, Point? at = null) => Note(text, at);

        /// <summary>The wait while a text is read, until it is disposed.</summary>
        public static WaitNote ShowReading(Point? at) => new WaitNote(Texts.Of(Texts.Reading), at ?? Mouse());

        private static Point Mouse()
        {
            Native.GetCursorPos(out var p);
            return new Point(p.X, p.Y);
        }

        // A note at the mouse for a few seconds.
        private static void Note(string text, Point? at)
        {
            var bubble = new Bubble(14) { Text = text };
            bubble.ShowNear(at ?? Mouse(), 16, 16);
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) };
            timer.Tick += (s, e) => { timer.Stop(); bubble.Close(); };
            timer.Start();
        }
    }
}
