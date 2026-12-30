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
    (root / 'FateList.cs').write_bytes((rendering / 'FateList.cs').read_bytes())
    (root / 'Program.cs').write_bytes((here / 'Program.cs').read_bytes())
    (root / 'Panels.cs').write_text('using System.Numerics;\nnamespace Atlas14.Rendering;\n'
        + section(fate, 'public sealed class FatePanel', '    private static readonly PillProfile')
        + section(fate, '    private readonly List<', '    private static bool Over(')
        + section(fate, '    public void Prepare(', '        swallowEscape &= ImGui.') + '    }\n'
        + section(fate, '    private Vector4 Place(', '    public void Draw(') + '}\n'
        + 'partial class Quest {\n'
        + section(quest, '    private void CloseLog(', '    public bool PointerOver')
        + section(quest, '    public void OnOpen(', '    public void OnClose(')
        + section(quest, '    public void Toggle()', '    private static bool Over(') + '}\n', encoding='utf-8')
    plugin = (rendering.parent / 'Atlas14Plugin.cs').read_text(encoding='utf-8-sig')
    command = section(plugin, 'BaseActivationPath = "/fatelist"', '        });')
    (root / 'Commands.cs').write_text('namespace Atlas14; partial class Commands { '
        + 'public Commands() { var System = this; Handler = new() { ' + command + ' }; } }', encoding='utf-8')
    result = subprocess.run(['dotnet', 'run', '-c', 'Debug'], cwd=root, check=False)
raise SystemExit(result.returncode)
