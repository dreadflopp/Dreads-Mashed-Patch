using DreadsMashedPatch.PropertyHandlers.Collections;
using DreadsMashedPatch.PropertyHandlers.Policies;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Plugins;
using DreadsMashedPatch.PropertyHandlers.Abstracts;

namespace DreadsMashedPatch.PropertyHandlers.ByRecord.Quest
{
    public class QuestFragmentAliasHandler : AbstractListPropertyHandler<IQuestFragmentAliasGetter>
    {
        public override string PropertyName => "VirtualMachineAdapter.Aliases";
        public override ListSemantics Semantics => ListSemantics.SortedKeyed;

        protected override bool IsItemIdentityEqual(IQuestFragmentAliasGetter? left, IQuestFragmentAliasGetter? right) =>
            left?.Property.Alias == right?.Property.Alias;

        protected override IReadOnlyList<object?> GetSortKey(IQuestFragmentAliasGetter item) => [item.Property.Alias];

        public override List<IQuestFragmentAliasGetter>? GetValue(IMajorRecordGetter record)
        {
            if (record is IQuestGetter questRecord && questRecord.VirtualMachineAdapter != null)
            {
                return questRecord.VirtualMachineAdapter.Aliases?.ToList();
            }
            return null;
        }

        public override void SetValue(IMajorRecord record, List<IQuestFragmentAliasGetter>? value)
        {
            if (record is IQuest questRecord && value != null)
            {
                questRecord.VirtualMachineAdapter ??= new QuestAdapter();
                if (questRecord.VirtualMachineAdapter.Aliases != null)
                {
                    var destinationAliases = questRecord.VirtualMachineAdapter.Aliases.ToList();
                    questRecord.VirtualMachineAdapter.Aliases.Clear();
                    foreach (var alias in value)
                    {
                        if (alias != null)
                        {
                            var newAlias = alias.DeepCopy();
                            var destinationAlias = destinationAliases.FirstOrDefault(candidate =>
                                candidate.Property.Alias == alias.Property.Alias);
                            PapyrusUnusedDataPolicy.PreserveObjectUnusedValue(
                                newAlias.Property,
                                destinationAlias?.Property);

                            foreach (var script in newAlias.Scripts)
                            {
                                var destinationScript = destinationAlias?.Scripts.FirstOrDefault(candidate =>
                                    string.Equals(candidate.Name, script.Name, StringComparison.Ordinal));
                                PapyrusUnusedDataPolicy.PreserveScriptUnusedValues(script, destinationScript);
                            }
                            questRecord.VirtualMachineAdapter.Aliases.Add(newAlias);
                        }
                    }
                }
            }
        }

        protected override bool IsItemEqual(IQuestFragmentAliasGetter? item1, IQuestFragmentAliasGetter? item2)
        {
            if (item1 == null && item2 == null) return true;
            if (item1 == null || item2 == null) return false;

            if (item1.Version != item2.Version) return false;
            if (item1.ObjectFormat != item2.ObjectFormat) return false;
            if (item1.Scripts.Count != item2.Scripts.Count) return false;

            var scripts1 = item1.Scripts.OrderBy(s => s.Name).ToList();
            var scripts2 = item2.Scripts.OrderBy(s => s.Name).ToList();

            for (int i = 0; i < scripts1.Count; i++)
            {
                if (!AreScriptEntriesEqual(scripts1[i], scripts2[i])) return false;
            }

            if (!ArePropertiesEqual(item1.Property, item2.Property)) return false;

            return true;
        }

        protected override string FormatItem(IQuestFragmentAliasGetter? item)
        {
            if (item == null) return "null";
            return $"FragmentAlias(Version={item.Version}, ObjectFormat={item.ObjectFormat}, Scripts={item.Scripts.Count})";
        }

        private bool AreScriptEntriesEqual(IScriptEntryGetter script1, IScriptEntryGetter script2)
        {
            if (script1.Name != script2.Name) return false;
            if (script1.Flags != script2.Flags) return false;
            if (script1.Properties.Count != script2.Properties.Count) return false;

            var props1 = script1.Properties.OrderBy(p => p.Name).ToList();
            var props2 = script2.Properties.OrderBy(p => p.Name).ToList();

            for (int i = 0; i < props1.Count; i++)
            {
                if (!AreScriptPropertiesEqual(props1[i], props2[i])) return false;
            }

            return true;
        }

        private static bool AreScriptPropertiesEqual(IScriptPropertyGetter prop1, IScriptPropertyGetter prop2)
        {
            // Alias object arrays compare their targets and alias IDs without element metadata.
            if (prop1 is IScriptObjectListPropertyGetter a && prop2 is IScriptObjectListPropertyGetter b)
                return a.Name == b.Name && a.Flags == b.Flags && AreObjectListsEqual(a.Objects, b.Objects);

            return AbstractScriptListPropertyHandler.AreScriptPropertiesEqual(prop1, prop2);
        }

        private static bool AreObjectListsEqual(IReadOnlyList<IScriptObjectPropertyGetter>? list1, IReadOnlyList<IScriptObjectPropertyGetter>? list2)
        {
            if (list1 == null && list2 == null) return true;
            if (list1 == null || list2 == null) return false;
            if (list1.Count != list2.Count) return false;

            for (int i = 0; i < list1.Count; i++)
            {
                var obj1 = list1[i];
                var obj2 = list2[i];
                if (obj1?.Object.FormKey != obj2?.Object.FormKey ||
                    obj1?.Alias != obj2?.Alias)
                    return false;
            }
            return true;
        }

        private bool ArePropertiesEqual(object prop1, object prop2)
        {
            if (prop1 == null && prop2 == null) return true;
            if (prop1 == null || prop2 == null) return false;
            if (prop1.GetType() != prop2.GetType()) return false;

            if (prop1 is IScriptObjectPropertyGetter scriptProp1 && prop2 is IScriptObjectPropertyGetter scriptProp2)
            {
                return scriptProp1.Name == scriptProp2.Name &&
                       scriptProp1.Flags == scriptProp2.Flags &&
                       scriptProp1.Object.FormKey == scriptProp2.Object.FormKey &&
                       scriptProp1.Alias == scriptProp2.Alias;
            }

            return prop1.Equals(prop2);
        }

    }
}
