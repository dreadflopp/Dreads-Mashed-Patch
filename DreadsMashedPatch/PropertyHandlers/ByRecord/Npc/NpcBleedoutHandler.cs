using DreadsMashedPatch.PropertyHandlers.Abstracts;
using DreadsMashedPatch.PropertyHandlers.Interfaces;
using DreadsMashedPatch.PropertyHandlers.Reflection;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace DreadsMashedPatch.PropertyHandlers.ByRecord.Npc;

public readonly record struct NpcBleedoutValue(bool Enabled, short Threshold);

// Keep the authored ACBS threshold even when the override is disabled or the threshold is zero.
public sealed class NpcBleedoutHandler : AbstractPropertyHandler<NpcBleedoutValue>, IPropertyGroupHandler
{
    private readonly SimpleReflectionFlagPropertyHandler<NpcConfiguration.Flag, INpc, INpcGetter> _enabled =
        new("Configuration.Flags", preserveUnknownBits: true, includedFlags: [NpcConfiguration.Flag.BleedoutOverride]);
    private readonly SimpleReflectionPropertyHandler<short, INpc, INpcGetter> _threshold =
        new("Configuration.BleedoutOverride");

    public override string PropertyName => "Bleedout";
    public IReadOnlySet<string> GroupedProperties { get; } = new HashSet<string>(StringComparer.Ordinal)
        { "Configuration.Flags.BleedoutOverride", "Configuration.BleedoutOverride" };

    public override NpcBleedoutValue GetValue(IMajorRecordGetter record) =>
        new(_enabled.GetValue(record).HasFlag(NpcConfiguration.Flag.BleedoutOverride), _threshold.GetValue(record));

    public override void SetValue(IMajorRecord record, NpcBleedoutValue value)
    {
        _enabled.SetValue(record, value.Enabled ? NpcConfiguration.Flag.BleedoutOverride : 0);
        _threshold.SetValue(record, value.Threshold);
    }
}
