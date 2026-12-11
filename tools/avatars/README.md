# Avatar tools

Tools for making the avatar packs that players pick from when they join a table.
They are not part of the solution build and never run on the server.

## Casino regulars generator

[`CasinoRegulars.cs`](CasinoRegulars.cs) draws the 24 busts of the default pack,
"Casino regulars". The art is original to this repository, so the pack needs no attribution.

### Running it

It is a .NET file-based app: a single C# file that `dotnet run` builds and runs without a
project file. Run it from the repository root, because the output folder is a relative path:

```bash
dotnet run tools/avatars/CasinoRegulars.cs
```

It prints one line per bust and overwrites `01.svg` to `24.svg` in
`src/PlanningPoker.Web/wwwroot/avatars/casino-regulars/`. Commit the SVG files it writes; the
web app serves them as static files and never runs the generator.

It does **not** touch `src/PlanningPoker.Web/wwwroot/avatars/packs.json`. That manifest is
edited by hand, so packs added later are never overwritten. If you change how many busts there
are, update the pack's `avatars` list there to match.

### How a bust is drawn

Every bust is the same head and shoulders in a white shirt, waistcoat and gold bow tie, drawn
with a handful of SVG paths and circles. The `viewBox` is `7 4.5 50 50`, which frames the head
and shoulders in a square that fits the round seat avatar. Each file is about 1 KB.

Shapes are drawn back to front:

1. Hair behind the head (long hair, or a bun).
2. Shirt, waistcoat and two gold buttons.
3. Neck (skin shaded to 88%), bow tie and knot.
4. Ears (skin shaded to 92%) and head.
5. Beard, if the bust has one, in the hair colour.
6. Hair in front of the head (short, bun and long share a fringe; quiff and curly have their own).
7. Eyes and a smile. On a beard the smile is cream instead of near-black so it still shows.

`Shade` darkens a colour by multiplying each red, green and blue channel by a factor.

### What varies

The `regulars` array lists the 24 busts in file order. Each entry is a `Regular` record:

| Field | Values |
| --- | --- |
| `Skin` | 1 (lightest) to 6: `#f6d7c3`, `#eabf9b`, `#d39b6c`, `#a86d45`, `#7a4a2c`, `#4f3020` |
| `Style` | `Long`, `Bun`, `Curly`, `Short`, `Quiff`, `Bald` |
| `Hair` | black `#1f1a17`, brown `#5b3a24`, auburn `#9a3b1c`, blond `#d9b25a`, gray `#a8a8a8` |
| `Vest` | burgundy `#7a1f2b`, navy `#1e3a8a`, green `#13523a`, charcoal `#2b2b2b` |
| `Beard` | `true` or `false` |

The list is balanced by hand: each skin tone and each hair style appears 4 times, each
waistcoat colour 6 times, the hair colours are spread out, and 7 busts have beards.

### Changing the art

1. Edit the `regulars` array (or the drawing code) in `CasinoRegulars.cs`.
2. Run the generator from the repository root.
3. Look at the busts at seat size in the running app before committing. Small details vanish
   at that size, so favour bold shapes and strong contrast.
4. Keep the avatar ids stable. Players' last choice is remembered as `packId/avatarId`, so
   renumbering busts changes what returning players see.

## Adding another pack

A pack is a folder under `src/PlanningPoker.Web/wwwroot/avatars/` plus an entry in
`packs.json`. `defaultPack` names the pack every new table uses. Each pack entry has:

| Field | Meaning |
| --- | --- |
| `id` | Stable id, stored in the `pp_avatar` cookie as `packId/avatarId`. Never rename it once in use. |
| `name` | Shown at the top of the avatar picker, for example "Casino regulars pack". |
| `folder` | The pack's folder under `wwwroot/avatars/`. |
| `avatars` | The pictures in picker order, each an `id` and a `file` (the file name in the folder). |
| `attribution` | `null` for art made for this site. For anyone else's art: `text` (required), and optionally `author`, `authorUrl`, `license`, `licenseUrl` and `sourceUrl`. The picker shows it as a credit line with links. |

The app checks the manifest when it starts and refuses to start if it is wrong:

- the default pack must exist, and no pack or avatar id may appear twice;
- ids, folders and file names may only use letters, digits, `.`, `-` and `_`, may not start with
  `.`, and are at most 64 characters (they end up in URLs and in the cookie);
- attribution links must be absolute `http` or `https` URLs.

`AvatarCatalogTests` also loads the real `packs.json` and fails if any listed image file is
missing, so `dotnet test` catches a typo before the app does.

Pictures should be square, look right inside a circle, and still read at 30 to 48 pixels.
Transparent backgrounds are fine: seats paint the seat colour behind them. Check that the art's
licence allows use in this project before adding it, and fill in `attribution` if it asks for credit.
