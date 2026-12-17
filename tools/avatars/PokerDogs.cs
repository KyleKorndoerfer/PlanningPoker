#!/usr/bin/env dotnet
// Draws the 12 "poker dogs" busts of the dog breed avatar pack as small SVG files.
//
// Run from the repository root (a .NET file-based app, no project needed):
//   dotnet run tools/avatars/PokerDogs.cs
// It overwrites one <breed>.svg per dog in src/PlanningPoker.Web/wwwroot/avatars/poker-dogs/.
// The pack's entry in wwwroot/avatars/packs.json is maintained by hand.
// See tools/avatars/README.md for how it works and how to change the art.
//
// The art is original to this repository. It nods to the old "dogs playing poker" paintings
// with a few props (a dealer's visor, a cigar, an ace up the sleeve) but copies none of them.
// Every dog wears the same shirt, waistcoat and gold bow tie as the casino regulars, framed
// the same way, so both packs sit at the table at the same size.

using System.Globalization;
using System.Text;

const string OutputFolder = "src/PlanningPoker.Web/wwwroot/avatars/poker-dogs";

(string Id, Func<string> Draw)[] dogs =
[
    ("golden-retriever", Dogs.GoldenRetriever),
    ("labrador", Dogs.Labrador),
    ("beagle", Dogs.Beagle),
    ("german-shepherd", Dogs.GermanShepherd),
    ("bulldog", Dogs.Bulldog),
    ("pug", Dogs.Pug),
    ("dalmatian", Dogs.Dalmatian),
    ("husky", Dogs.Husky),
    ("corgi", Dogs.Corgi),
    ("poodle", Dogs.Poodle),
    ("boxer", Dogs.Boxer),
    ("dachshund", Dogs.Dachshund),
];

Directory.CreateDirectory(OutputFolder);
foreach (var (id, draw) in dogs)
{
    var path = Path.Combine(OutputFolder, $"{id}.svg");
    File.WriteAllText(path, draw());
    Console.WriteLine(path);
}

static class Dogs
{
    const string Burgundy = "#7a1f2b", Navy = "#1e3a8a", Green = "#13523a", Charcoal = "#2b2b2b";
    const string Cream = "#f4efe4", Ink = "#1f1a17", NoseBlack = "#1a1514", Pink = "#e7a9a0";

    // ---- Breeds, in file order ----

    public static string GoldenRetriever()
    {
        const string fur = "#d9a55a";
        return Svg(Body(fur, Green), Head(fur), FloppyEars("#c08840", 34), Muzzle("#ecc98f"),
            Eyes(), Nose(), Mouth(open: true), Visor());
    }

    public static string Labrador()
    {
        const string fur = "#2b2522";
        return Svg(Body(fur, Burgundy), Head(fur), FloppyEars("#1d1917", 32), Muzzle("#3a322e"),
            Eyes("#6b3f22"), Nose(color: "#0d0b0a"), Mouth(color: "#0d0b0a"), Cigar());
    }

    public static string Beagle()
    {
        const string fur = "#a8672e";
        return Svg(Body(fur, Navy, bib: Cream), Head(fur), Blaze(Cream, 14, 2.6), Muzzle(Cream, 31, 6.6, 5),
            FloppyEars("#5a3418", 37), Eyes(), Nose(), Mouth(open: true));
    }

    public static string GermanShepherd()
    {
        const string fur = "#c98a46", saddle = "#2a211b";
        return Svg(PointedEars(saddle, "#7a5a44", tall: true), Body(fur, Charcoal), Head(fur, 10.6, 11),
            Path("M25 14.6 C28 13.6 36 13.6 39 14.6 C38 19 35.5 21 32 21.4 C28.5 21 26 19 25 14.6 Z", saddle),
            Muzzle("#e2b47a", 31.4, 5.6, 5.2),
            Path("M28 27.4 C29 25.4 35 25.4 36 27.4 L35 31 L29 31 Z", saddle),
            Brows("#e8c08a", 21.6), Eyes("#3a2416"), Nose(28.8), Mouth(28.8));
    }

