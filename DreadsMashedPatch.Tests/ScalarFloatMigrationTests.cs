using DreadsMashedPatch.RecordHandlers.ByRecord;
using DreadsMashedPatch.PropertyHandlers.ByRecord.Worldspace;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Xunit;

namespace DreadsMashedPatch.Tests;

[Collection("CoverageFixes")]
public sealed class ScalarFloatMigrationTests : IDisposable
{
    public void Dispose() => CoverageTestHistory.Reset();

    [Fact]
    public void OrdinaryScalarHandlersShareTheLightingPolicy()
    {
        foreach (var handler in new[]
        {
            new NpcRecordHandler().PropertyHandlers["Height"],
            new NpcRecordHandler().PropertyHandlers["PlayerSkills.FarAwayModelDistance"],
            new WeaponRecordHandler().PropertyHandlers["Data.Speed"],
            new WeaponRecordHandler().PropertyHandlers["BasicStats.Weight"],
            new ObjectEffectRecordHandler().PropertyHandlers["ChargeTime"],
            new PlacedObjectRecordHandler().PropertyHandlers["Scale"],
            new CombatStyleRecordHandler().PropertyHandlers["LongRangeStrafeMult"],
            new WorldspaceRecordHandler().PropertyHandlers["DistantLodMultiplier"],
            new LightRecordHandler().PropertyHandlers["NearClip"]
        })
        {
            Assert.True(handler.AreValuesEqual(-4e-7f, 0f), handler.PropertyName);
            Assert.False(handler.AreValuesEqual(0f, 6e-7f), handler.PropertyName);
            Assert.False(handler.AreValuesEqual(1f, 1.00001f), handler.PropertyName);
            Assert.True(handler.AreValuesEqual(float.NaN, float.NaN), handler.PropertyName);
            Assert.True(handler.AreValuesEqual(float.PositiveInfinity, float.PositiveInfinity), handler.PropertyName);
        }
        var scale = new PlacedObjectRecordHandler().PropertyHandlers["Scale"];
        Assert.False(scale.AreValuesEqual(0f, null));
        Assert.True(scale.AreValuesEqual(null, null));
    }

    [Fact]
    public void WorldspaceGroupsPreservePresenceAndCompareOrdinaryScalars()
    {
        var lod = new LodDataHandler();
        var original = new WorldspaceLodDataValue(FormKey.Null, 0);
        Assert.True(lod.AreValuesEqual(original, original with { Height = 4e-7f }));
        Assert.False(lod.AreValuesEqual(original, original with { Height = null }));
        Assert.False(lod.AreValuesEqual(original, original with { Height = 6e-7f }));
        var map = new WorldspaceMapOffsetValue(1f, default);
        Assert.False(new WorldMapOffsetHandler().AreValuesEqual(map, map with { Scale = 1.00001f }));
    }

