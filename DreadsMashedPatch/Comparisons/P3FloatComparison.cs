using Noggog;

namespace DreadsMashedPatch.Comparisons;

public static class P3FloatComparison
{
    public static bool AreEqual(P3Float left, P3Float right) =>
        FloatComparison.AreEqual(left.X, right.X)
        && FloatComparison.AreEqual(left.Y, right.Y)
        && FloatComparison.AreEqual(left.Z, right.Z);

    public static bool RotationsEqual(P3Float left, P3Float right) =>
        FloatComparison.RotationKey(left.X).Equals(FloatComparison.RotationKey(right.X))
        && FloatComparison.RotationKey(left.Y).Equals(FloatComparison.RotationKey(right.Y))
        && FloatComparison.RotationKey(left.Z).Equals(FloatComparison.RotationKey(right.Z));

    internal static bool SameBits(P3Float left, P3Float right) =>
        BitConverter.SingleToInt32Bits(left.X) == BitConverter.SingleToInt32Bits(right.X)
        && BitConverter.SingleToInt32Bits(left.Y) == BitConverter.SingleToInt32Bits(right.Y)
        && BitConverter.SingleToInt32Bits(left.Z) == BitConverter.SingleToInt32Bits(right.Z);
}
