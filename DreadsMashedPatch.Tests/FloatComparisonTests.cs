using DreadsMashedPatch.Comparisons;
using Xunit;

namespace DreadsMashedPatch.Tests;

public sealed class FloatComparisonTests
{
    [Fact]
    public void OrdinarySinglesMatchSseEdit415fExtendedSortKeysAtMidpoints()
    {
        // Captured by tools/FloatAudit/probe.pas on the 32-bit executable.
        // Bit i is one if (2i+1)/128 rounded up, least significant bit first.
        var roundedUp = Convert.FromHexString(
            "220aaa00a8aa0200a8aaaaaa0a00000080aaaaaaaaaaaaaaaa00000000000000" +
            "00a0aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa0000000000000000000000000000" +
            "000000aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa" +
            "aaaaaaaa02000000000000000000000000000000000000000000000000000000");

        for (int i = 0; i < 1024; i++)
        {
            float midpoint = (2 * i + 1) / 128f;
            double low = Math.Floor(midpoint * 1_000_000d);
            double expected = low + ((roundedUp[i / 8] >> (i % 8)) & 1);
            Assert.Equal(expected, FloatComparison.GetKey(midpoint));
            Assert.Equal(-expected, FloatComparison.GetKey(-midpoint));
            Assert.Equal(low, FloatComparison.GetKey(MathF.BitDecrement(midpoint)));
            Assert.Equal(low + 1, FloatComparison.GetKey(MathF.BitIncrement(midpoint)));
        }
    }

    [Fact]
    public void NearZeroAndBoundaryNeighborsUseStableKeys()
    {
        foreach (float value in new[] { -0f, float.Epsilon, BitConverter.Int32BitsToSingle(0x007fffff), 5e-7f })
        {
            Assert.True(FloatComparison.AreEqual(0, value));
            Assert.True(FloatComparison.AreEqual(0, -value));
        }
        Assert.False(FloatComparison.AreEqual(5e-7f, MathF.BitIncrement(5e-7f)));
        Assert.True(FloatComparison.AreEqual(MathF.BitDecrement(1f), 1f));
        Assert.True(FloatComparison.AreEqual(1f, MathF.BitIncrement(1f)));
        Assert.True(FloatComparison.AreEqual(MathF.BitDecrement(1f), MathF.BitIncrement(1f)));
        Assert.False(FloatComparison.AreEqual(1f, 1.00001f));
    }

    [Fact]
    public void SpecialKeysMatchSseEditOverflowAndExtrema()
    {
        float[] distinct = [0f, 1e12f, float.MaxValue, float.MinValue, float.PositiveInfinity, float.NegativeInfinity, float.NaN];
        foreach (var a in distinct)
        foreach (var b in distinct)
            Assert.Equal(a.Equals(b), FloatComparison.AreEqual(a, b));

        Assert.True(FloatComparison.AreEqual(float.NaN, BitConverter.Int32BitsToSingle(0x7FC00001)));
        Assert.True(FloatComparison.AreEqual(1e13f, float.NaN));
        Assert.True(FloatComparison.AreEqual(-1e20f, 1e30f));
    }
}
