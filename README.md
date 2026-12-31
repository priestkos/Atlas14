# <img src="images/icon.png" width="96" align="left"> Atlas14

A replacement for the FFXIV main map, with search, filters, travel cards, a Quest Log, world pins and Lifestream buttons.

`/atlas` · Dalamud API 15 · .NET 10

<br clear="left">

> **Atlas14 is a remake of [Gratis](https://github.com/t3sco/Gratis) 0.1.4.0 by t3sco, which is itself based on
> [Mappy](https://github.com/harbingerftw/Mappy) 3.2.0.0 by MidoriKami and harbingerftw.** Its git history starts with
> Gratis's own. Bugs in Atlas14 belong here, not with the Gratis or Mappy authors.

> **No support will be provided. This software is to be used as is, without warranty of any kind.**

## What it does

The rectangular map has an optional inset glow. Accent colour sets the colour of the player arrow, active controls and search selections. Settings uses the K’os Mos theme and Libron typeface.

When upgrading from Classic or applying a Classic profile, teleport actions, nearest aetheryte buttons, the palette teleport button, aethernet replacement and click-through start off. Re-enable the ones you want in settings.

- **A flat ImGui map in place of the game's.** Use your usual map key to open it.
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
  profiles. Existing pins stay available, including pins copied by earlier versions.
  Left-click a pin to spotlight it. Right-click to open its actions. Hovering alone does not open the actions.
- **Icon settings.** Pick one kind of map icon, then hide it, resize it, tint it, or turn off its tooltip or
  clicks.
- **Lifestream buttons.** When Lifestream is loaded: "Let Lifestream take me there" on an aethernet guide, "Go to
  <world>" for a pin on another world, and "Change instance" and "Stop Lifestream" in the right-click menu.
- **Remembers your view.** Each zone keeps its own pan and zoom. Small areas fit themselves. Turn off Follow player and it stays off when you reopen the map.
- **Quest Log.** Click the map’s quest button to show Accepted, Completed and Available quests. The panel starts closed each time you open the map. The game’s Journal stays separate.
- **FATEs.** Every FATE on the map with level, progress, time left and distance, an EXP-bonus badge and Shared FATE
  progress.
- **Travel cards.** Attuned or not, the fare, and the nearest aetheryte for a quest. The Atlas14 Aethernet window has
  guided trips. A click starts the game's own Teleport.
- **Flags and links.** Flag history, a measuring tool, arrows to targets off the edge of the map, and `<flag>` links
  copied for you to paste.
- **Settings.** Window presets, independent opacity for Dim and Click-through, and profiles with undo. You can also paste `GRATIS1:` settings profiles.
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
| Pin files and scope rules (`Pins/`) | Atlas14 |
| Icon settings (`Rendering/IconOverrides.cs`) | Mappy's `IconSetting`, rebuilt for Atlas14 |
| Lifestream calls (`Controllers/LifestreamIpc.cs`) | Lifestream's own IPC (`IPC/IPCProvider.cs`) |

**Pins.** Each pin is one file, `pluginConfigs\Atlas14\pins\<id>.json`. A save writes a temporary file and then
replaces the pin file. A pin file that cannot be read is skipped and named in Settings. "Only for this character" stores
a hash of the character's content ID (`SHA-256("Atlas14:" + id)`, first 16 hex digits), never the ID itself. Pins
that an older build kept in the settings file move to pin files once, as All worlds pins for every character.

**Saved data.** Atlas14 uses its own pins and icon settings. It no longer scans other plugins for pins, icons or settings.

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
| `/atlas mtr preview` | Preview a walking route to your flag on the current map for up to 30 seconds with MappingTheRealm 2.0. Does not move your character. |
| `/atlas mtr off` | Clear the route preview |
| `/atlas link` | Print a clickable map link to the spot under your cursor (or to you) and copy it |
| `/atlas lens cycle` | Switch to the next preset |
| `/atlas fatelist enable` | Open the FATE list |
| `/atlas questlist enable` | Create the quest list or toggle an existing window |
| `/atlas flaglist enable` | Create flag history or toggle an existing window |
| `/atlas probe` | Check current location and Lifestream status without requesting travel |
| `/atlas perf` | Time Atlas14's own drawing while the map is open |
| `/atlas report` | Save a diagnostic report file (no character names) |

Each list command requires a verb: `enable`, `disable` or `toggle`. For example, `/atlas fatelist disable` closes the FATE list.

`/atlas help` lists visible commands, including diagnostics such as `/atlas pvp` and `/atlas markers`.

## Settings

Open **Map tools, presets and layers** on the map toolbar for **FATEs**, **Quests** and **Flag history**.

Settings has six tabs: **Appearance**, **Map**, **Controls**, **Advanced**, **Changelog** and **Profiles**.
A small blue **!** marks a setting that differs from its default.

- **Advanced → Resets**: hold Ctrl while clicking the reset button for the scope you want. A plain click does nothing. Resets leave disabled travel actions, teleport buttons, aetheryte chips, the Atlas14 aethernet window and Lifestream buttons off. Applying a saved profile can change them.
- **Controls → Window**: save the map's size and position as a window preset. Once you save one, choose where the map opens normally and whether duties use a different preset. Without a preset, the map uses its last position.
- **Profiles** save portable settings such as colours and controls. They don't move the map window or replace your saved window presets.
- **Controls → Layout & visibility → Map opacity**: choose when to **Fade map** or enable **Click-through while moving**. Choosing one turns off the other. Each keeps its own opacity setting.
- **Controls → Cards & motion → Motion**: adjust animations and speed separately.
- **Map → Places → Spotlight**: right-click a marker and choose **Spotlight** to bring it into view. The dotted line shows direction, not a walking route. Pan or zoom to keep your view, or let the highlight expire to return to the previous view when available.
- **Appearance → Look → Text size**: Normal (the original 14 px body and 12 px small text), Large (16 and 14,
  default) or Larger (18 and 16).
- **Map → Filters → Filter buttons**: choose which buttons the filter list shows.
- **Map → Markers → Your pins**: saved pin count, file problems and pins on other worlds (with a Lifestream button).
- **Map → Markers → Arrow and cone follow**: choose **Character arrow, camera cone** to keep the arrow facing the direction your character faces while you turn the camera. If camera data is unavailable, the cone follows the arrow. **Camera** and **Character** turn both together.
- **Map → Markers → Icon settings**: adjust one icon at a time.
- **Map → Places → Travel → Lifestream buttons**: on by default. The buttons show only while Lifestream is loaded.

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
4. Use your usual map key to open the map. `/atlas` toggles settings.

## Tests

`Atlas14.Tests` compiles Atlas14's pure files without Dalamud and runs them under xUnit. The tests cover:

- Pin sharing and map visibility at gathering nodes.
- Settings heading contrast on normal and hovered rows.
- The filter groups: each of the 20 filters has a name, the first 12 keep their saved positions, and every new
  filter is part of exactly one old filter. A copy of the old grouping is in the test and compared against every icon
  family. An old 12-entry preset gives each new filter its parent's state.
- Pin scope, owner keys, file round trips, deletion, unreadable files and preservation of old import history.
- Icon scale, visibility, tint, window edge zones, text sizes,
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
dotnet test Atlas14.Tests/Atlas14.Tests.csproj -c Release
dotnet run --project tests/IconGrid -c Release
dotnet run --project tests/MtrPreview -c Release
```

## Limits

- Seen in game once, on 2026-12-17: `/atlas probe` ran and Lifestream 2.6.2.0 answered `Lifestream.IsBusy`. Everything
  added after that (the filter changes, world pins, icon settings, the Lifestream buttons, larger text, the bigger
  resize corner, no setup screen, zone clicks on region maps) is compiled and unit-tested only.
- The other Lifestream calls are taken from Lifestream's source, not tried in game. `/atlas probe` asks the three
  read-only instance calls.
- Larger text can clip in a few fixed-width places (the 306 px right-click menu, toolbar labels). Normal restores the
  original sizes.
- Share codes (`atlas-pin:`) carry the map, position, title, note and colour, not the world or character scope. A
  pin from a share code starts as an All worlds pin for every character.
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
Atlas14/Pins/                 pin files and scope rules
Atlas14/Rendering/            chrome, search, filters, panels, pins on the map, icon settings
Atlas14/Windows/              map, settings, Aethernet, quest and flag list windows
KosLib/                       KosLib submodule (source-included)
Atlas14.Tests/                xUnit tests for the pure files
images/                       icon.svg (source) and icon.png (512 px)
```

## Credits and licence

- Gratis by t3sco: the map, its chrome, search, filters, Quest Log and travel, which Atlas14 is a remake of.
- Mappy by MidoriKami (original author) and harbingerftw (maintainer of the 3.2.0.0 fork), and KamiLib/MappyLib by
  MidoriKami and contributors. The icon settings follow Mappy's.
- WukLamark by Bronya-Rand: source format for pins copied by earlier versions.
- Lifestream by NightmareXIV: the travel buttons call its IPC.
- Geist by Vercel (SIL OFL 1.1), Lucide icons (ISC) and Phosphor icons (MIT), bundled as Gratis bundled them.
- [NOTICE.md](NOTICE.md) has the full list with licences. FINAL FANTASY XIV is a registered trademark of Square Enix.
  This is a fan project, not affiliated with or endorsed by Square Enix.

Licensed under AGPL-3.0-or-later, like Gratis and Mappy. See [LICENSE](LICENSE).