    public static string Bulldog()
    {
        const string fur = "#d8b48a", jowl = "#a8835c", white = "#f6efe2";
        return Svg(Body(fur, Burgundy, bib: Cream), Head(fur, 13.2, 10.4, 25.6), RoseEars(jowl),
            Blaze(white, 16, 3), Ellipse(32, 31.6, 9, 5, white),
            Stroke("M23.5 31 C23 35.5 27 37.4 32 37.4 C37 37.4 41 35.5 40.5 31", jowl, 0.9),
            Stroke("M29 21.8 Q32 20.6 35 21.8 M29.6 19.8 Q32 18.8 34.4 19.8", "#b0906a", 0.6),
            Eyes(y: 24.8, dx: 5.4), Nose(29.2, 2.8),
            "<path d=\"M26.5 33 Q32 36.8 37.5 33\" fill=\"#5a2a2a\" stroke=\"#1a1514\" stroke-width=\"0.8\"/>",
            Path("M28 33.9 L28.6 32.4 L29.2 34.3 Z M36 33.9 L35.4 32.4 L34.8 34.3 Z", "#fff"), Ace());
    }

    public static string Pug()
    {
        const string fur = "#dcc29a", mask = "#2a211b";
        return Svg(Body(fur, Navy), Head(fur, 11.4, 10.4, 25.4), FoldedEars(mask),
            Stroke("M28.5 19.6 Q32 18.4 35.5 19.6 M29.2 21.4 Q32 20.4 34.8 21.4", "#a88e66", 0.6),
            Muzzle(mask, 30.6, 6.8, 5), Eyes(NoseBlack, 24.6, 5),
            Nose(28.8, 2, "#0d0b0a"), Mouth(28.8, "#7a6a5a", open: true));
    }

    public static string Dalmatian()
    {
        const string fur = "#f7f4ee";
        var spots = new StringBuilder();
        foreach (var (x, y, r) in new[] { (25, 19, 1.3), (38.5, 17.5, 1.1), (41, 25, 0.9), (23, 27, 1), (36, 20.5, 0.7), (28.5, 16, 0.7), (39, 30.5, 0.8) })
        {
            spots.Append(Circle(x, y, r, Ink));
        }
        return Svg(Body(fur, Green), Circle(28, 38, 0.8, Ink), Circle(31, 41, 0.8, Ink), Circle(35, 38, 0.8, Ink),
            Head(fur), Muzzle("#ffffff"), spots.ToString(),
            FloppyEars("#f0ece4", 32), Both(Circle(18.6, 25, 1.1, Ink) + Circle(20.4, 29.4, 0.8, Ink)),
            Circle(36.6, 24.2, 2.6, Ink), Eyes("#5a3418"), Nose(), Mouth(), Visor());
    }

    public static string Husky()
    {
        const string fur = "#5f6773", white = "#f4f4f2";
        return Svg(PointedEars(fur, "#d9b3ad"), Body(fur, Charcoal, bib: white), Head(fur),
            Path("M21.2 27 C21 22 24 19.5 27.6 21 C29.4 21.8 30.6 22 32 17.8 C33.4 22 34.6 21.8 36.4 21 C40 19.5 43 22 42.8 27 C42 33 37 36 32 36 C27 36 22 33 21.2 27 Z", white),
            Eyes("#4aa3df"), Nose(), Mouth(open: true));
    }

    public static string Corgi()
    {
        const string fur = "#d98a3a", white = "#f6efe4";
        return Svg(PointedEars(fur, "#f0b9a8", tall: true), Body(fur, Burgundy, bib: white), Head(fur, 11.2, 10.2, 25.2),
            Blaze(white, 14.5, 2.4), Muzzle(white, 31, 7, 5), Eyes(), Nose(), Mouth(open: true), Cigar());
    }

    public static string Poodle()
    {
        const string fur = "#f3ead8";
        var curl = Shade(fur, 0.92);
        var topknot = new StringBuilder();
        foreach (var (x, y) in new[] { (25.5, 15.6), (29, 13), (32.5, 12.2), (36, 13), (39, 15.6), (27, 17.5), (32, 15.5), (37, 17.5) })
        {
            topknot.Append(Circle(x, y, 3.2, curl));
        }
        var ear = new StringBuilder();
        foreach (var (x, y) in new[] { (19, 24), (18.2, 28.5), (19.4, 32.6), (17.2, 32) })
        {
            ear.Append(Circle(x, y, 3.1, curl));
        }
        return Svg(Body(fur, Navy), Head(fur, 10, 10.4, 25.4), topknot.ToString(), Both(ear.ToString()),
            Muzzle("#faf5ea", 31.2, 5, 4.8), Eyes(), Nose(29.6, 2, "#2a211b"), Mouth(29.6),
            Path("M37.5 13 L40 11.5 L40 14.5 Z M37.5 13 L35 11.5 L35 14.5 Z", "#b3202a"));
    }

