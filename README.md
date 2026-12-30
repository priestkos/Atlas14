# <img src="images/icon.png" width="96" align="left"> Atlas14

A replacement for the FFXIV main map, with search, filters, travel cards, a Quest Log, world pins and Lifestream buttons.

`/atlas` · Dalamud API 15 · .NET 10

<br clear="left">

> **Atlas14 is a remake of [Gratis](https://github.com/t3sco/Gratis) 0.1.4.0 by t3sco, which is itself based on
> [Mappy](https://github.com/harbingerftw/Mappy) 3.2.0.0 by MidoriKami and harbingerftw.** Its git history starts with
> Gratis's own. Bugs in Atlas14 belong here, not with the Gratis or Mappy authors.

> **No support will be provided. This software is to be used as is, without warranty of any kind.**

## Screenshots

These images are **mock-ups** (HTML rendered to PNG). They are not real in-game captures and do not show the actual FFXIV client UI; the maps are illustrated stand-ins, not the game's map art.

| | |
| --- | --- |
| ![Region map mock-up](docs/screenshots/01-region-map-zone-click.png) | **Region map** — La Noscea with the toolbar, the location card and the coordinates. Limsa Lominsa Upper Decks lights up under the cursor and the cursor turns into a hand; a click opens that zone. |
| ![Search mock-up](docs/screenshots/02-search-places.png) | **Search** — *noscea* typed in the toolbar's search field, the *All / Aetherytes / Zones / Quests / Markers* chips, and results with *Attuned* or *Not yet attuned* and a *Teleport · gil* button. |
| ![Filters mock-up](docs/screenshots/03-filters.png) | **Filters** — the filter list under the eye button: *Players* hidden, *Fishing* highlighted, and the legend for click, Shift, Ctrl/Alt and right-click. |
| ![Presets mock-up](docs/screenshots/04-presets.png) | **Presets** — the preset picker in the map controls menu (*Explore, Quests, Gather, Hunt, Travel, Minimal*) with *Travel* applied: aetherytes, exits and duties stand out, the rest are dimmed. |
| ![World pin mock-up](docs/screenshots/05-world-pin.png) | **World pin** — *Pin details* after *Add pin here*: title, note, *Edge pointer*, *Only on Phoenix* (this world or all worlds), *Only for this character* (one character or everyone) and the pin colour. |
| ![Aethernet guide mock-up](docs/screenshots/06-aethernet-guide-lifestream.png) | **Aethernet guide** — at the aethernet shard on the way to Culinarians' Guild, with *Let Lifestream take me there* (shown only while Lifestream is loaded). |
| ![Quest Log mock-up](docs/screenshots/07-quest-log.png) | **Quest Log** — beside the map: *Accepted / Completed / Available*, story progress, Scenario and Side quests with levels; hovering a quest rings its marker. |
| ![Settings mock-up](docs/screenshots/08-settings-text-size.png) | **Settings** — the seven tabs and the search field, Appearance → Look with *Text size* open (*Normal, Large, Larger*; Large is the default). |

## Mock-up video

A short **mock-up** walkthrough (not real gameplay) cross-fades through a click on a zone of the La Noscea region map, a place search, a Ctrl-click filter focus, the Travel preset, a world pin added from the right-click menu and the aethernet guide's Lifestream button, with bottom captions. The gold **Mock-up** label stays visible for the whole clip.

- [mockup-walkthrough.mp4](docs/videos/mockup-walkthrough.mp4) (H.264, 1280×720, ~15 s)
- [mockup-walkthrough.gif](docs/videos/mockup-walkthrough.gif) (preview)

## What it does

- **A flat ImGui map in place of the game's.** Your usual map key or `/atlas map` opens it. It has two looks: Atlas14
  (custom chrome) and Classic.
- **Search.** Zones, aetherytes, quests, markers, NPCs and your pins, with distance, attunement and teleport cost.
  Browse by expansion and zone when you have no place in mind.
- **Click a zone to open it.** On a region map such as La Noscea, click anywhere on a zone's shape to open that zone.
  Where shapes overlap (Limsa's Upper Decks, Lower Decks and Airship Landing), the smaller one wins. Place names that
  point to another map open it too. The zone under the cursor lights up.
- **Filters and presets.** Each filter button stands for one kind of marker. There are 20 filters, among them hunt
  marks, fishing spots, duty entrances, aether currents, landmarks, summoning bells and market boards, the Gold Saucer
  and leves. Click a filter to hide or show it. Shift-click shows only that filter. Ctrl-click or Alt-click focuses on
  it, which dims the others. Right-click highlights or dims it. A preset (Explore, Quests, Gather, Hunt, Travel, Minimal,
  or your own) sets all filters at once.
- **World pins.** You can add as many pins as you like. Each pin is for all worlds or only the world you made it on,
  and for every character on this PC or only the current one. Pins are kept in their own files, outside the settings
  profiles. Your WukLamark and Gratis pins can be copied in once.
- **Icon settings (from Mappy).** Pick one kind of map icon, then hide it, resize it, tint it, or turn off its tooltip or
  clicks. Mappy's own icon settings can be copied in once.
- **Lifestream buttons.** When Lifestream is loaded: "Let Lifestream take me there" on an aethernet guide, "Go to
  <world>" for a pin on another world, and "Change instance" and "Stop Lifestream" in the right-click menu.
- **Remembers your view.** Each zone keeps its own pan and zoom. Small areas fit themselves. Follow player starts again
  a moment after you drag.
- **Quest Log.** Accepted, Completed and Available quests next to the map. It can take the place of the game's Journal.
- **FATEs.** Every FATE on the map with level, progress, time left and distance, an EXP-bonus badge and Shared FATE
  progress.
- **Travel cards.** Attuned or not, the fare, and the nearest aetheryte for a quest. The Atlas14 Aethernet window has
  guided trips. A click starts the game's own Teleport.
- **Flags and links.** Flag history, a measuring tool, arrows to targets off the edge of the map, and `<flag>` links
  copied for you to paste.
- **Settings.** Window presets, colour presets, a circular map, settings profiles with undo, and a one-time copy of
  Mappy's `System.config.json`. Settings profiles copied from Gratis (`GRATIS1:` codes) paste in too.
- **The family look.** The chrome takes its colours from KosLib's MaterialKos scheme in KosMos colours.
- **Readable text.** A Text size setting (Normal, Large, Larger) for the map's menus, cards and panels and the settings
  window. Large is the default.
- **No setup screen.** The first launch opens the map with the defaults.

### What it is not meant to do

- **It does not move your character on its own.** Travel buttons start the game's Teleport. A Lifestream button asks
  Lifestream for a trip only when you press it, and a world change needs two clicks. Atlas14 never calls Lifestream by
  itself and never walks a path for you.
- **It does not send chat.** `<flag>` links are copied. Pasting and pressing Enter stay yours.
- **It does not talk to the internet.** Gratis's feedback button (which posted to its author's server) and its
  five-minute update check are removed. Dalamud's installer still shows updates.
- **It does not draw fog of war.** Mappy's fog needed a hook on the game's render thread, and Gratis removed it because
  memory use kept growing. Atlas14 leaves it out by decision.
- **It does not replace the minimap,** and it does not draw pins on it. It is a main-map plugin.

## How it works

The map is an ImGui window that takes over from the game's `AreaMap` addon. Three hooks on `AgentMap` (`ShowMap`,
`OpenMap`, `SetFlagMapMarker`) let the game's own open requests and flags reach it. Everything Gratis 0.1.4.0 did is
carried over, apart from the changes listed in this README.

| Part | Source |
| --- | --- |
| Map window, markers, search, presets, Quest Log, travel | Gratis 0.1.4.0 (`49efcc9`) |
| Window, command and config helpers (`Compat/`) | KamiLib, as bundled by Mappy and Gratis |
| Chrome colours (`Rendering/AtlasPalette.cs`) | KosLib MaterialKos, KosMos dark scheme |
| Filter groups (`Rendering/MarkerGroups.cs`) | Gratis's 12 groups, 8 of them split into finer filters by Atlas14 |
| Pin files, scope rules, one-time imports (`Pins/`) | Atlas14 |
| Icon settings (`Rendering/IconOverrides.cs`) | Mappy's `IconSetting`, rebuilt for Atlas14 |
| Lifestream calls (`Controllers/LifestreamIpc.cs`) | Lifestream's own IPC (`IPC/IPCProvider.cs`) |

**Pins.** Each pin is one file, `pluginConfigs\Atlas14\pins\<id>.json`. A save writes a temporary file and then
replaces the pin file. A pin file that cannot be read is skipped and named in Settings. "Only for this character" stores
a hash of the character's content ID (`SHA-256("Atlas14:" + id)`, first 16 hex digits), never the ID itself. Pins
that an older build kept in the settings file move to pin files once, as All worlds pins for every character.

**One-time imports.** WukLamark's markers (with their templates resolved) and Gratis's pins are converted to Atlas14
pins. Atlas14 only reads those files and never writes them. `pins\imported.json` records each imported pin, so a pin you
delete after an import does not come back. A WukLamark marker that is personal to another character is skipped, because
Atlas14 cannot tell which of your characters it belongs to.

**Lifestream.** The calls are `IsBusy`, `Abort`, `ChangeWorldById`, `AethernetTeleportById`, `CanChangeInstance`,
`GetNumberOfInstances`, `GetCurrentInstance` and `ChangeInstance`, with the `Lifestream.` prefix. Each call is guarded.
If a call fails, Atlas14 shows the failure and does not try again.

**Loading.** Dalamud loads a plugin fresh each time, so none of its code is compiled yet. Right after loading, Atlas14
compiles its own methods on a low-priority background thread, map drawing first (`Classes/JitWarmup.cs`). This logs one
line: `Pre-compiled N methods in N ms`. Before this, the first map open after a load compiled about 440 methods on the
game thread, measured at 426 ms. Map artwork is decoded once per map and shared by the blended texture, the colour
presets and the small-room scan (`MapRenderer/MapPixelStore.cs`). BC1 maps go through Atlas14's own decoder
(`Rendering/MapTextureDecode.cs`), which gives the same bytes as Lumina's path in one array.

## Commands

| Command | Effect |
| --- | --- |
| `/atlas` | Open settings |
| `/atlas map` | Open or close the map |
| `/atlas mtr preview` | Preview a walking route to your flag on the current map for up to 30 seconds with MappingTheRealm 2.0. Does not move your character. |
| `/atlas mtr off` | Clear the route preview |
| `/atlas journal` | Open or close the Quest Log |
| `/atlas whatsnew` | Show what changed in the latest version |
| `/atlas link` | Print a clickable map link to the spot under your cursor (or to you) and copy it |
| `/atlas lens cycle` | Switch to the next preset |
| `/atlas fatelist`, `/atlas questlist`, `/atlas flaglist` | Open the FATE, quest or flag history list |
| `/atlas probe` | Read-only checks: Lifestream's answers, and what a WukLamark or Gratis pin import would find |
| `/atlas perf` | Time Atlas14's own drawing while the map is open |
| `/atlas report` | Save a diagnostic report file (no character names) |

`/atlas help` lists the rest (diagnostics such as `/atlas pvp`, `/atlas glass`, `/atlas markers`).

## Settings

The settings window has seven tabs (`Windows/SettingsLayout.Tabs.cs`): **Essentials**, **Appearance**, **Map**,
**Controls**, **Tweaks**, **Advanced** and **Changelog**, with a search field over all of them.

- **Appearance → Style → Text size**: Normal (the original 14 px body and 12 px small text), Large (16 and 14,
  default) or Larger (18 and 16).
- **Map → Filters**: which filter buttons the filter list shows, and the presets.
- **Map → Markers → Your pins**: how many pins you have, your pins on other worlds (with a Lifestream button), and the
  one-time WukLamark and Gratis copy.
- **Map → Markers → Icon settings**: one icon at a time, and the one-time copy from Mappy.
- **Map → Travel → Lifestream buttons**: on by default. The buttons show only while Lifestream is loaded.

Settings live in `pluginConfigs\Atlas14\`. Gratis's, Mappy's and WukLamark's own files are never written.

## Build

Requires the .NET 10 SDK and the Dalamud dev distribution (`%APPDATA%\XIVLauncher\addon\Hooks\dev`, or
`DALAMUD_HOME`). KosLib is a git submodule:

```
git submodule update --init
dotnet build Atlas14/Atlas14.csproj -c Debug      # load Atlas14/bin/Debug/Atlas14.dll as a dev plugin
dotnet build Atlas14/Atlas14.csproj -c Release    # zip in Atlas14/bin/Release/Atlas14/latest.zip
```

`.github/workflows/build.yml` builds and tests every push. `release.yml` runs the tests, builds and publishes
`latest.zip` from `main`.

## Install (dev plugin)

1. Disable Gratis and Mappy first: two map replacements fight over the map key.
2. `/xlsettings` → Experimental → Dev Plugin Locations → add `Atlas14\bin\Debug\Atlas14.dll` (or the Release one).
3. `/xlplugins` → Dev Tools → enable **Atlas14**.
4. `/atlas map` opens the map. `/atlas` opens settings.

## Tests

`Atlas14.Tests` compiles Atlas14's pure files without Dalamud and runs them under xUnit. The tests cover:

- Circular map input, pin sharing and map visibility at gathering nodes.
- Settings heading contrast on normal and hovered rows.
- The filter groups: each of the 20 filters has a name, the first 12 keep their saved positions, and every new
  filter is part of exactly one old filter. A copy of the old grouping is in the test and compared against every icon
  family. An old 12-entry preset gives each new filter its parent's state.
- The pin rules (world, character, ward), the editor's scope choices, the WukLamark and Gratis conversions, the import
  ledger, and the pin files (round trip, 250 pins on one map, bad files skipped and named, delete).
- WukLamark's template resolution and import ownership, Gratis pin reading, and both owner-key formulas against
  values computed outside .NET.
- Mappy's icon settings (defaults left out, changes copied, unreadable files), the window edge zones, the text sizes,
  and text contrast of the chrome over a white and a black map, with a control that must fail.
- Zone clicks on region maps: a hit counts only on a painted pixel of the zone's shape, and the smaller shape wins
  where two overlap. Checked offline against the installed game's maps: 81 zones that link to a map, on 43 maps, can
  all be reached by a click (a click on the zone's centre, as before, missed or opened the wrong map for 27 of them).
- The BC1 map decoder against BCnEncoder 2.2.1, the library Dalamud ships: random blocks, every red endpoint pair and
  the integer rounding. The in-place layer blend is checked against the old one. All 2,105 BC1 map textures in the
  installed game were also compared offline, outside the test suite: all 2,105 byte-identical.
- The background compile: a prepared method does not compile again on its first call (checked against one that was
  not prepared), no static constructor runs, methods with no code of their own are skipped, and it stops when cancelled.

```
dotnet test Atlas14.Tests/Atlas14.Tests.csproj -c Release    # 180 tests
dotnet run --project tests/IconGrid -c Release
dotnet run --project tests/MtrPreview -c Release
```

## Limits

- Seen in game once, on 2026-12-17: `/atlas probe` ran and Lifestream 2.6.2.0 answered `Lifestream.IsBusy`. Everything
  added after that (the filter changes, world pins, icon settings, the Lifestream buttons, larger text, the bigger
  resize corner, no setup screen, zone clicks on region maps) is compiled and unit-tested only.
- Zone clicks on region maps work in the Atlas14 look only. The Classic look keeps region icons unclickable
  (`Inert` in `Extensions/MapMarkerInfoExtensions.cs`).
- The other Lifestream calls are taken from Lifestream's source, not tried in game. `/atlas probe` asks the three
  read-only instance calls.
- Larger text can clip in a few fixed-width places (the 306 px right-click menu, toolbar labels). Normal restores the
  original sizes.
- Share codes (`atlas-pin:`) carry the map, position, title, note and colour, not the world or character scope. A
  pin from a share code starts as an All worlds pin for every character.
- Imported WukLamark shapes, game icons, sizes and visibility radius are not drawn. The pin keeps its name, note,
  position, colour, world, ward and character scope.
- The licence notice is at the bottom of Settings → Changelog. Credits are in this README and NOTICE.md only.
- Gratis's visual tests and preview harness were never part of its repository, so the map drawing itself has no
  off-game test.
- Two hitches after a reload remain, to look at later. Both were seen once in `dalamud.log` on 2026-12-22 and have
  not been traced:
  - `QuestLogGame::Update` took 101 ms right after loading, 3.7 s before the background compile finished, so it may
    still have been compiling on the game thread. Not checked.
  - A `UiBuilder(Atlas14)` frame took 138 ms, 1.3 s after the background compile finished (8,785 methods, 0 left).
    The first map open used to take 429 ms. Its own code was already compiled, so the cause is something else and is
    not known yet.

## Layout

```
Atlas14/Atlas14Plugin.cs      entry point: services, windows, commands, teardown
Atlas14/Classes/              commands, diagnostics and marker drawing (ProbeCommand.cs is Atlas14's)
Atlas14/Compat/               KamiLib helpers (AGPL-3.0, licences kept)
Atlas14/Controllers/          game-side state: map agent hooks, flags, quests, aethernet, Lifestream IPC
Atlas14/MapRenderer/          the map renderer: map texture, colour, and per-kind marker layers
Atlas14/Pins/                 pin files, scope rules, WukLamark and Gratis imports
Atlas14/Rendering/            chrome, search, filters, panels, pins on the map, icon settings
Atlas14/Windows/              map, settings, Aethernet, FATE/quest/flag list windows
KosLib/                       KosLib submodule (source-included)
Atlas14.Tests/                xUnit tests for the pure files
images/                       icon.svg (source) and icon.png (512 px)
```

## Credits and licence

- Gratis by t3sco: the map, its chrome, search, filters, Quest Log and travel, which Atlas14 is a remake of.
- Mappy by MidoriKami (original author) and harbingerftw (maintainer of the 3.2.0.0 fork), and KamiLib/MappyLib by
  MidoriKami and contributors. The icon settings follow Mappy's.
- WukLamark by Bronya-Rand: Atlas14 reads its marker files for the one-time import.
- Lifestream by NightmareXIV: the travel buttons call its IPC.
- Geist by Vercel (SIL OFL 1.1), Lucide icons (ISC) and Phosphor icons (MIT), bundled as Gratis bundled them.
- [NOTICE.md](NOTICE.md) has the full list with licences. FINAL FANTASY XIV is a registered trademark of Square Enix.
  This is a fan project, not affiliated with or endorsed by Square Enix.

Licensed under AGPL-3.0-or-later, like Gratis and Mappy. See [LICENSE](LICENSE).