    [Fact]
    public void IntegerBackedScalarsCompareTheCodesWrittenByMutagen()
    {
        var sound = new SoundCategoryRecordHandler().PropertyHandlers;
        foreach (var name in new[] { "StaticVolumeMultiplier", "DefaultMenuVolume" })
        {
            Assert.False(sound[name].AreValuesEqual(null, 0f));
            Assert.True(sound[name].AreValuesEqual(0f, 0.4f / 65535));
            Assert.False(sound[name].AreValuesEqual(58981f / 65535, 58982f / 65535));
        }
        var armor = new ArmorRecordHandler().PropertyHandlers["ArmorRating"];
        Assert.True(armor.AreValuesEqual(1f, 1.004f));
        Assert.False(armor.AreValuesEqual(1f, 1.006f));
        var hours = new DialogResponseRecordHandler().PropertyHandlers["ResetHours"];
        Assert.True(hours.AreValuesEqual(0f, 0.00015f));
        Assert.False(hours.AreValuesEqual(0f, 24f / 65535));
        var weather = new WeatherRecordHandler().PropertyHandlers;
        Assert.True(weather["TransDelta"].AreValuesEqual(0f, 1.9f));
        Assert.False(weather["TransDelta"].AreValuesEqual(0f, 4f));
        Assert.False(weather["WindDirection"].AreValuesEqual(0f, 0.002f));
        Assert.True(weather["WindDirectionRange"].AreValuesEqual(0f, 0.002f));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SingleVolumeStepSurvivesUnauthorizedReturn(bool authorize)
    {
        CoverageTestHistory.Configure(authorize);
        var mods = CoverageTestHistory.Mods();
        var key = new FormKey(CoverageTestHistory.Original, 0x0172A1);
        for (int i = 0; i < mods.Length; i++)
            mods[i].SoundCategories.Add(new SoundCategory(key, SkyrimRelease.SkyrimSE)
            {
                StaticVolumeMultiplier = (i == 1 ? 58982f : 58981f) / 65535f
            });
        using var state = CoverageTestHistory.State(mods);
        var report = Program.RunPatchWithReport(state);
        Assert.Empty(report.Errors);
        Assert.Empty(report.SkippedRecords);
        if (authorize)
        {
            Assert.Empty(state.PatchMod.SoundCategories);
            return;
        }
        using var stream = new MemoryStream();
        state.PatchMod.WriteToBinary(stream);
        stream.Position = 0;
        using var overlay = SkyrimMod.CreateFromBinaryOverlay(stream, SkyrimRelease.SkyrimSE, state.PatchMod.ModKey);
        Assert.Equal(58982f / 65535f, Assert.Single(overlay.SoundCategories).StaticVolumeMultiplier);
    }

    [Fact]
    public void MovementUsesDegreesForSpedAndUnwrappedRadiansForInam()
    {
        var movement = new MovementTypeRecordHandler().PropertyHandlers;
        foreach (var name in new[] { "RotateInPlaceWalk", "RotateInPlaceRun", "RotateWhileMovingRun" })
        {
            var rotation = movement[name];
            Assert.True(rotation.AreValuesEqual(0f, MathF.Tau * 57.2958f));
            Assert.True(rotation.AreValuesEqual(-MathF.PI / 2 * 57.2958f, 3 * MathF.PI / 2 * 57.2958f));
            Assert.False(rotation.AreValuesEqual(0f, 1e-6f * 57.2958f));
        }
        var thresholds = movement["AnimationChangeThresholds"];
        Assert.False(thresholds.AreValuesEqual(
            new AnimationChangeThresholds { Directional = 0.001f },
            new AnimationChangeThresholds { Directional = 0.00100002f }));
        Assert.True(thresholds.AreValuesEqual(
            new AnimationChangeThresholds { MovementSpeed = 0.001f },
            new AnimationChangeThresholds { MovementSpeed = 0.00100002f }));
        Assert.True(thresholds.AreValuesEqual(new AnimationChangeThresholds(), new AnimationChangeThresholds { Directional = 4e-7f }));
        Assert.False(thresholds.AreValuesEqual(new AnimationChangeThresholds(), new AnimationChangeThresholds { RotationSpeed = MathF.Tau }));
        Assert.True(thresholds.AreValuesEqual(new AnimationChangeThresholds(), new AnimationChangeThresholds { MovementSpeed = 4e-7f }));
    }

    [Fact]
    public void LightPeriodUsesScaledSixPlaces()
    {
        var period = new LightRecordHandler().PropertyHandlers["FlickerPeriod"];
        Assert.True(period.AreValuesEqual(1f, 1.000012f));
        Assert.False(period.AreValuesEqual(1f, 1.00006f));
        Assert.True(period.AreValuesEqual(0f, 5e-5f));
        Assert.False(period.AreValuesEqual(0f, 5.01e-5f));

        // SSEEdit 4.1.5f LIGH DATA period keys for (2i+1)/32. Set bits round up.
        var up = Convert.FromHexString(
            "08800088200880200800000000a00228800228000220000000a0aa0080aa0000" +
            "aa0000a80000a80000a00000800000000000000080aaaa0a000000a8aa0a0000");
        for (int i = 0; i < 512; i++)
        {
            float midpoint = (2 * i + 1) / 32f;
            bool roundsUp = (up[i / 8] & (1 << (i % 8))) != 0;
            Assert.Equal(roundsUp, period.AreValuesEqual(midpoint, MathF.BitIncrement(midpoint)));
            Assert.Equal(!roundsUp, period.AreValuesEqual(midpoint, MathF.BitDecrement(midpoint)));
        }
    }
}
