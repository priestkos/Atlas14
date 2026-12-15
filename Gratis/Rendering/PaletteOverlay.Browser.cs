using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Gratis.Controllers;
#if GRATIS_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Gratis.Rendering;

public sealed partial class PaletteOverlay {
    public Vector2 FirstCardCenter { get; private set; }
    private const int ZonePageSize = 10;
    internal const float NearbyCardHeight = 154, ExpansionCardHeight = 216;
    private readonly HashSet<uint> openZones = [];
    private readonly Dictionary<uint, int> zoneLimits = [];
    private bool resetBrowserScroll;
    private PaletteZone[]? itemZones;
    private BrowserItem[] browserItems = [];
    private readonly record struct BrowserItem(PaletteZone Zone, PlaceResult? Result = null, int Remaining = 0) {
        public bool More => Remaining > 0;
        public string Id { get; } = Result?.Place.Id ?? "zone-" + Zone.MapId + (Remaining > 0 ? "-more" : "");
        public string Label { get; } = Remaining > 0 ? $"Show {Math.Min(ZonePageSize, Remaining)} more" : Zone.Name;
    }

    private void ResetZones() {
        openZones.Clear();
        zoneLimits.Clear();
        itemZones = null;
        browserItems = [];
    }

    private BrowserItem[] BrowserItems() {
        if (ReferenceEquals(itemZones, browserZones))
            return browserItems;
        var items = new List<BrowserItem>(browserZones.Length);
        foreach (var zone in browserZones) {
            items.Add(new(zone));
            if (!openZones.Contains(zone.MapId))
                continue;
            var limit = zoneLimits.GetValueOrDefault(zone.MapId, ZonePageSize);
            for (var i = 0; i < Math.Min(limit, zone.Places.Length); i++)
                items.Add(new(zone, zone.Places[i]));
            if (zone.Places.Length > limit)
                items.Add(new(zone, Remaining: zone.Places.Length - limit));
        }
        itemZones = browserZones;
        return browserItems = items.ToArray();
    }

    private void RefreshZones(PaletteZone[] zones) {
        var previous = ReferenceEquals(itemZones, browserZones) && browserSelection < browserItems.Length
            ? browserItems[browserSelection].Id : null;
        browserZones = zones;
        if (previous == null || zones.Length == 0)
            return;
        var items = BrowserItems();
        var next = Array.FindIndex(items, item => item.Id == previous);
        if (next == browserSelection)
            return;
        if (next >= 0)
            browserSelection = next;
        scrollSelection = true;
    }

    private void ToggleZone(BrowserItem item) {
        itemZones = null;
        if (item.More)
            zoneLimits[item.Zone.MapId] = zoneLimits.GetValueOrDefault(item.Zone.MapId, ZonePageSize) + ZonePageSize;
        else if (!openZones.Remove(item.Zone.MapId))
            openZones.Add(item.Zone.MapId);
    }

    private void SetQuery(string text) {
        query = text;
        queryInputId = $"##place-query-{++openSerial}";
        focusSearch = true;
    }

