#!/usr/bin/env dotnet
// Draws the 24 "casino regulars" busts of the default avatar pack as small SVG files.
//
// Run from the repository root (a .NET file-based app, no project needed):
//   dotnet run tools/avatars/CasinoRegulars.cs
// It overwrites 01.svg to 24.svg in src/PlanningPoker.Web/wwwroot/avatars/casino-regulars/.
// The pack's entry in wwwroot/avatars/packs.json is maintained by hand.
// See tools/avatars/README.md for how it works and how to change the art.
//
// The art is original to this repository: a head and shoulders in a white shirt, waistcoat
// and bow tie, varied by skin tone, hair style, hair colour, beard and waistcoat colour.

using System.Globalization;
using System.Text;

const string OutputFolder = "src/PlanningPoker.Web/wwwroot/avatars/casino-regulars";

// Skin tones, light to dark.
string[] skins = ["#f6d7c3", "#eabf9b", "#d39b6c", "#a86d45", "#7a4a2c", "#4f3020"];

const string Black = "#1f1a17", Brown = "#5b3a24", Auburn = "#9a3b1c", Blond = "#d9b25a", Gray = "#a8a8a8";
const string Burgundy = "#7a1f2b", Navy = "#1e3a8a", Green = "#13523a", Charcoal = "#2b2b2b";

// Each style, vest colour and skin tone appears 4, 6 and 4 times; hair colours are spread out.
Regular[] regulars =
[
    new(1, Style.Long, Blond, Burgundy, Beard: false),
    new(2, Style.Short, Brown, Navy, Beard: true),
    new(3, Style.Curly, Black, Green, Beard: false),
    new(4, Style.Bun, Auburn, Charcoal, Beard: false),
    new(5, Style.Quiff, Black, Burgundy, Beard: false),
    new(6, Style.Bald, Black, Navy, Beard: true),
    new(1, Style.Quiff, Auburn, Green, Beard: false),
    new(2, Style.Bun, Auburn, Charcoal, Beard: false),
    new(3, Style.Long, Brown, Burgundy, Beard: false),
    new(4, Style.Short, Gray, Navy, Beard: true),
    new(5, Style.Curly, Gray, Green, Beard: false),
    new(6, Style.Long, Black, Charcoal, Beard: false),
    new(1, Style.Bald, Gray, Burgundy, Beard: true),
    new(2, Style.Curly, Blond, Navy, Beard: false),
    new(3, Style.Quiff, Brown, Green, Beard: true),
    new(4, Style.Long, Auburn, Charcoal, Beard: false),
    new(5, Style.Bun, Gray, Burgundy, Beard: false),
    new(6, Style.Short, Black, Navy, Beard: false),
    new(1, Style.Short, Blond, Green, Beard: false),
    new(2, Style.Bald, Black, Charcoal, Beard: true),
    new(3, Style.Bun, Blond, Burgundy, Beard: false),
    new(4, Style.Curly, Brown, Navy, Beard: false),
    new(5, Style.Bald, Gray, Green, Beard: false),
    new(6, Style.Quiff, Brown, Charcoal, Beard: true),
];

Directory.CreateDirectory(OutputFolder);
for (var i = 0; i < regulars.Length; i++)
{
    var r = regulars[i];
    var path = Path.Combine(OutputFolder, $"{i + 1:00}.svg");
    File.WriteAllText(path, Draw(skins[r.Skin - 1], r));
    Console.WriteLine($"{path}  skin {r.Skin}, {r.Style}, {r.Hair}, vest {r.Vest}{(r.Beard ? ", beard" : "")}");
}

