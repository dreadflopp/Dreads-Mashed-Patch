using DreadsMashedPatch.Comparisons;
using DreadsMashedPatch.Diagnostics;
using DreadsMashedPatch.PropertyHandlers.Collections;
using DreadsMashedPatch.PropertyHandlers.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Abstracts;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace DreadsMashedPatch.PropertyHandlers.ByRecord.Perk;

public sealed class EffectsHandler : AbstractListPropertyHandler<IAPerkEffectGetter>
{
    public override string PropertyName => "Effects";

    public override ListSemantics Semantics => ListSemantics.SortedKeyed;

    public override List<IAPerkEffectGetter>? GetValue(IMajorRecordGetter record)
    {
        return record is IPerkGetter perk
            ? perk.Effects.Cast<IAPerkEffectGetter>().ToList()
            : null;
    }

    public override void SetValue(IMajorRecord record, List<IAPerkEffectGetter>? value)
    {
        if (record is not IPerk perk)
        {
            LogCollector.AddError(PropertyName, $"Error: Record does not implement IPerk for {PropertyName}");
            return;
        }

        perk.Effects.Clear();
        if (value == null)
        {
            return;
        }

        foreach (var effect in value)
        {
            perk.Effects.Add(effect.DeepCopy());
        }
    }

    // Use concrete masks so each subtype keeps its own nonnumeric fields.
    private static readonly PerkQuestEffect.TranslationMask PerkQuestEffectMask = new(true)
        { Conditions = false };
    private static readonly PerkAbilityEffect.TranslationMask PerkAbilityEffectMask = new(true)
        { Conditions = false };
    private static readonly PerkEntryPointAbsoluteValue.TranslationMask AbsoluteValueMask = new(true)
        { Conditions = false };
    private static readonly PerkEntryPointModifyValue.TranslationMask ModifyValueMask = new(true)
        { Conditions = false, Value = false };
    private static readonly PerkEntryPointModifyValues.TranslationMask ModifyValuesMask = new(true)
        { Conditions = false, Value = false, Value2 = false };
    private static readonly PerkEntryPointAddRangeToValue.TranslationMask AddRangeToValueMask = new(true)
        { Conditions = false, From = false, To = false };
    private static readonly PerkEntryPointModifyActorValue.TranslationMask ModifyActorValueMask = new(true)
        { Conditions = false, Value = false };
    private static readonly PerkEntryPointAddLeveledItem.TranslationMask AddLeveledItemMask = new(true)
        { Conditions = false };
    private static readonly PerkEntryPointAddActivateChoice.TranslationMask AddActivateChoiceMask = new(true)
        { Conditions = false };
    private static readonly PerkEntryPointSelectSpell.TranslationMask SelectSpellMask = new(true)
        { Conditions = false };
    private static readonly PerkEntryPointSelectText.TranslationMask SelectTextMask = new(true)
        { Conditions = false };
    private static readonly PerkEntryPointSetText.TranslationMask SetTextMask = new(true)
        { Conditions = false };

