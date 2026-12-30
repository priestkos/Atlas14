"""Compile production panel transitions without loading ImGui or Dalamud."""
from pathlib import Path
import subprocess
import tempfile

here = Path(__file__).resolve().parent
rendering = here.parents[1] / 'Atlas14' / 'Rendering'


def section(text, start, end):
    first = text.index(start)
    return text[first:text.index(end, first)]


fate = (rendering / 'FatePanel.cs').read_text(encoding='utf-8-sig')
quest = (rendering / 'QuestLogPanel.cs').read_text(encoding='utf-8-sig')
with tempfile.TemporaryDirectory(dir=here) as tmp:
    root = Path(tmp)
    (root / 'Lifecycle.csproj').write_text('''<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable>
    <NoWarn>CS0414</NoWarn>
  </PropertyGroup>
</Project>''')
    (root / 'Serialization.cs').write_bytes((rendering.parent / 'Compat/Configuration/Configuration.Serialization.cs').read_bytes())
    (root / 'QuestConfig.cs').write_bytes((rendering / 'MapDrawingConfig.QuestLog.cs').read_bytes())
    (root / 'FateList.cs').write_bytes((rendering / 'FateList.cs').read_bytes())
    (root / 'Program.cs').write_bytes((here / 'Program.cs').read_bytes())
    (root / 'Panels.cs').write_text('using System.Numerics;\nnamespace Atlas14.Rendering;\n'
        + section(fate, 'public sealed class FatePanel', '    private static readonly PillProfile')
        + section(fate, '    private readonly List<', '    private static bool Over(')
        + section(fate, '    public void Prepare(', '        swallowEscape &= ImGui.') + '    }\n'
        + section(fate, '    private Vector4 Place(', '    public void Draw(') + '}\n'
        + 'partial class Quest {\n'
        + section(quest, '    private void CloseLog(', '    public bool PointerOver')
        + section(quest, '    public void OnOpen(', '    private static bool Over(') + '}\n', encoding='utf-8')
    plugin = (rendering.parent / 'Atlas14Plugin.cs').read_text(encoding='utf-8-sig')
    command = section(plugin, 'BaseActivationPath = "/fatelist"', '        });')
    (root / 'Commands.cs').write_text('namespace Atlas14; partial class Commands { '
        + 'public Commands() { var System = this; Handler = new() { ' + command + ' }; } }', encoding='utf-8')
    window = (rendering.parent / 'Windows' / 'MapWindow.cs').read_text(encoding='utf-8-sig')
    toolbar = (rendering.parent / 'Classes/MapWindowComponents/MapToolbar.cs').read_text(encoding='utf-8-sig')
    config = (rendering / 'MapDrawingConfig.cs').read_text(encoding='utf-8-sig')
    system = (rendering.parent / 'Data/SystemConfig.cs').read_text(encoding='utf-8-sig')
    renderer = (rendering / 'MapRendererFrame.cs').read_text(encoding='utf-8-sig')
    follow = (rendering / 'FollowReturn.cs').read_text(encoding='utf-8-sig')
    if 'JournalController' in plugin or '/journal' in plugin or (rendering.parent / 'Controllers/AddonJournalController.cs').exists():
        raise AssertionError('native journal integration still present')
    presets = (rendering.parent / 'Windows/SettingsPresets.cs').read_text(encoding='utf-8-sig')
    entry = (rendering.parent / 'Windows/SettingsEntry.cs').read_text(encoding='utf-8-sig')
    if '"FollowPlayer"' in presets or 'config.SetFollowPlayer((bool)value)' not in entry:
        raise AssertionError('Follow preference must use its own editor, not a preset')
    (root / 'Follow.cs').write_text('using System.Numerics; namespace Atlas14.Rendering; '
        + section(follow, 'public enum FollowState', '    private Vector2 velocity,')
        + 'private Vector2 velocity, previousPlayer = default, movementAnchor;'
        + 'private double lastInteraction; private ulong? map; private bool enabled;\n'
        + section(follow, '    public void Reset()', '    public Vector2 Update(') + '}\n'
        + 'public partial class MapDrawingConfig { '
        + section(config, '    public bool FollowPlayer', '    public FollowReturnTrigger FollowReturnTrigger')
        + section(system, '    public bool FollowOnOpen', '    public bool AutoSwitchOnZoneChange')
        + section(system, '    public CenterTarget CenterOnOpen', '    public bool EnableShiftDragMove') + '}\n'
        + 'partial class FollowHost { public void Open() { '
        + section(window, '        if (ProcessingCommand)', '        System.MapRenderer.Frame.CenterOnOpen(')
        + '} public void Drag() { var host = this; var drag = true; '
        + section(renderer, '        if (!viewportMotion.Interact(', '    public void PanViewport(')
        + 'public void Click() { '
        + section(toolbar, '            case ToolbarAction.Follow: {', '                    break;').split('{', 1)[1]
        + '} }', encoding='utf-8')
    result = subprocess.run(['dotnet', 'run', '-c', 'Debug'], cwd=root, check=False)
raise SystemExit(result.returncode)
