using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Atlas14.Rendering;
using Xunit;

namespace Atlas14.Tests;

public class IconOverrideTests {
    private static string Entry(uint id, string hide = "false", string tip = "true", string scale = "1", string click = "true",
        string colour = """{"X":1,"Y":1,"Z":1,"W":1}""") =>
        $$"""
        "{{id}}":{"IconId":{{id}},"Hide":{{hide}},"AllowTooltip":{{tip}},"Scale":{{scale}},"AllowClick":{{click}},"Color":{{colour}}}
        """;

    [Fact]
    public void DefaultsAreLeftOut() {
        var map = IconOverrides.FromMappy("{\"IconSettingMap\":{" + Entry(60448) + "," + Entry(60442) + "}}", out var entries);
        Assert.Equal(2, entries);
        Assert.Empty(map!);
    }

    [Fact]
    public void ChangedEntriesAreCopied() {
        var json = "{\"IconSettingMap\":{\"$type\":\"x\"," + string.Join(",",
            Entry(60453, hide: "true"), Entry(60412, scale: "2.5"), Entry(60441, tip: "false", click: "false"),
            Entry(60460, colour: """{"X":1,"Y":0,"Z":0,"W":1}"""), Entry(60470, scale: "999")) + "}}";
        var map = IconOverrides.FromMappy(json, out var entries)!;
        Assert.Equal(5, entries);
        Assert.Equal(5, map.Count);
        Assert.True(map[60453].Hide);
        Assert.Equal(2.5f, map[60412].Scale);
        Assert.False(map[60441].AllowTooltip);
        Assert.False(map[60441].AllowClick);
        Assert.Equal(new Vector4(1, 0, 0, 1), IconOverrides.Unpack(map[60460].Tint));
        Assert.Equal(IconOverrides.MaxScale, map[60470].Scale); // clamped to Mappy's own range
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\"Other\":1}")]
    public void UnreadableIsNull(string json) => Assert.Null(IconOverrides.FromMappy(json, out _));

    [Fact]
    public void FlagAndTargetAreNeverHidden() {
        var hidden = new IconOverride { Hide = true };
        Assert.True(IconOverrides.Hides(hidden, flagOrTarget: false));
        Assert.False(IconOverrides.Hides(hidden, flagOrTarget: true));
        Assert.False(IconOverrides.Hides(null, false));
    }

    [Fact]
    public void ScaleIsClampedAndDefaultsToOne() {
        Assert.Equal(1f, IconOverrides.ScaleOf(null));
        Assert.Equal(1f, IconOverrides.ScaleOf(new IconOverride { Scale = float.NaN }));
        Assert.Equal(IconOverrides.MinScale, IconOverrides.ScaleOf(new IconOverride { Scale = 0 }));
    }

    [Fact] public void NoTintIsWhite() => Assert.Equal(Vector4.One, IconOverrides.Unpack(0));

    [Fact]
    public void TheUsersMappyFileIfPresent() {
        // read-only: his real file had 275 entries, none changed (plan section 0); skipped on machines without it
        var path = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData),
            "XIVLauncher", "pluginConfigs", "Mappy", "Icons.config.json");
        if (!File.Exists(path))
            return;
        var map = IconOverrides.FromMappy(File.ReadAllText(path), out var entries);
        Assert.NotNull(map);
        Assert.True(entries > 0);
    }
}
