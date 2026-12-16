#if ATLAS14_PREVIEW
using ImGuiNET;
#else
#endif

namespace Atlas14.Rendering;

public sealed partial class MapAssistance {
    private readonly SectionHeaderCache travelHeading = new();
    private void CardHeading(string label, string name, string detail, string subtitle = "") =>
        SectionHeader.Travel(travelHeading, label, name, detail, subtitle, AtlasTheme.ChromeScale);

    internal static bool QuietButton(string text) =>
        global::Atlas14.Rendering.ActionButton.Draw(text, text, new(ActionFaces.Quiet));

    internal static bool ActionButton(string text, char icon) =>
        global::Atlas14.Rendering.ActionButton.Draw(text, text, new(ActionFaces.Action, Icon: icon));

    internal static bool PrimaryTravelButton(string text, char icon) =>
        global::Atlas14.Rendering.ActionButton.Draw(text, text, new(ActionFaces.PrimaryTravel, Icon: icon));
}
