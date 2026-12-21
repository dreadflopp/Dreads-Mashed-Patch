using Mutagen.Bethesda.Skyrim;

namespace DreadsMashedPatch.PropertyHandlers.Abstracts;

// Nested rows previously used generated equality. Retain its nonnumeric fields,
// including padding, independently of top-level CTDA alignment and unused-data policy.
internal static class NestedConditionComparison
{
    private static readonly ConditionFloat.TranslationMask FloatMask = new(true) { ComparisonValue = false };
    private static readonly GetWithinDistanceConditionData.TranslationMask DistanceMask = new(true) { Distance = false };
    private static readonly ConditionFloat.TranslationMask FloatDistanceMask = new(true)
        { ComparisonValue = false, Data = DistanceMask };
    private static readonly ConditionGlobal.TranslationMask GlobalDistanceMask = new(true) { Data = DistanceMask };

    public static bool AreEqual(IReadOnlyList<IConditionGetter>? left, IReadOnlyList<IConditionGetter>? right) =>
        CollectionComparisonHelper.SequenceEqual(left, right, RowsEqual);

    private static bool RowsEqual(IConditionGetter left, IConditionGetter right)
    {
        bool distance = left.Data is IGetWithinDistanceConditionDataGetter;
        if (distance != (right.Data is IGetWithinDistanceConditionDataGetter)) return false;
        if (left.Data is IGetWithinDistanceConditionDataGetter a && right.Data is IGetWithinDistanceConditionDataGetter b
            && !FloatComparison.AreEqual(a.Distance, b.Distance)) return false;

        return (left, right) switch
        {
            (IConditionFloatGetter x, IConditionFloatGetter y) =>
                FloatComparison.AreEqual(x.ComparisonValue, y.ComparisonValue)
                && ConditionFloatMixIn.Equals(x, y, distance ? FloatDistanceMask : FloatMask),
            (IConditionGlobalGetter x, IConditionGlobalGetter y) =>
                ConditionGlobalMixIn.Equals(x, y, distance ? GlobalDistanceMask : null),
            _ => ConditionMixIn.Equals(left, right)
        };
    }
}