    public static string Boxer()
    {
        const string fur = "#c58447", mask = "#2a211b", white = "#f6efe4";
        return Svg(Body(fur, Green, bib: Cream), Head(fur, 11, 10.8, 25), FoldedEars(Shade(fur, 0.8)),
            Blaze(white, 15, 1.8),
            Path("M25.4 28 C26 25.6 29 25.4 32 27 C35 25.4 38 25.6 38.6 28 C38.8 33.6 36.2 36.4 32 36.4 C27.8 36.4 25.2 33.6 25.4 28 Z", mask),
            Path("M31 22 L33 22 L33.4 27.4 L30.6 27.4 Z", white),
            Eyes("#3a2416", 23.4, 4.8), Brows(Shade(fur, 0.75), 21),
            Nose(28.8, 2.6, "#0d0b0a"), Mouth(28.8, "#6b5040"));
    }

    public static string Dachshund()
    {
        const string fur = "#9c4a22";
        return Svg(Body(fur, Charcoal), Head(fur, 10.2, 10, 23.8), Ellipse(32, 31.4, 5, 6, Shade(fur, 1.12)),
            FloppyEars(Shade(fur, 0.78), 36), Eyes(Ink, 22.6, 4.4), Brows(Shade(fur, 1.3), 19.8),
            Nose(31.8, 2.2), Mouth(31.8, "#3a1a0c"), Ace());
    }

    // ---- Shared parts, drawn back to front by the order each breed passes them ----

    static string Svg(params string[] parts) =>
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"7 4.5 50 50\">" + string.Concat(parts) + "</svg>\n";

    // Shirt, waistcoat, buttons, furry neck (with an optional chest bib) and bow tie: the same
    // outfit and framing as the casino regulars.
    static string Body(string fur, string vest, string? bib = null) =>
        Path("M8 64 C8 50 18 43.5 32 43.5 C46 43.5 56 50 56 64 Z", Cream)
        + Path("M8 64 C8 52 14 46 23 44.2 L32 60 L41 44.2 C50 46 56 52 56 64 Z", vest)
        + Circle(29, 52, 1, "#e8c872") + Circle(35, 52, 1, "#e8c872")
        + Path("M25.5 32 L38.5 32 L38 43.5 C35 45.5 29 45.5 26 43.5 Z", Shade(fur, 0.9))
        + (bib is null ? "" : Path("M28 36 L36 36 L35.5 43.8 C33.5 45 30.5 45 28.5 43.8 Z", bib))
        + Path("M32 46 L26.5 43.2 L26.5 48.8 Z M32 46 L37.5 43.2 L37.5 48.8 Z", "#141414")
        + Circle(32, 46, 1.6, "#e8c872");

    static string Head(string fur, double rx = 11, double ry = 10.6, double cy = 24.8) => Ellipse(32, cy, rx, ry, fur);

    static string Muzzle(string color, double cy = 30.8, double rx = 6.4, double ry = 4.8) => Ellipse(32, cy, rx, ry, color);

    // A light stripe from the forehead down to the muzzle.
    static string Blaze(string color, double top, double w) =>
        Path(I($"M{32 - w} 30 C{32 - w * 0.8} 24 {32 - w * 0.4} {top + 3} 32 {top} C{32 + w * 0.4} {top + 3} {32 + w * 0.8} 24 {32 + w} 30 Z"), color);

    static string Brows(string color, double y) =>
        I($"<ellipse cx=\"27.4\" cy=\"{y}\" rx=\"1.3\" ry=\"0.9\" fill=\"{color}\"/><ellipse cx=\"36.6\" cy=\"{y}\" rx=\"1.3\" ry=\"0.9\" fill=\"{color}\"/>");

    static string Eyes(string color = Ink, double y = 24.2, double dx = 4.6)
    {
        var eyes = new StringBuilder();
        foreach (var side in new[] { -1, 1 })
        {
            var x = 32 + side * dx;
            eyes.Append(Circle(x, y, 1.5, color)).Append(Circle(x + 0.5, y - 0.5, 0.45, "#fff"));
        }
        return eyes.ToString();
    }

    static string Nose(double y = 29.4, double w = 2.4, string color = NoseBlack) =>
        Path(I($"M{32 - w} {y - 0.6} C{32 - w} {y - 1.9} {32 + w} {y - 1.9} {32 + w} {y - 0.6} C{32 + w} {y + 0.6} 32.8 {y + 1.4} 32 {y + 1.4} C31.2 {y + 1.4} {32 - w} {y + 0.6} {32 - w} {y - 0.6} Z"), color);

