using DreadsMashedPatch.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Reflection;
using System.Globalization;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Noggog;

namespace DreadsMashedPatch.PropertyHandlers.General;

/// <summary>
/// Treats a placed reference's complete DATA placement as one cohesive value while
/// comparing its serialized position and rotation components at xEdit-visible precision.
/// </summary>
public class PlacementPropertyHandler<TRecord, TRecordGetter>
    : GeneratedCopyReflectionPropertyHandler<IPlacementGetter, Placement, TRecord, TRecordGetter>
    where TRecord : class, IMajorRecord
    where TRecordGetter : class, IMajorRecordGetter
{
    public PlacementPropertyHandler()
        : base("Placement", value => value.DeepCopy(), GeometryComparison.Placement)
    {
    }

    public override string FormatValue(object? value)
    {
        if (value is not IPlacementGetter placement)
        {
            return base.FormatValue(value);
        }

        return $"Position=({FormatPosition(placement.Position)}), RotationDegrees=({FormatRotation(placement.Rotation)})";
    }

    private static string FormatPosition(P3Float value)
    {
        return string.Join(", ",
            FormatPositionComponent(value.X),
            FormatPositionComponent(value.Y),
            FormatPositionComponent(value.Z));
    }

    private static string FormatRotation(P3Float value)
    {
        return string.Join(", ",
            FormatRotationComponent(value.X),
            FormatRotationComponent(value.Y),
            FormatRotationComponent(value.Z));
    }

    private static string FormatPositionComponent(float value)
    {
        var normalized = FloatComparison.GetKey(value) / 1_000_000d;
        return normalized.ToString("F6", CultureInfo.InvariantCulture);
    }

    private static string FormatRotationComponent(float radians)
    {
        return (FloatComparison.RotationKey(radians) / 10_000d)
            .ToString("F4", CultureInfo.InvariantCulture);
    }
}
