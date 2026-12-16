using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using Atlas14.Controllers;

namespace Atlas14.Rendering;

internal readonly record struct PaletteRowText(string Name, string Detail, string Expansion, string Distance,
    string Coordinates, string Identifier, string? CompactName);

internal sealed class PaletteRowNames {
    private readonly Dictionary<(int, PlaceKind), string> counts = [];
    private readonly Dictionary<(string, bool, float), ActionLabelCache> fitted = [];

    public string Fit(string text, float width, bool secondary = false) {
        if (!fitted.TryGetValue((text, secondary, width), out var cache)) {
            if (fitted.Count >= 2048)
                fitted.Clear();
            cache = new();
            fitted.Add((text, secondary, width), cache);
        }
        return cache.Fit(text, width);
    }

    public string Count(int count, PlaceKind kind) {
        if (!counts.TryGetValue((count, kind), out var text)) {
            text = PaletteBrowser.Count(count, kind);
            counts.Add((count, kind), text);
        }
        return text;
    }

    private sealed class Names {
        public CultureInfo? Culture;
        public bool? Shared;
        public readonly Dictionary<PlaceResult, PaletteRowText> Rows = [];
        public readonly Dictionary<uint, (string Action, string Fee)> Costs = [];
    }

    private readonly ConditionalWeakTable<PlaceResult[], Names> snapshots = new();

    private Names For(PlaceResult[] results) {
        var names = snapshots.GetValue(results, static _ => new());
        var culture = CultureInfo.CurrentCulture;
        if (!ReferenceEquals(names.Culture, culture) || !culture.IsReadOnly || !culture.NumberFormat.IsReadOnly) {
            names.Culture = culture;
            names.Rows.Clear();
            names.Costs.Clear();
        }
        return names;
    }

    public bool SharedExpansion(PlaceResult[] results) {
        var names = For(results);
        if (names.Shared is not { } shared) {
            shared = results.Length > 0 && results.All(r => r.Place.Expansion == results[0].Place.Expansion);
            names.Shared = shared;
        }
        return shared;
    }

    public string ActionLabel(PlaceResult result, PlaceResult[] results, bool feeOnly = false) {
        if (result.Access.Cost is not { } cost) return "Teleport";
        var names = For(results);
        if (!names.Costs.TryGetValue(cost, out var text)) {
            var fee = $"{cost:N0} gil";
            text = ("Teleport · " + fee, fee);
            names.Costs.Add(cost, text);
        }
        return feeOnly ? text.Fee : text.Action;
    }

    public string Get(PlaceResult result, PlaceResult[] results) => Text(result, results).Name;

    public PaletteRowText Text(PlaceResult result, PlaceResult[] results) {
        var names = For(results);
        if (!names.Rows.TryGetValue(result, out var name)) {
            var coordinates = PaletteBrowser.Coordinates(result, results);
            var title = PaletteBrowser.Name(result, results);
            var detail = PaletteBrowser.Detail(result.Place);
            var compact = result.Place.Kind == PlaceKind.Zone && detail.Length > 0 && title.Length > detail.Length + 1
                && title[detail.Length] == ' ' && title.StartsWith(detail, StringComparison.Ordinal)
                ? title[(detail.Length + 1)..] : null;
            name = new(title, detail,
                PaletteBrowser.Expansion(result.Place), result.Distance is { } distance ? $"{distance:0}y" : "",
                coordinates, result.Place.World == null && coordinates.Length > 0 ? result.Place.Id : "", compact);
            names.Rows.Add(result, name);
        }
        return name;
    }
}
