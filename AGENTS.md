# AGENTS.md

Guide for anyone, human or AI, working in this repository. Read it before changing code.

## What this is

A planning poker website that looks and feels like a casino card table. Someone opens a
table and picks a deck (Fibonacci 0–21 or T-shirt XS–XL). Others join by room code or
invite link, enter a name, optionally pick an avatar, and take a seat (up to 12). Everyone plays a card face down;
the dealer reveals, the table shows the average (or most common size), a suggested
estimate and a chip stack per value, and then deals a new round.

It is a generic estimation session: there is no story text, ticket link or hand number.

The approved clickable mockup is the visual reference for screens and styling:
https://claude.ai/artifact/LixFau7VjJyfyagcw1Umnx
The look is original. Do not copy the branding, logos or artwork of any real casino or game.

## Stack

| Concern | Choice | Why |
| --- | --- | --- |
| Runtime | .NET 11 (`net11.0`), pinned by `global.json` | Supported on Azure App Service (Linux and Windows) |
| UI | Blazor Web App, **Interactive Server** render mode | All UI logic in C#; live updates over the built-in SignalR circuit |
| Real-time | Blazor Server's SignalR circuit, plus an in-memory table service | No extra hub or client library needed for v1 |
| Styling | Plain CSS (`wwwroot/app.css` and component-scoped `.razor.css`) | No CSS framework; theme colours are CSS variables in `app.css` |
| Fonts | System font stacks only | Nothing loaded from a font CDN |
| Tests | xUnit v3 on Microsoft.Testing.Platform | |
| Telemetry | `Microsoft.OpenTelemetry` sending to Application Insights | Microsoft's recommended OpenTelemetry package; off unless a connection string is set |
| Hosting | Azure App Service, Linux, one instance | See `docs/deploy-azure.md` |

### Dependency rules

- **No npm, no JavaScript frameworks, no CSS frameworks, no CDN scripts.** The only
  JavaScript is what the Blazor framework ships, plus the template's `ReconnectModal.razor.js` and
  the avatar picker's `AvatarPicker.razor.js` (opens the dialog, writes the avatar cookie).
  If a feature truly needs JS interop, keep it to a small file in this repo and say why in the PR.
- Every NuGet version lives in `Directory.Packages.props` (central package management).
  Add a package only when the framework cannot reasonably do the job, and explain it in the PR.
- `NuGetAudit` is on for direct and transitive packages and warnings are errors, so a
  package with a known vulnerability fails the build.

## Repository layout

```
PlanningPoker.slnx              Solution (new XML format)
global.json                     Pins the SDK and selects Microsoft.Testing.Platform for dotnet test
Directory.Build.props           Shared settings: target framework, nullable, analyzers, warnings as errors
Directory.Packages.props        All NuGet package versions
.editorconfig                   Code style
.github/
  workflows/build.yml           Reusable build: Release build, tests, publish artifact, Bicep checks
  workflows/pr.yml              Runs the build for every pull request into main
  workflows/release-drafter.yml Labels pull requests and keeps the draft release notes current
  pull_request_template.md      Why / what changed / checklist shown on every new pull request
  dependabot.yml                Weekly updates for actions, NuGet packages and the .NET SDK
  release-drafter.yml           Release notes categories, version rules and autolabeler patterns
docs/
  deploy-azure.md               Step-by-step Azure App Service deployment (run by the owner)
infra/
  main.bicep                    Azure resources: Linux App Service plan, web app, publishing and log settings,
                                Log Analytics workspace, Application Insights, optional exception alert
  main.bicepparam               Values for main.bicep (app name, size, extra app settings, telemetry limits)
src/
  PlanningPoker.Core/           Domain logic: decks, tables, seats, votes, results. No ASP.NET references.
    Avatars/                    AvatarCatalog (packs from packs.json, builds image URLs), AvatarPack,
                                AvatarOption, PackAttribution
    Decks/                      Deck, Card, DeckType
    Tables/                     Table (seats, dealer, play, reveal, deal), RoundResult, TableRuleException
    Rooms/                      TableService (in-memory tables, locking, presence, cleanup),
                                TableConnection (one open page), TableView/SeatView (what one viewer
                                may see), RoomCode
  PlanningPoker.Web/            Blazor Web App (Interactive Server)
    Components/Pages/           Routable pages: Home (lobby, "/") and TablePage ("/t/{code}")
    Components/Shared/          PokerTable (header, felt, seats), CenterPot (reveal, results, chips),
                                PlayerHand, JoinSeat, SeatAvatar (initials with the avatar on top),
                                AvatarPicker (modal dialog), ChipLogo
    Components/Layout/          Layout and the reconnect modal
    Services/                   Web-only code: PlayerCookie, CurrentPlayer, CircuitPresence,
                                SecurityHeaders, SeatLayout, SeatStyle, IdleTableSweeper,
                                AvatarCatalogSetup (AddAvatarCatalog), AvatarMemory (pp_avatar),
                                TelemetrySetup (AddTelemetry)
    wwwroot/                    Static assets (app.css)
      avatars/                  Avatar packs: packs.json manifest and one folder of images per pack
tests/
  PlanningPoker.Core.Tests/     Unit tests for PlanningPoker.Core, mirroring its folders
tools/
  avatars/                      Avatar art generators (casino regulars, poker dogs); see tools/avatars/README.md
```

