using DreadsMashedPatch.Diagnostics;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using DreadsMashedPatch.PropertyHandlers.Abstracts;

namespace DreadsMashedPatch.PropertyHandlers.ByRecord.Npc
{
    public class PlayerSkillsFarAwayModelDistanceHandler : AbstractPropertyHandler<float>
    {
        public override string PropertyName => "PlayerSkills.FarAwayModelDistance";

        public override float GetValue(IMajorRecordGetter record)
        {
            if (record is INpcGetter npcRecord)
            {
                return npcRecord.PlayerSkills?.FarAwayModelDistance ?? 0f;
            }
            else
            {
                LogCollector.AddError(PropertyName, $"Error: Record does not implement INpcGetter for {PropertyName}");
            }
            return 0f;
        }

        public override void SetValue(IMajorRecord record, float value)
        {
            if (record is INpc npcRecord)
            {
                if (npcRecord.PlayerSkills == null)
                {
                    npcRecord.PlayerSkills = new PlayerSkills();
                }
                npcRecord.PlayerSkills.FarAwayModelDistance = value;
            }
            else
            {
                LogCollector.AddError(PropertyName, $"Error: Record does not implement INpc for {PropertyName}");
            }
        }
    }
}
