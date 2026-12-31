/*
    Copyright (C) 2022  MidoriKami

    This program is free software: you can redistribute it and/or modify
    it under the terms of the GNU Affero General Public License as
    published by the Free Software Foundation, either version 3 of the
    License, or (at your option) any later version.

    This program is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
    GNU Affero General Public License for more details.

    You should have received a copy of the GNU Affero General Public License
    along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;

namespace Atlas14.Compat.Window;

[Flags]
public enum WindowFlags { None = 0, OpenImmediately = 1, IsConfigWindow = 2, RequireLoggedIn = 4, }

public abstract class Window : Dalamud.Interface.Windowing.Window {
    private bool isCollapsed;
    public IDalamudPluginInterface PluginInterface { get; set; } = null!;
    public WindowManager ParentWindowManager { get; set; } = null!;

    public WindowFlags WindowFlags { get; set; }

    protected Window(string windowName, Vector2 size, bool fixedSize = false) : base(windowName) {
        SizeConstraints = new WindowSizeConstraints {
            MinimumSize = size,
            MaximumSize = fixedSize ? size : new Vector2(float.PositiveInfinity), };

        if (fixedSize) {
            Flags |= ImGuiWindowFlags.NoResize;
        }

        DisableFadeInFadeOut = true;

        Collapsed = false;
        CollapsedCondition = ImGuiCond.Always;
    }

    // Dalamud checks the fade flag immediately after PreOpenCheck. Map overlays
    // override this callback and retain their own visibility transitions.
    public override void PreOpenCheck() =>
        DisableFadeInFadeOut = System.SystemConfig?.EffectiveInterfaceMotion != Rendering.InterfaceAnimationMode.Full;

    private Windows.SettingsTheme? toolTheme;

    public override void PreDraw() => toolTheme = Windows.SettingsTheme.Push(System.SystemConfig, this is Windows.ConfigurationWindow);

    public override void PostDraw() {
        var theme = toolTheme;
        toolTheme = null;
        theme?.Pop();
    }

    public virtual void Load() {
    }

    protected abstract void DrawContents();

    public void Open()
        => IsOpen = true;

    public void Close()
        => IsOpen = false;

    public void UnCollapseOrShow() {
        if (isCollapsed) {
            isCollapsed = false;
            Collapsed = false;
            IsOpen = true;
        }
        else {
            IsOpen = true;
        }
    }

    public void UnCollapseOrToggle() {
        if (isCollapsed) {
            isCollapsed = false;
            Collapsed = false;
            IsOpen = true;
        }
        else {
            Toggle();
        }
    }

    public override void Update()
        => isCollapsed = true;

    public override void Draw() {
        isCollapsed = false;
        Collapsed = null;

        DrawContents();
    }
}