`tools/` holds developer utilities that are not part of the solution build. Each folder has its own
README; for the avatar art, read [tools/avatars/README.md](tools/avatars/README.md).

## Architecture

- **Core holds the rules.** Anything that can be decided without a browser (which cards a
  deck has, who may reveal, how the average and suggestion are worked out, seat limits)
  belongs in `PlanningPoker.Core` and gets unit tests there. Razor components stay thin:
  they render state and forward clicks.
- **Web holds the wiring.** The web project registers Core services, hosts the pages and
  pushes table changes to every seated player's circuit.
- **State is in memory (v1).** Tables live in the `TableService` singleton in the web app's process.
  That means one App Service instance; tables vanish on restart. Scaling out later would
  need a backplane (for example Azure SignalR Service) and shared state; that is a separate decision.
- **How a change reaches every player.** A component calls a `TableService` method (for
  example `Play`). The service takes that table's lock, applies the rule on `Table`, bumps
  the table's version, releases the lock and then calls every watcher. Each watching
  component re-reads its `TableView` and calls `InvokeAsync(StateHasChanged)`, and Blazor
  pushes the new HTML diff down that player's SignalR circuit.
- **Components only ever render a `TableView`.** It is built per viewer, hides other players'
  face-down cards before the reveal and never contains player ids. Do not hand `Table` or
  `Seat` to a component.
- **Who "you" are.** `PlayerCookie` middleware gives each browser a random id in an HttpOnly,
  SameSite=Lax cookie (`pp_player`, 30 days). `App.razor` reads it during the first request and
  passes it to `Routes`, which cascades a `CurrentPlayer` to every page. There is no sign-in:
  a new browser or cleared cookies means a new player. Never put the id in markup or URLs.
- **Avatars.** `builder.AddAvatarCatalog()` reads `wwwroot/avatars/packs.json` once at startup into
  the `AvatarCatalog` singleton; a missing or invalid manifest stops the app there. Whoever opens
  a table picks its pack in the lobby (`Home` lists `AvatarCatalog.Packs` in manifest order when
  there is more than one, preselecting the default), and everyone at that table picks from that
  pack; an unknown pack id falls back to the default. Seats store
  only an avatar id; `TableView` resolves it to `SeatView.AvatarUrl` on the server, and
  `AvatarCatalog` is the only code that builds avatar URLs. `SeatAvatar` always draws the
  initials and lays the image on top; an image that fails to load is removed (`@onerror`), so the
  initials show. Hovering an avatar shows the player's name. Players pick an avatar on the join
  page, or later by clicking their own seat, which goes through `TablePage.Act` like other actions.
  How to make or add packs: [tools/avatars/README.md](tools/avatars/README.md).
- **Last avatar choice.** The `pp_avatar` cookie (`packId/avatarId`, 30 days, SameSite=Lax) is
  written in the browser by `AvatarPicker.razor.js` whenever a player picks an avatar, and cleared
  when they pick initials. `App.razor` reads it on the first request and passes it through
  `Routes` to the scoped `AvatarMemory`. The join page preselects it only if it belongs to the
  table's pack. It is not HttpOnly because the page writes it; it holds nothing secret and is
  always checked against the pack before use.
- **Every page is Interactive Server** (set once on `Routes` in `App.razor`). The invite link is
  simply `/t/{code}`; `TablePage` shows `JoinSeat` until you are seated.
- **Watch in `OnAfterRender(firstRender)`**, not `OnInitialized`: pages are prerendered first, and
  a watcher added during prerender would never be disposed. `TableService.Watch` returns a
  `TableConnection`; register it with `CircuitPresence` and dispose both in `Dispose`.
