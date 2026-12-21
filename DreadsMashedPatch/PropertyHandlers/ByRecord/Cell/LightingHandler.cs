using DreadsMashedPatch.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Comparisons;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using DreadsMashedPatch.PropertyHandlers.Abstracts;
using DreadsMashedPatch.PropertyHandlers.Interfaces;

namespace DreadsMashedPatch.PropertyHandlers.ByRecord.Cell
{
    public class LightingHandler : AbstractPropertyHandler<ICellLightingGetter>, IDiagnosticDiffPropertyHandler
    {
        public override string PropertyName => "Lighting";

        public override void SetValue(IMajorRecord record, ICellLightingGetter? value)
        {
            if (record is ICell cell)
            {
                cell.Lighting = value?.DeepCopy();
            }
        }

        public override ICellLightingGetter? GetValue(IMajorRecordGetter record)
        {
            if (record is ICellGetter cell)
            {
                return cell.Lighting;
            }
            return null;
        }

        public override bool AreValuesEqual(ICellLightingGetter? value1, ICellLightingGetter? value2) =>
            FirstDifference(value1, value2, describe: false) == null;

        public string FormatIdentity(object? value) => FormatValue(value);

        public string FormatDifference(object? olderValue, object? newerValue) =>
            FirstDifference((ICellLightingGetter?)olderValue, (ICellLightingGetter?)newerValue, describe: true)
            ?? "No semantic changes";

        // The normal equality path returns only interned field names on mismatch.
        private static string? FirstDifference(ICellLightingGetter? value1, ICellLightingGetter? value2, bool describe)
        {
            if (value1 == null || value2 == null)
                return value1 == value2 ? null : "Lighting presence";

            if (value1.Versioning != value2.Versioning) return nameof(value1.Versioning);
            if (value1.AmbientColor != value2.AmbientColor) return nameof(value1.AmbientColor);
            if (value1.DirectionalColor != value2.DirectionalColor) return nameof(value1.DirectionalColor);
            if (value1.FogNearColor != value2.FogNearColor) return nameof(value1.FogNearColor);
            if (!FloatComparison.AreEqual(value1.FogNear, value2.FogNear))
                return describe ? Describe(nameof(value1.FogNear), value1.FogNear, value2.FogNear) : nameof(value1.FogNear);
            if (!FloatComparison.AreEqual(value1.FogFar, value2.FogFar))
                return describe ? Describe(nameof(value1.FogFar), value1.FogFar, value2.FogFar) : nameof(value1.FogFar);
            if (value1.DirectionalRotationXY != value2.DirectionalRotationXY) return nameof(value1.DirectionalRotationXY);
            if (value1.DirectionalRotationZ != value2.DirectionalRotationZ) return nameof(value1.DirectionalRotationZ);
            if (!FloatComparison.AreEqual(value1.DirectionalFade, value2.DirectionalFade))
                return describe ? Describe(nameof(value1.DirectionalFade), value1.DirectionalFade, value2.DirectionalFade) : nameof(value1.DirectionalFade);
            if (!FloatComparison.AreEqual(value1.FogClipDistance, value2.FogClipDistance))
                return describe ? Describe(nameof(value1.FogClipDistance), value1.FogClipDistance, value2.FogClipDistance) : nameof(value1.FogClipDistance);
            if (!FloatComparison.AreEqual(value1.FogPower, value2.FogPower))
                return describe ? Describe(nameof(value1.FogPower), value1.FogPower, value2.FogPower) : nameof(value1.FogPower);
            if (!AmbientColorsComparison.AreEqual(value1.AmbientColors, value2.AmbientColors))
            {
                if (describe && !FloatComparison.AreEqual(value1.AmbientColors.Scale, value2.AmbientColors.Scale))
                    return Describe("AmbientColors.Scale", value1.AmbientColors.Scale, value2.AmbientColors.Scale);
                return nameof(value1.AmbientColors);
            }
            if (value1.FogFarColor != value2.FogFarColor) return nameof(value1.FogFarColor);
            if (!FloatComparison.AreEqual(value1.FogMax, value2.FogMax))
                return describe ? Describe(nameof(value1.FogMax), value1.FogMax, value2.FogMax) : nameof(value1.FogMax);
            if (!FloatComparison.AreEqual(value1.LightFadeBegin, value2.LightFadeBegin))
                return describe ? Describe(nameof(value1.LightFadeBegin), value1.LightFadeBegin, value2.LightFadeBegin) : nameof(value1.LightFadeBegin);
            if (!FloatComparison.AreEqual(value1.LightFadeEnd, value2.LightFadeEnd))
                return describe ? Describe(nameof(value1.LightFadeEnd), value1.LightFadeEnd, value2.LightFadeEnd) : nameof(value1.LightFadeEnd);
            if (value1.Inherits != value2.Inherits) return nameof(value1.Inherits);
            return null;
        }

        private static string Describe(string field, float left, float right) =>
            $"Lighting.{field} (XCLL, wbFloat 6): {FloatComparison.DescribeOrdinary(left)} -> {FloatComparison.DescribeOrdinary(right)}";

        public override string FormatValue(object? value)
        {
            if (value is ICellLightingGetter l)
            {
                return $"Amb:{l.AmbientColor} Dir:{l.DirectionalColor} FogN:{l.FogNear:R} FogF:{l.FogFar:R} Fade:{l.LightFadeBegin:R}..{l.LightFadeEnd:R}";
            }
            return base.FormatValue(value);
        }
    }
}
