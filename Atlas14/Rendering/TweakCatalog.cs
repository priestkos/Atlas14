using System;
using System.Collections.Generic;
using System.Linq;
using Atlas14.Data;
using Atlas14.Windows;

namespace Atlas14.Rendering;

public static class TweakCatalog {
    public static IReadOnlyList<string> Groups { get; } = Array.AsReadOnly(new[] {
        "Navigation",
        "Markers",
        "Travel",
        "Window",
        "Display",
        "Time and info" });
    public static IReadOnlyList<TweakDefinition> All { get; } = Array.AsReadOnly(Create());

    public static TweakDefinition[] Find(SystemConfig config, string search = "", bool modifiedOnly = false) =>
        All.Select(t => (Tweak: t, Rank: t.Rank(search.Trim()))).Where(
            t => t.Rank >= 0 && (!modifiedOnly || t.Tweak.IsModified(config))).OrderByDescending(t => t.Rank).ThenBy(
            t => GroupOrder(t.Tweak.Group)).ThenBy(t => t.Tweak.Name, StringComparer.OrdinalIgnoreCase).Select(
            t => t.Tweak).ToArray();

    private static int GroupOrder(string group) {
        for (var i = 0; i < Groups.Count; i++)
            if (Groups[i] == group)
                return i;
        return Groups.Count;
    }

