using System.Numerics;
using Atlas14.Pins;

namespace Atlas14.Rendering;

internal readonly record struct PinScope((ulong Key, long Session) View, int Revision, PinPlace Place);

internal sealed class PinInput {
    private int lastFrame = -1;
    private PinScope scope;
    private UserPin? pressed;
    private Vector2 start;
    internal UserPin? Card { get; private set; }
    internal bool Pending => Card != null || pressed != null;
    internal bool BlockMap { get; private set; }

    internal static bool Label(PinLabelMode mode, bool hovered) => mode == PinLabelMode.Always
        || mode == PinLabelMode.OnHover && hovered;

    internal void Clear() => Card = pressed = null;

    internal UserPin? CardForDraw(PinScope current, bool available) {
        if (scope != current || !available)
            Clear();
        return Card;
    }

    // BlockMap owns the entire dismissal frame, but a left press must still be able to become a pan.
    internal UserPin? Step(int frame, PinScope current, bool allowed, bool cardVisible, UserPin? hit,
        bool insideCard, bool right, bool left, bool down, bool released, bool dragging, Vector2 mouse,
        float threshold) {
        if (frame != lastFrame + 1)
            Clear();
        lastFrame = frame;
        var hadCard = Card != null;
        BlockMap = hadCard || right && hit != null;
        if (scope != current || !allowed || !cardVisible)
            Clear();
        scope = current;
        if (!allowed || hadCard) {
            if (!insideCard && (left || right))
                Clear();
            return null;
        }
        if (right || dragging) {
            pressed = null;
            if (right && !dragging && !down && !released)
                Card = hit;
            return null;
        }
        if (left) {
            pressed = hit;
            start = mouse;
        }
        if (pressed != null && !(Vector2.DistanceSquared(start, mouse) < threshold * threshold))
            pressed = null;
        var click = released && pressed != null && pressed == hit;
        if (!down)
            pressed = null;
        return click ? hit : null;
    }
}
