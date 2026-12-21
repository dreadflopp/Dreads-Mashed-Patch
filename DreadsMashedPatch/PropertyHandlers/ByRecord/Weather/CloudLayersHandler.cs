using DreadsMashedPatch.Comparisons;
using DreadsMashedPatch.Diagnostics;
using System;
using System.Collections.Generic;
using System.Linq;
using DreadsMashedPatch.PropertyHandlers.Abstracts;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace DreadsMashedPatch.PropertyHandlers.ByRecord.Weather
{
    public class CloudLayersHandler : AbstractPropertyHandler<IReadOnlyList<ICloudLayerGetter>>
    {
        private static readonly CloudLayer.TranslationMask NonFloatFields = new(true)
            { XSpeed = false, YSpeed = false, Alphas = false };

        // WeatherBinaryWriteTranslation.ConvertFromSpeed uses single arithmetic before rounding.
        private static double? SpeedCode(float? speed) =>
            speed.HasValue ? Math.Round(speed.Value * 10f * 127f + 127f) : null;

        private static bool AlphasEqual(IWeatherAlphaGetter? a, IWeatherAlphaGetter? b) =>
            a is null || b is null ? a is null && b is null
                : FloatComparison.AreEqual(a.Sunrise, b.Sunrise)
                    && FloatComparison.AreEqual(a.Day, b.Day)
                    && FloatComparison.AreEqual(a.Sunset, b.Sunset)
                    && FloatComparison.AreEqual(a.Night, b.Night);

        public override string PropertyName => "Clouds";

        public override IReadOnlyList<ICloudLayerGetter>? GetValue(IMajorRecordGetter record)
        {
            if (record is IWeatherGetter weatherRecord)
            {
                return weatherRecord.Clouds;
            }

            LogCollector.AddError(PropertyName, $"Error: Record does not implement IWeatherGetter for {PropertyName}");
            return null;
        }

        public override void SetValue(IMajorRecord record, IReadOnlyList<ICloudLayerGetter>? value)
        {
            if (record is not IWeather weatherRecord)
            {
                LogCollector.AddError(PropertyName, $"Error: Record does not implement IWeather for {PropertyName}");
                return;
            }

            var target = weatherRecord.Clouds;
            for (var i = 0; i < target.Length; i++)
            {
                if (value != null && i < value.Count && value[i] != null)
                {
                    target[i] = value[i].DeepCopy();
                }
                else
                {
                    target[i] = new CloudLayer();
                }
            }
        }

        public override bool AreValuesEqual(IReadOnlyList<ICloudLayerGetter>? value1, IReadOnlyList<ICloudLayerGetter>? value2)
        {
            if (value1 == null && value2 == null) return true;
            if (value1 == null || value2 == null) return false;
            if (value1.Count != value2.Count) return false;

            for (var i = 0; i < value1.Count; i++)
            {
                var v1 = value1[i];
                var v2 = value2[i];

                if (v1 == null && v2 == null)
                {
                    continue;
                }

                if (v1 == null || v2 == null)
                {
                    return false;
                }

                if (!CloudLayerMixIn.Equals(v1, v2, NonFloatFields)
                    || !Nullable.Equals(SpeedCode(v1.XSpeed), SpeedCode(v2.XSpeed))
                    || !Nullable.Equals(SpeedCode(v1.YSpeed), SpeedCode(v2.YSpeed))
                    || !AlphasEqual(v1.Alphas, v2.Alphas))
                {
                    return false;
                }
            }

            return true;
        }

        public override string FormatValue(object? value)
        {
            if (value is IReadOnlyList<ICloudLayerGetter> list)
            {
                return $"Count={list.Count}";
            }

            return value?.ToString() ?? "null";
        }
    }
}
