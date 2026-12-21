using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using DreadsMashedPatch.PropertyHandlers.Abstracts;

namespace DreadsMashedPatch.PropertyHandlers.ByRecord.ObjectEffect
{
    public class ChargeTimeHandler : AbstractPropertyHandler<float?>
    {
        public override string PropertyName => "ChargeTime";

        public override void SetValue(IMajorRecord record, float? value)
        {
            var objectEffectRecord = TryCastRecord<IObjectEffect>(record, PropertyName);
            if (objectEffectRecord != null)
            {
                objectEffectRecord.ChargeTime = value ?? 0f;
            }
        }

        public override float? GetValue(IMajorRecordGetter record)
        {
            var objectEffectRecord = TryCastRecord<IObjectEffectGetter>(record, PropertyName);
            if (objectEffectRecord != null)
            {
                return objectEffectRecord.ChargeTime;
            }
            return null;
        }
    }
}