    private void DrawBrowser(MapDrawingConfig config, float scale) {
        var width = ImGui.GetContentRegionAvail().X;
        var columns = expansion == null ? PaletteBrowser.Columns(width, scale) : 1;
        var items = expansion == null ? [] : BrowserItems();
        var count = expansion == null ? expansions.Length : items.Length;
        var horizontal = (IsOpen && ImGui.IsKeyPressed(ImGuiKey.RightArrow) ? 1 : 0)
            - (IsOpen && ImGui.IsKeyPressed(ImGuiKey.LeftArrow) ? 1 : 0);
        var vertical = (IsOpen && ImGui.IsKeyPressed(ImGuiKey.DownArrow) ? 1 : 0)
            - (IsOpen && ImGui.IsKeyPressed(ImGuiKey.UpArrow) ? 1 : 0);
        var previous = browserSelection;
        browserSelection = PaletteBrowser.Navigate(browserSelection, count, columns,
            expansion == null ? horizontal : 0, vertical);
        if (IsOpen && ImGui.IsKeyPressed(ImGuiKey.Home))
            browserSelection = 0;
        if (IsOpen && ImGui.IsKeyPressed(ImGuiKey.End))
            browserSelection = Math.Max(0, count - 1);
        if (IsOpen && ImGui.IsKeyPressed(ImGuiKey.PageDown))
            browserSelection = Math.Max(0, Math.Min(count - 1, browserSelection + columns * 2));
        if (IsOpen && ImGui.IsKeyPressed(ImGuiKey.PageUp))
            browserSelection = Math.Max(0, browserSelection - columns * 2);
        var keyboardMoved = previous != browserSelection || expansion != null && scrollSelection;
        if (keyboardMoved)
            scrollSelection = true;
        if (expansion != null && IsOpen && queryEmptyBeforeInput && ImGui.IsKeyPressed(ImGuiKey.Backspace, false)) {
            BrowseExpansion(null);
            return;
        }
        if (expansion != null && count > 0 && horizontal != 0) {
            var zone = items[browserSelection].Zone;
            itemZones = null;
            if (horizontal > 0)
                openZones.Add(zone.MapId);
            else {
                openZones.Remove(zone.MapId);
                browserSelection = Array.FindIndex(items, item => item.Zone == zone);
            }
            items = BrowserItems();
            count = items.Length;
            keyboardMoved |= previous != browserSelection;
        }
        if (count > 0 && IsOpen && ImGui.IsKeyPressed(ImGuiKey.Enter, false)) {
            if (expansion == null) {
                BrowseExpansion(expansions[browserSelection].Id);
                return;
            }
            var item = items[browserSelection];
            if (item.Result != null)
                submitResult = previous == browserSelection;
            else {
                ToggleZone(item);
                items = BrowserItems();
                count = items.Length;
            }
            keyboardMoved = true;
        }

        if (expansion == null) {
            if (scope == 0) {
                if (nearby.Any(found => found.HasValue)) {
                    if (!PanelSearch || ImGui.GetWindowHeight() >= 80 * scale)
                        Section("Nearby", scale, GratisIcons.LocateFixed);
                    if (DrawNearby(config, scale, columns, width))
                        return;
                }
                if (recent.Count > 0 || recentQueries.Count > 0)
                    DrawRecent(config, scale);
            }
            SectionHeader.Draw("Explore the realms", SectionFaces.Palette, scale, GratisIcons.Compass,
                shortLabel: "Realms");
        }
        else {
            if (DrawBackHeader(expansions.FirstOrDefault(e => e.Id == expansion)?.Name ?? "Places", scale)) {
                BrowseExpansion(null);
                return;
            }
        }

        if (count == 0) {
            EmptyState.Draw(source.Building ? "Loading places..." : scope == 3
                ? "No quests to show." : "No places to show.", EmptyFaces.PaletteBrowser);
            return;
        }
        if (expansion != null) {
            DrawBrowserZones(items, keyboardMoved, config, scale, width);
            return;
        }
        var start = ImGui.GetCursorScreenPos();
        var gap = GratisTheme.Gap * scale;
        var cardSize = new Vector2((width - (columns - 1) * gap) / columns, (PanelSearch ? 44 : ExpansionCardHeight) * scale);
        for (var i = 0; i < count; i++) {
            var position = start + new Vector2(i % columns * (cardSize.X + gap), i / columns * (cardSize.Y + gap));
            ImGui.SetCursorScreenPos(position);
            ImGui.PushID("browser-" + expansions[i].Id);
            var clicked = ImGui.InvisibleButton("##card", cardSize);
            var hovered = ImGui.IsItemHovered();
            if (hovered && !keyboardMoved && ImGui.GetIO().MouseDelta.LengthSquared() > 0)
                browserSelection = i;
            if (keyboardMoved && i == browserSelection)
                UiMotion.ScrollToItem(resultsScrollId);
            if (i == 0)
                FirstCardCenter = position + cardSize / 2;
            var cover = expansions[i].Cover;
            if (ImGui.IsItemVisible()) {
                UiMotion.ItemId("##card");
                using var entrance = UiMotion.Surface("##card-enter", position, IsOpen, i < 8 ? i * .02f : 0);
                using var control = UiMotion.Control(ImGui.GetWindowDrawList(), position, position + cardSize);
                var subtitle = rowNames.Count(expansions[i].Places, scopes[scope]);
                DrawCard(cover, expansions[i].Name, "", ExpansionAccent(cover.Expansion), subtitle, position,
                    cardSize, i == browserSelection, config, scale, expansionCard: true);
            }
            ImGui.PopID();
            if (clicked) {
                BrowseExpansion(expansions[i].Id);
                return;
            }
        }
        ImGui.SetCursorScreenPos(start + new Vector2(0, (count + columns - 1) / columns * (cardSize.Y + gap)));
        ImGui.Dummy(Vector2.Zero);
    }

