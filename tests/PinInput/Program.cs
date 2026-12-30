using Atlas14.Rendering;
using System.Numerics;

int checks = 0, failures = 0;
void Check(bool ok, string name) {
    checks++;
    if (!ok) {
        failures++;
        Console.WriteLine("FAIL: " + name);
    }
}

HostReplay.Run(Check);

var rendering = Path.GetFullPath("../../../../../Atlas14/Rendering", AppContext.BaseDirectory);
var overlay = File.ReadAllText(Path.Combine(rendering, "PinOverlay.cs"));
var window = File.ReadAllText(Path.Combine(rendering, "MapWindowFrame.cs"));
Check(!overlay.Contains("hover = pin;") && !overlay.Contains("lastHover"), "hover cannot open or time out actions");
Check(overlay.Contains("ImGui.IsMouseClicked(ImGuiMouseButton.Right)"), "pin receives right click");
var hit = window.IndexOf("PrepareMarkers(host", StringComparison.Ordinal);
var dynamicDraw = window.IndexOf("host.Renderer.DrawDynamicElements()", StringComparison.Ordinal);
Check(hit >= 0 && hit < dynamicDraw && dynamicDraw < window.IndexOf("DrawMarkers(host)", StringComparison.Ordinal),
    "pin claims input before dynamic marker callbacks and paints afterward");

var a = new UserPin();
var b = new UserPin();
var input = new PinInput();
var scope = new PinScope((1, 1), 1, default);
int frame = 0;
UserPin? Step(UserPin? hit = null, bool right = false, bool left = false, bool held = false,
    bool released = false, bool dragging = false, bool allowed = true, bool visible = true,
    bool inside = false, float x = 0) {
    var selected = input.Step(++frame, scope, allowed, visible, hit, inside,
        right, left, left || held, released, dragging, new Vector2(x, 0), 6);
    input.CardForDraw(scope, true);
    return selected;
}
Step(a);
Check(input.Card == null && !input.BlockMap, "hover is passive");
foreach (var mode in Enum.GetValues<PinLabelMode>()) {
    Check(PinInput.Label(mode, true) == (mode != PinLabelMode.Never), $"{mode} hovered");
    Check(PinInput.Label(mode, false) == (mode == PinLabelMode.Always), $"{mode} away");
}
Check(Step(a, right: true) == null && input.Card == a && input.BlockMap, "right opens only actions");
for (int i = 0; i < 180; i++) Step(b);
Check(input.Card == a, "crossing another pin does not retarget or expire");
Step(left: true, inside: true);
Check(input.Card == a && input.BlockMap, "card button press is retained");
Step(released: true, inside: true);
Check(input.Card == a && input.BlockMap, "card button release cannot start map action");
foreach (bool right in new[] { true, false }) {
    Step(b, right: right, left: !right);
    Check(input.Card == null && input.BlockMap, "outside dismiss consumes press");
    Check(Step(b, released: true) == null && !input.BlockMap, "no stale release");
    Step(a, right: true);
}
Step(allowed: false);
Check(input.Card == null, "escape/focus loss cancels");
Step(a, right: true, allowed: false);
Check(input.Card == null, "blocked press");
Step(a, right: true);
Step(visible: false);
Check(input.Card == null, "pin disappeared");
Step(a, right: true);
frame++;
Step();
Check(input.Card == null && !input.BlockMap, "skipped frame");
foreach (var next in new[] { scope with { View = (1, 2) }, scope with { Revision = 2 },
    scope with { Place = new(1, 2, 3, null) } }) {
    Step(a, right: true);
    Check(input.Card == a, "fresh open");
    scope = next;
    Step();
    Check(input.Card == null, "view/store/place change");
}
Step(a, left: true);
Check(!input.BlockMap, "left allows map pan");
Step(a, held: true);
Check(Step(a, released: true) == a && Step(a, released: true) == null, "one Spotlight on release");
Step(a, left: true);
Step(held: true, dragging: true);
Check(Step(a, released: true) == null, "drag back");
Step(a, left: true);
Check(Step(a, released: true, x: 6) == null, "release at threshold");
Step(a, left: true);
Check(Step(b, released: true) == null, "release on different pin");
Step(a, left: true);
frame++;
Check(Step(a, released: true) == null, "no stale press");
Step(a, right: true, held: true);
Check(input.Card == null && input.BlockMap, "right during left hold cannot open either menu");

Step();
Step(a, left: true);
Step(a, held: true, x: 12);
Check(Step(a, released: true) == null, "movement cancels even when drag flag is reset by pan");
Step(a, left: true);
Step(a, held: true, allowed: false);
Check(Step(a, released: true) == null, "capture interruption cancels click");
Step(a, left: true);
scope = scope with { Revision = 3 };
Check(Step(a, released: true) == null, "revision cancels click");
Step(right: true);
Check(input.Card == null && !input.BlockMap, "ordinary map context menu remains available");
var menu = File.ReadAllText(Path.Combine(rendering, "ContextMenu.cs"));
Check(window.Contains("context.WindowMoveInputBlocked |= pins?.BlockMap == true;")
    && menu.Contains("!MapDrawContext.Current.WindowMoveInputBlocked"), "Atlas context menu observes pin claim");
Check(window.Contains("if (MapDrawContext.Current.Assistance?.PinLayer?.BlockMap == true || panelInput")
    && window.Contains("host.DrawContextMenu(MapDrawOffset)"), "legacy context menu behind input guard");
Check(overlay.Contains("ImGui.IsItemActive()") && overlay.Contains("var clicked = ImGui.InvisibleButton(buttonId"),
    "only ImGui-owned left clicks may Spotlight");
Step(a, right: true);
Check(input.CardForDraw(scope with { Revision = 5 }, true) == null, "revalidate after other markers draw");
Step(b, right: true);
Check(input.CardForDraw(scope, false) == null, "palette took over between input and draw");
Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;
