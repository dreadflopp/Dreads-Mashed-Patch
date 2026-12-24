using DreadsMashedPatch.PropertyHandlers.Reflection;
using DreadsMashedPatch.RecordHandlers.ByRecord;
using Mutagen.Bethesda.Skyrim;
using RecordHandlerCoverage;
using Xunit;

namespace DreadsMashedPatch.Tests;

public sealed class NpcFlagCoverageTests
{
    [Fact]
    public void LiveRegistryIdentifiesSpecializedOwnersAndOnlyReviewedGaps()
    {
        var bits = NpcFlagCoverage.Inspect(new NpcRecordHandler().PropertyHandlers).ToDictionary(bit => bit.Path);
        Assert.All(bits.Values, bit => Assert.Null(bit.Error));
        Assert.Equal("Appearance", Assert.Single(bits["Configuration.Flags.Female"].Owners));
        Assert.Equal("Configuration.Flags", Assert.Single(bits["Configuration.Flags.Essential"].Owners));
        Assert.Equal("Bleedout", Assert.Single(bits["Configuration.Flags.BleedoutOverride"].Owners));
        Assert.Equal("TemplateAndTraits", Assert.Single(bits["Configuration.TemplateFlags.Traits"].Owners));
        Assert.Equal(new[]
        {
            "Configuration.Flags.LoopedAudio", "Configuration.Flags.LoopedScript",
            "Configuration.Flags.SimpleActor", "Configuration.Flags.UseTemplate"
        }, bits.Values.Where(bit => bit.Owners.Count == 0).Select(bit => bit.Path).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void ContainerRegistrationCannotHideMissingOrDuplicateBitOwnership()
    {
        var handlers = new NpcRecordHandler().PropertyHandlers;
        handlers["Configuration.Flags.Gameplay"] =
            new SimpleReflectionFlagPropertyHandler<NpcConfiguration.Flag, INpc, INpcGetter>(
                "Configuration.Flags", preserveUnknownBits: true, includedFlags: [NpcConfiguration.Flag.Female]);

        var bits = NpcFlagCoverage.Inspect(handlers).ToDictionary(bit => bit.Path);
        Assert.Empty(bits["Configuration.Flags.DoesntAffectStealthMeter"].Owners);
        var duplicate = bits["Configuration.Flags.Female"];
        Assert.Equal(2, duplicate.Owners.Count);
        Assert.NotNull(duplicate.Error);
    }
}
