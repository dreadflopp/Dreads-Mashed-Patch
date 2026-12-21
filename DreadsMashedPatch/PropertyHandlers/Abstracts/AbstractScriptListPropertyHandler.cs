using DreadsMashedPatch.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Collections;
using DreadsMashedPatch.PropertyHandlers.Policies;
using Mutagen.Bethesda.Skyrim;

namespace DreadsMashedPatch.PropertyHandlers.Abstracts;

/// <summary>
/// Shared atomic forwarding behavior for Papyrus script entries.
/// Script name is identity. Flags and the complete property collection are the
/// script value and are replaced together when a new change is accepted.
/// Record-specific adapters supply VMAD access/construction; script ownership
/// and comparison follow this shared policy.
/// </summary>
public abstract class AbstractScriptListPropertyHandler : AbstractListPropertyHandler<IScriptEntryGetter>
{
    public override ListSemantics Semantics => ListSemantics.SortedKeyed;

    protected override IReadOnlyList<object?> GetSortKey(IScriptEntryGetter item) => [item.Name];

    protected internal static bool AreScriptCollectionsEqual(
        IReadOnlyList<IScriptEntryGetter> value1,
        IReadOnlyList<IScriptEntryGetter> value2) =>
        CollectionComparisonHelper.UnorderedEquals(value1, value2, AreScriptsEqual);

    protected override bool IsItemEqual(IScriptEntryGetter? item1, IScriptEntryGetter? item2)
    {
        if (item1 == null && item2 == null) return true;
        if (item1 == null || item2 == null) return false;

        // Script content must never be part of list identity: doing so turns a
        // modification into a removal plus an addition and can create duplicates.
        return string.Equals(item1.Name, item2.Name, StringComparison.Ordinal);
    }

    // A missing VMAD is valid. Null entries inside a script list are malformed
    // and must still fail record processing through the script comparer.
    protected override bool IsItemContentEqual(IScriptEntryGetter? left, IScriptEntryGetter? right) =>
        AreScriptsEqual(left!, right!);

    protected override IScriptEntryGetter CopyReplacement(IScriptEntryGetter incoming, IScriptEntryGetter previous) =>
        PapyrusUnusedDataPolicy.CopyScript(incoming, previous);

    protected internal static bool AreScriptsEqual(IScriptEntryGetter script1, IScriptEntryGetter script2)
    {
        if (!string.Equals(script1.Name, script2.Name, StringComparison.Ordinal) ||
            script1.Flags != script2.Flags ||
            script1.Properties.Count != script2.Properties.Count)
        {
            return false;
        }

        var unmatched = script2.Properties.ToList();
        foreach (var property in script1.Properties)
        {
            var matchIndex = unmatched.FindIndex(candidate => AreScriptPropertiesEqual(property, candidate));
            if (matchIndex < 0) return false;
            unmatched.RemoveAt(matchIndex);
        }

        return unmatched.Count == 0;
    }

    protected internal static bool AreScriptPropertiesEqual(
        IScriptPropertyGetter property1,
        IScriptPropertyGetter property2)
    {
        if (!string.Equals(property1.Name, property2.Name, StringComparison.Ordinal) ||
            property1.Flags != property2.Flags)
        {
            return false;
        }

        return property1 switch
        {
            IScriptBoolPropertyGetter value1 when property2 is IScriptBoolPropertyGetter value2 =>
                value1.Data == value2.Data,
            IScriptIntPropertyGetter value1 when property2 is IScriptIntPropertyGetter value2 =>
                value1.Data == value2.Data,
            IScriptFloatPropertyGetter value1 when property2 is IScriptFloatPropertyGetter value2 =>
                FloatComparison.AreEqual(value1.Data, value2.Data),
            IScriptStringPropertyGetter value1 when property2 is IScriptStringPropertyGetter value2 =>
                string.Equals(value1.Data, value2.Data, StringComparison.Ordinal),
            IScriptObjectPropertyGetter value1 when property2 is IScriptObjectPropertyGetter value2 =>
                AreObjectValuesEqual(value1, value2),
            IScriptBoolListPropertyGetter value1 when property2 is IScriptBoolListPropertyGetter value2 =>
                value1.Data.SequenceEqual(value2.Data),
            IScriptIntListPropertyGetter value1 when property2 is IScriptIntListPropertyGetter value2 =>
                value1.Data.SequenceEqual(value2.Data),
            IScriptFloatListPropertyGetter value1 when property2 is IScriptFloatListPropertyGetter value2 =>
                CollectionComparisonHelper.FloatsEqual(value1.Data, value2.Data),
            IScriptStringListPropertyGetter value1 when property2 is IScriptStringListPropertyGetter value2 =>
                value1.Data.SequenceEqual(value2.Data, StringComparer.Ordinal),
            IScriptObjectListPropertyGetter value1 when property2 is IScriptObjectListPropertyGetter value2 =>
                AreObjectListsEqual(value1.Objects, value2.Objects),
            _ => false
        };
    }

    protected override string FormatItem(IScriptEntryGetter? item)
    {
        return item == null
            ? "null"
            : $"Script({item.Name}, Flags: {item.Flags}, Properties: {item.Properties.Count})";
    }

    private static bool AreObjectValuesEqual(
        IScriptObjectPropertyGetter value1,
        IScriptObjectPropertyGetter value2)
    {
        return string.Equals(value1.Name, value2.Name, StringComparison.Ordinal) &&
               value1.Flags == value2.Flags &&
               value1.Object.FormKey == value2.Object.FormKey &&
               value1.Alias == value2.Alias;
    }

    private static bool AreObjectListsEqual(
        IReadOnlyList<IScriptObjectPropertyGetter> list1,
        IReadOnlyList<IScriptObjectPropertyGetter> list2)
    {
        return list1.Count == list2.Count &&
               list1.Zip(list2).All(pair => AreObjectValuesEqual(pair.First, pair.Second));
    }

}