    private bool DrawBackHeader(string name, float scale) {
        var position = ImGui.GetCursorScreenPos();
        var size = new Vector2(ImGui.GetContentRegionAvail().X, GratisTheme.ControlHeight * scale);
        ImGui.PushID("browser-back");
        var clicked = ChromeControls.Button("##back", size);
        var list = ImGui.GetWindowDrawList();
        ChromeControls.Feedback(list, position, position + size, scale: scale);
        GratisIcons.Draw(list, position + new Vector2(18 * scale, size.Y / 2), GratisIcons.ArrowLeft,
            GratisTheme.WarmAccent with { W = .75f }, 14 * scale);
        float lineHeight;
        using (MapDrawContext.Current.GetChromeFont(GratisTheme.TextSize * scale, ChromeFontRole.Body)?.Push())
            lineHeight = ImGui.GetTextLineHeight();
        list.PushClipRect(position, position + size, true);
        PaletteRowDrawing.TextPair(list, position + new Vector2(40 * scale, (size.Y - lineHeight) / 2),
            size.X - 52 * scale, name, "All expansions", scale, rowNames);
        list.PopClipRect();
        ImGui.PopID();
        return clicked;
    }

    private void DrawBrowserZones(BrowserItem[] items, bool keyboardMoved, MapDrawingConfig config, float scale,
        float width) {
        var firstResult = true;
        for (var i = 0; i < items.Length; i++) {
            var item = items[i];
            if (item.Result is { } result) {
                scrollSelection = keyboardMoved;
                if (firstResult) {
                    FirstResultCenter = ImGui.GetCursorScreenPos() + new Vector2(width / 2, 38 * scale);
                    firstResult = false;
                }
                DrawRow(result, i, config, scale, width, browse: true);
                continue;
            }
            ImGui.PushID(item.Id);
            var position = ImGui.GetCursorScreenPos();
            var clicked = ChromeControls.Button("##zone", new Vector2(width, 42 * scale));
            if (keyboardMoved && i == browserSelection)
                UiMotion.ScrollToItem(resultsScrollId);
            if (!ImGui.IsItemVisible()) {
                ImGui.PopID();
                continue;
            }
            var list = ImGui.GetWindowDrawList();
            PaletteRowDrawing.Background(list, position, new(width, 42 * scale), config.AccentColor,
                i == browserSelection, ImGui.IsItemHovered(), scale);
            ChromeControls.Feedback(list, position, position + new Vector2(width, 42 * scale),
                fill: false, scale: scale);
            GratisIcons.Draw(list, position + new Vector2(16, 21) * scale,
                !item.More && openZones.Contains(item.Zone.MapId) ? GratisIcons.Minus : GratisIcons.Plus,
                GratisTheme.Secondary, 12 * scale);
            PaletteRowDrawing.TextPair(list, position + new Vector2(32, 13) * scale, width - 44 * scale,
                item.Label, item.More ? "" : rowNames.Count(item.Zone.Places.Length, scopes[scope]), scale, rowNames);
            if (ImGui.IsItemHovered() && !keyboardMoved && ImGui.GetIO().MouseDelta.LengthSquared() > 0)
                browserSelection = i;
            ImGui.PopID();
            if (clicked) {
                browserSelection = i;
                ToggleZone(item);
            }
        }
    }

    private static readonly (string Title, string Compact, string Query, uint Icon)[] NearbyCards = [
        ("Nearest aetheryte", "Aetheryte", "aetheryte", 60453),
        ("Nearest market board", "Market board", "market board", 60460),
        ("Nearest inn", "Inn", "inn", 60436),
    ];

