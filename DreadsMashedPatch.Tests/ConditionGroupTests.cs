using DreadsMashedPatch.Diagnostics;
using DreadsMashedPatch.Settings;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Xunit;

namespace DreadsMashedPatch.Tests;

[Collection("CoverageFixes")]
public sealed class ConditionGroupTests : IDisposable
{
    public void Dispose() => CoverageTestHistory.Reset();

    // Each letter names a distinct graph variable. Repeating P exercises the same
    // alignment key in multiple rows, as in Sacrilege's Blood from a Stone checks.
    [Theory]
    [InlineData("AGU", "A|PD|P", "A|PGUD|P")]
    [InlineData("AGU", "A|PD|PU|PN|P", "A|PGD|PU|PN|P")]
    [InlineData("AX", "A|B|C", "A|B|CX")]
    [InlineData("AXDY", "A|BD|E", "A|BXD|EY")]
    [InlineData("AXBY", "A|B|C", "A|B|CXY")]
    public void InterruptedAlternativesStayTogetherAfterReload(string earlier, string winner, string expected)
    {
        var (result, log) = Run("A", earlier, winner);
        Assert.Equal(expected, result);
        var warning = SingleWarning(log);
        Assert.Contains("Restored an OR group from Winner.esp at row 1", warning);
        Assert.Contains("Earlier.esp", warning);
        Assert.DoesNotContain("Combined conditions", warning);
    }

    [Theory]
    [InlineData("A", "AX", "AY", "AXY")]
    [InlineData("A", "A|B", "A", "A|B")]
    [InlineData("A", "A|B", "", "A|B")]
    [InlineData("A", "A|B|C", "A", "A|B|C")]
    [InlineData("A", "ABC|", "A", "ABC|")]
    [InlineData("A", "A|B|", "A", "A|B|")]
    [InlineData("", "A|", "", "A|")]
    public void SingleOperatorListsIgnoreTheFinalFlag(string original, string earlier, string winner, string expected)
    {
        var (result, log) = Run(original, earlier, winner);
        Assert.Equal(expected, result);
        Assert.DoesNotContain("[Warning]", log);
    }

    [Theory]
    [InlineData("A", "A|PD|P", "AGU", "A|PD|PGU", true)]
    [InlineData("A|B", "A|BX", "A|CB", "A|CBX", true)]
    [InlineData("A|B", "XA|B", "A|B|", "XA|B|", false)]
    [InlineData("", "A|B", "X", "A|BX", false)]
    public void ChangedMixedListsWarnEvenWhenGroupsAreIntact(
        string original, string earlier, string winner, string expected, bool debug)
    {
        var (result, log) = Run(original, earlier, winner, debug);
        Assert.Equal(expected, result);
        var warning = SingleWarning(log);
        Assert.Contains("both AND and OR", warning);
        Assert.Contains("Earlier.esp", warning);
        Assert.Contains("Winner.esp", warning);
    }

    [Fact]
    public void ValueOnlyChangeToMixedListWarnsWithoutAnEditorId()
    {
        var mods = History("A|BX", "A|BX", "A|BX");
        foreach (var mod in mods) Assert.Single(mod.MagicEffects).EditorID = null;
        var row = Assert.IsType<ConditionFloat>(Assert.Single(mods[1].MagicEffects).Conditions[0]);
        row.ComparisonValue = 7;

        var (saved, log) = Patch(mods, debug: false);
        Assert.NotNull(saved);
        Assert.Equal("A|BX", Describe(saved));
        Assert.Equal(7, Assert.IsType<ConditionFloat>(saved.Conditions[0]).ComparisonValue);
        var warning = Assert.Single(log.Split('\n'), line => line.Contains("[Warning]"));
        Assert.Contains("(no EditorID) Conditions", warning);
        Assert.Contains("both AND and OR", warning);
        Assert.Contains("Earlier.esp", warning);
    }

