using System;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public sealed class SettingsEntry {
    public string Section { get; }
    public string Group { get; }
    public string Path { get; }
    public string Label { get; }
    public string? Tooltip { get; }
    public bool Advanced { get; }
    public Func<SystemConfig, bool> Visible { get; }
    public Func<SystemConfig, bool> Enabled { get; }
    private readonly FieldInfo[] fields;
    private readonly float minimum, maximum;
    private readonly string format;
    private readonly string[]? choices;
    private string[]? enumNames;

    public SettingsEntry(string section, string group, string path, string label, float min = 0, float max = 1,
        string format = "%.2f", string? choices = null, Func<SystemConfig, bool>? visible = null, Func<SystemConfig,
        bool>? enabled = null, string? tip = null, bool advanced = false) {
        Section = section;
        Group = group;
        Path = path;
        Label = label;
        Tooltip = tip;
        Advanced = advanced;
        minimum = min;
        maximum = max;
        this.format = format;
        this.choices = choices?.Split('|');
        Visible = visible ?? (_ => true);
        Enabled = enabled ?? (_ => true);
        var type = typeof(SystemConfig);
        fields = path.Split('.').Select(name => {
            var field = type.GetField(name) ?? throw new ArgumentException($"Unknown setting {path}.");
            type = field.FieldType;
            return field;
        }).ToArray();
    }

    public float Minimum => minimum;
    public float Maximum => maximum;
    public int ChoiceCount => choices?.Length ?? 0;

    // Resolve after catalog construction: tweak metadata itself looks up the owning settings.
    private string SearchAliases => field ??= BuildAliases();

    private string BuildAliases() {
        var aliases = Path switch {
            "MoveHandle" or "AltDragMovesWindow" or "EnableShiftDragMove" => "Move window with",
            "HideWithGameGui" => "Hide the map when game UI is hidden",
            "HideBetweenAreas" or "HideInCombat" => "Hide the map when",
            _ => "",
        };
        foreach (var tweak in TweakCatalog.All)
            if (tweak.ConfigPath == Path)
                return $"{aliases} {tweak.Id} {tweak.Group} {tweak.Description} {tweak.IntegrationNote}";
        return aliases;
    }

    public bool Matches(string search) => string.IsNullOrWhiteSpace(search)
        || search.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word =>
            SettingsLayout.RowLabel(this).Contains(word, StringComparison.OrdinalIgnoreCase)
            || Path.Contains(word, StringComparison.OrdinalIgnoreCase)
            || Group.Contains(word, StringComparison.OrdinalIgnoreCase)
            || Section.Contains(word, StringComparison.OrdinalIgnoreCase)
            || SettingsLayout.GroupLabel(Group).Contains(word, StringComparison.OrdinalIgnoreCase)
            || SettingsLayout.SectionLabel(Section).Contains(word, StringComparison.OrdinalIgnoreCase)
            || SearchAliases.Contains(word, StringComparison.OrdinalIgnoreCase));

    private object Owner(SystemConfig config) {
        object owner = config;
        foreach (var field in fields[..^1])
            owner = field.GetValue(owner)!;
        return owner;
    }

    public object Value(SystemConfig config) => fields[^1].GetValue(Owner(config))!;
    internal SettingsPreset? Palette { get; set; }

    // Legacy reads the vector directly. Default ignores it but keeps it for Custom.
    internal bool Equivalent(SystemConfig config, object value, object target) => Equals(value, target)
        || value is 0 or MarkerColors.Legacy && target is 0 or MarkerColors.Legacy
        && Palette is { Picker: not null } palette && Path != nameof(SystemConfig.PartyColourMode)
        && palette.ChoiceColor(config, MarkerColors.Custom) == palette.ChoiceColor(config, 0);

    public void Set(SystemConfig config, object value) {
        if (Path == nameof(SystemConfig.FollowPlayer)) {
            config.SetFollowPlayer((bool)value);
            return;
        }
        fields[^1].SetValue(Owner(config), value);
        if (Path == "ToolbarAnchor")
            config.ToolbarAnchorExplicit = true;
        if (Path == "LocationAnchor")
            config.LocationAnchorExplicit = true;
        if (Path == "CoordinateAnchor")
            config.CoordinateAnchorExplicit = true;
    }

    // Only an explicit editor change replaces the other mode. Profile restore and reset use Set directly.
    internal void SetFromEditor(SystemConfig config, object value) {
        Set(config, value);
        if (MarkerColors.ModePath(Path) is { } mode)
            SettingsLayout.Entries.Single(e => e.Path == mode).Set(config, MarkerColors.Custom);
        if (Path == nameof(SystemConfig.GhostMode) && config.GhostMode)
            config.FadeMode = 0;
        if (Path == nameof(SystemConfig.FadeMode) && config.FadeMode != 0)
            config.GhostMode = false;
    }

    public void Reset(SystemConfig config, SystemConfig defaults) {
        if (Path is "Profiles" or "PinData" or "WindowPresets" or "CustomLenses")
            return;
        Set(config, Value(defaults));
        if (Path == "ToolbarAnchor")
            config.ToolbarAnchorExplicit = defaults.ToolbarAnchorExplicit;
        if (Path == "LocationAnchor")
            config.LocationAnchorExplicit = defaults.LocationAnchorExplicit;
        if (Path == "CoordinateAnchor")
            config.CoordinateAnchorExplicit = defaults.CoordinateAnchorExplicit;
    }

    public bool Draw(SystemConfig config) {
        if (Path == "WindowPresets")
            return SettingsWindowPresets.Draw(config);
        if (Path == "Profiles")
            return SettingsProfilesDrawing.Draw(config);
        if (Path == "PinData")
            return PinsPanel.Draw();
        if (Path == "IconOverrides")
            return IconOverridesPanel.Draw(config);
        if (Path == "ActiveLens")
            return Rendering.LensDrawing.DrawSelector(config);
        if (Path == "CustomLenses")
            return Rendering.LensDrawing.DrawEditor(config);
        if (Path == "LensCycleKey")
            return Rendering.LensDrawing.DrawKeyBinding(config);
        var value = Value(config);
        var changed = false;
        switch (value) {
            case bool flag:
                changed = SettingsTheme.Toggle("##value", ref flag);
                value = flag;
                break;
            case float number:
                var sizeScale = Path == "FlatMarkerSize" ? MathF.Max(config.IconScale / .5f, .001f) : 1;
                number *= sizeScale;
                changed = SettingsTheme.Slider("##value", ref number, minimum, maximum, format,
                    AtlasTheme.SettingsScheme?.Primary ?? config.AccentColor);
                value = number / sizeScale;
                break;
            case int number:
                if (choices is null) {
                    float numeric = number;
                    changed = SettingsTheme.Slider("##value", ref numeric, minimum, maximum, "%d", AtlasTheme.SettingsScheme?.Primary ?? config.AccentColor,
                        true);
                    number = (int)numeric;
                }
                else
                    changed = ChromeControls.Combo("##value", ref number, choices, SettingsTheme.Scale);
                value = number;
                break;
            case FadeMode mode:
                var defaultFlags = (int)SettingsLayout.DefaultFadeMode;
                var selected = (int)mode;
                var summary = selected == 0 ? "Never" : (selected & 1) != 0 ? "Always" : string.Join(", ", new[] {
                        (4, "Moving"),
                        (8, "Focused"),
                        (16, "Unfocused") }.Where(item => (selected & item.Item1) != 0).Select(item => item.Item2));
                if (ImGui.BeginCombo("##value", summary)) {
                    foreach (var (bit, name) in new[] { (1, "Always"), (4, "When moving"), (8, "When focused"),
                        (16, "When unfocused") }) {
                        var on = (selected & bit) != 0;
                        SettingsLayout.ChangedMark(on != ((defaultFlags & bit) != 0));
                        var toggled = SettingsTheme.Toggle("##" + name, ref on, name);
                        if (toggled) {
                            selected = on ? selected | bit : selected & ~bit;
                            changed = true;
                        }
                    }
                    ImGui.EndCombo();
                }
                value = (FadeMode)selected;
                break;
            case Enum option:
                var names = choices ?? (enumNames ??= Enum.GetNames(option.GetType()));
                var index = Convert.ToInt32(option);
                changed = ChromeControls.Combo("##value", ref index, names, SettingsTheme.Scale);
                value = Enum.ToObject(option.GetType(), index);
                break;
            case Vector2 vector:
                var width = ImGui.CalcItemWidth();
                ImGui.SetNextItemWidth(width);
                changed = SettingsTheme.Slider("##x", ref vector.X, minimum, maximum, format, AtlasTheme.SettingsScheme?.Primary ?? config.AccentColor);
                ImGui.SetNextItemWidth(width);
                changed |= SettingsTheme.Slider("##y", ref vector.Y, minimum, maximum, format, AtlasTheme.SettingsScheme?.Primary ?? config.AccentColor);
                value = vector;
                break;
            case Vector3 vector:
                changed = ImGui.ColorEdit3("##value", ref vector, ImGuiColorEditFlags.NoInputs);
                value = vector;
                break;
            case Vector4 vector:
                changed = ImGui.ColorEdit4("##value", ref vector, ImGuiColorEditFlags.NoInputs
                    | ImGuiColorEditFlags.AlphaBar);
                if (MarkerColors.IsCustomPath(Path) && MarkerColors.IsUnreadable(vector))
                    ImGui.TextColored(AtlasTheme.WarmAccent, "Too transparent to distinguish on map terrain.");
                value = vector;
                break;
            case string text:
                changed = ImGui.InputText("##value", ref text, 64);
                value = text;
                break;
            default:
                throw new InvalidOperationException($"Unsupported setting type at {Path}.");
        }
        if (changed)
            SetFromEditor(config, value);
        return changed;
    }
}
