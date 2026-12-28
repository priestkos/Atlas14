using System;
using System.Collections.Generic;
using System.Linq;
using Atlas14.Data;
using Atlas14.Rendering;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    private static SettingsEntry[] CreateEntries() {
        var entries = new List<SettingsEntry>();
        var section = "";
        var group = "";
        var advanced = AdvancedPaths();
        advanced.UnionWith(SettingsPresets.CoveredPaths());
        advanced.UnionWith(SettingsMultiSelects.CoveredPaths());
        var advancedSeen = 0;
        Func<SystemConfig, bool> visible = _ => true;
        void Group(string area, string name, Func<SystemConfig, bool>? show = null) {
            section = area;
            group = name;
            visible = show ?? (_ => true);
        }
        void Add(string path, string label, float min = 0, float max = 1, string format = "%.2f",
            string? choices = null, Func<SystemConfig, bool>? when = null, string? tip = null) {
            var isAdvanced = advanced.Contains(path);
            advancedSeen += isAdvanced ? 1 : 0;
            var rowVisible = path is "CenterOnFlag" or "CenterOnGathering" or "CenterOnQuest"
                ? (Func<SystemConfig, bool>)(c => !c.IsAtlas) : visible;
            entries.Add(new SettingsEntry(section, group, path, label, min, max, format, choices, rowVisible, when, tip,
                isAdvanced));
        }
        bool Atlas14(SystemConfig c) => c.IsAtlas;
        bool Classic(SystemConfig c) => false;
        bool ConicRing(SystemConfig c) => c.IsAtlas && !c.NeutralFrame && c.FramePreset == FramePreset.Hairline;
        bool FlatMarkers(SystemConfig c) => c.IsAtlas && c.MarkerStyle == 1
            && c.Markers.IconStyle != MarkerIconStyle.Game;

        Group("Appearance", "Profiles");
        Add("Profiles", "Settings profiles",
            tip: "Save up to five named sets of your settings, switch between them, or copy one as text to share. "
                + "Window position, filters and pins are not included. Applying a profile can be undone once.");

        Group("Appearance", "Style");
        Add("VisualStyle", "Visual style", choices: "Atlas14|Classic");
        Add("MapCircle", "Circular map");
        Add("TextSize", "Text size", choices: "Normal|Large|Larger", when: Atlas14,
            tip: "Text in the map's menus, cards and panels and in this window. Normal is the original size.");
        Group("Appearance", "Settings window", Atlas14);
        Add("SettingsPalette", "Colour theme", choices: string.Join('|', KosLib.KosStyles.Labels),
            tip: "Changes this window without changing the map or your font.");
        Add("SettingsFont", "Settings font", choices: string.Join('|', KosLib.KosFonts.Labels),
            tip: "Changes this window only. Georgia uses Windows fonts and falls back to Libron if missing.");
        Group("Appearance", "Atlas14 style", Atlas14);
        Add("AccentColor", "Accent colour");
        Add("FramePreset", "Frame preset", choices: "Hairline|Double ring|Inset glow|Notched corners|Soft shadow|None");
        Add("NeutralFrame", "Atlas14 frame style");
        Add("FlatCornerRadius", "Corner radius", 0, 80, "%.0f px", when: c => c.NeutralFrame && !c.MapCircle);
        Group("Appearance", "Map recolour");
        Add("MapColour.Preset", "Recolour preset");
        Add("MapColour.Brightness", "Brightness", -1, 1, when: c => c.MapColour.Preset == MapColourPreset.Custom);
        Add("MapColour.Contrast", "Contrast", 0, 3, "%.2fx", when: c => c.MapColour.Preset == MapColourPreset.Custom);
        Add("MapColour.Saturation", "Saturation", 0, 2, "%.2fx",
            when: c => c.MapColour.Preset == MapColourPreset.Custom);
        Add("MapColour.HueShift", "Hue shift", -180, 180, "%.0f deg",
            when: c => c.MapColour.Preset == MapColourPreset.Custom);
        Add("MapColour.Tint", "Tint", when: c => c.MapColour.Preset == MapColourPreset.Custom);
        Add("MapColour.TintStrength", "Tint strength", when: c => c.MapColour.Preset == MapColourPreset.Custom);
        Add("MapColour.GradientEnabled", "Three-colour map", when: c => c.MapColour.Preset == MapColourPreset.Custom);
        Add("MapColour.Shadow", "Shadow colour",
            when: c => c.MapColour.Preset == MapColourPreset.Custom && c.MapColour.GradientEnabled);
        Add("MapColour.Mid", "Midtone colour",
            when: c => c.MapColour.Preset == MapColourPreset.Custom && c.MapColour.GradientEnabled);
        Add("MapColour.Highlight", "Highlight colour",
            when: c => c.MapColour.Preset == MapColourPreset.Custom && c.MapColour.GradientEnabled);
        Group("Appearance", "Edge feather", Atlas14);
        Add("FeatherEnabled", "Soften map edge");
        Add("FeatherWidth", "Feather width", 0, 48, "%.0f px", when: c => c.FeatherEnabled,
            tip: "Fades the map edge. Markers stay inside the solid area.");
        Group("Appearance", "Conic ring", ConicRing);
        Add("RingEnabled", "Gradient border");
        Add("RingThickness", "Border thickness", .5f, 8, "%.1f px", when: c => c.RingEnabled);
        Add("RingColorA", "Border colour 1", when: c => c.RingEnabled);
        Add("RingColorB", "Border colour 2", when: c => c.RingEnabled);
        Add("RingAccentColor", "Accent colour stop", when: c => c.RingEnabled);
        Add("RingAngle", "Angle offset", -180, 180, "%.0f deg", when: c => c.RingEnabled);
        Add("RingSweepWidth", "Highlight width", 5, 180, "%.0f deg", when: c => c.RingEnabled);
        Add("RingIntensity", "Highlight intensity", when: c => c.RingEnabled);
        Add("RingRotate", "Rotate border", when: c => c.RingEnabled);
        Add("RingRotationSpeed", "Rotation speed", -20, 20, "%.1f deg/s", when: c => c.RingEnabled && c.RingRotate);
        Group("Appearance", "Glass surfaces", Atlas14);
        Add("GlassEnabled", "Frosted panels");
        Add("GlassBlur", "Blur behind panels", when: c => c.GlassEnabled);
        Add("GlassBlurRadius", "Blur radius", 0, 48, "%.0f px", when: c => c.GlassEnabled && c.GlassBlur,
            tip: "Higher is more blur. Circular maps get a tint instead of a blur.");
        Add("GlassTintOpacity", "Brightness tint", 0, .08f, "%.3f", when: c => c.GlassEnabled);
        Add("GlassHighlight", "Panel edge shine", 0, .6f, when: c => c.GlassEnabled);
        Add("GlassGrain", "Grain", when: c => c.GlassEnabled);
        Add("GlassGrainIntensity", "Grain strength", 0, .04f, "%.3f", when: c => c.GlassEnabled && c.GlassGrain);
        Group("Appearance", "Classic frame", Classic);
        Add("MapRounding", "Corner radius", 0, 80, "%.0f px", when: c => !c.MapCircle);
        Add("MapBorder", "Border");
        Add("MapBorderColor", "Border colour", when: c => c.MapBorder);
        Add("MapBorderThickness", "Border thickness", .5f, 8, "%.1f px", when: c => c.MapBorder);
        Add("MapGlow", "Inner glow");
        Add("MapGlowColor", "Glow colour", when: c => c.MapGlow);
        Add("MapGlowSize", "Glow size", 2, 60, "%.0f px", when: c => c.MapGlow);
        Add("MapGlowPulse", "Glow pulse", when: c => c.MapGlow);
        Add("MapGlowSpeed", "Pulse speed", .2f, 6, "%.1f rad/s", when: c => c.MapGlow && c.MapGlowPulse > 0);
        Add("MapVignette", "Darken the map edge");

        Group("Map", "Travel", Atlas14);
        Add("LifestreamButtons", "Lifestream buttons",
            tip: "When Lifestream is loaded, Atlas14 adds buttons that ask Lifestream to make a trip for you: the "
                + "aethernet step of a guide, the world of a pin, and the instance in the right-click menu. "
                + "Nothing happens until you press one.");
        Add("TravelActions", "Travel actions",
            tip: "Offers a teleport to the nearest aetheryte for quests and objectives. It uses the game's "
                    + "Teleport. For aethernet places, Atlas14 shows the nearest aetheryte and the place to "
                    + "pick there.");
        Add("TravelConfirmGil", "Confirm travel cost", 0, 10000, "%.0f gil");
        Add("AetheryteChips", "Nearest aetheryte buttons");
        Add("AetheryteAttunementStyle", "Dim aetherytes you have not attuned to",
            tip: "Dim aetherytes you have not attuned to and show their status on hover.");
        Group("Map", "Viewport");
        Add("FollowPlayer", "Follow player");
        Add("RememberMapView", "Remember map views", when: Atlas14,
            tip: "Remembers up to 100 maps.");
        Add("RememberMapLens", "Remember map filters", when: Atlas14);
        Add("ScaleWithFrame", "Zoom with the window size");
        Add("ClampToMap", "Keep the view inside the map");
        Add("FitSmallRoomsToContent", "Zoom small areas to fit", when: Atlas14,
            tip: "The first time you visit a small room, the map zooms in on it. You can still zoom out to "
                    + "see the whole map.");
        Add("FollowReturnToPlayer", "Return to player after dragging", when: c => c.IsAtlas,
            tip: "Keeps Follow player on while you look around the map. In the Classic look, a drag stops "
                    + "Follow player.");
        Add("FollowReturnTrigger", "Go back to you when", choices: "When player moves|When unfocused|After idle",
            when: c => c.IsAtlas && c.FollowReturnToPlayer);
        Add("FollowReturnIdleSeconds", "Go back after this long", .5f, 20, "%.1f s",
            when: c => c.IsAtlas && c.FollowReturnToPlayer && c.FollowReturnTrigger == FollowReturnTrigger.AfterIdle);
        Add("FollowReturnEaseMs", "Glide time going back", 0, 1500, "%.0f ms",
            when: c => c.IsAtlas && c.FollowReturnToPlayer && c.InterfaceAnimations != InterfaceAnimationMode.Off);
        Add("LockCenterOnMap", "Lock map centre");
        Add("ZoomLocked", "Lock zoom");
        Group("Map", "Zoom");
        Add("UseLinearZoom", "Linear zoom");
        Add("ZoomSpeed", "Wheel zoom step", .001f, .5f, "%.3f / tick");
        Group("Map", "Place search", Atlas14);
        Add("Palette", "Place search");
        Add("PaletteTeleportButton", "Allow teleports from search",
            tip: "Enter shows the place on the map. Alt+Enter teleports there, but only to an aetheryte "
                    + "you have attuned to.");
        Add("PaletteShowUnattuned", "Show unattuned aetherytes");
        Add("SightseeingLog", "Uncompleted sightseeing in search", when: Atlas14);
        Add("TripleTriadOpponents", "Unbeaten Triple Triad opponents on map and in search", when: Atlas14);
        Add("PaletteImagery", "Location artwork",
            tip: "Shows the game's artwork next to search results. A plain box shows while the artwork "
                    + "loads.");
        Add("PaletteMaxResults", "Search results shown", 1, 12, "%.0f");
        Group("Map", "Quest Log", Atlas14);
        Add("QuestLogShowLocked", "Show quests you have not unlocked");
        Add("QuestLogOpenWithMap", "Open quest log with the map");
        Add("QuestLogPinned", "Keep quest log pinned");
        Add("QuestLogKeepOpenOnShow", "Keep the Quest Log open after Show on map",
            when: c => !c.QuestLogPinned);
        Add("QuestLogRememberSearch", "Remember my search text");
        Add("QuestLogWidth", "Quest log panel width", 240, 440, "%.0f px");
        Group("Map", "Journal replacement", Atlas14);
        Add("QuestLogReplaceJournal", "Use the Atlas14 Quest Log instead of the game's Journal");
        Group("Map", "Aethernet", Atlas14);
        Add("UseAethernetWindow", "Use Atlas14 aethernet window");
        Group("Map", "Window");
        Add("WindowPresets", "Window presets",
            tip: "Save up to five window sizes and positions by name. Pick one to use it, rename it or "
                    + "delete it. With Open at, the map uses the chosen one each time it opens.");
        Group("Map", "On open");
        Add("FollowOnOpen", "Follow player on open");
        Add("CenterOnOpen", "Centre on open", choices: "Disabled|Player|Map");
        Group("Map", "Zone changes");
        Add("AutoSwitchOnZoneChange", "Switch map when changing zone");
        Add("OnlyIfViewingCurrentZone", "Stay on a map I opened myself", when: c => c.AutoSwitchOnZoneChange,
            tip: "When this is off, the map always changes to your new zone, even if you were looking at "
                    + "another map.");
        Add("SwitchInDuties", "Switch maps in duties", when: c => c.AutoSwitchOnZoneChange);
        Group("Map", "Map links");
        Add("CenterOnFlag", "Centre on flags");
        Add("CenterOnGathering", "Centre on gathering areas");
        Add("CenterOnQuest", "Centre on quests");
        Group("Map", "Spotlight", Atlas14);
        Add("QuestSpotlight", "Highlight quest targets");
        Add("SpotlightDim", "Dim the rest of the map", 0, .85f, "%.2f");
        Add("SpotlightPulse", "Pulse the target icon");
        Add("SpotlightSeconds", "Highlight duration", 1, 30, "%.0f s");
        Add("SpotlightIncludePlayer", "Fit you and the target");
        Add("SpotlightDistanceChip", "Show distance");
        Add("SpotlightGuideLine", "Dotted line to target", tip: "A straight line, not the path you walk.");
        Add("SpotlightHideOthers", "Hide other icons at first",
            tip: "For two seconds, the other map icons almost disappear so that you can see the target.");
        Group("Map", "Measure", Atlas14);
        Add("MeasureTool", "Ctrl-drag to measure",
            tip: "Hold Ctrl and drag to measure a distance in yalms. Esc clears it. Right-click copies it. "
                    + "Alt-drag moves the window.");
        Group("Map", "Edge pointers", Atlas14);
        Add("EdgePointers", "Arrows to off-screen targets");
        Add("EdgePointerMax", "Most arrows at once", 1, 12, "%.0f");
        Add("EdgePointerDistance", "Show distances on arrows");
        Add("EdgePointerParty", "Include party members",
            tip: "Quest and objective targets always get an arrow.");
        Group("Map", "Map labels");
        Add("ShowTextLabels", "Text labels");
        Add("ScaleTextWithZoom", "Resize labels when zooming", when: c => c.ShowTextLabels);
        Add("LargeAreaTextScale", "Large label size", 1, 4, "%.2fx", when: c => c.ShowTextLabels);
        Add("SmallAreaTextScale", "Small label size", .5f, 3, "%.2fx", when: c => c.ShowTextLabels);
        Add("LargeAreaTextOpacity", "Large label opacity", .05f, 1, "%.2f", when: c => c.ShowTextLabels && c.IsAtlas,
            tip: "If big area names cover markers, lower this.");
        Add("SmallAreaTextOpacity", "Small label opacity", .05f, 1, "%.2f", when: c => c.ShowTextLabels && c.IsAtlas);
        Add("MapLabelColor", "Label colour", when: c => c.ShowTextLabels && c.IsAtlas);
        Add("HideOverlappingLabels", "Hide overlapping labels", when: c => c.ShowTextLabels && c.IsAtlas,
            tip: "When two labels would overlap, only the larger one is shown.");

        Group("Filters", "Filter buttons", Atlas14);
        foreach (var category in Enum.GetValues<MarkerGroup>())
            Add("Filters." + category, MarkerVisibility.Names[(int)category],
                tip: "Shows this filter's button in the filter list. It does not change the map.");
        Group("Filters", "Presets", Atlas14);
        Add("ActiveLens", "Preset in use");
        Add("CustomLenses", "Your presets");
        Add("LensTintsMap", "Tint the map with the preset's colour");
        Add("LensAuto", "Pick the preset for me",
            tip: "Minimal in duties. Gather near gathering points on a gathering job. Explore everywhere else.");
        Add("LensCycleKey", "Key to switch presets");
        Add("PeekKey", "Hold to show everything",
            tip: "While you hold this key, every marker shows. Right Alt by default. It works only while the "
                + "pointer is over the map or the map has focus.");
        Group("Markers", "Pins and notes", Atlas14);
        Add("Pins", "User pins");
        Add("PinLabels", "Pin labels", choices: "On hover|Always|Never");
        Add("PinData", "Your pins",
            tip: "How many pins you have, your pins on other worlds, and a one-time copy of your WukLamark and "
                + "Gratis pins. Those plugins are not changed.");
        Group("Markers", "Icon settings");
        Add("IconOverrides", "One icon at a time",
            tip: "Hide, resize or tint one kind of map icon, or turn off its tooltip or clicks.");
        Group("Markers", "Visibility and interaction");
        Add("ShowPlayers", "Other players");
        Add("ShowEnemies", "Enemy markers", tip: "Living hostile enemies near you. An enemy you need for a quest, a FATE or the hunting "
                + "log glows gold. Hidden in PvP.");
        Add("Markers.ShowFateProgress", "Show FATE progress on markers", when: Atlas14);
        Add("Markers.ShowAetherCurrents", "Show uncollected aether currents", when: Atlas14);
        Add("Markers.ShowGatherWindows", "Show timed gathering windows on hover", when: Atlas14);
        Add("ShowMiscTooltips", "Extra marker tooltips");
        Add("Markers.Opacity", "Marker opacity", .2f, 1, "%.2f", when: c => c.IsAtlas,
            tip: "How see-through map markers are. A marker under the pointer is always fully solid.");
        Group("Markers", "Game icon scale", c => !FlatMarkers(c));
        Add("IconScale", "Icon scale", .1f, 3, "%.2fx");
        Group("Markers", "Legacy zoom scale", c => !c.IsAtlas || !c.Markers.ScaleWithZoom);
        Add("ScaleWithZoom", "Resize icons when zooming");
        Group("Markers", "Marker colours and size", FlatMarkers);
        Add("FlatMarkerSize", "Marker size", 6, 24, "%.0f px",
            tip: "The size before you zoom.");
        Add("PoiMarkerColor", "Points of interest");
        Add("TransportMarkerColor", "Transport");
        Add("ObjectiveMarkerColor", "Objectives");
        Add("LinkMarkerColor", "Map links and exits");
        Add("ServiceMarkerColor", "Shops and services");
        Add("PartyMarkerColor", "Alliance colour");
        Group("Markers", "Marker colours and size", Atlas14);
        Add("OtherPlayerMarkerColor", "Other players custom colour", tip: MarkerColors.PriorityTip);
        Add("EnemyEngagedMarkerColor", "Engaged enemies custom colour", tip: MarkerColors.PriorityTip);
        Add("EnemyIdleMarkerColor", "Idle enemies custom colour", tip: MarkerColors.PriorityTip);
        Group("Markers", "Player");
        Add("ShowPlayerIcon", "Player icon");
        Add("PlayerIconScale", "Player icon size", .1f, 4, "%.2fx", when: c => c.ShowPlayerIcon);
        Add("ScalePlayerCone", "Keep view cone the same size", tip: "Keeps the view cone the same size when you zoom.");
        Group("Markers", "Atlas14 player", Atlas14);
        Add("FlatPlayer", "Arrow and soft view cone");
        Add("PlayerArrowSmoothing", "Arrow smoothing", choices: "Off|Low|Medium|High",
            tip: "Smooths how the arrow and the view cone turn. With animations off, they turn at once.");
        Add("ArrowPoints", "Arrow and cone follow", choices: "Camera|Character",
            tip: "Camera: the arrow and view cone turn with the game camera, like the game's own map. "
                    + "Character: they show the way your character faces. If Atlas14 cannot read the camera, it "
                    + "uses Character.");
        Add("PlayerInnerHighlight", "Arrow highlight", when: c => c.FlatPlayer && c.ShowPlayerIcon);
        Add("SoftConeLength", "Cone length", 0, 200, "%.0f px", when: c => c.FlatPlayer);
        Add("SoftConeOpacity", "Cone opacity", 0, .5f, when: c => c.FlatPlayer);
        Group("Markers", "Classic cone", Classic);
        Add("ConeSize", "Cone length", 0, 300, "%.0f px");
        Add("PlayerConeColor", "Cone colour");
        Add("PlayerConeOutlineColor", "Cone outline");
        Group("Markers", "Radar and areas");
        Add("ShowRadar", "Radar radius");
        Add("ShowRadarInDuties", "Radar in duties", when: c => c.ShowRadar);
        Add("RadarColor", "Radar fill", when: c => c.ShowRadar);
        Add("RadarOutlineColor", "Radar outline", when: c => c.ShowRadar);
        Add("AreaColor", "Area fill");
        Add("AreaOutlineColor", "Area outline");
        Add("QuestAreaColor", "Quest area fill", when: Atlas14,
            tip: "The circle around a quest objective on the map. Opacity sets how strong its fill is.");
        Add("QuestAreaOutlineColor", "Quest area outline", when: Atlas14);

        Group("Chrome & motion", "Chrome visibility", Atlas14);
        Add("AutoHideChrome", "Auto-hide controls",
            tip: "Fades the toolbar, location and coordinates when you do not move the mouse. Point at the "
                    + "map to bring them back.");
        Add("PinChrome", "Keep controls visible");
        Add("ChromeTitleMinAlpha", "Location card opacity when idle", when: c => c.AutoHideChrome && !c.PinChrome,
            tip: "How much of the location card you still see after the controls fade. 0 hides it.");
        Add("ChromeControlsMinAlpha", "Toolbar and coordinates opacity when idle",
            when: c => c.AutoHideChrome && !c.PinChrome,
            tip: "How much of the toolbar and coordinates you still see after they fade. 0 hides them.");
        Add("ChromeIdleDelay", "Wait before fading", 0, 10, "%.1f s", when: c => c.AutoHideChrome && !c.PinChrome);
        Add("ChromeFadeDurationMs", "Fade time", 0, 2000, "%.0f ms", when: c => c.AutoHideChrome && !c.PinChrome);
        Add("GhostMode", "Click-through while moving",
            tip: "While you move, the map fades and your clicks go through it to the game. Point at the "
                    + "map to bring it back. This replaces the older map fade.");
        Add("GhostOpacity", "Opacity while moving", .05f, 1, "%.2f", when: c => c.GhostMode);
        Add("GhostRestoreDelay", "Click-through delay after stopping", 0, 5, "%.1f s", when: c => c.GhostMode,
            tip: "How long clicks keep going through after you stop moving. Point at the map to stop it at "
                    + "once.");
        Group("Chrome & motion", "Chrome layout", Atlas14);
        Add("ChromeScale", "Control size", .8f, 1.6f, "%.2fx");
        const string anchors = "Top left|Top centre|Top right|Bottom left|Bottom centre|Bottom right";
        Add("ToolbarAnchor", "Toolbar position", choices: anchors);
        Add("LocationAnchor", "Location card position", choices: anchors);
        Add("CoordinateAnchor", "Coordinates position", choices: anchors);
        Add("TravelCardAnchor", "Travel status position", choices: anchors,
            tip: "Items in the same corner stack toward the middle. Location and coordinates share a row "
                    + "when there is room. Reset section puts back the default layout.");
        Group("Chrome & motion", "Toolbar visibility", c => !c.IsAtlas || (!c.AutoHideChrome && !c.PinChrome));
        Add("AlwaysShowToolbar", "Always show toolbar");
        Add("ShowToolbarOnHover", "Show toolbar on hover", when: c => !c.AlwaysShowToolbar);
        Group("Chrome & motion", "Atlas14 toolbar", Atlas14);
        Add("SegmentedToolbar", "Split toolbar into groups");
        Add("IconSize", "Toolbar icon size", 12, 24, "%.0f px", when: c => c.SegmentedToolbar);
        Group("Chrome & motion", "Classic toolbar", Classic);
        Add("ToolbarFade", "Toolbar opacity");
        Group("Chrome & motion", "Title");
        Add("ShowTitleOnMap", "Title on map");
        Add("LocationPlacement", "Location text position", choices: "Floating|In toolbar", when: c => c.ShowTitleOnMap,
            tip: "In toolbar: the place name goes in the toolbar row, between its buttons, and the toolbar "
                    + "grows to fit it. It hides with the toolbar. Circular maps keep the floating location.");
        Add("ShowRegionLabel", "Region in title");
        Add("ShowMapLabel", "Map in title");
        Add("ShowAreaLabel", "Area in title", when: c => !c.IsAtlas);
        Add("ShowSubAreaLabel", "Sub-area in title", when: c => !c.IsAtlas);
        Group("Chrome & motion", "Atlas14 title", _ => false);
        Add("CompactTitle", "Location card");
        Group("Chrome & motion", "Atlas14 title", Atlas14);
        Add("LocationCardShows", "Location card shows", choices: "Area only|Zone|Zone + area|Region, zone and area",
            when: c => c.ShowTitleOnMap);
        Group("Chrome & motion", "Classic title", Classic);
        Add("TitleCorner", "Title corner", choices: "Top left|Top right|Bottom left|Bottom right",
            when: c => c.ShowTitleOnMap);
        Add("TitleOffset", "Title offset", 0, 100, "%.0f px", when: c => c.ShowTitleOnMap);
        Add("TitleBelowToolbar", "Keep clear of toolbar", when: c => c.ShowTitleOnMap);
        Add("TitleScale", "Title size", .6f, 2.5f, "%.2fx", when: c => c.ShowTitleOnMap);
        Add("TitleSeparator", "Separator", when: c => c.ShowTitleOnMap);
        Add("TitleFont", "Title font", choices: "Dalamud default|Noto Sans|Axis|Meidinger|Trump Gothic|Jupiter",
            when: c => c.ShowTitleOnMap);
        Add("TitleBold", "Title boldness", 0, 1.5f, "%.1f px", when: c => c.ShowTitleOnMap);
        Add("TitleStacked", "Stacked title", when: c => c.ShowTitleOnMap);
        Add("TitleSecondaryAbove", "Secondary line above", when: c => c.ShowTitleOnMap && c.TitleStacked);
        Add("TitleSecondaryScale", "Secondary line size", .5f, 1.2f, "%.2fx",
            when: c => c.ShowTitleOnMap && c.TitleStacked);
        Add("TitleLineSpacing", "Line spacing", 0, 12, "%.0f px", when: c => c.ShowTitleOnMap && c.TitleStacked);
        Add("TitleSecondaryColor", "Secondary line colour", when: c => c.ShowTitleOnMap && c.TitleStacked);
        Add("TitleColor", "Title colour", when: c => c.ShowTitleOnMap);
        Add("TitleOutline", "Text outline", when: c => c.ShowTitleOnMap);
        Add("TitleOutlineColor", "Text outline colour", when: c => c.ShowTitleOnMap && c.TitleOutline);
        Add("TitleBackground", "Title background", when: c => c.ShowTitleOnMap);
        Add("TitleBackgroundColor", "Title background colour", when: c => c.ShowTitleOnMap && c.TitleBackground);
        Add("TitlePadding", "Title padding", 0, 30, "%.0f px", when: c => c.ShowTitleOnMap && c.TitleBackground);
        Add("TitleRounding", "Title corner radius", 0, 20, "%.0f px", when: c => c.ShowTitleOnMap && c.TitleBackground);
        Add("TitleBorder", "Title border", when: c => c.ShowTitleOnMap && c.TitleBackground);
        Add("TitleBorderColor", "Title border colour",
            when: c => c.ShowTitleOnMap && c.TitleBackground && c.TitleBorder);
        Group("Chrome & motion", "Coordinates");
        Add("ShowCoordinateBar", "Coordinates");
        Group("Chrome & motion", "Atlas14 coordinates", Atlas14);
        Add("CoordinatesShow", "Coordinates show", choices: "Player|Cursor|Both", when: c => c.ShowCoordinateBar);
        Add("ShowEorzeaTime", "Eorzean time in coordinates", when: c => c.ShowCoordinateBar,
            tip: "Shows Eorzea time (ET) next to the map coordinates. It needs the coordinate card.");
        Add("ShowWeather", "Weather on zone hover");
        Group("Chrome & motion", "Classic coordinates", Classic);
        Add("CoordinateTextColor", "Coordinate text colour", when: c => c.ShowCoordinateBar);
        Add("CoordinateBarFade", "Coordinate bar opacity", when: c => c.ShowCoordinateBar);
        Group("Chrome & motion", "Hover cards", Atlas14);
        Add("HoverCardStyle", "Hover card style", choices: "Atlas14|Classic");
        Add("HoverCardSwatch", "Marker swatch", when: c => c.HoverCardStyle == 0);
        Group("Chrome & motion", "Motion", Atlas14);
        Add("InterfaceAnimations", "Animations", choices: "Full|Reduced|Off");
        Add("AnimationSpeed", "Animation speed", .5f, 1.5f, "%.2fx",
            when: c => c.InterfaceAnimations != InterfaceAnimationMode.Off);
        Add("Motion.Pings", "Flag, quest and FATE pings", when: c => c.InterfaceAnimations != InterfaceAnimationMode.Off);
        Add("Motion.PingSeconds", "Ping duration", .3f, 1.5f, "%.2f s", when: c => c.InterfaceAnimations != InterfaceAnimationMode.Off && c.Motion.Pings);
        Add("Motion.PlayerTrail", "Player trail", when: c => c.InterfaceAnimations != InterfaceAnimationMode.Off);
        Add("Motion.TrailSeconds", "Trail duration", 0, 10, "%.1f s",
            when: c => c.InterfaceAnimations != InterfaceAnimationMode.Off && c.Motion.PlayerTrail);
        Add("Motion.TrailOpacity", "Trail opacity", .05f, .5f, when: c => c.InterfaceAnimations != InterfaceAnimationMode.Off && c.Motion.PlayerTrail);
        Add("Motion.EaseFollow", "Smooth follow", when: c => c.InterfaceAnimations != InterfaceAnimationMode.Off);
        Add("Motion.EaseZoom", "Smooth wheel zoom", when: c => c.InterfaceAnimations != InterfaceAnimationMode.Off);
        Add("Motion.PanInertia", "Keep gliding after a drag", when: c => c.InterfaceAnimations != InterfaceAnimationMode.Off);
        Add("Motion.PanInertiaStrength", "Drag glide time", .1f, 1, "%.2f s",
            when: c => c.InterfaceAnimations != InterfaceAnimationMode.Off && c.Motion.PanInertia,
            tip: "How long the glide lasts. Clicking or zooming stops it.");
        Add("Motion.SettleSeconds", "Pan and zoom smoothing", .05f, .3f, "%.2f s",
            when: c => c.InterfaceAnimations != InterfaceAnimationMode.Off && (c.Motion.EaseFollow || c.Motion.EaseZoom));
        Add("Motion.ZoneTransition", "Zone fade and slide", when: c => c.InterfaceAnimations != InterfaceAnimationMode.Off);
        Add("Motion.ZoneSeconds", "Zone transition duration", .08f, .4f, "%.2f s",
            when: c => c.InterfaceAnimations != InterfaceAnimationMode.Off && c.Motion.ZoneTransition);
        Add("Motion.ZoneSlidePixels", "Zone slide distance", 0, 16, "%.0f px",
            when: c => c.InterfaceAnimations != InterfaceAnimationMode.Off && c.Motion.ZoneTransition);
        Group("Chrome & motion", "Map opacity");
        Add("FadeMode", "Fade map");
        Add("FadePercent", "Map opacity when faded", .05f, 1, when: c => (int)c.FadeMode != 0);
        Group("Chrome & motion", "Arrival notices", Atlas14);
        Add("SubZoneBanner", "Area name when you arrive",
            tip: "Shows the name of a new area for 1.8 seconds, even while the controls are hidden.");
        Add("FlagArrival", "Flag arrival notification");
        Add("FlagArrivalRadius", "Flag arrival radius", 1, 40, "%.1f yalms");
        Group("Chrome & motion", "Extras", Atlas14);
        Add("AtlasContextMenu", "Atlas14 context menu");

        Group("Advanced", "Window behaviour");
        Add("KeepOpen", "Keep map open");
        Add("LockWindow", "Lock window position");
        Add("MoveHandle", "Top-edge move handle", when: c => c.IsAtlas,
            tip: "Drag the thin bar at the top, or any edge of the window, to move it. Drag a corner to resize it.");
        Add("ClassicMoveHandle", "Top-edge move handle", when: c => !c.IsAtlas);
        Add("AltDragMovesWindow", "Alt-drag moves window");
        Add("MoveHandleSnap", "Snap window while moving",
            tip: "Double-click the handle to snap the window, or to put it back. Hold Shift to line it up "
                    + "with the screen edges.");
        Add("EnableShiftDragMove", "Shift-drag moves window",
            tip: "Hold Shift and drag anywhere on the map to move the window. On by default.");
        Add("NoFocusOnAppear", "Do not take keyboard focus");
        Add("HideWithGameGui", "Hide with game UI");
        Add("HideBetweenAreas", "Hide between areas");
        Add("HideInCombat", "Hide in combat");
        Add("SuppressNativeMapOpenSound", "Mute the game's map sound");
        Group("Advanced", "Native window", c => !c.IsAtlas || !c.NeutralFrame);
        Add("HideWindowFrame", "Hide the game's window frame");
        Add("HideWindowBackground", "Hide the game's window background");
        Group("Advanced", "Map backdrop");
        Add("BlurBackground", "Blur behind map",
            tip: "Blurs everything behind the map. Frosted panels blurs only the small panels.");
        Add("BlurStrength", "Blur strength", .5f, 10, "%.1fx", when: c => c.BlurBackground);
        Group("Advanced", "Diagnostics");
        Add("DebugMode", "Debug marker details", tip: "Shows a marker's ID when you point at it. This setting is not saved.");
        presetCache = SettingsPreset.CreateAll(SettingsPresets.Definitions, entries);
        multiSelectCache = SettingsMultiSelect.CreateAll(SettingsMultiSelects.Definitions, entries);
        if (advancedSeen != advanced.Count)
            throw new InvalidOperationException("Advanced settings not in the catalog: "
                + string.Join(", ", advanced.Except(entries.Select(e => e.Path))));
        return entries.OrderBy(GroupRank).ToArray();
    }

    private static int GroupRank(SettingsEntry entry) => GroupRank(entry.Section, entry.Group);

    private static int GroupRank(string section, string group) {
        var rank = Array.IndexOf(GroupPriority, $"{section}/{group}");
        return rank < 0 ? GroupPriority.Length : rank;
    }

    private static SettingsPreset[]? presetCache;
    public static SettingsPreset[] Presets => presetCache ?? throw new InvalidOperationException("The catalog is not built.");
    private static SettingsMultiSelect[]? multiSelectCache;
    public static SettingsMultiSelect[] MultiSelects =>
        multiSelectCache ?? throw new InvalidOperationException("The catalog is not built.");

    private static readonly string[] GroupPriority = [
        "Appearance/Profiles", "Appearance/Style", "Appearance/Atlas14 style", "Appearance/Classic frame", "Appearance/Map recolour",
        "Appearance/Frame effects", "Appearance/Glass surfaces", "Appearance/Edge feather", "Appearance/Conic ring",
        "Map/Viewport", "Map/Zoom", "Map/Map labels", "Map/Zone changes", "Map/On open", "Map/Place search",
        "Map/Travel", "Map/Map links", "Map/Window", "Map/Spotlight", "Map/Edge pointers", "Map/Measure",
        "Markers/Visibility and interaction", "Markers/Game icon scale", "Markers/Marker colours and size",
        "Markers/Legacy zoom scale", "Markers/Player", "Markers/Atlas14 player", "Markers/Pins and notes",
        "Chrome & motion/Map opacity", "Chrome & motion/Chrome visibility", "Chrome & motion/Toolbar visibility",
        "Chrome & motion/Atlas14 toolbar", "Chrome & motion/Classic toolbar", "Chrome & motion/Title",
        "Chrome & motion/Atlas14 title", "Chrome & motion/Classic title", "Chrome & motion/Coordinates",
        "Chrome & motion/Atlas14 coordinates", "Chrome & motion/Classic coordinates", "Chrome & motion/Chrome layout",
        "Chrome & motion/Hover cards", "Chrome & motion/Motion", "Chrome & motion/Arrival notices",
        "Chrome & motion/Extras",
        "Filters/Filter buttons", "Filters/Presets",
        "Advanced/Window behaviour", "Advanced/Native window", "Advanced/Map backdrop", "Advanced/Diagnostics",
    ];
}
