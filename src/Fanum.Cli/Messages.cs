// What Roda and Fanum say to each other: one line of JSON per message, camelCase, UTF-8. docs/DEVELOPING.md names
// every field. Either side may be the newer one, so fields are only added.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;
using Fanum.Engine;

namespace Fanum.Cli
{
    internal sealed class Request
    {
        public string Op { get; set; }
        public GrabKind Kind { get; set; }
        public bool FromMenu { get; set; }
        /// <summary>Where a grab goes: "clipboard" (and the Save As box, as the options say), "picture" or "text".</summary>
        public string To { get; set; } = "clipboard";
        public GrabOptions Options { get; set; } = new GrabOptions();
        /// <summary>"" for Fanum's own text reader, "windows" for Windows' own choice, or the tag of one of its readers.</summary>
        public string Language { get; set; } = "";
        /// <summary>A PNG picture an earlier "kept" gave.</summary>
        public byte[] Image { get; set; }
        public string Name { get; set; }
        public string Text { get; set; }
        public bool Taken { get; set; }
        public Dictionary<string, string> Texts { get; set; }
    }

    internal sealed record Reader(string Tag, string Name);

    internal sealed record Readers(bool Available, string Windows, IEnumerable<Reader> List);

    internal sealed record Spot(int X, int Y)
    {
        public static Spot Of(Point p) => new Spot(p.X, p.Y);
    }

    internal static class Wire
    {
        public static readonly JsonSerializerOptions Json = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        };
    }
}
