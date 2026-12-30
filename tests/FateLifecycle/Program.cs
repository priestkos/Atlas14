using System.Numerics;
using Atlas14.Rendering;

var failures = 0;
var cases = 0;
void Test(string name, Action<MapDrawContext, FatePanel> run) {
    var context = MapDrawContext.Current = new();
    cases++;
    try { run(context, context.Fates); }
    catch (Exception e) { failures++; Console.WriteLine($"FAIL {name}: {e.Message}"); }
}
void Check(bool ok, string message) {
    if (!ok) throw new Exception(message);
}
foreach (var reason in new[] { FateList.OtherMapReason, FateList.NoRoomReason }) {
    foreach (var reopen in new[] { false, true }) {
        Test($"previous {reason} reopen={reopen}", (c, f) => {
            c.Block(reason);
            c.Open(f);
            c.Frame(f);
            Check(f.Reason == reason, "missing initial refusal");
            if (reopen) f.OnClose();
            c.Block("");
            Check(f.RequestOpen(), "rejected stale reason");
            if (reopen) c.Open(f);
            c.Frame(f);
            Check(f.IsOpen && f.Reason == "", "fresh request lost");
        });
    }
}
Test("automatic quest then manual quest", (c, f) => {
    c.Config.QuestLogOpenWithMap = true;
    f.RequestOpen();
    c.Open(f);
    Check(c.QuestLog.IsOpen, "quest did not auto-open");
    c.Frame(f);
    Check(f.IsOpen && !c.QuestLog.IsOpen, "auto quest displaced explicit FATE");
    c.QuestLog.Toggle();
    c.Frame(f);
    Check(!f.IsOpen && c.QuestLog.IsOpen, "manual quest lost");
    f.Toggle();
    Check(f.IsOpen && !c.QuestLog.IsOpen, "manual FATE lost");
});
Test("pinned with room", (c, f) => {
    c.Config.QuestLogPinned = true;
    c.Open(f);
    f.RequestOpen();
    c.Frame(f);
    Check(f.IsOpen && c.QuestLog.IsOpen, "pinned panel displaced");
});
foreach (var reason in new[] { FateList.OtherMapReason, FateList.NoRoomReason, FateList.PvpReason, "missing" }) {
    Test($"current refusal {reason}", (c, f) => {
        c.Config.QuestLogOpenWithMap = true;
        c.Open(f);
        c.Frame(f);
        f.RequestOpen();
        c.Block(reason);
        c.Frame(f);
        Check(!f.IsOpen && c.QuestLog.IsOpen, "invalid request disturbed panels");
        c.Block("");
        c.Frame(f);
        Check(!f.IsOpen, "refusal replayed");
    });
}
Test("cancel before prepare", (c, f) => {
    f.RequestOpen();
    f.OnClose();
    c.Open(f);
    c.Frame(f);
    Check(!f.IsOpen, "cancelled request replayed");
});
Test("consume while already open", (c, f) => {
    c.Open(f);
    f.RequestOpen();
    c.Frame(f);
    Check(f.IsOpen, "request lost");
    c.Open(f);
    c.Frame(f);
    Check(!f.IsOpen, "consumed request replayed");
});
foreach (var enable in new[] { false, true }) {
    Test($"pending command cancellation enable={enable}", (c, f) => {
        var commands = new Atlas14.Commands();
        var handler = commands.Handler;
        (enable ? handler.EnableDelegate : handler.ToggleDelegate)("");
        handler.ToggleDelegate("");
        c.Open(f);
        c.Frame(f);
        Check(!f.IsOpen && commands.Opens == 1, $"open={f.IsOpen}, map calls={commands.Opens}");
        handler.ToggleDelegate("");
        c.Frame(f);
        Check(f.IsOpen && commands.Opens == 2, "fresh toggle lost");
        handler.ToggleDelegate("");
        Check(!f.IsOpen && commands.Opens == 2, "visible toggle reopened map");
    });
}
Console.WriteLine($"{cases - failures}/{cases} passed");
return failures == 0 ? 0 : 1;

namespace Atlas14 {
    partial class Commands {
        public sealed class Binding {
            public required string BaseActivationPath;
            public required Action<string> EnableDelegate, DisableDelegate, ToggleDelegate;
        }
        public readonly Binding Handler;
        public int Opens;
        public Commands MapWindow => this;
        public void OpenFateList() { Opens++; MapDrawContext.Current.Fates.RequestOpen(); }
    }
}
namespace Atlas14.Rendering {
    public class MapDrawContext : IFateListSource, IMapWindowHost {
        public static MapDrawContext Current { get; set; } = new();
        public MapDrawingConfig Config { get; } = new();
        public Quest QuestLog { get; } = new();
        public FatePanel Fates { get; } = new();
        public object QuestLogSource => this;
        public IFateListSource? FateSource => missing ? null : this;
        bool missing;
        public bool IsPvP { get; set; }
        public MapDrawContext? Palette => null;
        public MapDrawContext? Assistance => null;
        public MapDrawContext? PinLayer => null;
        public bool CapturesInput => false;
        public bool IsOpen => false;
        public FateListSnapshot Snapshot => throw new NotSupportedException();
        public bool Locate(FateListEntry fate) => throw new NotSupportedException();
        public string Unavailable { get; set; } = "";
        public void Open(FatePanel f) { QuestLog.OnOpen(Config); f.OnOpen(); }
        public void Frame(FatePanel f) => f.Prepare(this, default, new(900, 600));
        public void Block(string reason) {
            missing = reason == "missing";
            IsPvP = reason == FateList.PvpReason;
            Unavailable = reason == FateList.OtherMapReason ? reason : "";
            Config.QuestLogPinned = reason == FateList.NoRoomReason;
            QuestLog.Bounds = new(Config.QuestLogPinned ? 150 : 500, 0, 800, 500);
        }
    }
    public interface IMapWindowHost { MapDrawingConfig Config { get; } MapDrawContext? Palette { get; } }
    public class MapDrawingConfig {
        public bool QuestLogPinned, QuestLogOpenWithMap;
        public bool QuestLogRememberSearch => false;
    }
    public partial class Quest {
        bool requestedOpen, keyboard, rowKeyboard, focusSearch, initialized, gesture, swallowEscape, searchOpen;
        string query = "";
        Action? Closed => null;
        void HideSearch() { }
        void CloseDetail() { }
        public Vector4 Bounds = new(500, 0, 800, 500);
        public Vector4 DetailBounds => default;
    }
    public struct QuestLogLayout {
        public Vector4 Panel => new(600, 0, 900, 500);
        public bool ReservePanel => true;
        public Vector4 ToggleAt(int index) => default;
        internal static QuestLogLayout ForHost(IMapWindowHost host, Vector2 pos, Vector2 size, float width,
            out float min, out float max) { min = 0; max = size.X; return default; }
    }
    static class ChromeLayout { public static bool QuestButtonsShown(MapDrawContext c) => true; }
    static class AtlasTheme { public const float ChromeScale = 1, Gap = 8; }
    static class FateProgress { public static string FormatTime(long t) => throw new NotSupportedException(); }
}
