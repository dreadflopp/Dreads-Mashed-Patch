using DreadsMashedPatch.Diagnostics;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Plugins.Aspects;
using DreadsMashedPatch.PropertyHandlers.Abstracts;

namespace DreadsMashedPatch.PropertyHandlers.General
{
    public class WeightHandler : AbstractPropertyHandler<float?>
    {
        public override string PropertyName => "Weight";

        public override void SetValue(IMajorRecord record, float? value)
        {
            if (record is IWeightValue weightValue)
            {
                weightValue.Weight = value ?? 0f;
            }
            else if (record is IWeapon weapon)
            {
                weapon.BasicStats ??= new WeaponBasicStats();
                weapon.BasicStats.Weight = value ?? 0f;
            }
            else
            {
                LogCollector.AddError(PropertyName, $"Error: Record does not implement IWeightValue for {PropertyName}");
            }
        }

        public override float? GetValue(IMajorRecordGetter record)
        {
            if (record is IWeightValueGetter weightValue)
            {
                return weightValue.Weight;
            }
            else if (record is IWeaponGetter weapon)
            {
                return weapon.BasicStats?.Weight;
            }
            else if (record is IContainerGetter container)
            {
                return container.Weight;
            }
            else
            {
                LogCollector.AddError(PropertyName, $"Error: Record does not implement IWeightValueGetter for {PropertyName}");
            }
            return null;
        }
    }
}