- **Presence.** A seated player is "away" when none of their pages has a live connection.
  `CircuitPresence` (a scoped `CircuitHandler`) marks a tab's connections offline the moment its
  circuit drops and online when it reconnects, so a closed tab shows "away" within a second.
  If the dealer is away longer than `Tables:DealerHandoffAfter` (10 seconds), the dealer role
  passes to the next connected player clockwise and stays there if the old dealer returns.
  Seats of players away longer than `Tables:AwayGracePeriod` (2 minutes) are freed; that longer
  grace period covers refreshes, locked phones and short network drops without losing a seat or card.
- **`TablePage` owns every action.** Child components (`PokerTable`, `CenterPot`, `PlayerHand`)
  only raise callbacks; `TablePage.Act` calls `TableService`, shows any `TableRuleException`
  message, and refreshes. Keep new table actions on that path.
- **Seat layout** (`SeatLayout`) spreads the seated players evenly around the oval with you at
  the bottom, clockwise in seat order, so each player sees the table from their own chair.
- **JS interop** is kept to two places. "Copy invite link" calls `navigator.clipboard.writeText`
  directly through `IJSRuntime`; the link is also shown in a read-only field as a fallback.
  `AvatarPicker` imports its collocated module `AvatarPicker.razor.js` for `showModal` (Blazor
  cannot open a `<dialog>` as a modal) and `remember` (writes `pp_avatar`). The dialog closes
  without script: its buttons sit in a `<form method="dialog">`, and Esc is native. Wrap every
  interop call in a `try`/`catch` for `JSException` and `JSDisconnectedException`.
- **Security headers.** `SecurityHeaders` adds a strict Content Security Policy (scripts, styles,
  fonts and connections from this site only; no inline scripts) plus nosniff, no-referrer and
  frame-ancestors 'none'. Inline `style` attributes are allowed because seat positions use them.
  Do not add inline `<script>` blocks or `<ImportMap />`: the policy blocks them. Check the
  browser console for CSP errors after any change to `App.razor`.
- **Telemetry.** `builder.AddTelemetry()` sends errors, logs and traces to Application Insights when
  `APPLICATIONINSIGHTS_CONNECTION_STRING` is set (`main.bicep` sets it); without it, nothing is
  collected. Unhandled request and circuit errors are logged by the framework. Log an exception
  yourself only where the framework never sees it: a `catch` that carries on, or a task nobody
  awaits (in a component, pass the error to `DispatchExceptionAsync`). Do not log expected cases such
  as `TableRuleException`. `Logging:OpenTelemetry` in `appsettings.json` sets which levels are sent.
- **Sampling is off** (`Telemetry:SamplingRatio` is 1.0) until a stable `Microsoft.OpenTelemetry`
  honours it. Keep `EnableTraceBasedLogsSampler` false: the default drops exceptions. The comments in
  `TelemetrySetup` say why.
- **Health check:** `GET /healthz` returns `Healthy`; App Service uses it to restart a stuck app.
- **Room codes** look like `K7QM-2XR`, come from a cryptographic random source, and use an
  alphabet without look-alike characters. `RoomCode.Normalize` accepts any case, spaces or no hyphen.
- **Limits and cleanup** (all under `Tables` in `appsettings.json`; `IdleTableSweeper` runs every
  `SweepInterval`, 5 seconds):
  - at most `TableService.MaxOpenTables` (1,000) open tables;
  - a table closes once nobody has had it open for `IdleTimeout` (30 minutes);
  - a table also closes after `MaxQuietTime` (3 hours) with no actions at all, even if pages are
    still open, which catches forgotten browser tabs;
  - the dealer role passes on after `DealerHandoffAfter` (10 seconds) away;
  - seats are freed after `AwayGracePeriod` (2 minutes) away.
  For manual testing, override with environment variables, for example
  `Tables__AwayGracePeriod=00:00:20`.

## Table rules (as implemented in Core)

- Up to 12 seats (`Table.MaxSeats`), spaced evenly around the table by the UI. A new player takes the lowest free seat; sitting again with the same player id renames them.
  Names are trimmed and 1 to 24 characters.
- Whoever opens the table is the dealer. Only the dealer can reveal and deal a new round.
  If the dealer leaves, the next seated player clockwise becomes dealer. `PassDealer` hands the
  role on early (used when the dealer goes away), skipping players who cannot take it.
