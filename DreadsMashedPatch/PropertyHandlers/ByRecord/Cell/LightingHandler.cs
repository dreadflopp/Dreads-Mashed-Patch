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

            if (value1.Versioning != value2.Versioning)
                return describe ? DescribeValue(nameof(value1.Versioning), value1.Versioning, value2.Versioning) : nameof(value1.Versioning);
            if (value1.AmbientColor != value2.AmbientColor)
                return describe ? DescribeValue(nameof(value1.AmbientColor), value1.AmbientColor, value2.AmbientColor) : nameof(value1.AmbientColor);
            if (value1.DirectionalColor != value2.DirectionalColor)
                return describe ? DescribeValue(nameof(value1.DirectionalColor), value1.DirectionalColor, value2.DirectionalColor) : nameof(value1.DirectionalColor);
            if (value1.FogNearColor != value2.FogNearColor)
                return describe ? DescribeValue(nameof(value1.FogNearColor), value1.FogNearColor, value2.FogNearColor) : nameof(value1.FogNearColor);
            if (!FloatComparison.AreEqual(value1.FogNear, value2.FogNear))
                return describe ? Describe(nameof(value1.FogNear), value1.FogNear, value2.FogNear) : nameof(value1.FogNear);
            if (!FloatComparison.AreEqual(value1.FogFar, value2.FogFar))
                return describe ? Describe(nameof(value1.FogFar), value1.FogFar, value2.FogFar) : nameof(value1.FogFar);
            if (value1.DirectionalRotationXY != value2.DirectionalRotationXY)
                return describe ? DescribeValue(nameof(value1.DirectionalRotationXY), value1.DirectionalRotationXY, value2.DirectionalRotationXY) : nameof(value1.DirectionalRotationXY);
            if (value1.DirectionalRotationZ != value2.DirectionalRotationZ)
                return describe ? DescribeValue(nameof(value1.DirectionalRotationZ), value1.DirectionalRotationZ, value2.DirectionalRotationZ) : nameof(value1.DirectionalRotationZ);
            if (!FloatComparison.AreEqual(value1.DirectionalFade, value2.DirectionalFade))
                return describe ? Describe(nameof(value1.DirectionalFade), value1.DirectionalFade, value2.DirectionalFade) : nameof(value1.DirectionalFade);
            if (!FloatComparison.AreEqual(value1.FogClipDistance, value2.FogClipDistance))
                return describe ? Describe(nameof(value1.FogClipDistance), value1.FogClipDistance, value2.FogClipDistance) : nameof(value1.FogClipDistance);
            if (!FloatComparison.AreEqual(value1.FogPower, value2.FogPower))
                return describe ? Describe(nameof(value1.FogPower), value1.FogPower, value2.FogPower) : nameof(value1.FogPower);
            if (!AmbientColorsComparison.AreEqual(value1.AmbientColors, value2.AmbientColors))
                return describe ? DescribeAmbientDifference(value1.AmbientColors, value2.AmbientColors) : nameof(value1.AmbientColors);
            if (value1.FogFarColor != value2.FogFarColor)
                return describe ? DescribeValue(nameof(value1.FogFarColor), value1.FogFarColor, value2.FogFarColor) : nameof(value1.FogFarColor);
            if (!FloatComparison.AreEqual(value1.FogMax, value2.FogMax))
                return describe ? Describe(nameof(value1.FogMax), value1.FogMax, value2.FogMax) : nameof(value1.FogMax);
            if (!FloatComparison.AreEqual(value1.LightFadeBegin, value2.LightFadeBegin))
                return describe ? Describe(nameof(value1.LightFadeBegin), value1.LightFadeBegin, value2.LightFadeBegin) : nameof(value1.LightFadeBegin);
            if (!FloatComparison.AreEqual(value1.LightFadeEnd, value2.LightFadeEnd))
                return describe ? Describe(nameof(value1.LightFadeEnd), value1.LightFadeEnd, value2.LightFadeEnd) : nameof(value1.LightFadeEnd);
            if (value1.Inherits != value2.Inherits)
                return describe ? DescribeInheritance(nameof(value1.Inherits), value1.Inherits, value2.Inherits) : nameof(value1.Inherits);
            return null;
        }

        private static string DescribeAmbientDifference(IAmbientColorsGetter left, IAmbientColorsGetter right)
        {
            if (!FloatComparison.AreEqual(left.Scale, right.Scale))
                return Describe("AmbientColors.Scale", left.Scale, right.Scale);
            if (left.Versioning != right.Versioning)
                return DescribeValue("AmbientColors.Versioning", left.Versioning, right.Versioning);
            if (left.DirectionalXPlus != right.DirectionalXPlus)
                return DescribeValue("AmbientColors.DirectionalXPlus", left.DirectionalXPlus, right.DirectionalXPlus);
            if (left.DirectionalXMinus != right.DirectionalXMinus)
                return DescribeValue("AmbientColors.DirectionalXMinus", left.DirectionalXMinus, right.DirectionalXMinus);
            if (left.DirectionalYPlus != right.DirectionalYPlus)
                return DescribeValue("AmbientColors.DirectionalYPlus", left.DirectionalYPlus, right.DirectionalYPlus);
            if (left.DirectionalYMinus != right.DirectionalYMinus)
                return DescribeValue("AmbientColors.DirectionalYMinus", left.DirectionalYMinus, right.DirectionalYMinus);
            if (left.DirectionalZPlus != right.DirectionalZPlus)
                return DescribeValue("AmbientColors.DirectionalZPlus", left.DirectionalZPlus, right.DirectionalZPlus);
            if (left.DirectionalZMinus != right.DirectionalZMinus)
                return DescribeValue("AmbientColors.DirectionalZMinus", left.DirectionalZMinus, right.DirectionalZMinus);
            if (left.Specular != right.Specular)
                return DescribeValue("AmbientColors.Specular", left.Specular, right.Specular);
            return nameof(ICellLightingGetter.AmbientColors);
        }

        private static string DescribeValue<T>(string field, T left, T right) =>
            $"Lighting.{field} (XCLL): {left} -> {right}";

        private static string DescribeInheritance(string field, CellLighting.Inherit left, CellLighting.Inherit right) =>
            $"Lighting.{field} (XCLL): 0x{(uint)left:X4} -> 0x{(uint)right:X4} (changed: {left ^ right})";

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
