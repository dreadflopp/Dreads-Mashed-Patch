using DreadsMashedPatch.PropertyHandlers.ByRecord.Cell;
using DreadsMashedPatch.RecordHandlers.ByRecord;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Xunit;

namespace DreadsMashedPatch.Tests;

[Collection("CoverageFixes")]
public sealed class LightingFloatTests : IDisposable
{
    public void Dispose() => CoverageTestHistory.Reset();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WaterDisplayRemovalRequiresPermissionDespiteCaseOnlyRestoration(bool authorized)
    {
        CoverageTestHistory.Configure(authorized);
        var mods = CoverageTestHistory.Mods();
        string?[] paths = [@"Data\Textures\Cubemaps\WRTemple_e.dds", null, @"data\textures\Cubemaps\wrtemple_e.dds"];
        for (var i = 0; i < mods.Length; i++)
        {
            AddCell(mods[i], CoverageTestHistory.RecordKey, 0);
            var cell = Assert.Single(mods[i].EnumerateMajorRecords<ICell>());
            cell.WaterEnvironmentMap = paths[i];
            cell.WaterNoiseTexture = i == 2 ? "water/noise.dds" : @"Water\Noise.dds";
        }
        using var state = CoverageTestHistory.State(mods);
        var report = Program.RunPatchWithReport(state);
        Assert.Empty(report.Errors);
        Assert.Empty(report.SkippedRecords);
        if (authorized) Assert.Empty(state.PatchMod.Cells);
        else Assert.Null(Assert.Single(state.PatchMod.EnumerateMajorRecords<ICellGetter>()).WaterEnvironmentMap);
    }

    [Fact]
    public void DeepDiveReportsFirstSemanticDifferenceWithRawBitsAndKeys()
    {
        var handler = new LightingHandler();
        var left = new CellLighting { FogNear = 1e-8f, LightFadeBegin = 1 };
        var right = new CellLighting { LightFadeBegin = 1 };
        Assert.Equal("No semantic changes", handler.FormatDifference(left, right));
        right.LightFadeBegin = 2;
        right.LightFadeEnd = 3;
        var diff = handler.FormatDifference(left, right);
        Assert.Contains("Lighting.LightFadeBegin", diff);
        Assert.Contains("1 (0x3F800000, key=1000000)", diff);
        Assert.Contains("2 (0x40000000, key=2000000)", diff);
        Assert.DoesNotContain("LightFadeEnd", diff);
        Assert.Equal("Lighting presence", handler.FormatDifference(null, right));
        right.AmbientColors.Scale = 1;
        Assert.Contains("Lighting.AmbientColors.Scale", handler.FormatDifference(left, right));
    }

    [Fact]
    public void DeepDiveIdentifiesNestedLightingColorsAndBothValues()
    {
        var handler = new LightingHandler();
        var left = new CellLighting();
        left.AmbientColors.Specular = System.Drawing.Color.FromArgb(0, 135, 121, 90);
        var right = left.DeepCopy();
        right.AmbientColors.Specular = System.Drawing.Color.FromArgb(0, 0, 0, 0);

        Assert.False(handler.AreValuesEqual(left, right));
        Assert.Equal("Lighting.AmbientColors.Specular (XCLL): Color [A=0, R=135, G=121, B=90] -> Color [A=0, R=0, G=0, B=0]",
            handler.FormatDifference(left, right));
        right.AmbientColors.DirectionalZMinus = System.Drawing.Color.Red;
        Assert.Contains("Lighting.AmbientColors.DirectionalZMinus", handler.FormatDifference(left, right));
    }

