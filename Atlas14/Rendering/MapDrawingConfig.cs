using System.Drawing;
using System.Numerics;
using System.Text.Json.Serialization;
using Atlas14.Compat.Configuration;

namespace Atlas14.Rendering;

public partial class MapDrawingConfig : CharacterConfiguration {
    public bool ScaleWithFrame = true;
    public bool ClampToMap = true;
    public bool FitSmallRoomsToContent = true;
    [JsonIgnore]
    public bool ViewportSmallMap { get; set; }

    public bool ShowEnemies = false;

    public bool Palette = true;
    public bool PaletteTeleportButton = true;
    public bool PaletteShowUnattuned = true;
    public int PaletteMaxResults = 8;
    public bool PaletteHintSeen = false;

    public bool QuestSpotlight = true;
    public float SpotlightDim = .35f;
    public bool SpotlightPulse = true;
    public float SpotlightSeconds = 8;
    public bool SpotlightIncludePlayer = true;
    public bool SpotlightDistanceChip = true;
    public bool SpotlightGuideLine = true;
    public bool SpotlightHideOthers = true;

    public MarkerSettings Markers = new();
    public string ActiveLens = "Explore";
    public global::System.Collections.Generic.List<Lens> CustomLenses = [];
    public bool LensTintsMap = false;
    public bool LensAuto = true;
    public int LensCycleKey = 0;
    public MarkerPeekKey PeekKey = MarkerPeekKey.RightAlt;
    public bool QuickFilterBar = true;
    public void ResetMarkers() => Markers = new MarkerSettings();

    [JsonInclude, JsonPropertyName("VisualStyle"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    private int LegacyLayout { get; set; }

    private void MigrateRetiredSettings() {
        // The previous layout blocked these actions even when their saved switches were on.
        if (LegacyLayout != 0) {
            TravelActions = PaletteTeleportButton = AetheryteChips = false;
            UseAethernetWindow = QuestLogReplaceJournal = GhostMode = false;
            LensCycleKey = 0;
            TravelActionsInitialized = true;
            LegacyLayout = 0;
        }
        if (ReduceMotion)
            InterfaceAnimations = InterfaceAnimationMode.Off;
        ReduceMotion = false;
    }

    public bool ReduceMotion = false;
    public MotionSettings Motion = new();

    public int MarkerStyle = 1;
    public int HoverCardStyle = 0;
    public Vector4 AccentColor = AtlasTheme.DefaultAccent;
    public float FlatMarkerSize = 13;
    public bool HoverCardSwatch = true;
    public Vector4 PoiMarkerColor = AtlasTheme.Poi;
    public Vector4 TransportMarkerColor = AtlasTheme.Transport;
    public Vector4 ObjectiveMarkerColor = AtlasTheme.Objective;
    public Vector4 LinkMarkerColor = AtlasTheme.Link;
    public Vector4 ServiceMarkerColor = AtlasTheme.Service;
    public Vector4 PartyMarkerColor = AtlasTheme.Party;
    public Vector4 OtherPlayerMarkerColor = Vector4.One;
    public Vector4 EnemyEngagedMarkerColor = new(1f, .38f, .32f, .9f);
    public Vector4 EnemyIdleMarkerColor = new(1, 1, 1, .4f);
    public bool FlatPlayer = true;
    public bool PlayerInnerHighlight = true;
    public float SoftConeLength = 160;
    public float SoftConeOpacity = .5f;
    public bool SegmentedToolbar = true;
    public float IconSize = 16;
    public bool AutoHideChrome = true;
    public float ChromeIdleDelay = 0;
    public float ChromeFadeDurationMs = 403;
    public float ChromeTitleMinAlpha = .73f;
    public float ChromeControlsMinAlpha = 0;
    public bool PinChrome = false;
    public float ChromeScale = 1;
    public bool RestoreOpacityOnHover = true;
    public ChromeAnchor ToolbarAnchor = ChromeAnchor.TopCenter;
    public bool ToolbarAnchorExplicit = false;
    public ChromeAnchor FilterBarAnchor = ChromeAnchor.BottomLeft;
    public ChromeAnchor LocationAnchor = ChromeAnchor.TopLeft;
    public ChromeAnchor CoordinateAnchor = ChromeAnchor.BottomCenter;
    public ChromeAnchor TravelCardAnchor = ChromeAnchor.TopCenter;

    public bool NeutralFrame = true;
    public FramePreset FramePreset = FramePreset.Hairline;
    public float FlatCornerRadius = 12;
    public int FrameFont = 0;
    public bool FeatherEnabled = false;
    public float FeatherWidth = 25;
    public bool RingEnabled = true;
    public float RingThickness = 5.9f;
    public Vector4 RingColorA = new(.943128f, .151973f, .151973f, .12f);
    public Vector4 RingColorB = new(.336493f, .25835f, .25835f, .12f);
    public Vector4 RingAccentColor = new(1, 1, 1, .95f);
    public float RingAngle = 85;
    public float RingSweepWidth = 180;
    public float RingIntensity = 1;
    public bool RingRotate = true;
    public float RingRotationSpeed = -9.6f;

    [JsonIgnore] public bool UseCustomWindowChrome => HideWindowFrame || NeutralFrame;

    public bool ShowCoordinateBar = true;
    public bool HideOverlappingLabels = true;
    public Vector4 MapLabelColor = Vector4.One;

    public float IconScale = 0.50f;
    public bool FollowPlayer = true;
    public bool FollowReturnToPlayer = true;
    public FollowReturnTrigger FollowReturnTrigger = FollowReturnTrigger.WhenPlayerMoves;
    public float FollowReturnIdleSeconds = 3;
    public float FollowReturnEaseMs = 658;
    public bool ScalePlayerCone = true;
    public float ConeSize = 123.5f;
    public bool HideWindowFrame = true;
    public bool ShowTitleOnMap = true;
    public bool MapCircle = false;
    public bool ScaleWithZoom = true;
    public Vector4 AreaColor = ColorVector(KnownColor.CornflowerBlue) with { W = 0.33f };
    public Vector4 AreaOutlineColor = ColorVector(KnownColor.CornflowerBlue) with { W = 0.30f };
    public Vector4 QuestAreaColor = new(0.25f, 0.55f, 1.0f, 0.20f);
    public Vector4 QuestAreaOutlineColor = new(0.25f, 0.55f, 1.0f, 0.85f);
    public Vector4 PlayerConeColor = ColorVector(KnownColor.CornflowerBlue) with { W = 0.33f };
    public Vector4 PlayerConeOutlineColor = ColorVector(KnownColor.CornflowerBlue) with { W = 1.0f };
    public bool ShowPlayerIcon = true;
    public float PlayerIconScale = .82f;
    public PlayerArrowSmoothing PlayerArrowSmoothing = global::Atlas14.Rendering.PlayerArrowSmoothing.Low;
    public PlayerArrowDirection ArrowPoints = PlayerArrowDirection.Character;
    [JsonIgnore]
    public bool DebugMode = false;
    public bool TextPixelSnap = false;
    public int TextOversampleH = 1;

    protected static Vector4 ColorVector(KnownColor color) {
        var value = Color.FromKnownColor(color);
        return new Vector4(value.R, value.G, value.B, value.A) / 255.0f;
    }
}