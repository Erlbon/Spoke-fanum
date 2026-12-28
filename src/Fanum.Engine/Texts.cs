// The words Fanum shows. Fanum speaks English; the program that starts it (Roda) is told which texts there are and may
// answer with them in the user's language.

using System.Collections.Generic;
using System.Linq;

namespace Fanum.Engine
{
    public static class Texts
    {
        internal const string PickerHint = "Drag to crop  ·  click a window to grab it  ·  Enter: the whole screen  ·  Esc: cancel";
        internal const string NoWindow = "No window to grab";
        internal const string ClipboardBusy = "Could not copy: the clipboard is busy";
        internal const string CopiedToClipboard = "Copied to the clipboard";
        internal const string SavedAndCopied = "Saved and copied: {0}";
        internal const string Saved = "Saved: {0}";
        internal const string CopiedNotSaved = "Copied to the clipboard (not saved)";
        internal const string GrabFailed = "The screen grab failed";
        internal const string CouldNotSave = "Could not save the picture";
        internal const string CopiedCouldNotSave = "Copied to the clipboard, but could not save the picture";
        internal const string SaveTitle = "Save the screen grab";
        internal const string JpegPicture = "JPEG picture";
        internal const string PngPicture = "PNG picture";
        internal const string WebpPicture = "WebP picture";
        internal const string Copied = "Copied";
        internal const string Save = "Save...";
        internal const string CopiedUncompressed = "Copied uncompressed";
        internal const string Reading = "Reading the text...";
        internal const string NoTextFound = "No text found";
        internal const string CopiedOneLine = "Copied 1 line of text";
        internal const string CopiedLines = "Copied {0} lines of text";
        internal const string CouldNotRead = "Could not read the text";

        /// <summary>Every text above, in English.</summary>
        public static readonly IReadOnlyList<string> All = typeof(Texts)
            .GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
            .Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()).ToList();

        /// <summary>The texts in the user's language, by their English; one that is missing stays English.</summary>
        public static IReadOnlyDictionary<string, string> Shown { get; set; } = new Dictionary<string, string>();

        internal static string Of(string english, params object[] values) =>
            string.Format(Shown.TryGetValue(english, out string shown) ? shown : english, values);
    }
}