    private PlaceResult?[] FindNearby() {
        var entries = source.Entries.Concat(MapDrawContext.Current.MarkerTargets.Entries).ToArray();
        var cards = new PlaceResult?[NearbyCards.Length];
        nearbyTitles = new string?[NearbyCards.Length];
        for (var i = 0; i < NearbyCards.Length; i++) {
            if (NearestPlaces.Find(entries, NearbyCards[i].Query, context, source.Access, showUnattuned)
                is not { Length: > 0 } found)
                continue;
            cards[i] = found[0];
            nearbyTitles[i] = i == 0 && found[0].Place.Kind == PlaceKind.Marker
                ? NearestShard(entries, found[0].Place, 40) : i == 1 ? NearestShard(entries, found[0].Place, 150) : null;
        }
        return cards;
    }

    private static string? NearestShard(PlaceEntry[] entries, PlaceEntry place, float within) {
        if (place.World is not { } at)
            return null;
        string? name = null;
        foreach (var candidate in entries) {
            if (candidate.Kind != PlaceKind.Aetheryte || candidate.MapId != place.MapId
                || candidate.World is not { } position)
                continue;
            var distance = Vector2.Distance(at, position);
            if (distance >= within)
                continue;
            within = distance;
            name = candidate.Name;
        }
        return name;
    }

    private bool DrawNearby(MapDrawingConfig config, float scale, int columns, float width) {
        var start = ImGui.GetCursorScreenPos();
        var gap = GratisTheme.Gap * scale;
        var shown = Enumerable.Range(0, NearbyCards.Length).Where(i => nearby[i].HasValue).ToArray();
        columns = Math.Max(1, Math.Min(columns, shown.Length));
        var cardSize = new Vector2((width - (columns - 1) * gap) / columns, (PanelSearch ? 44 : NearbyCardHeight) * scale);
        for (var slot = 0; slot < shown.Length; slot++) {
            var i = shown[slot];
            var position = start + new Vector2(slot % columns * (cardSize.X + gap),
                slot / columns * (cardSize.Y + gap));
            ImGui.SetCursorScreenPos(position);
            var found = nearby[i];
            ImGui.PushID(HashCode.Combine(i, found?.Place.InteractionId));
            var clicked = ImGui.InvisibleButton("##card", cardSize);
            var hovered = ImGui.IsItemHovered();
            if (ImGui.IsItemVisible()) {
                UiMotion.ItemId("##card");
                using var control = UiMotion.Control(ImGui.GetWindowDrawList(), position, position + cardSize);
                var text = found is { } result ? rowNames.Text(result, results) : default;
                DrawCard(found?.Place, nearbyTitles[i] ?? found?.Place.Name ?? NearbyCards[i].Title,
                    PanelSearch ? NearbyCards[i].Compact : NearbyCards[i].Title, GratisTheme.Transport,
                    text.Detail, position, cardSize, hovered, config, scale,
                    trailing: text.Distance, iconId: NearbyCards[i].Icon, slide: false);
            }
            ImGui.PopID();
            if (!clicked || found is not { } target)
                continue;
            Activate(target.Place);
            return true;
        }
        ImGui.SetCursorScreenPos(start + new Vector2(0, (shown.Length + columns - 1) / columns * (cardSize.Y + gap)));
        ImGui.Dummy(Vector2.Zero);
        return false;
    }

    private void DrawRecent(MapDrawingConfig config, float scale) {
        var visited = source.Entries.Where(p => recent.ContainsKey(p.Id)).OrderByDescending(p =>
            recent[p.Id]).Take(2).ToArray();
        if (visited.Length > 0)
            Section("Recently visited", scale, GratisIcons.Repeat);
        foreach (var place in visited)
            DrawQuickPlace(new(place, 0, source.Access(place),
                place.MapId == context.MapId && context.Player is { } player && place.World is { } world
                    ? Vector2.Distance(player, world) : null),
                place.Name, config, scale);
        if (recentQueries.Count > 0) {
            Section("Recent searches", scale, GratisIcons.Search);
            foreach (var text in recentQueries.Take(3))
                if (ChromeControls.TextButton(text, new Vector2(-1, GratisTheme.ControlHeight * scale)))
                    SetQuery(text);
        }
    }

