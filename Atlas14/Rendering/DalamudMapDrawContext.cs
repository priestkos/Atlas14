using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Atlas14.Classes;
using Atlas14.Compat.Extensions;
using Math = global::System.Math;

namespace Atlas14.Rendering;

internal sealed partial class DalamudMapDrawContext : MapDrawContext, IDisposable {
    private bool loggedBlurSuccess;

    private bool loggedBlurFailure;

    public override bool IsPvP => Service.ClientState.IsPvP;

    public override ILocationMenuSource? LocationMenu => System.MapWindow.PlacePalette;
    public override IQuestLogSource? QuestLogSource => System.MapWindow.QuestLog;
    public override IFateListSource? FateSource => System.MapWindow.FateList;
    public override ISharedFateSource? SharedFateSource => System.MapWindow.SharedFates;
    public override void JournalReplacementChanged() => System.JournalController?.Refresh();

    public override void OpenFilterSettings() => System.ConfigWindow.OpenSection("Filters");

    public override bool TryBlurBehind(ImDrawListPtr list, Vector2 min, Vector2 max, float rounding, float radius,
        float opacity = 1, bool prepend = false) {
        var frame = ImGui.GetFrameCount();
        if (!Blur.CanAttempt(frame) || !float.IsFinite(radius) || radius <= 0 || !float.IsFinite(opacity)
            || opacity < 1 / 255f)
            return false;
        var strength = BlurDiagnostics.Strength(radius, Math.Clamp(opacity, 0, 1));
        Blur.Attempt(strength);
        try {
            AddHostBlur(list, min, max, rounding, strength, prepend);
            Blur.Succeeded();
            if (!loggedBlurSuccess) {
                loggedBlurSuccess = true;
                Service.Log.Information(
                    $"[Atlas14] First blur callback recorded (strength {strength:0.##}); /atlas glass "
                    + "reports recording status, not GPU completion.");
            }
            return true;
        }
        catch (Exception error) {
            Blur.Failed(error, frame);
            if (!loggedBlurFailure) {
                loggedBlurFailure = true;
                Service.Log.Information("[Atlas14] First blur recording failure; using tinted glass and retrying after "
                    + $"120 frames: {Blur.LastException}");
            }
            return false;
        }
    }

