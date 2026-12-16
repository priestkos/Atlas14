using System.Collections.Generic;

namespace Atlas14.Rendering;

public enum PinLabelMode {
    OnHover, Always, Never
}

public partial class MapDrawingConfig {
    public bool Pins = true;
    /// <summary>Show Lifestream buttons (aethernet, world, instance) when Lifestream is loaded.</summary>
    public bool LifestreamButtons = true;
    public PinLabelMode PinLabels = PinLabelMode.OnHover;
    /// <summary>Where older builds kept pins. Read once and moved to pin files by PinStore; empty afterwards.</summary>
    public Dictionary<uint, List<UserPin>> PinData = [];
}