    private static TweakDefinition[] Create() {
        var items = new List<TweakDefinition>();
        void Add(string id, string group, char icon, string name, string description, string path,
            string? section = null, string? configureGroup = null, string? integration = null)
        {
            var owner = Array.Find(SettingsLayout.Entries, entry => entry.Path == path);
            items.Add(new(id, group, icon, owner?.Label ?? name, description, path,
                owner?.Section ?? section, owner?.Group ?? configureGroup, integration));
        }
        Add("pvp-map-only", "Markers", AtlasIcons.Flag, "PvP: show only what the game map shows",
            "Shows your party and alliance, not enemies or nearby players.", "PvpMapOnly",
            integration: "Always on. The game's own map still works in PvP.");
        Add("flag-arrival", "Navigation", AtlasIcons.Flag, "Flag arrival notification",
            "Show a small notice when you reach your flag.", "FlagArrival", section: "Chrome & motion",
            configureGroup: "Arrival notices");
        Add("map-memory", "Navigation", AtlasIcons.BookOpen, "Remember map views",
            "Reopen each map at the zoom and position you left it.", "RememberMapView", section: "Map", configureGroup: "Viewport");
        Add("zone-switch", "Navigation", AtlasIcons.Compass, "Switch map when changing zone",
            "Change to your new zone's map, unless you opened another map yourself.", "AutoSwitchOnZoneChange",
            section: "Map", configureGroup: "Zone changes");
        Add("measure", "Navigation", AtlasIcons.Crosshair, "Measure tool",
            "Ctrl-drag to measure a straight distance in yalms.", "MeasureTool");
        Add("spotlight", "Navigation", AtlasIcons.LocateFixed, "Highlight quest targets",
            "For a moment, highlight the quest target when you open a quest's map link.", "QuestSpotlight", section: "Map",
            configureGroup: "Spotlight");
        Add("follow-return", "Navigation", AtlasIcons.Repeat, "Return to player after dragging",
            "Start following you again after you drag the map.", "FollowReturnToPlayer", section: "Map",
            configureGroup: "Viewport");
        Add("frame-scale", "Navigation", AtlasIcons.LayoutGrid, "Zoom with the window size",
            "When you resize the map window, you keep seeing the same part of the map.", "ScaleWithFrame");
        Add("clamp-map", "Navigation", AtlasIcons.Anchor, "Keep the view inside the map", "You cannot drag the view past the edge of the map.",
            "ClampToMap");
        Add("small-rooms", "Navigation", AtlasIcons.House, "Zoom small areas to fit",
            "The first time you visit a small room or instance, the map zooms in on it.", "FitSmallRoomsToContent");
        Add("follow-open", "Navigation", AtlasIcons.LocateFixed, "Follow on open",
            "Resume Follow player on open after panning, if enabled.", "FollowOnOpen");
        Add("place-search", "Navigation", AtlasIcons.Search, "Place search",
            "Search for zones, aetherytes, services and pins.", "Palette", section: "Map",
            configureGroup: "Place search");
        Add("edge-pointers", "Markers", AtlasIcons.Compass, "Arrows to off-screen targets",
            "Arrows at the map edge point to important targets you cannot see.", "EdgePointers", section: "Map",
            configureGroup: "Edge pointers");
        Add("attunement", "Markers", AtlasIcons.Landmark, "Dim aetherytes you have not attuned to",
            "They stay on the map, but dimmed.", "AetheryteAttunementStyle");
        Add("pins", "Markers", AtlasIcons.MapPin, "User pins",
            "Add personal map pins with notes and share codes.", "Pins", section: "Markers",
            configureGroup: "Pins and notes");
        Add("marker-tooltips", "Markers", AtlasIcons.Info, "Extra marker tooltips",
            "Show more information when you point at a map marker.", "ShowMiscTooltips");
        Add("player-trail", "Markers", AtlasIcons.Footprints, "Player trail",
            "Leave a short fading trail behind the player.", "Motion.PlayerTrail", section: "Chrome & motion",
            configureGroup: "Motion");
        Add("aetheryte-chips", "Travel", AtlasIcons.Landmark, "Nearest aetheryte buttons",
            "Offer the nearest attuned aetheryte for distant targets.", "AetheryteChips", section: "Map",
            configureGroup: "Travel");
        Add("travel-actions", "Travel", AtlasIcons.Compass, "Travel actions",
            "Offer teleport buttons for quests and objectives.", "TravelActions", section: "Map",
            configureGroup: "Travel", integration: "Uses the game's Teleport. Aethernet destinations are guided: Atlas14 points you to the nearest aetheryte and what to choose there.");
        Add("fate-flag", "Travel", AtlasIcons.Flag, "Set a flag when you pick a FATE",
            "Pick a FATE in the list to put the map flag on it.", "SetFlagOnFateClick");
        Add("ghost", "Window", AtlasIcons.EyeOff, "Click-through while moving",
            "Fade the map and let clicks reach the game while you move.", "GhostMode", section: "Chrome & motion",
            configureGroup: "Chrome visibility");
        Add("move-handle", "Window", AtlasIcons.Anchor, "Top-edge move handle",
            "Drag the thin bar at the top, or any edge, to move the window. Drag a corner to resize it.", "MoveHandle", section: "Advanced",
            configureGroup: "Window behaviour");
        Add("alt-drag", "Window", AtlasIcons.Unlock, "Alt-drag move", "Hold Alt and drag to move the map window.",
            "AltDragMovesWindow");
        Add("move-snap", "Window", AtlasIcons.LayoutGrid, "Snap window while moving",
            "Double-click the move handle to snap or restore. Hold Shift to align to screen edges.", "MoveHandleSnap", section: "Advanced",
            configureGroup: "Window behaviour");
        Add("keep-open", "Window", AtlasIcons.Lock, "Keep map open", "Keep the map open after you close the game's map.",
            "KeepOpen");
        Add("avoid-focus", "Window", AtlasIcons.Eye, "Do not take keyboard focus",
            "The map opens, and your keys still go to the game.", "NoFocusOnAppear");
        Add("auto-hide", "Display", AtlasIcons.Eye, "Auto-hide controls",
            "Fade the toolbar, location and coordinates when you do not move the mouse. Point at the map to bring them back.", "AutoHideChrome", section: "Chrome & motion",
            configureGroup: "Chrome visibility");
        Add("context-menu", "Display", AtlasIcons.LayoutGrid, "Right-click menu", "Right-click the map for actions like setting a flag.",
            "AtlasContextMenu");
        Add("drag-inertia", "Display", AtlasIcons.Footprints, "Keep gliding after a drag",
            "After you let go, the map glides on for a moment.", "Motion.PanInertia", section: "Chrome & motion",
            configureGroup: "Motion");
        Add("interface-motion", "Display", AtlasIcons.Sparkles, "Animations",
            "Smooth movement for the toolbar, menus and lists. Choose how much and how fast.", "InterfaceAnimations",
            section: "Chrome & motion", configureGroup: "Motion");
        Add("location-card", "Display", AtlasIcons.MapPin, "Location card",
            "Show your zone and area together. Choose how much detail to show.", "ShowTitleOnMap",
            section: "Chrome & motion", configureGroup: "title");
        Add("coordinates-card", "Display", AtlasIcons.Crosshair, "Player and cursor coordinates",
            "Show your position and the cursor position together in a small card.", "ShowCoordinateBar",
            section: "Chrome & motion", configureGroup: "coordinates");
        Add("eorzea-time", "Time and info", AtlasIcons.Compass, "Eorzean time in coordinates",
            "Show Eorzea time beside the map coordinates.", "ShowEorzeaTime", section: "Chrome & motion",
            configureGroup: "coordinates");
        Add("sub-zone", "Time and info", AtlasIcons.MapPin, "Area name when you arrive",
            "Show the name of the area you just entered for a moment.", "SubZoneBanner");
        Add("mute-map-sound", "Time and info", AtlasIcons.Bell, "Mute the game's map sound",
            "No sound from the game when the map opens.", "SuppressNativeMapOpenSound");
        Add("whats-new", "Time and info", AtlasIcons.Sparkles, "Show what's new",
            "Show a short What's new window once after each update, and a small badge on the settings button when "
            + "there is something new in the Changelog.", "ShowWhatsNew");
        if (items.Select(t => t.Id).Distinct(StringComparer.Ordinal).Count() != items.Count
            || items.Select(t => t.ConfigPath).Distinct(StringComparer.Ordinal).Count() != items.Count
            || items.Any(t => !Groups.Contains(t.Group) || string.IsNullOrWhiteSpace(t.Description)))
            throw new InvalidOperationException(
                "Tweak catalog must have unique IDs/bindings and complete UI metadata.");
        return items.ToArray();
    }
}