    [global::System.Runtime.CompilerServices.MethodImpl(
        global::System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static void AddHostBlur(ImDrawListPtr list, Vector2 min, Vector2 max, float rounding, float strength,
        bool prepend) {
        if (prepend)
            ImGuiHelpers.PrependBlurBehind(list, min, max, strength, rounding, Vector4.Zero, Vector4.Zero, 0);
        else
            ImGuiHelpers.AddBlurBehind(list, min, max, strength, rounding, Vector4.Zero, Vector4.Zero, 0);
    }

    public override MapDrawingConfig Config => System.SystemConfig;

    public override void SaveConfig() => Data.SystemConfig.Save();

    public override bool InDuty => Service.Condition.IsBoundByDuty();

    public override bool LensInDuty => Lenses.FixedDuty(
        Service.Condition[global::Dalamud.Game.ClientState.Conditions.ConditionFlag.BoundByDuty],
        Service.ClientState.TerritoryType);

    public override bool LensGatheringClass => Service.ObjectTable.LocalPlayer?.ClassJob.RowId is 16 or 17 or 18;

    public override bool LensNearNode {
        get {
            if (IsPvP || Service.ObjectTable.LocalPlayer is not { } player)
                return false;
            foreach (var obj in Service.ObjectTable)
                if (obj.ObjectKind == global::Dalamud.Game.ClientState.Objects.Enums.ObjectKind.GatheringPoint
                    && Vector3.DistanceSquared(player.Position, obj.Position) < 900)
                    return true;
            return false;
        }
    }

    public override MapColourPreset ActiveColourPreset => System.SystemConfig.MapColour?.Preset
        ?? MapColourPreset.Original;

    public override MapColourParameters ActiveColourParameters => System.SystemConfig.MapColour?.Parameters
        ?? MapColourParameters.Identity;

    public override void ZoomCluster(Vector2 position, float scale) =>
        System.MapRenderer.ZoomToCluster(position, scale);

    public override float GlobalScale => ImGuiHelpers.GlobalScale;

    public override unsafe float MapSizeFactor => AgentMap.Instance()->SelectedMapSizeFactorFloat;

    private readonly Dictionary<uint, string> regionIconPaths = [];

    internal override string? RegionIconPath(uint id) {
        if (regionIconPaths.TryGetValue(id, out var path))
            return path;
        if (!Service.TextureProvider.TryGetIconPath(new GameIconLookup(id), out path))
            return null;
        return regionIconPaths[id] = path;
    }

    private readonly Dictionary<uint, global::System.Threading.Tasks.Task<ZoneShapeMask?>> zoneMasks = [];

    // Read from the game's own icon file, off the draw thread: the 1024 px version decodes in a few ms, once per icon.
    internal override ZoneShapeMask? ZoneMask(uint id) {
        if (!zoneMasks.TryGetValue(id, out var task)) {
            if (zoneMasks.Count >= 256)
                zoneMasks.Clear();
            zoneMasks[id] = task = global::System.Threading.Tasks.Task.Run(() => LoadZoneMask(id));
        }
        return task.IsCompletedSuccessfully ? task.Result : null;
    }

    private static ZoneShapeMask? LoadZoneMask(uint id) {
        try {
            var file = Service.DataManager.GetFile<Lumina.Data.Files.TexFile>($"ui/icon/{id / 1000 * 1000:000000}/{id:000000}.tex");
            return file is null ? null : ZoneShapeMask.FromBgra(file.ImageData, file.Header.Width, file.Header.Height);
        }
        catch (Exception error) {
            Service.Log.Warning(error, "[Atlas14] Could not read zone area {Icon}", id);
            return null;
        }
    }

    public override DrawTexture GetIcon(uint id) {
        if (!Service.TextureProvider.TryGetFromGameIcon(new GameIconLookup(id), out var shared))
            return new DrawTexture(default, default);
        var texture = shared.GetWrapOrEmpty();
        return new DrawTexture(texture.Handle, texture.Size);
    }

    public override bool PrepareMarker(MarkerInfo marker) {
        if (Config.IsAtlas && Config.AetheryteAttunementStyle)
            marker.AetheryteAttuned = System.MapWindow.PlacePalette.MarkerAttunement(marker.DataId ?? 0,
                MarkerIcon.Family(marker));
        if (marker.IsDynamicMarker) {
            foreach (var module in System.Modules) {
                if (module.ProcessMarker(marker))
                    break;
            }
        }
        return true;
    }

    public override bool IsRadiusHovered(Vector2 center, float radius) =>
        Vector2.Distance(ImGui.GetMousePos() - System.MapWindow.MapDrawOffset + ImGui.GetWindowPos(), center) <= radius
        && System.MapWindow.HoveredFlags.Any();

    public void Dispose() {
        CancelIconPlateReads();
        classicAxis?.Dispose();
        foreach (var font in titleFonts.Values)
            font.Dispose();
        titleFonts.Clear();
        textDrawFonts.Clear();
        foreach (var font in iconFonts.Values)
            font.Dispose();
        iconFonts.Clear();
        iconDrawFonts.Clear();
    }

    private static FontAwesomeIcon Icon(ToolbarAction action) => action switch {
        ToolbarAction.Parent => FontAwesomeIcon.ArrowUp,
        ToolbarAction.Layers => FontAwesomeIcon.LayerGroup,
        ToolbarAction.Follow => FontAwesomeIcon.LocationArrow,
        ToolbarAction.CenterPlayer => FontAwesomeIcon.ArrowsToCircle,
        ToolbarAction.CenterMap => FontAwesomeIcon.MapMarked,
        ToolbarAction.Search => FontAwesomeIcon.Search,
        ToolbarAction.Settings => FontAwesomeIcon.Cog,
        ToolbarAction.Close => FontAwesomeIcon.Times,
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };

    public override bool IconButton(ToolbarAction action, string id, string tooltip) =>
        AtlasGuiTweaks.IconButton(Icon(action), id, tooltip);

    public override float SettingsButtonWidth {
        get {
            using var font = Service.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push();
            return ImGui.CalcTextSize(FontAwesomeIcon.Cog.ToIconString()).X + ImGui.GetStyle().FramePadding.X * 2.0f;
        }
    }
}
