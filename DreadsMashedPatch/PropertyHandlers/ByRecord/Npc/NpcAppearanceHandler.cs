using DreadsMashedPatch.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Reflection;
using DreadsMashedPatch.PropertyHandlers.Abstracts;
using DreadsMashedPatch.PropertyHandlers.Formatting;
using DreadsMashedPatch.PropertyHandlers.Interfaces;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace DreadsMashedPatch.PropertyHandlers.ByRecord.Npc;

public sealed record NpcAppearanceValue(
    INpcGetter Snapshot, NpcConfiguration.Flag AppearanceFlags);

// Generated masked snapshots follow the project's complete-value copy pattern.
// Approved masked flag handlers preserve protection, other configuration bits and unknown bits.
public sealed class NpcAppearanceHandler : AbstractPropertyHandler<NpcAppearanceValue>, IPropertyGroupHandler
{
    public IReadOnlySet<string> GroupedProperties { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "HeadParts", "FaceMorph", "FaceParts", "TintLayers", "HeadTexture", "TextureLighting",
        "Race", "Weight", "WornArmor", "Configuration.Flags.Female"
    };
    private static readonly Mutagen.Bethesda.Skyrim.Npc.TranslationMask CopyMask = CreateMask(forCopy: true);
    private static readonly Mutagen.Bethesda.Skyrim.Npc.TranslationMask EqualityMask = CreateMask(forCopy: false);

    private static Mutagen.Bethesda.Skyrim.Npc.TranslationMask CreateMask(bool forCopy) => new(false)
    {
        HeadParts = forCopy, FaceMorph = forCopy, FaceParts = true, TintLayers = forCopy,
        HeadTexture = true, TextureLighting = true,
        Race = true, Weight = forCopy, WornArmor = true
    };

    private static readonly TintLayer.TranslationMask TintNonFloats = new(true) { InterpolationValue = false };

    private static readonly SimpleReflectionFlagPropertyHandler<NpcConfiguration.Flag, INpc, INpcGetter> AppearanceFlags =
        new("Configuration.Flags", preserveUnknownBits: true,
            includedFlags: [NpcConfiguration.Flag.Female]);

    public override string PropertyName => "Appearance";

    public override NpcAppearanceValue? GetValue(IMajorRecordGetter record) => record is INpcGetter npc
        ? new(npc.DeepCopy(CopyMask), AppearanceFlags.GetValue(npc) & NpcConfiguration.Flag.Female)
        : throw new ArgumentException("Expected an NPC record.", nameof(record));

    public override void SetValue(IMajorRecord record, NpcAppearanceValue? value)
    {
        if (record is not INpc npc || value is null)
            throw new ArgumentException("Expected an NPC appearance snapshot.");

        ((INpcInternal)npc).DeepCopyIn(value.Snapshot, out var errors, CopyMask);
        if (errors?.IsInError() == true) throw new InvalidOperationException("Could not copy the NPC appearance snapshot.");
        AppearanceFlags.SetValue(npc, value.AppearanceFlags);
    }

    public override bool AreValuesEqual(NpcAppearanceValue? left, NpcAppearanceValue? right) =>
        left is null || right is null ? left is null && right is null
            : NpcMixIn.Equals(left.Snapshot, right.Snapshot, EqualityMask)
                && FloatComparison.AreEqual(left.Snapshot.Weight, right.Snapshot.Weight)
                && AggregateComparison.NpcFaceMorphEqual(left.Snapshot.FaceMorph, right.Snapshot.FaceMorph)
                // xEdit defines both collections as sorted. Compare complete contents without
                // treating a reorder as an appearance edit; copying still retains authored order.
                && CollectionComparisonHelper.UnorderedEquals(left.Snapshot.HeadParts, right.Snapshot.HeadParts,
                    (a, b) => a.FormKey == b.FormKey)
                && CollectionComparisonHelper.UnorderedEquals(left.Snapshot.TintLayers, right.Snapshot.TintLayers,
                    (a, b) => FloatComparison.StoredIntegersEqual(a.InterpolationValue, b.InterpolationValue, 100)
                        && TintLayerMixIn.Equals(a, b, TintNonFloats))
                && AppearanceFlags.AreValuesEqual(left.AppearanceFlags, right.AppearanceFlags);

    public override string FormatValue(object? value)
    {
        if (value is not NpcAppearanceValue appearance) return "null";

        var npc = appearance.Snapshot;
        var textureLighting = npc.TextureLighting is { } color
            ? $"RGB({color.R}, {color.G}, {color.B})"
            : "null";
        var female = (appearance.AppearanceFlags & NpcConfiguration.Flag.Female) != 0;
        return $"Race={npc.Race.FormKey}, HeadParts=[{string.Join(", ", npc.HeadParts.Select(part => part.FormKey))}], " +
               $"TintLayers={DiagnosticValueFormatter.Format(npc.TintLayers)}, " +
               $"FaceMorph={DiagnosticValueFormatter.Format(npc.FaceMorph)}, " +
               $"FaceParts={DiagnosticValueFormatter.Format(npc.FaceParts)}, " +
               $"HeadTexture={DiagnosticValueFormatter.Format(npc.HeadTexture.FormKeyNullable)}, " +
               $"TextureLighting (QNAM)={textureLighting}, Weight={DiagnosticValueFormatter.Format(npc.Weight)}, " +
               $"WornArmor={DiagnosticValueFormatter.Format(npc.WornArmor.FormKeyNullable)}, " +
               $"Female={DiagnosticValueFormatter.Format(female)}";
    }
}