    [Fact]
    public void DeepDiveDistinguishesInheritanceChangesFromRotationEdits()
    {
        var handler = new LightingHandler();
        var left = new CellLighting { Inherits = (CellLighting.Inherit)0x009F };
        var right = new CellLighting { Inherits = (CellLighting.Inherit)0x07FF };
        var diff = handler.FormatDifference(left, right);
        Assert.Contains("Lighting.Inherits (XCLL): 0x009F -> 0x07FF", diff);
        Assert.Contains("DirectionalRotation", diff);
        Assert.Contains("DirectionalFade", diff);
        Assert.Contains("FogPower", diff);
        Assert.Contains("FogMax", diff);
        Assert.Contains("LightFadeDistances", diff);
        Assert.DoesNotContain("ClipDistance", diff);
        right.DirectionalRotationXY = 90;
        Assert.Equal("Lighting.DirectionalRotationXY (XCLL): 0 -> 90", handler.FormatDifference(left, right));
    }

    [Theory]
    [InlineData(0x0165AA, 0x0E, true)]
    [InlineData(0x016DF2, 0x63, true)]
    [InlineData(0x030313, 0x763, false)]
    public void ZeroedVanillaFadeDoesNotReplaceLighting(int id, int bits, bool lateZero)
    {
        CoverageTestHistory.Configure();
        var sources = CoverageTestHistory.Mods();
        var fix = new SkyrimMod(ModKey.FromNameAndExtension("Fix.esp"), SkyrimRelease.SkyrimSE);
        fix.ModHeader.MasterReferences.Add(new MasterReference { Master = CoverageTestHistory.Original });
        var key = new FormKey(CoverageTestHistory.Original, (uint)id);
        var residual = BitConverter.Int32BitsToSingle(bits);
        AddCell(sources[0], key, residual);
        AddCell(fix, key, 0);
        AddCell(sources[1], key, 31000, 1.2345678f);
        AddCell(sources[2], key, lateZero ? 0 : residual);

        using var state = CoverageTestHistory.State(sources[0], fix, sources[1], sources[2]);
        var report = Program.RunPatchWithReport(state);
        Assert.Empty(report.Errors);
        Assert.Empty(report.SkippedRecords);
        using var stream = new MemoryStream();
        state.PatchMod.WriteToBinary(stream);
        stream.Position = 0;
        using var overlay = SkyrimMod.CreateFromBinaryOverlay(stream, SkyrimRelease.SkyrimSE, state.PatchMod.ModKey);
        var saved = Assert.Single(overlay.EnumerateMajorRecords<ICellGetter>());
        Assert.Equal(key, saved.FormKey);
        Assert.Equal(31000f, saved.Lighting!.LightFadeBegin);
        Assert.Equal(BitConverter.SingleToInt32Bits(1.2345678f), BitConverter.SingleToInt32Bits(saved.Lighting.FogPower));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void EquivalentBaselineReturnRequiresAuthorization(bool master, bool virtualMaster)
    {
        CoverageTestHistory.Configure(virtualMaster);
        var mods = CoverageTestHistory.Mods();
        if (master) mods[2].ModHeader.MasterReferences.Add(new MasterReference { Master = CoverageTestHistory.Earlier });
        AddCell(mods[0], CoverageTestHistory.RecordKey, 0);
        AddCell(mods[1], CoverageTestHistory.RecordKey, 12);
        AddCell(mods[2], CoverageTestHistory.RecordKey, -0.0000004f);
        using var state = CoverageTestHistory.State(mods);
        Program.RunPatch(state);
        if (master || virtualMaster) Assert.Empty(state.PatchMod.Cells);
        else Assert.Equal(12f, Assert.Single(state.PatchMod.EnumerateMajorRecords<ICellGetter>()).Lighting!.LightFadeBegin);
    }

    private static void AddCell(SkyrimMod mod, FormKey key, float fade, float power = 1)
    {
        var cell = new Cell(key, SkyrimRelease.SkyrimSE)
        {
            Flags = Cell.Flag.IsInteriorCell,
            Lighting = new CellLighting { LightFadeBegin = fade, FogPower = power }
        };
        var sub = new CellSubBlock { BlockNumber = (int)(key.ID / 10 % 10), GroupType = GroupTypeEnum.InteriorCellSubBlock };
        sub.Cells.Add(cell);
        var block = new CellBlock { BlockNumber = (int)(key.ID % 10), GroupType = GroupTypeEnum.InteriorCellBlock };
        block.SubBlocks.Add(sub);
        mod.Cells.Add(block);
    }

    [Fact]
    public void AmbientScaleUsesSameBucketsWithoutIgnoringColorChanges()
    {
        var cell = new LightingHandler();
        var template = new LightingTemplateRecordHandler().PropertyHandlers;
        foreach (var name in new[] { "AmbientColors", "DirectionalAmbientColors" })
        {
            var a = new CellLighting();
            a.AmbientColors.Scale = 0;
            var b = a.DeepCopy();
            b.AmbientColors.Scale = 4e-7f;
            Assert.True(cell.AreValuesEqual(a, b));
            Assert.True(template[name].AreValuesEqual(a.AmbientColors, b.AmbientColors));
            b.AmbientColors.Scale = 6e-7f;
            Assert.False(cell.AreValuesEqual(a, b));
            Assert.False(template[name].AreValuesEqual(a.AmbientColors, b.AmbientColors));
            b.AmbientColors.Scale = 0;
            b.AmbientColors.DirectionalXPlus = System.Drawing.Color.Red;
            Assert.False(cell.AreValuesEqual(a, b));
            Assert.False(template[name].AreValuesEqual(a.AmbientColors, b.AmbientColors));
        }
    }

    [Fact]
    public void EqualLightingDoesNotRewriteTheWinner()
    {
        CoverageTestHistory.Configure();
        var mods = CoverageTestHistory.Mods();
        AddCell(mods[0], CoverageTestHistory.RecordKey, 0);
        AddCell(mods[1], CoverageTestHistory.RecordKey, 0.0546875f);
        AddCell(mods[2], CoverageTestHistory.RecordKey, MathF.BitDecrement(0.0546875f));

        using var state = CoverageTestHistory.State(mods);
        var report = Program.RunPatchWithReport(state);
        Assert.Empty(report.Errors);
        Assert.Empty(report.SkippedRecords);
        Assert.Empty(state.PatchMod.Cells);
    }

    [Fact]
    public void TemplateKeepsIndependentOwnersAndRawSelectedValues()
    {
        CoverageTestHistory.Configure();
        var mods = CoverageTestHistory.Mods();
        const float earlier = 1.0000123f;
        for (int i = 0; i < mods.Length; i++)
        {
            mods[i].LightingTemplates.Add(new LightingTemplate(CoverageTestHistory.RecordKey, SkyrimRelease.SkyrimSE)
            {
                FogNear = i == 1 ? earlier : 1f,
                FogFar = i == 2 ? 300f : 200f
            });
        }

        using var state = CoverageTestHistory.State(mods);
        var report = Program.RunPatchWithReport(state);
        Assert.Empty(report.Errors);
        Assert.Empty(report.SkippedRecords);
        var saved = Assert.Single(state.PatchMod.LightingTemplates);
        Assert.Equal(BitConverter.SingleToInt32Bits(earlier), BitConverter.SingleToInt32Bits(saved.FogNear));
        Assert.Equal(300f, saved.FogFar);
    }

    [Fact]
    public void TemplateScalarsKeepDistinctSixthDecimal()
    {
        var handlers = new LightingTemplateRecordHandler().PropertyHandlers;
        foreach (var name in new[] { "FogNear", "FogFar", "DirectionalFade", "FogClipDistance", "FogPower",
            "FogMax", "LightFadeStartDistance", "LightFadeEndDistance" })
        {
            Assert.True(handlers[name].AreValuesEqual(0f, 4e-7f));
            Assert.False(handlers[name].AreValuesEqual(0f, 6e-7f));
        }
    }
}