    private static void Section(string label, float scale, char icon) =>
        SectionHeader.Draw(label, SectionFaces.Palette, scale, icon);

    private void DrawQuickPlace(PlaceResult result, string title, MapDrawingConfig config, float scale) {
        var position = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        ImGui.PushID(result.Place.InteractionId);
        if (ImGui.InvisibleButton("##quick", new Vector2(width, 60 * scale)))
            Activate(result.Place);
        var list = ImGui.GetWindowDrawList();
        if (ImGui.IsItemHovered())
            list.AddRectFilled(position, position + new Vector2(width, 60 * scale),
                ImGui.GetColorU32(config.AccentColor with { W = .1f }), GratisTheme.Radius.Control * scale);
        var icon = width >= 145 * scale;
        if (icon) {
            list.AddCircleFilled(position + new Vector2(22, 29) * scale, 19 * scale,
                ImGui.GetColorU32(GratisTheme.Transport with { W = .09f }));
            DrawKindIcon(result.Place, list, position + new Vector2(22, 29) * scale, 18 * scale);
        }
        var text = rowNames.Text(result, results);
        var left = icon ? 52 : 8;
        var available = width - (icon ? 64 : 16) * scale;
        var cut = PaletteRowDrawing.TextPair(list, position + new Vector2(left, 8) * scale, available,
            title, text.Distance, scale, rowNames, compact: text.CompactName);
        cut |= PaletteRowDrawing.TextPair(list, position + new Vector2(left, 33) * scale, available,
            text.Detail, text.Expansion, scale, rowNames, secondary: true);
        if (cut && ImGui.IsItemHovered())
            placeTooltip.Show(title, text.Detail, text.Expansion);
        ImGui.PopID();
    }

