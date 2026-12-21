using DreadsMashedPatch.Comparisons;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using Noggog;
using DreadsMashedPatch.PropertyHandlers.Abstracts;

namespace DreadsMashedPatch.PropertyHandlers.ByRecord.Cell
{
    public class WaterVelocityHandler : AbstractPropertyHandler<ICellWaterVelocityGetter?>
    {
        public override string PropertyName => "WaterVelocity";

        public override void SetValue(IMajorRecord record, ICellWaterVelocityGetter? value)
        {
            var cellRecord = TryCastRecord<ICell>(record, PropertyName);
            if (cellRecord != null)
            {
                if (value != null)
                {
                    cellRecord.WaterVelocity = value.DeepCopy();
                }
                else
                {
                    cellRecord.WaterVelocity = null;
                }
            }
        }

        public override ICellWaterVelocityGetter? GetValue(IMajorRecordGetter record)
        {
            var cellRecord = TryCastRecord<ICellGetter>(record, PropertyName);
            return cellRecord?.WaterVelocity;
        }

        public override bool AreValuesEqual(ICellWaterVelocityGetter? value1, ICellWaterVelocityGetter? value2)
        {
            if (value1 == null && value2 == null) return true;
            if (value1 == null || value2 == null) return false;

            return P3FloatComparison.AreEqual(value1.Offset, value2.Offset) &&
                   value1.Unknown == value2.Unknown &&
                   P3FloatComparison.AreEqual(value1.Angle, value2.Angle) &&
                   AreByteArraysEqual(value1.Unknown2, value2.Unknown2);
        }

        private static bool AreByteArraysEqual(ReadOnlyMemorySlice<byte> bytes1, ReadOnlyMemorySlice<byte> bytes2)
        {
            return bytes1.Span.SequenceEqual(bytes2.Span);
        }

        public override string FormatValue(object? value)
        {
            if (value is ICellWaterVelocityGetter waterVelocity)
            {
                return $"WaterVelocity(Offset:{waterVelocity.Offset}, Unknown:{waterVelocity.Unknown}, Angle:{waterVelocity.Angle}, Unknown2:{waterVelocity.Unknown2.Length} bytes)";
            }
            return value?.ToString() ?? "null";
        }
    }
}
