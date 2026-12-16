using System;
using System.Numerics;
using Atlas14.Controllers;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Atlas14.Rendering;

public sealed partial class MapAssistance {
    public AetheryteChoice? Chip { get; private set; }
    public Vector2 ChipButtonCenter { get; private set; }
    public string ChipMessage { get; private set; } = "";
    public Vector2 ChipDismissButtonCenter { get; private set; }
    public Vector4 ChipBounds { get; private set; }
    private AetheryteChoice? retainedChoice;
    private TravelPlacement retainedChipLayout;
    private SpotlightRequest? dismissedTarget;
    private string? chipId;
    private bool chipRequiresTravelActions;
    private (PlaceEntry Target, TravelOffer Offer)? chipQuote;
    private SpotlightRequest? chipTarget;
    private double chipCreated, chipUntil, chipDrawn;
    public float ChipTimeRemaining { get; private set; }

    private void ResetChipQuote() {
        chipQuote = null;
        ChipMessage = "";
    }

    private void DrawAetheryteChip(IMapWindowHost host) {
        var previousBounds = ChipBounds;
        Chip = null;
        ChipBounds = Vector4.Zero;
        var request = ContextTarget(host) ?? StoryTarget(host)
            ?? (host.Renderer.Spotlight.Active ? host.Renderer.Spotlight.Request : null);
        if (request is null)
            dismissedTarget = chipTarget = null;
        if (!TravelReady || hovered != null || !host.Config.AetheryteChips || request is not { } target
            || target == dismissedTarget
            || !host.Config.TravelActions && (IsContextTarget(target) || target.Source == SpotlightSource.Quest)
            || (!AetheryteSelection.Useful(target.MapId, target.Target, places.Context.MapId, places.Context.Player)
                && !IsContextTarget(target))) {
            DrawChipExit();
            return;
        }
        if (chipTarget != target) {
            ResetChipQuote();
            chipTarget = target;
            chipCreated = host.Now;
            chipUntil = host.Now + 8;
            chipDrawn = host.Now;
        }
        var over = previousBounds != Vector4.Zero
            && ImGui.IsMouseHoveringRect(new(previousBounds.X, previousBounds.Y),
                new(previousBounds.Z, previousBounds.W), false);
        if (over || chipQuote != null) {
            chipUntil += Math.Max(0, host.Now - chipDrawn);
            if (IsContextTarget(target))
                contextTargetUntil = Math.Max(contextTargetUntil, chipUntil);
            if (storyTarget == target)
                storyUntil = Math.Max(storyUntil, chipUntil);
        }
        chipDrawn = host.Now;
        ChipTimeRemaining = (float)Math.Clamp(chipUntil - host.Now, 0, 8);
        if (ChipTimeRemaining <= 0) {
            dismissedTarget = target;
            DrawChipExit();
            return;
        }
        chipRequiresTravelActions = IsContextTarget(target) || target.Source == SpotlightSource.Quest;
        Chip = AetheryteSelection.Nearest(places.Entries, target.MapId, target.Target, places.Access,
            provider.ActiveAetheryte, available && host.Config.TravelActions);
        if (Chip is not { } choice) {
            DrawChipExit();
            return;
        }
        if (chipId != choice.Destination.Id) {
            chipId = choice.Destination.Id;
            ResetChipQuote();
        }
        var offer = OfferFor(choice.Destination);
        if (chipQuote is { } quote && (quote.Target != choice.Destination || quote.Offer != offer)) {
            ResetChipQuote();
            ChipMessage = TeleportFare.Changed;
        }
        var chipConfirm = chipQuote != null;
        var card = TravelCard(choice.Destination, choice.Aethernet ? "Aethernet" : "Nearest aetheryte",
            chipConfirm ? "" : ChipMessage, offer, choice.Aethernet, chipConfirm,
            host.Now > chipCreated);
        var layout = PlaceTravelCard("nearest-travel", card,
            host.Renderer.WorldToScreen(target.Target, ImGui.GetWindowPos()));
        ChipBounds = layout.Bounds;
        if (ChipBounds == Vector4.Zero) {
            DrawChipExit();
            return;
        }
        if (DismissPopover(ChipBounds, chipCreated)) {
            dismissedTarget = target;
            Chip = null;
            panelBounds.Clear();
            InputActive = false;
            ChipBounds = Vector4.Zero;
            DrawChipExit();
            return;
        }
        retainedChoice = choice;
        retainedChipLayout = layout;
        DrawPointer(ChipBounds, host.Renderer.WorldToScreen(target.Target, ImGui.GetWindowPos()));
        TravelPanel("##nearest-aetheryte", layout, () => {
            if (DrawTeleportCard(card, layout.Compact, out var close))
                RequestChip(choice, chipConfirm);
            ChipButtonCenter = TravelButtonCenter;
            ChipDismissButtonCenter = TravelCloseCenter;
            if (close) {
                ResetChipQuote();
                dismissedTarget = target;
                Chip = null;
                panelBounds.Clear();
                InputActive = false;
            }
        }, pivot: host.Renderer.WorldToScreen(target.Target, ImGui.GetWindowPos()));
    }

    private void DrawChipExit() {
        ResetChipQuote();
        var alpha = UiMotion.Visibility(ImGui.GetID("##nearest-aetheryte"), false);
        if (retainedChoice is not { } choice || alpha <= .001f || retainedChipLayout.Bounds == default)
            return;
        TravelPanel("##nearest-aetheryte", retainedChipLayout, () => {
            DrawTeleportCard(TravelCard(choice.Destination, choice.Aethernet ? "Aethernet" : "Nearest aetheryte",
                "", OfferFor(choice.Destination), choice.Aethernet, false, false), retainedChipLayout.Compact, out _);
        }, interactive: false);
    }

    public string RequestChip(AetheryteChoice choice, bool confirmed = false) {
        var quote = chipQuote;
        ResetChipQuote();
        if (confirmed && (quote is not { } active || active.Target != choice.Destination
            || choice.Aethernet && (pending != active.Target || pendingOffer != active.Offer)))
            return ChipMessage = TeleportFare.Changed;
        var offered = confirmed ? quote?.Offer : OfferFor(choice.Destination);
        if (!choice.Aethernet)
            places.Refresh();
        if (chipRequiresTravelActions && !MapDrawContext.Current.Config.TravelActions || !TravelReady
            || !places.Access(choice.Destination).Attuned || provider.IsBusy)
            return ChipMessage = "Unable to teleport now.";
        if (offered != OfferFor(choice.Destination))
            return ChipMessage = TeleportFare.Changed;
        ChipMessage = choice.Aethernet ? Request(choice.Destination, confirmed)
            : places.Teleport(choice.Destination, confirmed);
        if (ChipMessage.StartsWith("Confirm ", StringComparison.Ordinal) && offered is { } trip)
            chipQuote = (choice.Destination, trip);
        return ChipMessage;
    }
}