    private void DrawCard(PlaceEntry? place, string title, string tag, Vector4 accent, string subtitle, Vector2 min,
        Vector2 size, bool active, MapDrawingConfig config, float scale, bool expansionCard = false, string trailing = "",
        uint iconId = 0, bool slide = true) {
        var list = ImGui.GetWindowDrawList();
        var max = min + size;
        if (PanelSearch) {
            var width = size.X - 16 * scale;
            var primary = expansionCard ? title : tag;
            var detail = expansionCard ? subtitle : title;
            var selected = active && expansionCard;
            PaletteRowDrawing.Background(list, min, size, config.AccentColor, selected, ImGui.IsItemHovered(), scale);
            ChromeControls.Feedback(list, min, max, fill: false, scale: scale);
            if (selected)
                list.AddRect(min + new Vector2(scale), max - new Vector2(scale), ImGui.GetColorU32(GratisTheme.Crystal),
                    GratisTheme.Radius.Control * scale, ImDrawFlags.None, scale);
            var cut = PaletteRowDrawing.TextPair(list, min + new Vector2(8, 5) * scale, width, primary, trailing,
                scale, rowNames);
            cut |= PaletteRowDrawing.TextPair(list, min + new Vector2(8, 24) * scale, width, detail, "",
                scale, rowNames, secondary: true);
            if (cut && ImGui.IsItemHovered())
                placeTooltip.Show(primary, detail, trailing);
            return;
        }
        if (place != null && (iconId == 0 || config.PaletteImagery && source.Image(place).Ready))
            DrawArt(place, min, size, config, scale, GratisTheme.Radius.Card * scale, !expansionCard);
        else {
            var top = ImGui.GetColorU32(accent with { X = accent.X * .25f, Y = accent.Y * .25f, Z = accent.Z * .25f });
            var bottom = ImGui.GetColorU32(Vector4.Lerp(GratisTheme.Surface with { W = 1 }, accent, .4f));
            RoundedArtwork.Gradient(list, min, max, top, bottom, GratisTheme.Radius.Card * scale);
            if (iconId != 0 && MapDrawContext.Current.GetIcon(iconId) is { Size.X: > 0 } icon) {
                var extent = MathF.Min(size.X, size.Y) * .42f;
                var center = min + new Vector2(size.X / 2, size.Y * .38f);
                var half = new Vector2(extent) / 2;
                list.AddImage(icon.Handle, center - half, center + half);
            }
        }
        RoundedArtwork.Gradient(list, min + size * new Vector2(0, .22f), max, 0, 0xf5101012,
            GratisTheme.Radius.Card * scale, ImDrawFlags.RoundCornersBottom);
        if (tag.Length > 0)
            using (MapDrawContext.Current.GetChromeFont(GratisTheme.SmallTextSize * scale, ChromeFontRole.Chip)?.Push()) {
                var label = TextDrawing.Measure(tag);
                var pill = min + new Vector2(10, 10) * scale;
                var pillSize = label + new Vector2(16, 8) * scale;
                list.AddRectFilled(pill, pill + pillSize, ImGui.GetColorU32(new Vector4(0, 0, 0, .72f)),
                    GratisTheme.Radius.Pill(pillSize));
                TextDrawing.Draw(list, pill + new Vector2(8, 4) * scale, ImGui.GetColorU32(GratisTheme.Primary), tag);
            }
        float titleHeight, subtitleHeight;
        using (MapDrawContext.Current.GetChromeFont(GratisTheme.TextSize * scale, ChromeFontRole.Body)?.Push())
            titleHeight = ImGui.GetTextLineHeight();
        using (MapDrawContext.Current.GetChromeFont(GratisTheme.SmallTextSize * scale, ChromeFontRole.Body)?.Push())
            subtitleHeight = ImGui.GetTextLineHeight();
        var subtitleTop = size.Y - 12 * scale - subtitleHeight;
        list.PushClipRect(min + new Vector2(12 * scale, 0), max - new Vector2(10 * scale, 0), true);
        var titleTop = subtitle.Length > 0 || trailing.Length > 0 ? subtitleTop - 2 * scale - titleHeight
            : size.Y - 12 * scale - titleHeight;
        PaletteRowDrawing.TextPair(list, min + new Vector2(12 * scale, titleTop), size.X - 24 * scale, title, "", scale,
            rowNames);
        PaletteRowDrawing.TextPair(list, min + new Vector2(12 * scale, subtitleTop),
            size.X - 24 * scale, subtitle, trailing, scale, rowNames, secondary: true,
            keepTrailing: !expansionCard);
        list.PopClipRect();
        if (expansionCard && place != null) {
            var crest = source.Crest(place);
            if (crest.Ready) {
                var crestSize = new Vector2(crest.Width, crest.Height)
                    * (28 * scale / Math.Max(crest.Width, crest.Height));
                var crestMin = min + new Vector2(12 * scale, titleTop - 8 * scale - crestSize.Y);
                list.AddImage(crest.Handle, crestMin, crestMin + crestSize);
            }
        }
        var opacity = UiMotion.Value(ImGui.GetID("##browser-accent"), 7, active ? 1 : 0, initial: 0);
        if (opacity > .001f) {
            var indicator = active && slide ? UiMotion.Selection(selectionMotionKey, min) : min;
            list.AddRect(indicator, indicator + size, ImGui.GetColorU32(accent with { W = opacity }),
                GratisTheme.Radius.Card * scale, 0, 1.5f * scale);
        }
    }

    public static Vector4 ExpansionAccent(uint id) => id switch {
        0 => GratisTheme.WarmAccent,
        1 => GratisTheme.Crystal,
        2 => new(.85f, .24f, .30f, 1),
        3 => GratisTheme.Link,
        4 => Vector4.Lerp(GratisTheme.Service, GratisTheme.Transport, .5f),
        5 => GratisTheme.Objective,
        _ => GratisTheme.Transport,
    };

