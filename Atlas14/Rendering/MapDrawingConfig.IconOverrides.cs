using System.Collections.Generic;
using Newtonsoft.Json;

namespace Atlas14.Rendering;

public partial class MapDrawingConfig {
    /// <summary>Per-icon settings (Mappy's icon settings). Replace, so a load never adds to a default dictionary.</summary>
    [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
    public Dictionary<uint, IconOverride> IconOverrides = [];
}
