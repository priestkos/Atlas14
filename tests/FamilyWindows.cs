// Run with dotnet run --file tests/FamilyWindows.cs in the isolated build.
#:project ../Atlas14/Atlas14.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false
using Atlas14.Data;
using Atlas14.Rendering;
using Atlas14.Windows;
using System.Runtime.CompilerServices;

var dev = Environment.GetEnvironmentVariable("DALAMUD_HOME") ?? Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev");
System.Runtime.Loader.AssemblyLoadContext.Default.Resolving += (context, name) => {
    var file = Path.Combine(dev, name.Name + ".dll");
    return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
};
Run();
var picker = File.ReadAllText("Atlas14/Compat/Window/SelectionWindowBase.cs");
foreach (var action in new[] { "Confirm", "Cancel" }) {
    if (!picker.Contains($"SecondaryControls.Button(\"{action}\"") || !picker.Contains("ImGui.GetFrameHeight()"))
        throw new InvalidOperationException($"{action} needs a family button and space for the active frame height");
    Console.WriteLine($"PASS {action} uses the family button and a measured footer (source check)");
}
if (!picker.Contains("ImGui.IsItemFocused() && (ImGui.IsKeyPressed(ImGuiKey.Enter, false)")
    || !picker.Contains("ImGui.IsKeyPressed(ImGuiKey.KeypadEnter, false)")
    || !picker.Contains("ImRaii.Disabled(selected.Count is 0)"))
    throw new InvalidOperationException("Search Enter must not change selection on footer activation or key repeat");
var resultRows = File.ReadAllText("Atlas14/Classes/SelectionWindowComponents/DrawableOption.cs");
if (!resultRows.Contains("ImGui.GetTextLineHeight()") || !resultRows.Contains("CellPadding.Y"))
    throw new InvalidOperationException("Selection rows must centre the text block with current line and cell metrics");

[MethodImpl(MethodImplOptions.NoInlining)]
static void Run() {
    Atlas14.System.SystemConfig = new SystemConfig();
    foreach (var type in new[] { typeof(ConfigurationWindow), typeof(FlagHistoryWindow), typeof(QuestListWindow), typeof(MapSelectionWindow) }) {
        // Bypass command registration and sheet reads. Only the host's pre-open motion policy runs.
        var window = RuntimeHelpers.GetUninitializedObject(type);
        var fade = type.GetProperty("DisableFadeInFadeOut")!;
        fade.SetValue(window, true);
        foreach (var mode in new[] { InterfaceAnimationMode.Full, InterfaceAnimationMode.Off, InterfaceAnimationMode.Reduced, InterfaceAnimationMode.Full }) {
            Atlas14.System.SystemConfig.InterfaceAnimations = mode;
            type.GetMethod("PreOpenCheck")!.Invoke(window, null);
            if ((bool)fade.GetValue(window)! != (mode != InterfaceAnimationMode.Full))
                throw new InvalidOperationException($"{type.Name} window fade policy: {mode}");
        }
        Console.WriteLine($"PASS {type.Name} follows full, off, reduced and restored motion");
    }
}
