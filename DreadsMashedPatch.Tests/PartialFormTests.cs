using DreadsMashedPatch.Output;
using DreadsMashedPatch.Settings;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Xunit;
using static DreadsMashedPatch.Tests.CoverageTestHistory;

namespace DreadsMashedPatch.Tests;

[Collection("CoverageFixes")]
public sealed class PartialFormTests : IDisposable
{
    private const SkyrimRelease Release = SkyrimRelease.SkyrimSE;
    private const int Partial = 0x4000;

    public PartialFormTests() => Configure();
    public void Dispose() => Reset();

    [Fact]
    public void OnlySkyrimParentSignaturesUseBitFourteen()
    {
        IMajorRecord[] records = [new Cell(RecordKey, Release), new Worldspace(RecordKey, Release),
            new DialogTopic(RecordKey, Release), new Quest(RecordKey, Release), new Keyword(RecordKey, Release)];
        foreach (var record in records)
        {
            Assert.False(RecordPolicySources.IsPartialForm(record));
            record.MajorRecordFlagsRaw |= Partial;
            Assert.Equal(record is Cell or Worldspace or DialogTopic, RecordPolicySources.IsPartialForm(record));
        }
    }

    [Fact]
    public void PartialPriorityFallsThroughToCompletePriorityBeforeShortHistoryExit()
    {
        var mods = Mods();
        AddCell(mods[0]);
        AddCell(mods[1], true);
        AddCell(mods[2]).Lighting!.FogNear = 340;
        PatcherSettings.Apply(new PatcherConfiguration
        {
            AlwaysWinningMods = [Original.FileName.String, Earlier.FileName.String]
        });
        using var state = State(mods);
        Program.RunPatch(state);
        var saved = Assert.Single(state.PatchMod.EnumerateMajorRecords<ICellGetter>());
        Assert.Equal(100, saved.Lighting!.FogNear);
        Assert.False(RecordPolicySources.IsPartialForm(saved));
    }

    [Fact]
    public void TrailingPartialDoesNotRequireOverrideOfAlreadyWinningEdit()
    {
        var mods = Mods();
        AddCell(mods[0]);
        AddCell(mods[1]).Lighting!.FogNear = 340;
        AddCell(mods[2], true);
        using var state = State(mods);
        Program.RunPatch(state);
        Assert.Empty(state.PatchMod.Cells);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PartialParentCannotOwnPropertiesOrWinPriority(bool trailing)
    {
        var mods = Mods();
        AddCell(mods[0]);
        AddCell(mods[1]).Lighting!.FogNear = 340;
        AddCell(mods[2]);
        var partial = new SkyrimMod(ModKey.FromNameAndExtension("Partial.esp"), Release);
        partial.ModHeader.MasterReferences.Add(new MasterReference { Master = Original });
        AddCell(partial, true);
        PatcherSettings.Apply(new PatcherConfiguration { AlwaysWinningMods = [partial.ModKey.FileName.String] });
        using var state = State(mods[0], mods[1], trailing ? mods[2] : partial, trailing ? partial : mods[2]);
        Program.RunPatch(state);
        var cell = Assert.Single(state.PatchMod.EnumerateMajorRecords<ICellGetter>());
        Assert.Equal(340, cell.Lighting!.FogNear);
        Assert.Equal(Cell.Flag.IsInteriorCell, cell.Flags);
        Assert.False(RecordPolicySources.IsPartialForm(cell));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ChildUnderPartialWinnerUsesCompleteParentOnBinaryReload(bool persistent)
    {
        var mods = Mods();
        for (var i = 0; i < mods.Length; i++)
        {
            var cell = AddCell(mods[i], i == 2);
            var child = new PlacedObject(LinkKey, Release) { Scale = i == 1 ? 2 : 1 };
            if (persistent) child.MajorRecordFlagsRaw |= 0x400;
            (persistent ? cell.Persistent : cell.Temporary).Add(child);
        }
        using var state = State(mods);
        Program.RunPatch(state);
        using var stream = new MemoryStream();
        state.PatchMod.WriteToBinary(stream);
        stream.Position = 0;
        using var overlay = SkyrimMod.CreateFromBinaryOverlay(stream, Release, state.PatchMod.ModKey);
        var saved = Assert.Single(overlay.EnumerateMajorRecords<ICellGetter>());
        Assert.Equal(Cell.Flag.IsInteriorCell, saved.Flags);
        Assert.False(RecordPolicySources.IsPartialForm(saved));
        Assert.Equal(2, Assert.Single(persistent ? saved.Persistent : saved.Temporary).Scale);
        Assert.Empty(persistent ? saved.Temporary : saved.Persistent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ChildInsertionSeedsCompleteTopicOrWorldAndTopCell(bool dialog)
    {
        var mods = Mods();
        foreach (var mod in mods)
        {
            var flags = mod.ModKey == Winner ? Partial : 0;
            if (dialog)
            {
                var topic = new DialogTopic(RecordKey, Release) { MajorRecordFlagsRaw = flags };
                topic.Responses.Add(new DialogResponses(LinkKey, Release));
                mod.DialogTopics.Add(topic);
            }
            else
            {
                var world = new Worldspace(RecordKey, Release) { MajorRecordFlagsRaw = flags };
                world.TopCell = new Cell(new FormKey(Original, 0x802), Release) { MajorRecordFlagsRaw = flags | 0x400 };
                world.TopCell.Persistent.Add(new PlacedObject(LinkKey, Release) { MajorRecordFlagsRaw = 0x400 });
                mod.Worldspaces.Add(world);
            }
        }
        using var state = State(mods);
        var type = dialog ? typeof(IDialogResponsesGetter) : typeof(IPlacedObjectGetter);
        var child = state.LinkCache.ResolveAllContexts(LinkKey, type).First();
        RecordOverrideTransaction.Apply(child, state, r => r.EditorID = "Selected");
        var records = state.PatchMod.EnumerateMajorRecords().ToArray();
        Assert.Equal(dialog ? 2 : 3, records.Length);
        Assert.DoesNotContain(records, RecordPolicySources.IsPartialForm);
        Assert.Equal("Selected", records.Single(r => r.FormKey == LinkKey).EditorID);
    }

    private static Cell AddCell(SkyrimMod mod, bool partial = false)
    {
        var cell = new Cell(RecordKey, Release) { EditorID = "Cave" };
        if (partial) cell.MajorRecordFlagsRaw = Partial;
        else
        {
            cell.Flags = Cell.Flag.IsInteriorCell;
            cell.Lighting = new CellLighting { FogNear = 100 };
        }
        var sub = new CellSubBlock { BlockNumber = 4, GroupType = GroupTypeEnum.InteriorCellSubBlock };
        sub.Cells.Add(cell);
        var block = new CellBlock { BlockNumber = 8, GroupType = GroupTypeEnum.InteriorCellBlock };
        block.SubBlocks.Add(sub);
        mod.Cells.Add(block);
        return cell;
    }
}
