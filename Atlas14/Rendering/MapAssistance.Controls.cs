
namespace Atlas14.Rendering;

public sealed partial class MapAssistance {
    internal static bool ActionButton(string text, char icon) =>
        global::Atlas14.Rendering.ActionButton.Draw(text, text, new(ActionFaces.Action, Icon: icon));

}