    protected override bool IsItemEqual(IAPerkEffectGetter? item1, IAPerkEffectGetter? item2)
    {
        if (ReferenceEquals(item1, item2)) return true;
        if (item1 == null || item2 == null) return false;

        if (!CollectionComparisonHelper.SequenceEqual(item1.Conditions, item2.Conditions, (a, b) =>
            a.RunOnTabIndex == b.RunOnTabIndex && ConditionComparison.AreSequencesEqual(a.Conditions, b.Conditions)))
            return false;

        return (item1, item2) switch
        {
            (IPerkQuestEffectGetter a, IPerkQuestEffectGetter b) =>
                PerkQuestEffectMixIn.Equals(a, b, PerkQuestEffectMask),
            (IPerkAbilityEffectGetter a, IPerkAbilityEffectGetter b) =>
                PerkAbilityEffectMixIn.Equals(a, b, PerkAbilityEffectMask),
            (IPerkEntryPointAbsoluteValueGetter a, IPerkEntryPointAbsoluteValueGetter b) =>
                PerkEntryPointAbsoluteValueMixIn.Equals(a, b, AbsoluteValueMask),
            (IPerkEntryPointModifyValueGetter a, IPerkEntryPointModifyValueGetter b) =>
                FloatComparison.AreEqual(a.Value, b.Value)
                && PerkEntryPointModifyValueMixIn.Equals(a, b, ModifyValueMask),
            (IPerkEntryPointModifyValuesGetter a, IPerkEntryPointModifyValuesGetter b) =>
                FloatComparison.AreEqual(a.Value, b.Value)
                && FloatComparison.AreEqual(a.Value2, b.Value2)
                && PerkEntryPointModifyValuesMixIn.Equals(a, b, ModifyValuesMask),
            (IPerkEntryPointAddRangeToValueGetter a, IPerkEntryPointAddRangeToValueGetter b) =>
                FloatComparison.AreEqual(a.From, b.From)
                && FloatComparison.AreEqual(a.To, b.To)
                && PerkEntryPointAddRangeToValueMixIn.Equals(a, b, AddRangeToValueMask),
            (IPerkEntryPointModifyActorValueGetter a, IPerkEntryPointModifyActorValueGetter b) =>
                FloatComparison.AreEqual(a.Value, b.Value)
                && PerkEntryPointModifyActorValueMixIn.Equals(a, b, ModifyActorValueMask),
            (IPerkEntryPointAddLeveledItemGetter a, IPerkEntryPointAddLeveledItemGetter b) =>
                PerkEntryPointAddLeveledItemMixIn.Equals(a, b, AddLeveledItemMask),
            (IPerkEntryPointAddActivateChoiceGetter a, IPerkEntryPointAddActivateChoiceGetter b) =>
                PerkEntryPointAddActivateChoiceMixIn.Equals(a, b, AddActivateChoiceMask),
            (IPerkEntryPointSelectSpellGetter a, IPerkEntryPointSelectSpellGetter b) =>
                PerkEntryPointSelectSpellMixIn.Equals(a, b, SelectSpellMask),
            (IPerkEntryPointSelectTextGetter a, IPerkEntryPointSelectTextGetter b) =>
                PerkEntryPointSelectTextMixIn.Equals(a, b, SelectTextMask),
            (IPerkEntryPointSetTextGetter a, IPerkEntryPointSetTextGetter b) =>
                PerkEntryPointSetTextMixIn.Equals(a, b, SetTextMask),
            _ => false
        };
    }

    protected override bool IsItemIdentityEqual(IAPerkEffectGetter? left, IAPerkEffectGetter? right)
    {
        if (left == null || right == null) return left == null && right == null;
        return GetSortKey(left).SequenceEqual(GetSortKey(right));
    }

    protected override IReadOnlyList<object?> GetSortKey(IAPerkEffectGetter item)
    {
        (int Type, object? Data1, object? Data2) key = item switch
        {
            IPerkQuestEffectGetter quest => (0, quest.Quest.FormKey, quest.Stage),
            IPerkAbilityEffectGetter ability => (1, (object?)ability.Ability.FormKey, null),
            IAPerkEntryPointEffectGetter entry => (2, (object?)entry.EntryPoint, null),
            _ => (int.MaxValue, (object?)item.GetType().Name, null)
        };

        if (item is not IAPerkEntryPointEffectGetter entryPoint)
        {
            return [item.Rank, item.Priority, key.Type, key.Data1, key.Data2];
        }

        return
        [
            item.Rank,
            item.Priority,
            key.Type,
            key.Data1,
            GetFunctionParameterType(entryPoint),
            item.Flags.FragmentIndex
        ];
    }

    private static int GetFunctionParameterType(IAPerkEntryPointEffectGetter effect) => effect switch
    {
        IPerkEntryPointAbsoluteValueGetter => 0,
        IPerkEntryPointModifyValueGetter => 1,
        IPerkEntryPointModifyValuesGetter => 2,
        IPerkEntryPointAddRangeToValueGetter => 2,
        IPerkEntryPointModifyActorValueGetter => 2,
        IPerkEntryPointAddLeveledItemGetter => 3,
        IPerkEntryPointAddActivateChoiceGetter => 4,
        IPerkEntryPointSelectSpellGetter => 5,
        IPerkEntryPointSelectTextGetter => 6,
        IPerkEntryPointSetTextGetter => 7,
        _ => throw new InvalidOperationException($"Unsupported perk entry-point effect type {effect.GetType().Name}.")
    };
}
