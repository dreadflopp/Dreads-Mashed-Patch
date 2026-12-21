using DreadsMashedPatch.PropertyHandlers.Collections;
using DreadsMashedPatch.Contexts;
using DreadsMashedPatch.PropertyHandlers.Abstracts;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Xunit;
using ObjectEffectEffectsHandler = DreadsMashedPatch.PropertyHandlers.ByRecord.ObjectEffect.EffectsHandler;

namespace DreadsMashedPatch.Tests;

public sealed class ExactOrderedEffectsTests
{
    [Fact]
    public void IndependentColumnReplacesAtomicValuesAtTheSamePositions()
    {
        var context = Context("A", "B");

        Handler.ProcessColumn(UssepModKey, ["A", "B+condition"], context);
        Handler.ProcessColumn(
            MysticismModKey,
            ["X", "A+condition", "Y", "Z", "W"],
            context);

        Assert.Equal(
            ["X", "A+condition", "Y", "Z", "W"],
            ActiveValues(context));
        Assert.DoesNotContain("B+condition", ActiveValues(context));
        Assert.All(
            context.ForwardValueContexts!.Where(item => !item.IsRemoved),
            item => Assert.Equal(MysticismModKey.ToString(), item.OwnerMod));
    }

    [Fact]
    public void ReversionOfAtomicPositionStillRequiresOwnerPermission()
    {
        var context = Context("A");

        Handler.ProcessColumn(UssepModKey, ["B"], context);
        Handler.ProcessColumn(MysticismModKey, ["A"], context);

        Assert.Equal(["B"], ActiveValues(context));
        Assert.Equal(
            UssepModKey.ToString(),
            Assert.Single(context.ForwardValueContexts!, item => !item.IsRemoved).OwnerMod);
    }

    [Fact]
    public void ProtectedPayloadAtAnExactPositionKeepsItsOwner()
    {
        var context = Context("A", "A");
        Handler.ProcessColumn(UssepModKey, ["B", "A"], context);
        Handler.ProcessColumn(MysticismModKey, ["C", "C"], context);
        Handler.ProcessColumn(ModKey.FromNameAndExtension("Reset.esp"), ["A", "A"], context, MysticismModKey);

        Assert.Equal(["B", "A"], ActiveValues(context));
        Assert.Equal(UssepModKey.ToString(), context.ForwardValueContexts![0].OwnerMod);
    }

    [Fact]
    public void RemovedPositionStartsFreshAfterRestoration()
    {
        var context = Context("A");
        Handler.ProcessColumn(UssepModKey, ["B"], context);
        Handler.ProcessColumn(MysticismModKey, ["C"], context);
        Handler.ProcessColumn(MysticismModKey, [], context);
        Handler.ProcessColumn(MysticismModKey, ["D"], context);
        Handler.ProcessColumn(ModKey.FromNameAndExtension("Reset.esp"), ["A"], context, MysticismModKey);

        Assert.Equal(["A"], ActiveValues(context));
    }

    [Fact]
    public void OwnerCanRemoveItsTrailingPositionalItem()
    {
        var context = Context("A", "B");

        Handler.ProcessColumn(UssepModKey, ["A", "B+condition"], context);
        Handler.ProcessColumn(UssepModKey, ["A"], context);

        Assert.Equal(["A"], ActiveValues(context));
        Assert.Contains(
            context.ForwardValueContexts!,
            item => item.IsRemoved
                && item.AlignmentRowId == 1
                && item.OwnerMod == UssepModKey.ToString());
    }

    [Fact]
    public void AtomicEffectComparisonIncludesEveryGeneratedEffectField()
    {
        var handler = new ObjectEffectEffectsHandler();
        var baseEffect = new FormKey(SkyrimModKey, 0x1234);
        var first = Effect(baseEffect, magnitude: 10, area: 20, duration: 30);
        var same = first.DeepCopy();
        var changed = first.DeepCopy();
        changed.Data!.Duration = 31;
        var changedCondition = first.DeepCopy();
        changedCondition.Conditions.Add(new ConditionFloat { ComparisonValue = 1 });

        Assert.True(handler.AreValuesEqual([first], [same]));
        Assert.False(handler.AreValuesEqual([first], [changed]));
        Assert.False(handler.AreValuesEqual([first], [changedCondition]));
    }

    private static readonly ModKey SkyrimModKey = new("Skyrim.esm", ModType.Master);
    private static readonly ModKey UssepModKey = new("Unofficial Patch.esp", ModType.Plugin);
    private static readonly ModKey MysticismModKey = new("MysticismMagic.esp", ModType.Plugin);
    private static readonly TestExactOrderedHandler Handler = new();

    private static ListPropertyContext<TestValue> Context(params string[] values)
    {
        var originals = values
            .Select((value, position) => Item(value, position, SkyrimModKey))
            .ToList();
        return new ListPropertyContext<TestValue>
        {
            OriginalValueContexts = originals,
            ForwardValueContexts = originals
                .Select(item => Item(item.Value.Value, item.AlignmentRowId!.Value, SkyrimModKey))
                .ToList()
        };
    }

    private static ListPropertyValueContext<TestValue> Item(
        string value,
        int position,
        ModKey owner)
        => new(new TestValue(value), owner.ToString())
        {
            AlignmentRowId = position,
            AlignmentOwnerMod = owner.ToString()
        };

    private static string[] ActiveValues(ListPropertyContext<TestValue> context)
        => context.ForwardValueContexts!
            .Where(item => !item.IsRemoved)
            .Select(item => item.Value.Value)
            .ToArray();

    private static Effect Effect(FormKey baseEffect, float magnitude, int area, int duration)
        => new()
        {
            BaseEffect = new FormLinkNullable<IMagicEffectGetter>(baseEffect),
            Data = new EffectData
            {
                Magnitude = magnitude,
                Area = area,
                Duration = duration
            }
        };

    private sealed record TestValue(string Value);

    private sealed class TestExactOrderedHandler : AbstractListPropertyHandler<TestValue>
    {
        public override string PropertyName => "Effects";
        public override ListSemantics Semantics => ListSemantics.ExactOrdered;

        public void ProcessColumn(
            ModKey modKey,
            IReadOnlyList<string> declaredItems,
            ListPropertyContext<TestValue> context,
            params ModKey[] masters)
        {
            var mod = new SkyrimMod(modKey, SkyrimRelease.SkyrimSE);
            foreach (var master in masters) mod.ModHeader.MasterReferences.Add(new MasterReference { Master = master });
            ProcessExactOrderedItems(
                modKey.ToString(),
                mod,
                declaredItems.Select(value => new TestValue(value)).ToList(),
                context,
                context.ForwardValueContexts!);
        }

        public override void SetValue(IMajorRecord record, List<TestValue>? value)
            => throw new NotSupportedException();

        public override List<TestValue>? GetValue(IMajorRecordGetter record)
            => throw new NotSupportedException();

        protected override bool IsItemEqual(TestValue? item1, TestValue? item2)
            => item1 == item2;
    }
}
