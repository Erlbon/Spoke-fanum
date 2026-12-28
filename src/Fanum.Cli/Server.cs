// The running fanum.exe: it reads Roda's requests from its input, one line each, and writes what happens to its output.
// It ends when its input does, so it never outlives the Roda that started it.

using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Threading;
using Fanum.Engine;

namespace Fanum.Cli
{
    internal sealed class Server
    {
        private readonly Dispatcher _ui;
        private readonly ScreenGrabber _grabber;
        private readonly StreamWriter _out = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };
        private readonly StreamWriter _log = new StreamWriter(Console.OpenStandardError(), new UTF8Encoding(false)) { AutoFlush = true };
        private GrabKeyWatcher _keys;
        private TaskCompletionSource<bool> _panel;

        public Server(Dispatcher ui, uint host)
        {
            _ui = ui;
            _grabber = new ScreenGrabber(host, folder => Tell(new { Event = "folder", Folder = folder }), Log) { PostToPanel = Offer };
        }

        public void Start(bool keys)
        {
            if (keys) _keys = GrabKeyWatcher.Start(kind => Tell(new { Event = "key", Kind = kind }), _ui, Log);
            Tell(new { Event = "ready", Keys = _keys != null, Readers = ReadersNow(), Texts = Texts.All });
            Task.Run(Listen);
        }

        private async Task Listen()
        {
            using var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
            string line;
            while ((line = await input.ReadLineAsync()) != null)
            {
                Request r;
                try { r = JsonSerializer.Deserialize<Request>(line, Wire.Json); }
                catch (JsonException e) { Log($"a request was not understood: {e.Message}"); continue; }
                _ = _ui.BeginInvoke(() => Do(r));
            }
            _keys?.Dispose();
            Environment.Exit(0);   // at once, an open Save As box or not: Roda's setup may be waiting for this file
        }

        private void Do(Request r)
        {
            switch (r.Op)
            {
                case "grab":
                    _grabber.Grab(r.Kind, r.FromMenu, r.Options, r.To switch
                    {
                        "picture" => SendPicture,
                        "text" => p => { using (p.Image) ReadAndCopy(p.Image, r.Language, p.Mouse); },
                        _ => null,
                    });
                    break;
                case "panel": _panel?.TrySetResult(r.Taken); break;
                case "save": WithPicture(r.Image, p => _grabber.Save(p, r.Name, r.Options)); break;
                case "copy": WithPicture(r.Image, _grabber.CopyUncompressed); break;
                case "text": WithPicture(r.Image, p => ReadAndCopy(p, r.Language, null)); break;
                case "note": ScreenGrabber.ShowNote(r.Text); break;
                case "readers": Tell(new { Event = "readers", Readers = ReadersNow() }); break;
                case "texts": Texts.Shown = r.Texts; break;
                default: Log($"\"{r.Op}\" is not known to this Fanum"); break;
            }
        }

        // The panel's place on the screen is Roda's to know: it is asked, and gets the picture itself only when it said yes.
        private async Task<bool> Offer(PanelPost post)
        {
            _panel = new TaskCompletionSource<bool>();
            Tell(new { Event = "offer", post.Thumb, post.Name, post.Taken, Mouse = Spot.Of(post.Mouse) });
            bool taken = await Task.WhenAny(_panel.Task, Task.Delay(2000)) == _panel.Task && _panel.Task.Result;
            if (taken) Tell(new { Event = "kept", Image = PngCodec.EncodeOrFallback(post.Image, lossy: false, Log) });
            return taken;
        }

        private void SendPicture(GrabbedPicture p)
        {
            using (p.Image)
                Tell(new
                {
                    Event = "picture",
                    Image = PngCodec.EncodeOrFallback(p.Image, lossy: false, Log),
                    Small = PngCodec.EncodeOrFallback(p.Image, lossy: true, Log),
                    p.Title,
                    Window = p.Window.ToInt64(),
                    Mouse = Spot.Of(p.Mouse),
                });
        }

        private static void WithPicture(byte[] png, Action<Bitmap> use)
        {
            using var stream = new MemoryStream(png);
            using var picture = new Bitmap(stream);
            use(picture);
        }

        // Reads on its own copy of the picture, since the caller's is freed at the first wait.
        private async void ReadAndCopy(Bitmap picture, string language, Point? noteAt)
        {
            using var copy = new Bitmap(picture);
            try
            {
                string text;
                using (ScreenGrabber.ShowReading(noteAt)) text = await GrabText.Read(copy, language);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    try
                    {
                        System.Windows.Forms.Clipboard.SetDataObject(text, true, 10, 100);
                    }
                    catch (System.Runtime.InteropServices.ExternalException ex)
                    {
                        Log($"copying text failed: {ex.Message}");
                        ScreenGrabber.ShowClipboardBusy(noteAt);
                        return;
                    }
                }
                ScreenGrabber.ShowNote(GrabLogic.TextNote(text), noteAt);
            }
            catch (Exception ex)
            {
                Log($"reading text failed: {ex.GetType().Name}: {ex.Message}");
                ScreenGrabber.ShowCouldNotRead(noteAt);
            }
        }

        private static Readers ReadersNow() =>
            new Readers(GrabText.Available, GrabText.WindowsChoice, GrabText.Languages.Select(l => new Reader(l.Tag, l.Name)));

        private void Tell(object message) => Write(_out, JsonSerializer.Serialize(message, Wire.Json));

        private void Log(string line) => Write(_log, line);

        private static void Write(StreamWriter to, string line)
        {
            try { lock (to) to.WriteLine(line); }
            catch (IOException) { }   // Roda is gone; the end of the input ends this program
        }
    }
}
