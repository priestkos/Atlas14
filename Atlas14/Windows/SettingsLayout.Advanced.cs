using System;
using System.Collections.Generic;
using System.Linq;
using Atlas14.Rendering;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    private static HashSet<string> AdvancedPaths() {
        string[] advanced = [
            "MapColour.HueShift", "MapColour.Tint", "MapColour.TintStrength", "MapColour.GradientEnabled",
            "MapColour.Shadow", "MapColour.Mid", "MapColour.Highlight", "FeatherWidth", "RingThickness",
            "RingColorA", "RingColorB", "RingAccentColor", "RingAngle", "RingSweepWidth", "RingIntensity",
            "RingRotate", "RingRotationSpeed",
            "TravelConfirmGil", "RememberMapLens", "FollowReturnIdleSeconds", "FollowReturnEaseMs",
            "LockCenterOnMap", "ZoomLocked", "UseLinearZoom", "ZoomSpeed", "PaletteImagery",
            "PaletteMaxResults", "QuestLogWidth", "SwitchInDuties", "EdgePointerMax",
            "EdgePointerDistance", "ScaleTextWithZoom", "HideOverlappingLabels", "SpotlightDim", "SpotlightPulse",
            "SpotlightSeconds",
            "CustomLenses", "LensTintsMap", "LensCycleKey", "PeekKey",
            "PoiMarkerColor", "TransportMarkerColor", "ObjectiveMarkerColor", "LinkMarkerColor",
            "ServiceMarkerColor", "PartyMarkerColor", "OtherPlayerMarkerColor", "EnemyEngagedMarkerColor",
            "EnemyIdleMarkerColor", "ScalePlayerCone", "PlayerInnerHighlight", "SoftConeLength",
            "SoftConeOpacity", "ShowRadarInDuties",
            "RadarColor", "RadarOutlineColor", "AreaColor", "AreaOutlineColor", "QuestAreaColor", "QuestAreaOutlineColor",
            "ChromeTitleMinAlpha", "ChromeControlsMinAlpha", "ChromeIdleDelay", "ChromeFadeDurationMs",
            "GhostRestoreDelay", "ToolbarAnchor", "LocationAnchor", "CoordinateAnchor",
            "TravelCardAnchor", "SegmentedToolbar", "IconSize",
            "ShowRegionLabel", "ShowMapLabel",
            "HoverCardStyle", "HoverCardSwatch", "FlagArrivalRadius",
            "Motion.Pings", "Motion.PingSeconds", "Motion.TrailSeconds", "Motion.TrailOpacity", "Motion.EaseFollow",
            "Motion.EaseZoom", "Motion.PanInertiaStrength", "Motion.SettleSeconds", "Motion.ZoneTransition",
            "Motion.ZoneSeconds", "Motion.ZoneSlidePixels",
            "HideWindowFrame", "HideWindowBackground", "DebugMode",
        ];
        return [.. advanced, .. Enum.GetValues<MarkerGroup>().Select(group => "Filters." + group)];
    }
}
