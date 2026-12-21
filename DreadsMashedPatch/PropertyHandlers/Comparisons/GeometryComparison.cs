using DreadsMashedPatch.Comparisons;
using Mutagen.Bethesda.Skyrim;

namespace DreadsMashedPatch.PropertyHandlers.Comparisons;

internal static class GeometryComparison
{
    public static bool Placement(IPlacementGetter left, IPlacementGetter right) =>
        P3FloatComparison.AreEqual(left.Position, right.Position)
        && P3FloatComparison.RotationsEqual(left.Rotation, right.Rotation);

    public static bool Teleport(ITeleportDestinationGetter left, ITeleportDestinationGetter right) =>
        left.Door.Equals(right.Door) && left.Flags == right.Flags
        && P3FloatComparison.AreEqual(left.Position, right.Position)
        && P3FloatComparison.RotationsEqual(left.Rotation, right.Rotation);

    public static bool Primitive(IPlacedPrimitiveGetter left, IPlacedPrimitiveGetter right) =>
        left.Type == right.Type
        && left.Color.R == right.Color.R && left.Color.G == right.Color.G && left.Color.B == right.Color.B
        && FloatComparison.AreEqual(left.Unknown, right.Unknown)
        && FloatComparison.PrimitiveBoundsEqual(left.Bounds.X, right.Bounds.X)
        && FloatComparison.PrimitiveBoundsEqual(left.Bounds.Y, right.Bounds.Y)
        && FloatComparison.PrimitiveBoundsEqual(left.Bounds.Z, right.Bounds.Z);

    public static bool Bounding(IBoundingGetter left, IBoundingGetter right) =>
        FloatComparison.BoundingSizesEqual(left.Width, right.Width)
        && FloatComparison.BoundingSizesEqual(left.Height, right.Height)
        && P3FloatComparison.AreEqual(left.Position, right.Position)
        && FloatComparison.AreEqual(left.RotationQ1, right.RotationQ1)
        && FloatComparison.AreEqual(left.RotationQ2, right.RotationQ2)
        && FloatComparison.AreEqual(left.RotationQ3, right.RotationQ3)
        && FloatComparison.AreEqual(left.RotationQ4, right.RotationQ4);

    public static bool WaterVelocity(IWaterVelocityGetter left, IWaterVelocityGetter right) =>
        P3FloatComparison.AreEqual(left.Offset, right.Offset)
        && left.Unknown == right.Unknown
        && P3FloatComparison.AreEqual(left.Angle, right.Angle)
        && left.Unknown2.Span.SequenceEqual(right.Unknown2.Span);

    public static bool Mount(IMountDataGetter left, IMountDataGetter right) =>
        P3FloatComparison.AreEqual(left.MountOffset, right.MountOffset)
        && P3FloatComparison.AreEqual(left.DismountOffset, right.DismountOffset)
        && P3FloatComparison.AreEqual(left.MountCameraOffset, right.MountCameraOffset);

    // wbSimpleRecords treats vertices and the grid tail as bytes, including signed zeros.
    private static readonly NavigationMeshData.TranslationMask NonFloatData = new(true)
    {
        Vertices = false, MaxDistanceX = false, MaxDistanceY = false, Min = false, Max = false
    };

    public static bool Navmesh(INavigationMeshDataGetter left, INavigationMeshDataGetter right)
    {
        if (BitConverter.SingleToInt32Bits(left.MaxDistanceX) != BitConverter.SingleToInt32Bits(right.MaxDistanceX)
            || BitConverter.SingleToInt32Bits(left.MaxDistanceY) != BitConverter.SingleToInt32Bits(right.MaxDistanceY)
            || !P3FloatComparison.SameBits(left.Min, right.Min)
            || !P3FloatComparison.SameBits(left.Max, right.Max)
            || !NavigationMeshDataMixIn.Equals(left, right, NonFloatData))
            return false;

        var a = left.Vertices;
        var b = right.Vertices;
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
            if (!P3FloatComparison.SameBits(a[i], b[i])) return false;
        return true;
    }
}