- Players can play, change or take back a card until the reveal. Reveal needs at least one card.
- "?" means "not sure". It shows in the chip counts but never counts toward results.
- Fibonacci: average of the counted cards; the suggestion is the deck card nearest the average,
  rounding up on a tie. T-shirt: no average; the suggestion is the most common size, larger size on a tie.
- Agreement is measured in deck steps: same card = consensus, neighbouring cards = close, more = wide.
- Each table has an avatar pack (`Table.AvatarPack`, the default pack). A seat's avatar must be
  in that pack, or null for initials; anything else is refused. Sitting again replaces the avatar,
  and `ChangeAvatar` swaps it without touching the seat or the card played.
- Rule violations throw `TableRuleException` with a message that is safe to show to players.
- `Table` is not thread-safe. The service that owns tables must serialize calls per table.

## Build, run and test

Prerequisite: the .NET 11 SDK (`dotnet --version` should print 11.0.x).

```bash
dotnet build                                   # whole solution; warnings fail the build
dotnet test                                    # all tests
dotnet run --project src/PlanningPoker.Web     # http://localhost:5066 and https://localhost:7085
dotnet watch --project src/PlanningPoker.Web   # same, with hot reload
```

To trust the local HTTPS certificate once per machine: `dotnet dev-certs https --trust`.

Before you call a change done, `dotnet build` and `dotnet test` must both pass with no warnings.

## Continuous integration

- **`build.yml`** is reusable (`workflow_call`), runs on every push to `main` and can also be run by hand. Job `build` restores,
  builds in Release, runs the tests and publishes `src/PlanningPoker.Web`, uploading the output as
  the artifact `planningpoker-web-<short sha>` (kept 14 days). Job `bicep` compiles and lints
  `infra/main.bicep` and `main.bicepparam` without signing in to Azure.
- **`pr.yml`** calls `build.yml` for every pull request into `main`; a newer push cancels the older run.
- **`release-drafter.yml`** labels pull requests from their files, branch name and title, and on each
  merge to `main` updates a draft release named `vX.Y.Z`. Labels pick the section and the version
  bump: `feature`/`minor` bump the minor version, `major` the major, anything else the patch;
  `skip-changelog` leaves a change out. Publishing the draft (which creates the tag) is done by hand.
- **Dependabot** (`dependabot.yml`) opens weekly pull requests on Mondays for GitHub Actions,
  NuGet packages (minor and patch grouped) and the SDK in `global.json`, labelled `dependencies`.
- Branch names, pull request titles and labels that drive the release notes are described in
  [CONTRIBUTING.md](CONTRIBUTING.md#how-release-notes-work).
- Actions are pinned to full commit SHAs with the version in a comment. Update the SHA and the comment together.
- Workflows get read-only permissions by default; a job asks for more only when it needs it.

## Conventions

- C#: file-scoped namespaces, nullable enabled, `var` when the type is obvious,
  `sealed` classes and `record`s by default. Namespaces follow folders.
- Public members in Core get a short `///` summary when the name alone does not say it.
- Tests: one test class per production class, in the matching folder. Name tests as
  sentences with underscores (`Find_ignores_case`). Arrange, act, assert, separated by blank lines.
- Logging: `[LoggerMessage]` partial methods, not direct `Logger.LogX` calls. In a `.razor` file the
  method must be `static` and take the `ILogger` as a parameter, because `@inject` makes a property.
- Razor: one component per file. Put styles in a `.razor.css` next to the component;
  only truly global styles go in `wwwroot/app.css`.
- Accessibility: real `<button>`, `<a>`, `<label>`/`<input>` elements; visible focus;
  text contrast of at least 4.5:1 on the felt and panels.
- Keep commits small and focused, one step of the plan at a time.

## Working agreements for AI agents

- Work in small, reviewable steps and explain each one.
- **Ask the owner before** committing, pushing, opening pull requests, adding NuGet packages,
  or touching anything in Azure (resources, deployments, secrets, settings). Azure changes are
  written down in `docs/deploy-azure.md` for the owner to run.
- Infrastructure changes go in `infra/main.bicep` (or its parameters), never only in the portal or
  CLI. Check them locally with `az bicep build --file infra/main.bicep` and
  `az bicep lint --file infra/main.bicep`; both work without signing in to Azure.
- Never commit secrets. Configuration that differs per environment goes in App Service
  settings or user secrets, not in `appsettings.json`.
