namespace DreadsMashedPatch.Comparisons;

internal static class CollectionComparisonHelper
{
    // Match each complete value once so duplicate counts remain significant.
    public static bool UnorderedEquals<T>(IReadOnlyCollection<T> left, IReadOnlyCollection<T> right,
        Func<T, T, bool> equals)
    {
        if (left.Count != right.Count) return false;
        var unmatched = right.ToList();
        foreach (var item in left)
        {
            var matchIndex = unmatched.FindIndex(candidate => equals(item, candidate));
            if (matchIndex < 0) return false;
            unmatched.RemoveAt(matchIndex);
        }

        return true;
    }

    public static bool SequenceEqual<T>(
        IReadOnlyList<T>? left,
        IReadOnlyList<T>? right,
        Func<T, T, bool> equals)
    {
        if (left == null || right == null) return left == null && right == null;
        if (left.Count != right.Count) return false;

        for (var index = 0; index < left.Count; index++)
        {
            if (!equals(left[index], right[index])) return false;
        }

        return true;
    }

    public static bool FloatsEqual(IReadOnlyList<float>? left, IReadOnlyList<float>? right) =>
        SequenceEqual(left, right, FloatComparison.AreEqual);
}
