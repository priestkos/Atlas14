using System.Numerics;
using System.Text.Json;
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
Test("explicit follow off survives reopening", (c, f) => {
    var host = new FollowHost();
    host.Click();
    Check(!host.SystemConfig.FollowPlayer, "toggle did not turn off");
    host.Open();
    Check(!host.SystemConfig.FollowPlayer && host.Opens == 0, "open forced follow");
    Check(c.Saves == 1, "toolbar did not save");
    var options = Atlas14.Compat.Configuration.Configuration.SerializerOptions;
    var restored = new FollowHost { SystemConfig = JsonSerializer.Deserialize<MapDrawingConfig>(
        JsonSerializer.Serialize(host.SystemConfig, options), options)! };
    restored.Open();
    Check(!restored.SystemConfig.FollowPlayer && restored.Opens == 0, "reload forced follow");
    restored.Click();
    Check(restored.SystemConfig.FollowPlayer && restored.Opens == 1 && c.Saves == 2, "cannot resume follow");
});
Test("navigation is temporary", (c, f) => {
    var host = new FollowHost { ProcessingCommand = true };
    host.Open();
    Check(host.SystemConfig.FollowPlayer && !host.SystemConfig.FollowingPlayer && host.Opens == 0, "command overwrote follow preference");
    host.Open();
    Check(host.SystemConfig.FollowingPlayer && host.Opens == 1, "ordinary reopen failed");
});
foreach (var autoReturn in new[] { true, false }) {
    Test($"drag with return={autoReturn}", (c, f) => {
        var host = new FollowHost();
        host.Config.FollowReturnToPlayer = autoReturn;
        host.Drag();
        Check(host.Config.FollowPlayer && host.Config.FollowingPlayer == autoReturn, "drag changed preference or ignored return");
        Check((host.Follow.State == FollowState.Detached) == autoReturn, "wrong drag state");
        var options = Atlas14.Compat.Configuration.Configuration.SerializerOptions;
        var cold = JsonSerializer.Deserialize<MapDrawingConfig>(JsonSerializer.Serialize(host.Config, options), options)!;
        Check(cold.FollowingPlayer, "pause persisted to disk");
        host.Config.FollowOnOpen = false;
        host.Open();
        Check(host.Config.FollowingPlayer == autoReturn && host.Opens == 0, "ignored resume policy");
        host.Config.FollowOnOpen = true;
        host.Open();
        Check(host.Config.FollowingPlayer && host.Opens == 1, "did not resume after drag");
        Check(host.Follow.State == FollowState.Following, "reopened detached");
        host.Click();
        host.Config.ResumeFollow();
        host.Drag();
        Check(!host.Config.FollowingPlayer && !host.Config.FollowPlayer, "navigation overrode explicit off");
    });
}
foreach (var reason in new[] { FateList.OtherMapReason, FateList.NoRoomReason }) {
    foreach (var reopen in new[] { false, true }) {
        Test($"previous {reason} reopen={reopen}", (c, f) => {
            c.Open(f);
            c.Block(reason);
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
Test("no sticky quest on reopen", (c, f) => {
    c.Open(f);
    c.QuestLog.Toggle();
    Check(c.QuestLog.IsOpen, "explicit open failed");
    c.QuestLog.Pin();
    Check(c.QuestLog.IsPinned, "pin failed");
    c.QuestLog.OnClose();
    c.Open(f);
    Check(!c.QuestLog.IsOpen, "pin reopened quest log");
    c.QuestLog.Toggle();
    Check(c.QuestLog.IsOpen, "pin blocked fresh toggle");
});
Test("retired preferences and explicit FATE", (c, f) => {
    var options = Atlas14.Compat.Configuration.Configuration.SerializerOptions;
    c.Config = JsonSerializer.Deserialize<MapDrawingConfig>(
        """{"QuestLogPinned":true,"QuestLogOpenWithMap":true,"QuestLogReplaceJournal":true,"QuestLogKeepOpenOnShow":true}""", options)!;
    var saved = JsonSerializer.Serialize(c.Config, options);
    Check(!saved.Contains("QuestLogPinned") && !saved.Contains("QuestLogOpenWithMap")
        && !saved.Contains("QuestLogReplaceJournal") && !saved.Contains("QuestLogKeepOpenOnShow"), "retired preferences saved");
    f.RequestOpen();
    c.Open(f);
    Check(!c.QuestLog.IsOpen, "quest auto-opened");
    c.Frame(f);
    Check(f.IsOpen && !c.QuestLog.IsOpen, "auto quest displaced explicit FATE");
    c.QuestLog.Toggle();
    c.Frame(f);
    Check(!f.IsOpen && c.QuestLog.IsOpen, "manual quest lost");
    f.Toggle();
    Check(f.IsOpen && !c.QuestLog.IsOpen, "manual FATE lost");
});
Test("pinned with room", (c, f) => {
    c.Open(f);
    c.QuestLog.Toggle();
    c.QuestLog.Pin();
    f.RequestOpen();
    c.Frame(f);
    Check(f.IsOpen && c.QuestLog.IsOpen, "pinned panel displaced");
});
foreach (var reason in new[] { FateList.OtherMapReason, FateList.NoRoomReason, FateList.PvpReason, "missing" }) {
    Test($"current refusal {reason}", (c, f) => {
        c.Open(f);
        c.QuestLog.Toggle();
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
        public int Saves;
        public MapDrawingConfig Config { get; set; } = new();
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
            var pin = reason == FateList.NoRoomReason;
            if (pin && !QuestLog.IsOpen) QuestLog.Toggle();
            if (pin != QuestLog.IsPinned) QuestLog.Pin();
            QuestLog.Bounds = new(pin ? 150 : 500, 0, 800, 500);
        }
    }
    public interface IMapWindowHost { MapDrawingConfig Config { get; } MapDrawContext? Palette { get; } }
    static class Data {
        public static class SystemConfig {
            public static void Save() => MapDrawContext.Current.Saves++;
        }
    }
    public enum CenterTarget { Player, Map }
    partial class FollowHost {
        public MapDrawingConfig SystemConfig = new();
        public FollowHost System => this;
        public FollowHost IntegrationsController => this;
        public bool ProcessingCommand { get; set; }
        public int Opens;
        public MapDrawingConfig Config => SystemConfig;
        public double Now => 1;
        public FollowHost MapRenderer => this;
        public FollowHost Frame => this;
        public FollowHost viewportMotion => this;
        public FollowReturn Follow { get; } = new();
        public bool Interact(MapDrawingConfig config, double now, bool drag) => Follow.Interact(config, now, drag);
        public void OpenOccupiedMap() => Opens++;
    }
    public partial class Quest {
        public void Pin() => TogglePin();
        bool keyboard, rowKeyboard, focusSearch, initialized, gesture, swallowEscape;
        bool InputActive, PointerOver;
        int motionEpoch;
        float Opacity, detailOpacity;
        object? detailQuest;
        uint HoveredQuestId;
        QuestLogLayout Layout;
        List<int> rows = [], sections = [];
        string query = "";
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
