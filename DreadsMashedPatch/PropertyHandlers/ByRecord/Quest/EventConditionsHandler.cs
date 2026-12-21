using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using DreadsMashedPatch.PropertyHandlers.Abstracts;

namespace DreadsMashedPatch.PropertyHandlers.ByRecord.Quest
{
    public class EventConditionsHandler : AbstractConditionsHandler<IQuestGetter, IQuest>
    {
        protected override IEnumerable<IConditionGetter>? GetConditions(IQuestGetter record)
        {
            return record.EventConditions;
        }

        protected override IEnumerable<IConditionGetter>? GetConditions(IQuest record)
        {
            return record.EventConditions;
        }

        protected override void UpdateConditionsCollection(IQuest record, List<IConditionGetter> conditions)
        {
            if (record.EventConditions != null)
            {
                record.EventConditions.Clear();
                foreach (var condition in conditions)
                {
                    if (condition == null) continue;

                    if (condition is Condition concreteCondition)
                    {
                        record.EventConditions.Add(concreteCondition);
                    }
                    else
                    {
                        var newCondition = condition.DeepCopy();
                        record.EventConditions.Add(newCondition);
                    }
                }
            }
        }
    }
}