    private void DrawArt(PlaceEntry place, Vector2 min, Vector2 size, MapDrawingConfig config, float scale, float radius,
        bool kindIcon = true) {
        var list = ImGui.GetWindowDrawList();
        var image = config.PaletteImagery ? source.Image(place) : default;
        if (image.Ready) {
            var sourceAspect = (float)image.Width / image.Height;
            var targetAspect = size.X / size.Y;
            var uvSize = sourceAspect > targetAspect ? new Vector2(targetAspect / sourceAspect, 1)
                : new Vector2(1, sourceAspect / targetAspect);
            var uvMin = (Vector2.One - uvSize) / 2;
            list.AddImageRounded(image.Handle, min, min + size, uvMin, uvMin + uvSize, 0xffffffff, radius);
        }
        else {
            var accent = ExpansionAccent(place.Expansion);
            var top = ImGui.GetColorU32(accent with { X = accent.X * .25f, Y = accent.Y * .25f, Z = accent.Z * .25f });
            var bottom = ImGui.GetColorU32(Vector4.Lerp(GratisTheme.Surface with { W = 1 }, accent, .4f));
            RoundedArtwork.Gradient(list, min, min + size, top, bottom, radius);
            if (config.PaletteImagery) {
                var seed = image.Seed != 0 ? image.Seed : place.MapId + place.Expansion * 31;
                list.PushClipRect(min, min + size, true);
                list.AddCircleFilled(min + size * new Vector2(.75f, .28f), MathF.Min(size.X, size.Y) * .12f,
                    ImGui.GetColorU32(accent with { W = .22f }), 32);
                for (var ridge = 0; ridge < 7; ridge++) {
                    var x = min.X + size.X * (ridge - 1) / 5;
                    var y = min.Y + size.Y * (.28f + ((seed + (uint)ridge * 17) % 31) / 100f);
                    RoundedArtwork.Triangle(list, min, min + size, radius,
                        new(x - size.X * .35f, min.Y + size.Y), new(x + size.X * .16f, y),
                        new(x + size.X * .65f, min.Y + size.Y),
                        ImGui.GetColorU32(Vector4.Lerp(accent, GratisTheme.Surface with { W = 1 },
                            .60f + ridge * .04f)));
                }
                list.PopClipRect();
            }
        }
        if (kindIcon)
            DrawKindIcon(place, list, min + new Vector2(size.X - 18 * scale, 19 * scale), 15 * scale);
    }

    private static char KindIcon(PlaceEntry place) => place.Kind switch {
        PlaceKind.Aetheryte => place.IsShard ? GratisIcons.Repeat : GratisIcons.Sparkles,
        PlaceKind.Zone => GratisIcons.Compass,
        PlaceKind.Quest => GratisIcons.BookOpen,
        PlaceKind.Flag => GratisIcons.Flag,
        PlaceKind.Pin => GratisIcons.MapPin,
        PlaceKind.Action => GratisIcons.LocateFixed,
        _ => GratisIcons.MapPin,
    };

    private static void DrawKindIcon(PlaceEntry place, ImDrawListPtr list, Vector2 center, float size) {
        if (place.Kind == PlaceKind.Quest) {
            var gold = ImGui.GetColorU32(GratisTheme.Objective);
            list.AddQuad(center - new Vector2(0, size * .52f), center + new Vector2(size * .4f, 0),
                center + new Vector2(0, size * .52f), center - new Vector2(size * .4f, 0), gold, 1.2f);
            list.AddLine(center - new Vector2(0, size * .23f), center + new Vector2(0, size * .08f), gold, 1.5f);
            list.AddCircleFilled(center + new Vector2(0, size * .25f), 1.1f, gold, 8);
            return;
        }
        if (place.Kind != PlaceKind.Aetheryte) {
            GratisIcons.Draw(list, center, KindIcon(place), GratisTheme.Primary, size);
            return;
        }
        var colour = ImGui.GetColorU32(GratisTheme.Transport);
        var top = center - new Vector2(0, size * .55f);
        var bottom = center + new Vector2(0, size * .55f);
        var left = center - new Vector2(size * .27f, 0);
        var right = center + new Vector2(size * .27f, 0);
        list.AddQuadFilled(top, right, bottom, left, ImGui.GetColorU32(GratisTheme.Transport with { W = .18f }));
        list.AddQuad(top, right, bottom, left, colour, 1.1f);
        list.AddLine(top, bottom, colour);
        list.AddLine(left, center + new Vector2(0, size * .15f), colour);
        list.AddLine(right, center + new Vector2(0, size * .15f), colour);
    }
}