static string Draw(string skin, Regular r)
{
    var svg = new StringBuilder();
    svg.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"7 4.5 50 50\">");

    // Hair that sits behind the head.
    switch (r.Style)
    {
        case Style.Long:
            Shape(svg, "M18.5 28 C18 15 25 11 32 11 C39 11 46 15 45.5 28 L47 44 C42 46 22 46 17 44 Z", r.Hair);
            break;
        case Style.Bun:
            Circle(svg, 32, 11, 5.5, r.Hair);
            break;
    }

    // Shirt, waistcoat and its buttons.
    Shape(svg, "M8 64 C8 50 18 43.5 32 43.5 C46 43.5 56 50 56 64 Z", "#f4efe4");
    Shape(svg, "M8 64 C8 52 14 46 23 44.2 L32 60 L41 44.2 C50 46 56 52 56 64 Z", r.Vest);
    Circle(svg, 29, 52, 1, "#e8c872");
    Circle(svg, 35, 52, 1, "#e8c872");

    // Neck, bow tie, ears and head.
    Shape(svg, "M27.5 35 L36.5 35 L36.5 43 C34 45.5 30 45.5 27.5 43 Z", Shade(skin, 0.88));
    Shape(svg, "M32 46 L26.5 43.2 L26.5 48.8 Z M32 46 L37.5 43.2 L37.5 48.8 Z", "#141414");
    Circle(svg, 32, 46, 1.6, "#e8c872");
    Circle(svg, 20.6, 27, 2.4, Shade(skin, 0.92));
    Circle(svg, 43.4, 27, 2.4, Shade(skin, 0.92));
    svg.Append(CultureInfo.InvariantCulture, $"<ellipse cx=\"32\" cy=\"26\" rx=\"11.5\" ry=\"12.5\" fill=\"{skin}\"/>");

    if (r.Beard)
    {
        Shape(svg, "M20.8 27 C21 36 26 39 32 39 C38 39 43 36 43.2 27 C42 31 40 33.5 37 33.5 C35 32 29 32 27 33.5 C24 33.5 22 31 20.8 27 Z", r.Hair);
    }

    // Hair that sits in front of the head.
    switch (r.Style)
    {
        case Style.Short or Style.Bun or Style.Long:
            Shape(svg, "M20.5 27 C20 17 25 13.5 32 13.5 C39 13.5 44 17 43.5 27 C42 22 38 19.5 33 19.5 C29 21.5 24 22 20.5 27 Z", r.Hair);
            break;
        case Style.Quiff:
            Shape(svg, "M20.5 26 C19.5 16 24 11 33 11.5 C41 12 45 17 43.5 26 C42 21 39 19 36 18.5 C31 20 25 20.5 20.5 26 Z", r.Hair);
            break;
        case Style.Curly:
            foreach (var (x, y) in new[] { (22, 22), (24, 17.5), (28.5, 14.5), (33.5, 13.5), (38.5, 15), (42, 19), (43, 23.5), (21, 26) })
            {
                Circle(svg, x, y, 4.6, r.Hair);
            }
            break;
    }

    // Eyes and smile. The smile turns light so it shows against a beard.
    Circle(svg, 27.6, 26.5, 1.4, "#1f1a17");
    Circle(svg, 36.4, 26.5, 1.4, "#1f1a17");
    var smile = r.Beard ? "#f4efe4" : "#1f1a17";
    svg.Append(CultureInfo.InvariantCulture, $"<path d=\"M28.5 31.5 Q32 34.5 35.5 31.5\" fill=\"none\" stroke=\"{smile}\" stroke-width=\"1.3\" stroke-linecap=\"round\"/>");

    svg.Append("</svg>\n");
    return svg.ToString();
}

static void Shape(StringBuilder svg, string d, string fill) =>
    svg.Append(CultureInfo.InvariantCulture, $"<path d=\"{d}\" fill=\"{fill}\"/>");

static void Circle(StringBuilder svg, double cx, double cy, double r, string fill) =>
    svg.Append(CultureInfo.InvariantCulture, $"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{r}\" fill=\"{fill}\"/>");

// Darkens a #rrggbb colour by multiplying each channel by the factor.
static string Shade(string hex, double factor)
{
    var shaded = new StringBuilder("#");
    for (var i = 1; i < 7; i += 2)
    {
        var channel = int.Parse(hex.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        shaded.Append(Math.Clamp((int)Math.Round(channel * factor), 0, 255).ToString("x2", CultureInfo.InvariantCulture));
    }
    return shaded.ToString();
}

enum Style { Long, Bun, Curly, Short, Quiff, Bald }

/// <summary>One bust: skin tone 1 (lightest) to 6, hair style, hair colour, waistcoat colour and beard.</summary>
sealed record Regular(int Skin, Style Style, string Hair, string Vest, bool Beard);
