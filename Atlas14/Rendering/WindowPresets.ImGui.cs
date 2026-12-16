using System;
using System.Collections.Generic;
using System.Numerics;
using Atlas14.Controllers;
using Atlas14.Data;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Atlas14.Rendering;

public sealed partial class WindowPresetController {
    private IMapWindowHost? host;
    private MoveWorkArea lastArea;
    private float lastScale;
    private bool observed;
    public void PrepareWindow(IMapWindowHost window, bool moving) {
        host = window;
        if (!DisplayGeometry.ValidSize(ImGui.GetIO().DisplaySize))
            return;
        var config = window.Config;
        if (resetPending) {
            resetPending = false;
            ImGui.SetNextWindowPos(config.WindowPosition);
            ImGui.SetNextWindowSize(config.WindowSize);
            window.SaveWindowPosition();
        }
        var settings = config.WindowPresetOptions;
        if (ObserveDuty(config, settings, MapDrawContext.Current.InDuty)) {
            ImGui.SetNextWindowPos(config.WindowPosition);
            ImGui.SetNextWindowSize(config.WindowSize);
            window.SaveWindowPosition();
        }
        var scale = MapDrawContext.Current.GlobalScale;
        var preset = settings.Find(Pending);
        var area = window.MoveWorkAreaAt(preset?.ScreenCenter ?? config.WindowPosition + config.WindowSize / 2);
        if (!DisplayGeometry.ValidArea(area))
            return;
        var busy = moving || ImGui.IsAnyMouseDown() || ImGui.IsAnyItemActive();
        var applied = ApplyPending(config, area, window.MinimumWindowSize, busy);
        if (!busy && !applied && (!observed || area != lastArea || scale != lastScale)) {
            var minimum = observed || settings.Presets.Count > 0 ? window.MinimumWindowSize : Vector2.One;
            var geometry = WindowPresetMath.Clamp(new(config.WindowPosition, config.WindowSize), area, minimum);
            applied = geometry.Position != config.WindowPosition || geometry.Size != config.WindowSize;
            config.WindowPosition = geometry.Position;
            config.WindowSize = geometry.Size;
            Decision = "display-clamp";
        }
        if (applied) {
            ImGui.SetNextWindowPos(config.WindowPosition);
            ImGui.SetNextWindowSize(config.WindowSize);
            window.SaveWindowPosition();
        }
        if (!busy) {
            observed = true;
            lastArea = area;
            lastScale = scale;
        }
    }

    private bool? dutyObserved;
    private WindowGeometry? beforeDuty;

    private bool ObserveDuty(SystemConfig config, WindowPresetSettings settings, bool inDuty) {
        if (dutyObserved is not { } was) {
            dutyObserved = inDuty;
            return false;
        }
        if (was == inDuty)
            return false;
        dutyObserved = inDuty;
        settings.Normalize();
        var outside = settings.ForContext(false);
        var inside = settings.ForContext(true);
        if (inDuty) {
            if (inside != 0 && inside != outside) {
                beforeDuty = new(config.WindowPosition, config.WindowSize);
                Pending = inside;
                Decision = "duty-entered";
            }
            return false;
        }
        var restore = beforeDuty;
        beforeDuty = null;
        if (outside != 0) {
            if (inside != outside) {
                Pending = outside;
                Decision = "duty-left";
            }
            return false;
        }
        if (restore is not { } before)
            return false;
        config.WindowPosition = before.Position;
        config.WindowSize = before.Size;
        Decision = "duty-left-restored";
        return true;
    }

    public void ResetCurrent(SystemConfig config) {
        var viewport = ImGui.GetMainViewport();
        ResetGeometry(config, new(viewport.WorkPos, viewport.WorkPos + viewport.WorkSize),
            host?.MinimumWindowSize ?? new Vector2(400, 250) * MapDrawContext.Current.GlobalScale);
    }

    public bool SaveCurrent(SystemConfig config, string name = "") {
        var settings = config.WindowPresetOptions;
        if (settings.Presets.Count >= WindowPresetSettings.Limit)
            return false;
        var slot = 1;
        while (settings.Find(slot) != null)
            slot++;
        var center = config.WindowPosition + config.WindowSize / 2;
        var area = host?.MoveWorkAreaAt(center) ?? MoveHandleScreen.At(center);
        settings.Presets.Add(WindowPresetMath.Capture(slot, name, new(config.WindowPosition, config.WindowSize), area));
        Changed();
        MapDrawContext.Current.SaveConfig();
        MapDrawContext.Current.ContextMenu.Notify($"Saved window preset {slot}");
        return true;
    }

    public IEnumerable<PlaceEntry> Commands(SystemConfig config) {
        foreach (var p in config.WindowPresetOptions.Presets)
            yield return new($"action:window:{p.Slot}", PlaceKind.Action, "Map: " + p.Name,
                $"Apply window preset {p.Slot}", 0, 0, Aliases: "window size position preset");
        if (config.WindowPresetOptions.Presets.Count < WindowPresetSettings.Limit)
            yield return new("action:window:save", PlaceKind.Action, "Save current as preset",
                "Save map window size and position", 0, 0, Aliases: "map window preset");
    }

    public bool Activate(string id, SystemConfig config) {
        if (!id.StartsWith("action:window:", StringComparison.Ordinal))
            return false;
        var suffix = id[14..];
        if (suffix == "save")
            SaveCurrent(config);
        else if (int.TryParse(suffix, out var slot) && config.WindowPresetOptions.Find(slot) != null)
            Request(slot);
        return true;
    }

    public IReadOnlyList<ContextMenuItem> Menu(SystemConfig config) {
        var rows = new List<ContextMenuItem>();
        foreach (var p in config.WindowPresetOptions.Presets) {
            var slot = p.Slot;
            rows.Add(new(p.Name, AtlasIcons.LayoutGrid, () => Request(slot)));
        }
        rows.Add(new("Save current as preset", AtlasIcons.Plus,
            config.WindowPresetOptions.Presets.Count < WindowPresetSettings.Limit ? () => SaveCurrent(config) : null));
        return rows;
    }
}
