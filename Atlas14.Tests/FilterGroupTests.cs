using System;
using System.Linq;
using Atlas14.Rendering;
using Xunit;

namespace Atlas14.Tests;

public class FilterGroupTests {
    private static readonly MarkerGroup[] Added = [MarkerGroup.Hunts, MarkerGroup.Fishing, MarkerGroup.Duties,
        MarkerGroup.AetherCurrents, MarkerGroup.Landmarks, MarkerGroup.Retainers, MarkerGroup.GoldSaucer, MarkerGroup.Leves];

    [Fact]
    public void EveryGroupHasNamesAndTheCountMatches() {
        Assert.Equal(MarkerGroups.Count, Enum.GetValues<MarkerGroup>().Length);
        Assert.Equal(MarkerGroups.Count, MarkerGroups.Names.Length);
        Assert.Equal(MarkerGroups.Count, MarkerGroups.ShortNames.Length);
        Assert.Equal(MarkerGroups.Names.Length, MarkerGroups.Names.Distinct().Count());
        Assert.Equal(MarkerGroups.ShortNames.Length, MarkerGroups.ShortNames.Distinct().Count());
    }

    [Fact]
    public void OriginalTwelveKeepTheirPositions() {
        // saved presets store states by position
        Assert.Equal(11, (int)MarkerGroup.Pins);
        Assert.Equal(12, (int)MarkerGroup.Hunts);
        Assert.Equal(MarkerGroups.OriginalCount, (int)MarkerGroup.Hunts);
    }

    [Theory]
    [InlineData(MarkerIconFamily.Hunt, MarkerGroup.Hunts)]
    [InlineData(MarkerIconFamily.Fishing, MarkerGroup.Fishing)]
    [InlineData(MarkerIconFamily.Gathering, MarkerGroup.GatheringHunts)]
    [InlineData(MarkerIconFamily.Botany, MarkerGroup.GatheringHunts)]
    [InlineData(MarkerIconFamily.Duty, MarkerGroup.Duties)]
    [InlineData(MarkerIconFamily.Guildhest, MarkerGroup.Services)] // was Services before the split; stays there
    [InlineData(MarkerIconFamily.Exit, MarkerGroup.Links)]
    [InlineData(MarkerIconFamily.AetherCurrent, MarkerGroup.AetherCurrents)]
    [InlineData(MarkerIconFamily.Landmark, MarkerGroup.Landmarks)]
    [InlineData(MarkerIconFamily.Bell, MarkerGroup.Retainers)]
    [InlineData(MarkerIconFamily.Market, MarkerGroup.Retainers)]
    [InlineData(MarkerIconFamily.Mail, MarkerGroup.Retainers)]
    [InlineData(MarkerIconFamily.Cards, MarkerGroup.GoldSaucer)]
    [InlineData(MarkerIconFamily.Gate, MarkerGroup.GoldSaucer)]
    [InlineData(MarkerIconFamily.Shop, MarkerGroup.Services)]
    [InlineData(MarkerIconFamily.Leve, MarkerGroup.Leves)]
    [InlineData(MarkerIconFamily.Lore, MarkerGroup.SideQuests)]
    [InlineData(MarkerIconFamily.Neutral, MarkerGroup.Other)]
    [InlineData(MarkerIconFamily.Pin, MarkerGroup.Other)] // as before the split: user pins have their own layer
    public void FamilyLandsInItsFilter(MarkerIconFamily family, MarkerGroup expected) => Assert.Equal(expected, MarkerGroups.Of(family));

    // MarkerVisibility.Group before the split (8cc7513), copied verbatim apart from the switch form
    private static MarkerGroup OldGroup(MarkerIconFamily family, bool side) => family switch {
        MarkerIconFamily.Quest => side ? MarkerGroup.SideQuests : MarkerGroup.Quests,
        MarkerIconFamily.Leve or MarkerIconFamily.Lore => MarkerGroup.SideQuests,
        MarkerIconFamily.Fate or MarkerIconFamily.FateBoss or MarkerIconFamily.FateCollect or MarkerIconFamily.FateDefend or MarkerIconFamily.FateEscort or MarkerIconFamily.FateSpecial => MarkerGroup.Fates,
        MarkerIconFamily.Aetheryte or MarkerIconFamily.Aethernet or MarkerIconFamily.Anchor or MarkerIconFamily.Chocobo => MarkerGroup.Transport,
        MarkerIconFamily.Exit or MarkerIconFamily.Duty => MarkerGroup.Links,
        MarkerIconFamily.Shop or MarkerIconFamily.Mender or MarkerIconFamily.Inn or MarkerIconFamily.Mail or MarkerIconFamily.Bell or MarkerIconFamily.Market or MarkerIconFamily.Cards or MarkerIconFamily.Gate or MarkerIconFamily.Novice or MarkerIconFamily.Guildhest => MarkerGroup.Services,
        MarkerIconFamily.Housing or MarkerIconFamily.Stable => MarkerGroup.Housing,
        MarkerIconFamily.Gathering or MarkerIconFamily.Botany or MarkerIconFamily.Fishing or MarkerIconFamily.Hunt => MarkerGroup.GatheringHunts,
        MarkerIconFamily.Treasure => MarkerGroup.Treasure,
        MarkerIconFamily.Party or MarkerIconFamily.Alliance or MarkerIconFamily.Player or MarkerIconFamily.Pet => MarkerGroup.Players,
        _ => MarkerGroup.Other,
    };