    // The line down from the nose and a curved "w" smile, with a tongue if the mouth is open.
    static string Mouth(double y = 29.4, string color = NoseBlack, bool open = false) =>
        Stroke(I($"M32 {y + 1.4} L32 {y + 2.8} M28.8 {y + 2.6} Q30.6 {y + 4.2} 32 {y + 2.8} Q33.4 {y + 4.2} 35.2 {y + 2.6}"), color, 0.9)
        + (open ? Path(I($"M30.4 {y + 3.6} Q32 {y + 7} 33.6 {y + 3.6} Z"), "#d9646e") : "");

    // Ears are drawn for the left side and mirrored for the right.
    static string PointedEars(string color, string inner = Pink, bool tall = false)
    {
        var tip = tall ? 6.5 : 9.5;
        return Both(Path(I($"M21.2 22 L19.6 {tip} L29 15.5 Z"), color) + Path(I($"M22.2 19.5 L21.2 {tip + 3.5} L26.6 16.6 Z"), inner));
    }

    static string FloppyEars(string color, double length) =>
        Both(Path(I($"M23.5 16.5 C18 16 14.5 21 15.2 {length - 6} C15.6 {length} 19.6 {length + 2} 21.8 {length - 2} C23.2 {length - 6} 23.6 21 23.5 16.5 Z"), color));

    static string FoldedEars(string color) =>
        Both(Path("M23.5 16 C19 13.6 15.6 15.6 16 20.8 C18.4 19.6 20.6 19.6 23.6 20.6 Z", color));

    static string RoseEars(string color) =>
        Both(Path("M22.5 16.8 C19 14.8 16.4 16.6 16.6 19.6 C18.6 18.6 20.4 19.2 21.8 20.8 Z", color));

    // ---- Card-table props ----

    static string Visor() =>
        "<path d=\"M19.6 20.5 C21 13 43 13 44.4 20.5 L42.5 21 C40 16.5 24 16.5 21.5 21 Z\" fill=\"#1d7a4c\" opacity=\"0.92\"/>"
        + Stroke("M20 20.6 C25 18 39 18 44 20.6", "#0f3f27", 0.7);

    static string Cigar() =>
        "<g transform=\"rotate(14 36 33.5)\">"
        + "<rect x=\"35\" y=\"32.6\" width=\"9\" height=\"1.9\" rx=\"0.8\" fill=\"#6b3f22\"/>"
        + "<rect x=\"37\" y=\"32.6\" width=\"1.4\" height=\"1.9\" fill=\"#c8a24a\"/>"
        + "<rect x=\"43.2\" y=\"32.6\" width=\"1\" height=\"1.9\" rx=\"0.5\" fill=\"#e0662b\"/></g>"
        + "<circle cx=\"46\" cy=\"33.6\" r=\"0.9\" fill=\"#bbb\" opacity=\"0.6\"/><circle cx=\"47.4\" cy=\"31.6\" r=\"1.2\" fill=\"#bbb\" opacity=\"0.45\"/>";

    // An ace of hearts tucked by the shoulder. The "A" is a path, not text, so it needs no font.
    static string Ace() =>
        "<g transform=\"rotate(-12 21 37)\">"
        + "<rect x=\"17.5\" y=\"32.5\" width=\"6\" height=\"8.4\" rx=\"0.8\" fill=\"#fbf8f0\" stroke=\"#c9c2b0\" stroke-width=\"0.3\"/>"
        + "<path d=\"M18.5 35.8 L19.5 33.3 L20.5 35.8 M18.9 34.9 L20.1 34.9\" fill=\"none\" stroke=\"#b3202a\" stroke-width=\"0.5\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>"
        + "<path d=\"M20.5 38.2 C19.6 37.2 19.8 36.4 20.5 36.8 C21.2 36.4 21.4 37.2 20.5 38.2 Z\" fill=\"#b3202a\"/></g>";

    // ---- SVG helpers ----

    static string Both(string left) => left + $"<g transform=\"translate(64 0) scale(-1 1)\">{left}</g>";

    static string Path(string d, string fill) => $"<path d=\"{d}\" fill=\"{fill}\"/>";

    static string Stroke(string d, string color, double width) =>
        I($"<path d=\"{d}\" fill=\"none\" stroke=\"{color}\" stroke-width=\"{width}\" stroke-linecap=\"round\"/>");

    static string Circle(double cx, double cy, double r, string fill) => I($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{r}\" fill=\"{fill}\"/>");

    static string Ellipse(double cx, double cy, double rx, double ry, string fill) =>
        I($"<ellipse cx=\"{cx}\" cy=\"{cy}\" rx=\"{rx}\" ry=\"{ry}\" fill=\"{fill}\"/>");

    static string I(FormattableString s) => FormattableString.Invariant(s);

    // Darkens (below 1) or lightens (above 1) a #rrggbb colour by multiplying each channel by the factor.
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
}