    [Fact]
    public void UnchangedMixedListStaysQuietWhenOtherFieldsAreForwarded()
    {
        var mods = History("A|BX", "A|BX", "A|BX");
        mods[1].MagicEffects[CoverageTestHistory.RecordKey].BaseCost = 25;
        var (saved, log) = Patch(mods);
        Assert.NotNull(saved);
        Assert.Equal("A|BX", Describe(saved));
        Assert.Equal(25, saved.BaseCost);
        Assert.DoesNotContain("[Warning]", log);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CompetingAlternativesKeepWinnerAndWarnOnce(bool debug)
    {
        var (result, log) = Run("A", "A|B", "A|C", debug);
        Assert.Null(result);
        var warning = SingleWarning(log);
        Assert.Contains("Ambiguous OR grouping", warning);
        Assert.Contains("An OR alternative became a requirement at row 3", warning);
        Assert.Contains("Earlier.esp", warning);
        Assert.Contains("Kept the winning condition list from Winner.esp", warning);
        Assert.Contains("Changes from other plugins may have been lost", warning);
    }

    [Theory]
    [InlineData("A", "A|B|", "AX")]
    [InlineData("A", "AX|Y", "A|B")]
    [InlineData("AD", "AXD|E", "A|BD|F")]
    public void UnsafeJoinDiscardsAllRepairsAndReportsOnlyTheFallback(string original, string earlier, string winner)
    {
        var (result, log) = Run(original, earlier, winner);
        Assert.Null(result);
        var warning = SingleWarning(log);
        Assert.Contains("Ambiguous OR grouping", warning);
        Assert.DoesNotContain("Restored an OR group", warning);
        Assert.DoesNotContain("Combined conditions", warning);
    }

    [Fact]
    public void SummaryModeShowsTheRepairInTheRunLog()
    {
        var (result, log) = Run("A", "AX", "A|B", debug: false);
        Assert.Equal("A|BX", result);
        Assert.Contains("Restored an OR group", SingleWarning(log));
    }

    [Theory]
    [InlineData("AX", "A|BX", false)]
    [InlineData("A|C", "A|B", true)]
    public void OtherFieldsStillMergeOnRepairAndFallback(string earlier, string expected, bool fallback)
    {
        var mods = History("A", earlier, "A|B");
        var key = CoverageTestHistory.RecordKey;
        var sound = CoverageTestHistory.LinkKey;
        mods[0].SoundDescriptors.Add(new SoundDescriptor(sound, SkyrimRelease.SkyrimSE));
        var edit = mods[1].MagicEffects[key];
        edit.BaseCost = 25;
        edit.Sounds = [new MagicEffectSound
        {
            Type = MagicEffect.SoundType.Release,
            Sound = new FormLink<ISoundDescriptorGetter>(sound)
        }];
        mods[2].MagicEffects[key].TaperDuration = 5;

        var (saved, log) = Patch(mods);
        Assert.NotNull(saved);
        Assert.Equal(expected, Describe(saved));
        Assert.Contains(fallback ? "Ambiguous OR grouping" : "Restored an OR group", SingleWarning(log));
        Assert.Equal(25, saved.BaseCost);
        Assert.Equal(5, saved.TaperDuration);
        Assert.Equal(sound, Assert.Single(saved.Sounds!).Sound.FormKey);
    }

    [Fact]
    public void MovingOnlyTheFirstDuplicatePreservesBothPayloadsAndTheSource()
    {
        var mods = History("A", "AX", "A|PD|P");
        var source = mods[2].MagicEffects[CoverageTestHistory.RecordKey];
        var first = Assert.IsType<ConditionFloat>(source.Conditions[1]);
        first.Flags = Condition.Flag.SwapSubjectAndTarget;
        first.Data.RunOnType = Condition.RunOnType.Target;
        first.CompareOperator = CompareOperator.GreaterThanOrEqualTo;
        first.ComparisonValue = 7;

        var (saved, _) = Patch(mods);
        Assert.NotNull(saved);
        Assert.Equal("A|PXD|P", Describe(saved));
        var moved = Assert.IsAssignableFrom<IConditionFloatGetter>(saved.Conditions[1]);
        Assert.Equal(first.Flags, moved.Flags);
        Assert.Equal(first.CompareOperator, moved.CompareOperator);
        Assert.Equal(first.ComparisonValue, moved.ComparisonValue);
        Assert.Equal(first.Data.RunOnType, moved.Data.RunOnType);
        Assert.Equal(0, Assert.IsAssignableFrom<IConditionFloatGetter>(saved.Conditions[4]).ComparisonValue);
        Assert.Equal("A|PD|P", Describe(source));
    }

    [Fact]
    public void AuthorizedRemovalKeepsWinningListQuietly()
    {
        var (result, log) = Run("A", "A|B", "A", authorized: true);
        Assert.Null(result);
        Assert.DoesNotContain("[Warning]", log);
    }

    [Fact]
    public void LaterUnchangedOverrideDoesNotUndoRepair()
    {
        var (result, log) = Patch(History("A", "AGU", "A|PD|P", "A|PD|P"));
        Assert.NotNull(result);
        Assert.Equal("A|PGUD|P", Describe(result));
        Assert.Contains("Restored an OR group", SingleWarning(log));
    }

    [Fact]
    public void TwoPossibleRepairsDoNotSelectAnArbitraryAlternative()
    {
        // The earlier mod owns X, B and C as independent checks. Both B and C
        // could now be moved beside A, with different logical consequences.
        var (result, log) = Patch(History("A", "AXBC", "A|B", "A|C"));
        Assert.Null(result);
        var warning = SingleWarning(log);
        Assert.Contains("Ambiguous OR grouping", warning);
        Assert.Contains("No unique authored OR group", warning);
        Assert.Contains("Kept the winning condition list from Last.esp", warning);
    }

    [Fact]
    public void AuthorizedRemovalAndRestorationUseTheRestoredGroup()
    {
        var (result, log) = Run("A|B", "A", "A|B", authorized: true);
        Assert.Null(result);
        Assert.DoesNotContain("[Warning]", log);
    }

    [Fact]
    public void AtomicPerkSelectionLeavesTheWinningGroupAlone()
    {
        var mods = History("A", "A|B", "A|C");
        foreach (var mod in mods)
        {
            var perk = new Perk(CoverageTestHistory.RecordKey, SkyrimRelease.SkyrimSE);
            perk.Conditions.AddRange(Assert.Single(mod.MagicEffects).Conditions);
            mod.MagicEffects.Clear();
            mod.Perks.Add(perk);
        }
        var (result, log) = Patch(mods);
        Assert.Null(result);
        Assert.DoesNotContain("[Warning]", log);
    }

    private static string SingleWarning(string log)
    {
        var warning = Assert.Single(log.Split('\n'), line => line.Contains("[Warning]"));
        Assert.Contains(CoverageTestHistory.RecordKey.ToString(), warning);
        Assert.Contains("(TestEffect) Conditions", warning);
        Assert.Contains("xEdit", warning);
        Assert.DoesNotContain("confidence", warning, StringComparison.OrdinalIgnoreCase);
        return warning;
    }

    private static (string? Result, string Log) Run(string original, string earlier, string winner,
        bool debug = true, bool authorized = false)
    {
        var (saved, log) = Patch(History(original, earlier, winner), debug, authorized);
        return (saved == null ? null : Describe(saved), log);
    }

    private static string Describe(IMagicEffectGetter effect) => string.Concat(effect.Conditions.Select(r =>
        ((IGetGraphVariableIntConditionDataGetter)r.Data).GraphVariable
        + (r.Flags.HasFlag(Condition.Flag.OR) ? "|" : "")));

    private static SkyrimMod[] History(string original, string earlier, string winner, string? lastOverride = null)
    {
        var mods = CoverageTestHistory.Mods().ToList();
        if (lastOverride != null)
        {
            var last = new SkyrimMod(ModKey.FromNameAndExtension("Last.esp"), SkyrimRelease.SkyrimSE);
            last.ModHeader.MasterReferences.Add(new MasterReference { Master = CoverageTestHistory.Original });
            mods.Add(last);
        }

        foreach (var (mod, text) in mods.Zip(new[] { original, earlier, winner, lastOverride ?? "" }))
        {
            var effect = new MagicEffect(CoverageTestHistory.RecordKey, SkyrimRelease.SkyrimSE) { EditorID = "TestEffect" };
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '|') continue;
                effect.Conditions.Add(new ConditionFloat
                {
                    Flags = i + 1 < text.Length && text[i + 1] == '|' ? Condition.Flag.OR : 0,
                    Data = new GetGraphVariableIntConditionData { GraphVariable = text[i].ToString() }
                });
            }
            mod.MagicEffects.Add(effect);
        }
        return mods.ToArray();
    }

    private static (MagicEffect? Result, string Log) Patch(SkyrimMod[] mods, bool debug = true, bool authorized = false)
    {
        CoverageTestHistory.Configure(authorized);
        LoggingSettings.Apply(new DiagnosticsSettings { DebugMode = debug, Verbosity = PatcherLogVerbosity.Detailed });
        using var state = CoverageTestHistory.State(mods);
        var previous = Console.Out;
        using var fullLog = new StringWriter();
        using var log = new StringWriter();
        var writer = new DreadsMashedPatch.App.Services.UiTextWriter(fullLog.Write, log.Write);
        PatchRunReport report;
        try { Console.SetOut(writer); report = Program.RunPatchWithReport(state); }
        finally { Console.SetOut(previous); writer.Dispose(); }
        Assert.True(report.Succeeded, fullLog.ToString());
        Assert.Equal(fullLog.ToString().Split('\n').Count(line => line.Contains("[Warning]")), writer.WarningCount);
        Assert.Empty(report.SkippedRecords);
        Assert.Empty(state.PatchMod.Perks);
        if (!state.PatchMod.MagicEffects.Any()) return (null, log.ToString());

        using var stream = new MemoryStream();
        state.PatchMod.WriteToBinary(stream);
        stream.Position = 0;
        using var overlay = SkyrimMod.CreateFromBinaryOverlay(stream, SkyrimRelease.SkyrimSE, state.PatchMod.ModKey);
        return (Assert.Single(overlay.MagicEffects).DeepCopy(), log.ToString());
    }
}