    [Fact]
    public void SplitOnlyRefinesTheOldGroups() {
        // every family, both quest flags: the new filter's parent is exactly the old filter
        foreach (var family in Enum.GetValues<MarkerIconFamily>())
            foreach (var side in new[] { false, true })
                Assert.True(OldGroup(family, side) == MarkerGroups.Parent(MarkerGroups.Of(family, side)), $"{family} side={side}");
    }

    [Fact]
    public void QuestSplitsBySideQuestFlag() {
        Assert.Equal(MarkerGroup.Quests, MarkerGroups.Of(MarkerIconFamily.Quest));
        Assert.Equal(MarkerGroup.SideQuests, MarkerGroups.Of(MarkerIconFamily.Quest, sideQuest: true));
    }

    [Fact]
    public void SplitGroupsComeFromTheGroupTheyUsedToBeIn() {
        // before the split each new filter's markers were in its parent: check Of() agrees for one family each
        Assert.Equal(MarkerGroup.GatheringHunts, MarkerGroups.Parent(MarkerGroups.Of(MarkerIconFamily.Hunt)));
        Assert.Equal(MarkerGroup.GatheringHunts, MarkerGroups.Parent(MarkerGroups.Of(MarkerIconFamily.Fishing)));
        Assert.Equal(MarkerGroup.Links, MarkerGroups.Parent(MarkerGroups.Of(MarkerIconFamily.Duty)));
        Assert.Equal(MarkerGroup.Services, MarkerGroups.Parent(MarkerGroups.Of(MarkerIconFamily.Market)));
        Assert.Equal(MarkerGroup.Services, MarkerGroups.Parent(MarkerGroups.Of(MarkerIconFamily.Cards)));
        Assert.Equal(MarkerGroup.SideQuests, MarkerGroups.Parent(MarkerGroups.Of(MarkerIconFamily.Leve)));
        Assert.Equal(MarkerGroup.Other, MarkerGroups.Parent(MarkerGroups.Of(MarkerIconFamily.AetherCurrent)));
        foreach (var group in Added)
            Assert.True((int)MarkerGroups.Parent(group) < MarkerGroups.OriginalCount);
        for (var i = 0; i < MarkerGroups.OriginalCount; i++)
            Assert.Equal((MarkerGroup)i, MarkerGroups.Parent((MarkerGroup)i));
    }

    [Fact]
    public void OldPresetGivesNewFiltersTheParentsState() {
        var old = Enumerable.Repeat(MarkerVisibilityState.Normal, MarkerGroups.OriginalCount).ToArray();
        old[(int)MarkerGroup.GatheringHunts] = MarkerVisibilityState.Hidden;
        old[(int)MarkerGroup.Services] = MarkerVisibilityState.Quiet;
        Assert.Equal(MarkerVisibilityState.Hidden, MarkerGroups.StateIn(old, MarkerGroup.Hunts));
        Assert.Equal(MarkerVisibilityState.Hidden, MarkerGroups.StateIn(old, MarkerGroup.Fishing));
        Assert.Equal(MarkerVisibilityState.Quiet, MarkerGroups.StateIn(old, MarkerGroup.Retainers));
        Assert.Equal(MarkerVisibilityState.Normal, MarkerGroups.StateIn(old, MarkerGroup.Duties));
        var expanded = MarkerGroups.Expand(old);
        Assert.Equal(MarkerGroups.Count, expanded.Length);
        Assert.Equal(MarkerVisibilityState.Quiet, expanded[(int)MarkerGroup.GoldSaucer]);
    }

    [Fact]
    public void NewPresetKeepsItsOwnValues() {
        var states = MarkerGroups.Expand(null);
        states[(int)MarkerGroup.GatheringHunts] = MarkerVisibilityState.Hidden;
        states[(int)MarkerGroup.Hunts] = MarkerVisibilityState.Loud;
        Assert.Equal(MarkerVisibilityState.Loud, MarkerGroups.StateIn(states, MarkerGroup.Hunts));
    }

    [Fact]
    public void BadSavedValueFallsBack() {
        var states = new MarkerVisibilityState[MarkerGroups.Count];
        states[(int)MarkerGroup.Hunts] = (MarkerVisibilityState)42;
        states[(int)MarkerGroup.GatheringHunts] = MarkerVisibilityState.Quiet;
        Assert.Equal(MarkerVisibilityState.Quiet, MarkerGroups.StateIn(states, MarkerGroup.Hunts));
        Assert.Equal(MarkerVisibilityState.Normal, MarkerGroups.StateIn(null, MarkerGroup.Quests));
    }

    [Fact]
    public void SingleFindsFocusAndOnly() {
        var overrides = new MarkerVisibilityState?[MarkerGroups.Count];
        Assert.Equal(-1, MarkerGroups.Single(overrides, MarkerVisibilityState.Hidden)); // nothing changed
        Array.Fill(overrides, MarkerVisibilityState.Hidden);
        overrides[3] = MarkerVisibilityState.Normal;
        Assert.Equal(3, MarkerGroups.Single(overrides, MarkerVisibilityState.Hidden));
        Assert.Equal(-1, MarkerGroups.Single(overrides, MarkerVisibilityState.Quiet));
        overrides[5] = MarkerVisibilityState.Loud;
        Assert.Equal(-1, MarkerGroups.Single(overrides, MarkerVisibilityState.Hidden));
    }
}
