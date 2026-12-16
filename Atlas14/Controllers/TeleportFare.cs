using System;

namespace Atlas14.Controllers;

internal sealed class TeleportFare {
    public const string Changed = "Travel cost changed. Choose again.";
    private (string Id, uint Cost)? pending;

    public void Clear() => pending = null;

    public string Check(PlaceEntry place, uint? offered, uint actual, int threshold, bool confirmed) {
        var accepted = confirmed && pending == (place.Id, actual);
        Clear();
        if (offered != actual)
            return Changed;
        if (actual == 0 || actual < Math.Max(0, threshold) || accepted)
            return "";
        pending = (place.Id, actual);
        return $"Confirm {actual:N0} gil to {place.Name}";
    }
}
