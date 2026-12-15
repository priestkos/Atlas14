using System;
using System.Numerics;
using Gratis.Controllers;
#if GRATIS_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Gratis.Rendering;

public sealed partial class PaletteOverlay {
    private static string PlaceStatus(PlaceResult result) {
        if (result.Place.Kind != PlaceKind.Aetheryte)
            return result.Place.Kind == PlaceKind.Action ? "Action" : "";
        if (result.Place.IsShard) return "Aethernet";
        return result.Access.Attuned ? "Attuned" : "Not yet attuned";
    }

    private readonly PlaceTooltip placeTooltip = new();
    private const float PanelHeight = 740;
    private readonly record struct QuestChipPlacement(int Row, float X, float Width);
    private uint selectionMotionKey, resultsScrollId;
    public void Draw(MapDrawingConfig config) {
        using var benchmark = BenchmarkProbe.Measure(BenchmarkSection.Palette);
        ConfirmationCenter = default;
        if (!config.IsGratis || !config.Palette)
            return;
        var alpha = UiMotion.Visibility(ImGui.GetID("##palette-motion"), IsOpen);
        if (alpha <= .001f && !IsOpen)
            return;
        Search(config);
        if (confirming is { } quote && (!config.PaletteTeleportButton || !QuoteCurrent(quote)))
            ExpireQuote();
        var scale = GratisTheme.ChromeScale;
        var (min, max) = ChromeLayout.SafeBounds();
        var card = LocationMenuDrawing.CardBounds;
        var anchorBottom = FieldBounds.Z > FieldBounds.X ? FieldBounds.W : MapToolbarDrawing.LastBounds.W;
        if (!PanelSearch && card.Z > card.X && card.Y < anchorBottom && card.W > min.Y)
            min.Y = MathF.Min(max.Y, MathF.Max(min.Y, card.W + GratisTheme.Gap * GratisTheme.ChromeScale));
        if (PanelSearch && (max.X - min.X < 120 * scale || max.Y - min.Y < 140 * scale))
            (min, max) = ChromeLayout.CompactBounds();
        var area = max - min;
        var questMaxHeight = area.Y / 3;
        var questHeight = PlaceSearch.Parse(query, scopes[scope]).Scope == PlaceKind.Quest
            ? QuestChips(config, scale, MathF.Min(940 * scale, area.X - 2 * GratisTheme.Gap * scale)
                - 2 * GratisTheme.Inset * scale, false, questMaxHeight) + GratisTheme.Gap * scale : 0;
        var size = Vector2.Min(new Vector2(940 * scale, PanelHeight * scale + questHeight),
            Vector2.Max(Vector2.One, area - new Vector2(PanelSearch ? 0 : GratisTheme.Gap * 2 * scale)));
        var anchor = FieldBounds.Z > FieldBounds.X ? FieldBounds : MapToolbarDrawing.LastBounds;
        if (PanelSearch) {
            PanelMin = TextDrawing.Snap((min + max - size) / 2);
            PanelMax = PanelMin + size;
        }
        else {
            var bounds = ChromePopoverMath.Place(anchor, size, min, max, GratisTheme.Gap * scale);
            PanelMin = new(bounds.X, bounds.Y);
            PanelMax = new(bounds.Z, bounds.W);
        }
        size = PanelMax - PanelMin;
        if (size.X < (PanelSearch ? 72 : 100) * scale || size.Y < 64 * scale)
            return;
        using var font = MapDrawContext.Current.GetChromeFont((GratisTheme.TextSize + 2) * scale,
            ChromeFontRole.Body)?.Push();
        var list = ImGui.GetWindowDrawList();
        list.AddRectFilled(PanelMin + new Vector2(0, 7 * scale), PanelMax + new Vector2(0, 7 * scale),
            ImGui.GetColorU32(new Vector4(0, 0, 0, .25f)), GratisTheme.Radius.Popup * scale);
        ImGui.SetCursorScreenPos(PanelMin);
        var promptOnly = confirming != null && size.Y < 170 * scale;
        var tightPanel = PanelSearch && (size.X < 140 * scale || size.Y < 170 * scale);
        var inset = tightPanel ? GratisTheme.Grid : GratisTheme.Inset;
        var spacing = tightPanel ? GratisTheme.Grid : GratisTheme.Gap;
        var fieldHeight = PanelSearch && !promptOnly ? (tightPanel ? 24 : GratisTheme.ControlHeight) * scale : 0;
        var shortSearch = size.Y - fieldHeight < (Home ? 84 : 118) * scale && (PanelSearch || !Home);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(inset, promptOnly ? GratisTheme.Grid : inset) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(spacing) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(12, 9) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, GratisTheme.Radius.Control * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, 4 * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarRounding, GratisTheme.Radius.Pill(new Vector2(4 * scale)));
        ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding, GratisTheme.Radius.Inner(GratisTheme.Radius.Control * scale, 2 * scale));
        ImGui.PushStyleColor(ImGuiCol.Text, GratisTheme.Primary);
        ImGui.PushStyleColor(ImGuiCol.TextDisabled, GratisTheme.Secondary);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.FrameBg, new Vector4(1, 1, 1, .055f));
        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(1, 1, 1, .055f));
        try {
            if (BeginChild("##place-palette", size, ImGuiWindowFlags.NoBackground
                    | ImGuiWindowFlags.NoScrollbar
                    | ImGuiWindowFlags.NoScrollWithMouse
                    | (IsOpen ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoInputs))) {
                var surface = ImGui.GetWindowDrawList();
                using var reveal = UiMotion.RevealHeight(surface, PanelMin, PanelMax, alpha);
                using var panelMotion = new UiMotion.VisualScope(surface, PanelMin, alpha,
                    UiMotion.Full ? new Vector2(0, (1 - alpha) * 6 * scale) : Vector2.Zero,
                    UiMotion.Full ? .97f + .03f * alpha : 1);
                ImGui.BeginDisabled(!IsOpen);
                surface.PushClipRect(PanelMin, PanelMax, false);
                MapWindowDrawing.DrawSurface(surface, PanelMin, PanelMax, GratisTheme.Radius.Popup * scale,
                    surfaceOpacity: 1);
                surface.PopClipRect();
                if (fieldHeight > 0 && shortSearch) {
                    var index = Array.IndexOf(scopes, PlaceSearch.Parse(query, scopes[scope]).Scope);
                    if (ChromeControls.IconButton("##scope-cycle", ScopeGlyph(index), cycleHints[index],
                        new(24 * scale, fieldHeight), scale, selected: index > 0, iconColor: GratisTheme.Primary))
                        ChangeScope((index + (ImGui.GetIO().KeyShift ? scopes.Length - 1 : 1)) % scopes.Length);
                    ImGui.SameLine(0, GratisTheme.Grid * scale);
                }
                if (fieldHeight > 0)
                    DrawInline(ImGui.GetCursorScreenPos(), new Vector2(ImGui.GetContentRegionAvail().X, fieldHeight));
                if (IsOpen && !promptOnly && ImGui.IsKeyPressed(ImGuiKey.Tab, false)) {
                    var current = Array.IndexOf(scopes, PlaceSearch.Parse(query, scopes[scope]).Scope);
                    ChangeScope((current + (ImGui.GetIO().KeyShift ? scopes.Length - 1 : 1)) % scopes.Length);
                }
                if (!promptOnly && !shortSearch)
                    DrawScopes(config, scale);
                Search(config);
                Array.Clear(questChipBounds);
                if (!promptOnly && !shortSearch && PlaceSearch.Parse(query, scopes[scope]).Scope == PlaceKind.Quest)
                    QuestChips(config, scale, ImGui.GetContentRegionAvail().X, true,
                        MathF.Min(questMaxHeight, ImGui.GetContentRegionAvail().Y / 2));
                Search(config);
                var available = ImGui.GetContentRegionAvail();
                var target = confirming;
                var notice = message;
                var footer = MeasureFooter(available, scale);
                var showResults = !promptOnly && (target == null || available.Y - footer.Height >= 52 * scale);
                var shown = UiMotion.Page("##palette-page", viewRevision, out var viewAlpha, out var viewInput);
                var outgoing = shown != viewRevision;
                var tightRows = tightPanel || !Home && (size.X < 400 * scale || size.Y < 180 * scale);
                if (tightRows)
                    ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
                if (showResults && BeginChild("##place-results", new Vector2(0, MathF.Max(1, available.Y - footer.Height)),
                    ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoScrollWithMouse | (IsOpen && viewInput
                        ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoInputs))) {
                    var reset = resetBrowserScroll && Home && IsOpen && !outgoing;
                    var navigating = IsOpen && !outgoing && (ImGui.IsKeyPressed(ImGuiKey.Home)
                        || ImGui.IsKeyPressed(ImGuiKey.End) || ImGui.IsKeyPressed(ImGuiKey.PageDown)
                        || ImGui.IsKeyPressed(ImGuiKey.PageUp) || ImGui.IsKeyPressed(ImGuiKey.DownArrow)
                        || ImGui.IsKeyPressed(ImGuiKey.UpArrow) || ImGui.IsKeyPressed(ImGuiKey.Enter, false));
                    resultsScrollId = UiMotion.ScrollList(reset, interrupt: navigating);
                    scrollSelection |= navigating;
                    submitResult = false;
                    if (reset)
                        resetBrowserScroll = false;
                    using var revealRows = UiMotion.RevealHeight(ImGui.GetWindowDrawList(), PanelMin, PanelMax, alpha);
                    selectionMotionKey = ImGui.GetID("##palette-selection");
                    using var resultsMotion = UiMotion.Surface("##results-motion", ImGui.GetWindowPos(), IsOpen);
                    using var pageMotion = new UiMotion.VisualScope(ImGui.GetWindowDrawList(), ImGui.GetWindowPos(),
                        viewAlpha, UiMotion.Full ? new Vector2((1 - viewAlpha) * 6 * scale, 0) : Vector2.Zero);
                    var currentResults = results;
                    var currentExpansions = expansions;
                    var currentBrowserZones = browserZones;
                    var currentExpansion = expansion;
                    var currentScope = scope;
                    var currentOpen = IsOpen;
                    if (outgoing) {
                        results = previousResults;
                        expansions = previousExpansions;
                        browserZones = previousBrowserZones;
                        expansion = previousExpansion;
                        scope = previousScope;
                        IsOpen = false;
                    }
                    ImGui.PushID(shown);
                    if (outgoing ? previousHome : Home)
                        using (BenchmarkProbe.Measure(BenchmarkSection.PaletteRows))
                            DrawBrowser(config, scale);
                    else {
                        if (IsOpen)
                            NavigateResults(size, scale);
                        if (results.Length == 0) {
                            EmptyState.Draw(source.Building ? "Loading places..." : "No places found",
                                EmptyFaces.PaletteSearch);
                        }
                        for (var i = 0; i < results.Length; i++)
                            DrawRow(results[i], i, config, scale, size.X);
                    }
                    ImGui.PopID();
                    if (outgoing) {
                        results = currentResults;
                        expansions = currentExpansions;
                        browserZones = currentBrowserZones;
                        expansion = currentExpansion;
                        scope = currentScope;
                        IsOpen = currentOpen;
                    }
                    if (!outgoing)
                        scrollSelection = false;
                }
                if (showResults)
                    ImGui.EndChild();
                if (tightRows)
                    ImGui.PopStyleVar();
                if (footer.Height > 0 && ReferenceEquals(target, confirming) && notice == message) {
                    if (showResults && footer.Height > 20 * scale)
                        ImGui.Separator();
                    DrawFooter(footer, scale);
                }
                ImGui.EndDisabled();
            }
            ImGui.EndChild();
        }
        finally { ImGui.PopStyleColor(5); ImGui.PopStyleVar(7); }
    }

    private static char ScopeGlyph(int index) => index switch {
        0 => GratisIcons.LayoutGrid,
        1 => GratisIcons.Sparkles,
        2 => GratisIcons.Compass,
        3 => GratisIcons.BookOpen,
        _ => GratisIcons.MapPin
    };

    private void DrawScopes(MapDrawingConfig config, float scale) {
        using var font = MapDrawContext.Current.GetChromeFont(GratisTheme.TextSize * scale, ChromeFontRole.Chip)?.Push();
        var effective = PlaceSearch.Parse(query, scopes[scope]).Scope;
        var available = ImGui.GetContentRegionAvail().X;
        var gap = (available < 152 * scale ? GratisTheme.Grid : GratisTheme.Gap) * scale;
        var minimum = scopes.Length * 24 * scale + (scopes.Length - 1) * gap;
        if (available < minimum) {
            var extra = MathF.Min((minimum - available) / 2, MathF.Max(0, ImGui.GetStyle().WindowPadding.X - GratisTheme.Grid * scale));
            ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() - new Vector2(extra, 0));
            available += 2 * extra;
        }
        if (available < minimum - 1) {
            var index = Array.IndexOf(scopes, effective);
            var label = ChromeControls.FitLabel(labels[index], available - ChipFaces.Regular.WidthPadding * scale);
            if (SegmentedChip.Draw("##scope-cycle", label, true,
                new(ChipFaces.Regular, config.AccentColor, new(available, ChipFaces.Regular.Height * scale),
                    scale, Icon: GratisIcons.Repeat, Tooltip: cycleHints[index])))
                ChangeScope((index + (ImGui.GetIO().KeyShift ? scopes.Length - 1 : 1)) % scopes.Length);
            return;
        }
        var required = (scopes.Length - 1) * gap;
        foreach (var label in labels)
            required += ImGui.CalcTextSize(label).X + ChipFaces.Regular.WidthPadding * scale;
        var compact = available < required;
        var width = (available - (scopes.Length - 1) * gap) / scopes.Length;
        for (var i = 0; i < scopes.Length; i++) {
            if (i > 0)
                ImGui.SameLine(0, gap);
            var label = compact ? i == 0 ? "All" : "" : labels[i];
            var chipWidth = compact ? width : ImGui.CalcTextSize(label).X + ChipFaces.Regular.WidthPadding * scale;
            var glyph = compact && i == 0 ? '\0' : ScopeGlyph(i);
            if (SegmentedChip.Draw(scopeIds[i], label, effective == scopes[i],
                new(ChipFaces.Regular, config.AccentColor,
                    new(MathF.Max(1, chipWidth), ChipFaces.Regular.Height * scale), scale,
                    Icon: glyph, Centered: compact, Tooltip: labels[i])))
                ChangeScope(i);
        }
    }

    private const string ConfirmLabel = "Confirm teleport";
    private static readonly ActionProfile CompactConfirm = ActionFaces.PrimaryTravel with {
        Label = ActionLabel.Center, IconSize = 0, WidthPadding = 16,
    };
    private readonly record struct FooterLayout(float Height, float ButtonWidth = 0, float TextHeight = 0,
        bool Stacked = false);

    private FooterLayout MeasureFooter(Vector2 available, float scale) {
        if (confirming is not { } quote)
            return new(message.Length == 0 ? 0 : available.Y >= 80 * scale ? 44 * scale : 16 * scale);
        using var font = MapDrawContext.Current.GetChromeFont(GratisTheme.SmallTextSize * scale,
            ChromeFontRole.Body)?.Push();
        var buttonWidth = ImGui.CalcTextSize(ConfirmLabel).X + ActionFaces.PrimaryTravel.WidthPadding * scale;
        var line = TextDrawing.Measure(quote.Detail);
        var stacked = buttonWidth + GratisTheme.Gap * scale + line.X > available.X;
        if (stacked)
            line = TextDrawing.Measure(quote.Detail, available.X);
        var extra = stacked ? line.Y + GratisTheme.Grid * scale : 0;
        return new((GratisTheme.ControlHeight + 2 * GratisTheme.Gap) * scale + extra + 2, buttonWidth, line.Y, stacked);
    }

    private void DrawFooter(FooterLayout layout, float scale) {
        using var font = MapDrawContext.Current.GetChromeFont(GratisTheme.SmallTextSize * scale,
            ChromeFontRole.Body)?.Push();
        var room = ImGui.GetContentRegionAvail();
        if (confirming is not { } target) {
            var notice = layout.Height <= 20 * scale && message == ChangedDetails ? "Travel changed" : message;
            var line = ChromeControls.FitLabel(notice, room.X);
            TextDrawing.Draw(ImGui.GetWindowDrawList(), ImGui.GetCursorScreenPos(), ImGui.GetColorU32(GratisTheme.Primary), line);
            ImGui.Dummy(new Vector2(room.X, ImGui.GetTextLineHeight()));
            if (line != message && ImGui.IsItemHovered())
                placeTooltip.Show(message, "", "");
            return;
        }
        ImGui.PushID(target.Target.Id);
        ImGui.PushID(target.Detail);
        if (layout.Stacked && layout.TextHeight + (GratisTheme.Grid + 24) * scale > room.Y) {
            using var scroll = FrameScopes.Child("##quote", room, ImGuiWindowFlags.NoBackground
                | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.AlwaysVerticalScrollbar);
            if (scroll.Visible) {
                UiMotion.ScrollList(resetQuoteScroll);
                if (resetQuoteScroll && ImGui.GetScrollY() > 0)
                    ImGui.SetCursorPosY(ImGui.GetCursorPosY() + ImGui.GetScrollY());
                resetQuoteScroll = false;
                var inner = ImGui.GetContentRegionAvail();
                var wrapped = TextDrawing.Measure(target.Detail, inner.X);
                DrawConfirmation(target, layout with { TextHeight = wrapped.Y }, inner.X,
                    GratisTheme.ControlHeight * scale, scale);
            }
        }
        else
            DrawConfirmation(target, layout, room.X, MathF.Min(GratisTheme.ControlHeight * scale,
                room.Y - (layout.Stacked ? layout.TextHeight + GratisTheme.Grid * scale : 0)), scale);
        ImGui.PopID();
        ImGui.PopID();
    }

    private void DrawConfirmation(TravelQuote target, FooterLayout layout, float width, float height, float scale) {
        var start = ImGui.GetCursorScreenPos();
        var compact = layout.ButtonWidth > width;
        var label = compact ? "Confirm" : ConfirmLabel;
        var face = compact ? CompactConfirm : ActionFaces.PrimaryTravel;
        var above = layout.Stacked ? layout.TextHeight + GratisTheme.Grid * scale : 0;
        if (height < 24 * scale || width < ImGui.CalcTextSize(label).X + face.WidthPadding * scale)
            return;
        start.Y += MathF.Max(0, (ImGui.GetContentRegionAvail().Y - height - above) / 2);
        var textAt = layout.Stacked ? start
            : start + new Vector2(layout.ButtonWidth + GratisTheme.Gap * scale, (height - layout.TextHeight) / 2);
        TextDrawing.Draw(ImGui.GetWindowDrawList(), textAt, ImGui.GetColorU32(GratisTheme.Primary),
            target.Detail, layout.Stacked ? width : 0);
        var min = start + new Vector2(0, above);
        var size = new Vector2(layout.Stacked ? width : layout.ButtonWidth, height);
        var list = ImGui.GetWindowDrawList();
        var clip = list.GetClipRectMin();
        var end = list.GetClipRectMax();
        ImGui.SetCursorScreenPos(min);
        var ready = ImGui.GetTime() >= target.ReadyAt && UiMotion.BackdropAlpha >= .9f
            && min.X >= clip.X - 1 && min.Y >= clip.Y - 1
            && min.X + size.X <= end.X + 1 && min.Y + size.Y <= end.Y + 1;
        var clicked = ActionButton.Draw(ConfirmLabel, label, new(face, Icon: GratisIcons.Compass,
            Enabled: ready, Size: size));
        ConfirmationCenter = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        if (clicked && ready && IsOpen)
            Teleport(target.Selection, true);
    }

    private float QuestChips(MapDrawingConfig config, float scale, float width, bool draw, float maxHeight) {
        var height = ChipFaces.Compact.Height * scale;
        if (MathF.Ceiling(height) > maxHeight)
            return 0;
        using var font = MapDrawContext.Current.GetChromeFont(GratisTheme.TextSize * scale,
            ChromeFontRole.Chip)?.Push();
        var gap = GratisTheme.Grid * scale;
        var rowStep = height + gap;
        Span<QuestChipPlacement> placements = stackalloc QuestChipPlacement[questFilters.Length];
        var rows = LayoutQuestChips(placements, width, gap, scale);
        var visibleRows = Math.Clamp((int)MathF.Floor((MathF.Floor(maxHeight) + gap) / rowStep), 1, rows);
        var visibleHeight = visibleRows * rowStep - gap;
        if (!draw)
            return visibleHeight;
        if (visibleRows == rows) {
            var start = ImGui.GetCursorScreenPos();
            DrawQuestChips(config, scale, placements, start, height, rowStep, 0, rows);
            ImGui.SetCursorScreenPos(start + new Vector2(0, visibleHeight));
            ImGui.Dummy(Vector2.Zero);
            return visibleHeight;
        }

        rows = LayoutQuestChips(placements, MathF.Floor(width) - ImGui.GetStyle().ScrollbarSize, gap, scale);
        ImGui.SetNextWindowContentSize(new Vector2(0, MathF.Ceiling(rows * rowStep - gap)));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        if (BeginChild("##quest-buckets", new(width, MathF.Ceiling(visibleHeight)),
                ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.AlwaysVerticalScrollbar)) {
            var scroll = ImGui.GetScrollY();
            var firstRow = Math.Clamp((int)MathF.Round(scroll / rowStep), 0, rows - visibleRows);
            var start = ImGui.GetCursorScreenPos() + new Vector2(0, scroll);
            DrawQuestChips(config, scale, placements, start, height, rowStep, firstRow, visibleRows);
        }
        ImGui.EndChild();
        ImGui.PopStyleVar();
        return visibleHeight;
    }

    private int LayoutQuestChips(Span<QuestChipPlacement> placements, float width, float gap, float scale) {
        width = MathF.Max(1, width);
        var x = 0f;
        var row = 0;
        for (var i = 0; i < questFilters.Length; i++) {
            if (i > 0 && questCounts[i] == 0) {
                placements[i] = default;
                continue;
            }
            var label = questChipLabels[i].Label(questLabels[i], questCounts[i]);
            var chipWidth = MathF.Min(width, TextDrawing.Measure(label).X + ChipFaces.Compact.WidthPadding * scale);
            if (x > 0 && x + chipWidth > width) {
                x = 0;
                row++;
            }
            placements[i] = new(row, x, chipWidth);
            x += chipWidth + gap;
        }
        return row + 1;
    }

    private void DrawQuestChips(MapDrawingConfig config, float scale, ReadOnlySpan<QuestChipPlacement> placements,
        Vector2 start, float height, float rowStep, int firstRow, int visibleRows) {
        for (var i = 0; i < placements.Length; i++) {
            var placement = placements[i];
            var row = placement.Row - firstRow;
            if (placement.Width <= 0 || row < 0 || row >= visibleRows)
                continue;
            ImGui.SetCursorScreenPos(start + new Vector2(placement.X, row * rowStep));
            var label = questChipLabels[i].Label(questLabels[i], questCounts[i]);
            if (SegmentedChip.Draw(questChipIds[i], label, questFilter == i,
                new(ChipFaces.Compact, config.AccentColor, new(placement.Width, height), scale,
                    LabelCache: questChipLabels[i]))) {
                questFilter = i;
                focusSearch = true;
            }
            var min = ImGui.GetItemRectMin();
            var max = ImGui.GetItemRectMax();
            questChipBounds[i] = new(min.X, min.Y, max.X, max.Y);
        }
    }

    private void NavigateResults(Vector2 size, float scale) {
        var page = Math.Max(1, (int)((size.Y / scale - 178) / 80));
        var previous = selected;
        if (ImGui.IsKeyPressed(ImGuiKey.DownArrow))
            selected++;
        if (ImGui.IsKeyPressed(ImGuiKey.UpArrow))
            selected--;
        if (ImGui.IsKeyPressed(ImGuiKey.PageDown))
            selected += page;
        if (ImGui.IsKeyPressed(ImGuiKey.PageUp))
            selected -= page;
        if (ImGui.IsKeyPressed(ImGuiKey.Home))
            selected = 0;
        if (ImGui.IsKeyPressed(ImGuiKey.End))
            selected = results.Length - 1;
        selected = Math.Clamp(selected, 0, Math.Max(0, results.Length - 1));
        if (previous != selected) {
            scrollSelection = true;
            confirming = null;
            message = "";
        }
        submitResult = previous == selected && ImGui.IsKeyPressed(ImGuiKey.Enter, false);
    }

    private const float RowActionTop = 21, ResultHeight = 76;
    private static readonly ActionProfile CompactTravel = ActionFaces.Action with {
        Label = ActionLabel.Center, IconSize = 0, WidthPadding = 16,
    };
    private readonly record struct RowAction(string? Label, float Width, bool Stacked, bool Compact);

    private RowAction MeasureTravelAction(PlaceResult result, float width, float scale, bool art) {
        using var font = MapDrawContext.Current.GetChromeFont(GratisTheme.SmallTextSize * scale,
            ChromeFontRole.Chip)?.Push();
        var label = result.Place.IsShard ? "Guide me" : rowNames.ActionLabel(result, results);
        var text = ImGui.CalcTextSize(label).X;
        var required = text + ActionFaces.Action.WidthPadding * scale;
        if (width >= required + (art ? 290 : 185) * scale)
            return new(label, required, false, false);
        var available = width - 2 * GratisTheme.Gap * scale;
        var height = ImGui.GetWindowHeight() - 2 * ImGui.GetStyle().WindowPadding.Y;
        if (height < (ResultHeight + GratisTheme.ControlHeight + GratisTheme.Gap) * scale
            || available < text + CompactTravel.WidthPadding * scale)
            return default;
        return new(label, available, true, available < required);
    }

    private void DrawRow(PlaceResult result, int index, MapDrawingConfig config, float scale, float width,
        bool browse = false) {
        var identity = result.Place.InteractionId;
        ImGui.PushID(identity);
        var start = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        var headerHeight = ResultHeight * scale;
        if (index == 0)
            FirstResultCenter = start + new Vector2(rowWidth / 2, headerHeight / 2);
        var art = config.PaletteImagery && width >= 460 * scale;
        var canTeleport = config.PaletteTeleportButton && confirming?.Target.Id != result.Place.Id
            && result.Place.Kind == PlaceKind.Aetheryte
            && result.Access.Attuned && (!result.Place.IsShard || MapDrawContext.Current.Assistance?.CanOffer(result.Place) == true);
        var action = canTeleport ? MeasureTravelAction(result, rowWidth, scale, art) : default;
        var gap = GratisTheme.Gap * scale;
        var extra = action.Stacked ? (GratisTheme.ControlHeight + GratisTheme.Gap) * scale : 0;
        var rowHeight = headerHeight + extra;
        var buttonWidth = action.Label != null && !action.Stacked ? action.Width + gap : 0;
        var show = ImGui.InvisibleButton("##show", new Vector2(MathF.Max(1, rowWidth - buttonWidth), headerHeight));
        var started = ImGui.IsItemActivated();
        var hovered = ImGui.IsItemHovered();
        if (hovered && !scrollSelection && ImGui.GetIO().MouseDelta.LengthSquared() > 0) {
            if (browse)
                browserSelection = index;
            else
                selected = index;
        }
        var active = index == (browse ? browserSelection : selected);
        if (scrollSelection && active)
            UiMotion.ScrollToItem(resultsScrollId, extra);
        if (!ImGui.IsItemVisible()) {
            if (pressedResult == identity)
                pressedResult = null;
            ImGui.SetCursorScreenPos(start + new Vector2(0, rowHeight + GratisTheme.Grid * scale));
            ImGui.Dummy(Vector2.Zero);
            ImGui.PopID();
            return;
        }
        var list = ImGui.GetWindowDrawList();
        UiMotion.ItemId("##show");
        using var rowMotion = UiMotion.Surface("##row-enter", start, IsOpen, index < 8 ? index * .02f : 0);
        using var control = UiMotion.Control(list, start, start + new Vector2(rowWidth, rowHeight));
        if (active) {
            var highlight = UiMotion.Selection(selectionMotionKey, start);
            list.AddRectFilled(highlight, highlight + new Vector2(rowWidth, rowHeight),
                ImGui.GetColorU32(config.AccentColor with { W = .12f }), GratisTheme.Radius.Control * scale);
        }
        PaletteRowDrawing.Background(list, start, new(rowWidth, rowHeight), config.AccentColor, active, hovered, scale);
        var imageWidth = art ? 90 * scale : 0;
        var icon = rowWidth >= 145 * scale;
        if (imageWidth > 0)
            DrawArt(result.Place, start + new Vector2(6, 6) * scale, new Vector2(imageWidth, headerHeight - 12 * scale),
                config, scale, GratisTheme.Radius.Inner(GratisTheme.Radius.Control * scale, 6 * scale));
        else if (icon)
            DrawKindIcon(result.Place, list, start + new Vector2(21, 26) * scale, GratisTheme.IconSize * scale);
        var top = ImGui.GetWindowHeight() < 40 * scale ? GratisTheme.Grid : 9;
        var textMin = start + new Vector2(imageWidth > 0 ? imageWidth + 18 * scale : (icon ? 40 : 8) * scale, top * scale);
        var aetheryte = result.Place.Kind == PlaceKind.Aetheryte;
        var textMax = start + new Vector2(rowWidth - buttonWidth - (buttonWidth == 0 && icon ? 14 : 8) * scale, headerHeight);
        var text = rowNames.Text(result, results);
        var textWidth = MathF.Max(0, textMax.X - textMin.X);
        var titleVisible = IsOpen && UiMotion.BackdropAlpha >= .9f && textWidth >= 24 * scale
            && textMin.X >= list.GetClipRectMin().X - 1 && textMax.X <= list.GetClipRectMax().X + 1
            && textMin.Y >= list.GetClipRectMin().Y - 1 && textMin.Y + GratisTheme.TextSize * scale <= list.GetClipRectMax().Y + 1;
        MapAssistance.TravelOffer? guide = null;
        var reason = action.Label != null || active && titleVisible && result.Place.IsShard
            ? TravelReason(result.Place, result.Access, out guide) : "";
        if (started)
            pressedResult = titleVisible ? identity : null;
        if (!titleVisible && pressedResult == identity)
            pressedResult = null;
        var buttonAt = start + (action.Stacked ? new Vector2(gap, headerHeight)
            : new Vector2(rowWidth - buttonWidth, RowActionTop * scale));
        var end = list.GetClipRectMax();
        var offerVisible = action.Label == null || buttonAt.X >= list.GetClipRectMin().X - 1
            && buttonAt.Y >= list.GetClipRectMin().Y - 1 && buttonAt.X + action.Width <= end.X + 1
            && buttonAt.Y + GratisTheme.ControlHeight * scale <= end.Y + 1;
        var feeOnly = canTeleport && !result.Place.IsShard && action.Label == null && result.Access.Cost != null;
        var shortFare = feeOnly && end.Y - list.GetClipRectMin().Y < 68 * scale;
        list.PushClipRect(textMin, Vector2.Max(textMin + Vector2.One, textMax), true);
        var showExpansion = !aetheryte && !browse && !rowNames.SharedExpansion(results);
        var muted = Vector4.Lerp(GratisTheme.Secondary, GratisTheme.Primary, active || hovered ? .62f : .32f);
        var nameCut = PaletteRowDrawing.TextPair(list, textMin, textWidth, text.Name,
            text.Distance.Length > 0 ? text.Distance : text.Identifier, scale, rowNames, secondaryInk: muted,
            compact: text.CompactName);
        var detail = text.Detail == text.Name ? "" : text.Detail;
        var detailCut = shortFare ? detail.Length > 0 : PaletteRowDrawing.TextPair(list,
            textMin + new Vector2(0, 23 * scale), textWidth, detail, showExpansion ? text.Expansion : "",
            scale, rowNames, secondary: true, secondaryInk: muted);
        var coordinatesCut = false;
        using (MapDrawContext.Current.GetChromeFont(GratisTheme.SmallTextSize * scale, ChromeFontRole.Body)?.Push()) {
            var status = shortFare ? "" : PlaceStatus(result);
            if (status == "Not yet attuned" && Pill.Measure(status, PillFaces.PaletteRow, scale).X > textWidth)
                status = "Not attuned";
            var pillSize = status.Length > 0 ? Pill.Measure(status, PillFaces.PaletteRow, scale) : Vector2.Zero;
            var besideDetail = aetheryte && TextDrawing.Measure(detail).X + gap + pillSize.X <= textWidth;
            var coordinateWidth = besideDetail || status.Length == 0 ? textWidth : textWidth - pillSize.X - gap;
            var meta = feeOnly ? rowNames.ActionLabel(result, results, feeOnly: true) : text.Coordinates;
            var metaSize = meta.Length > 0 ? TextDrawing.Measure(meta) : Vector2.Zero;
            if (feeOnly && metaSize.X > coordinateWidth) {
                status = "";
                coordinateWidth = textWidth;
            }
            var fits = meta.Length > 0 && metaSize.X <= coordinateWidth;
            var metaAt = textMin + new Vector2(0, (shortFare ? 17 : 43) * scale);
            if (feeOnly)
                offerVisible = fits && metaAt.Y + metaSize.Y <= end.Y + 1;
            coordinatesCut = text.Coordinates.Length > 0 && (feeOnly || !fits);
            if (fits)
                TextDrawing.Draw(list, metaAt, ImGui.GetColorU32(feeOnly ? GratisTheme.Primary : muted), meta);
            if (status.Length > 0) {
                var right = besideDetail || fits;
                var pillX = right ? textMax.X - pillSize.X : textMin.X;
                var pillY = besideDetail ? start.Y + (RowActionTop + GratisTheme.ControlHeight / 2) * scale - pillSize.Y / 2
                    : textMin.Y + 41 * scale;
                var ink = aetheryte && result.Access.Attuned ? GratisTheme.Crystal : GratisTheme.Primary;
                if (pillSize.X <= textWidth)
                    PaletteRowDrawing.Pill(list, new(pillX, pillY), status, ink, scale);
                else
                    TextDrawing.Draw(list, new(textMin.X, pillY), ImGui.GetColorU32(ink),
                        rowNames.Fit(status, textWidth, secondary: true));
            }
        }
        list.PopClipRect();
        if (show && titleVisible && pressedResult == identity)
            Activate(result.Place);
        else if (active && titleVisible) {
            var used = submitResult && UseSelectedResult(result, config, offerVisible, guide);
            if (!used)
                visibleChoice = (result.Place, result.Access, guide, offerVisible, ImGui.GetFrameCount());
        }
        if (hovered && (nameCut || detailCut || coordinatesCut))
            placeTooltip.Show(text.Name, detail, coordinatesCut ? text.Coordinates : "");
        if (action.Label is { } label) {
            ImGui.SetCursorScreenPos(buttonAt);
            using (MapDrawContext.Current.GetChromeFont(GratisTheme.SmallTextSize * scale, ChromeFontRole.Chip)?.Push())
                if (DrawTravelAction(action, label, titleVisible && offerVisible, scale, guide, reason))
                    Teleport(result, false);
        }
        ImGui.SetCursorScreenPos(start + new Vector2(0, rowHeight + GratisTheme.Grid * scale));
        ImGui.Dummy(Vector2.Zero);
        ImGui.PopID();
    }

    private static bool DrawTravelAction(RowAction action, string label, bool visible, float scale,
        MapAssistance.TravelOffer? guide, string reason) {
        var face = action.Compact ? CompactTravel : ActionFaces.Action;
        ImGui.PushID(unchecked((int)(guide?.Destination.AetheryteId ?? 0)));
        ImGui.PushID(unchecked((int)(guide?.Access.Cost ?? uint.MaxValue)));
        var clicked = ActionButton.Draw(label, label,
            new(face, Icon: GratisIcons.Compass, Enabled: reason.Length == 0 && visible,
                Size: new(action.Width, GratisTheme.ControlHeight * scale)));
        ImGui.PopID();
        ImGui.PopID();
        if (reason.Length > 0) UnavailableDrawing.Control(reason);
        return clicked && visible && reason.Length == 0;
    }
}
