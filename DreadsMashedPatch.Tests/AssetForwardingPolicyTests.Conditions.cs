using DreadsMashedPatch.Settings;
using DreadsMashedPatch.RecordHandlers.ByRecord;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using Xunit;

namespace DreadsMashedPatch.Tests;

public sealed partial class AssetForwardingPolicyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SpellOverrideRequiresAnActiveConditionChange(bool changeValue)
    {
        static Spell Version(float comparison, ushort padding) => new(Key, SkyrimRelease.SkyrimSE)
        {
            Effects =
            {
                new Effect
                {
                    Data = new EffectData { Magnitude = 2 },
                    Conditions =
                    {
                        new ConditionFloat
                        {
                            Data = new GetRandomPercentConditionData(),
                            ComparisonValue = comparison,
                            Unknown2 = padding
                        }
                    }
                }
            }
        };

        var patch = Run(new SpellRecordHandler(), new PatcherConfiguration(),
            Version(10, 0), Version(changeValue ? 20 : 10, 42), Version(10, 0));
        if (!changeValue)
        {
            Assert.Empty(patch.Spells);
            return;
        }

        using var stream = new MemoryStream();
        patch.WriteToBinary(stream);
        stream.Position = 0;
        using var overlay = SkyrimMod.CreateFromBinaryOverlay(stream, SkyrimRelease.SkyrimSE, Patch);
        var effect = Assert.Single(Assert.Single(overlay.Spells).Effects);
        Assert.Equal(2f, effect.Data!.Magnitude);
        var row = Assert.IsAssignableFrom<IConditionFloatGetter>(Assert.Single(effect.Conditions));
        Assert.Equal(20f, row.ComparisonValue);
        Assert.Equal(42, row.Unknown2);
    }
}
