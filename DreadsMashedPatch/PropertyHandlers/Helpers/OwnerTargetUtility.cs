using DreadsMashedPatch.Comparisons;
using Mutagen.Bethesda.Skyrim;

namespace DreadsMashedPatch.PropertyHandlers.Helpers
{
    internal static class OwnerTargetUtility
    {
        public static bool EntriesEqual(IContainerEntryGetter? left, IContainerEntryGetter? right) =>
            left is null || right is null ? left is null && right is null
                : left.Item.Item.FormKey == right.Item.Item.FormKey
                    && left.Item.Count == right.Item.Count
                    && ExtraDataEqual(left.Data, right.Data);

        public static bool ExtraDataEqual(IExtraDataGetter? left, IExtraDataGetter? right) =>
            left is null || right is null ? left is null && right is null
                : FloatComparison.AreEqual(left.ItemCondition, right.ItemCondition)
                    && AreEqual(left.Owner, right.Owner);

        public static OwnerTarget DeepCopy(IOwnerTargetGetter owner)
        {
            return owner.DeepCopy();
        }

        public static bool AreEqual(IOwnerTargetGetter? left, IOwnerTargetGetter? right)
        {
            if (left == null || right == null)
            {
                return left == null && right == null;
            }

            return OwnerTargetMixIn.Equals(left, right);
        }
    }
}
