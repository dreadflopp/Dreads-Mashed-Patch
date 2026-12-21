using DreadsMashedPatch.Contexts;
using DreadsMashedPatch.PropertyHandlers.Comparisons;
using DreadsMashedPatch.RecordHandlers.ByRecord;
using DreadsMashedPatch.PropertyHandlers.ByRecord.ConstructibleObject;
using DreadsMashedPatch.PropertyHandlers.Abstracts;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Xunit;

namespace DreadsMashedPatch.Tests;

public sealed class ConditionHandlerTests
{
    private static readonly ModKey SourceModKey = ModKey.FromNameAndExtension("ConditionSource.esp");

    private static bool NestedEqual(IConditionGetter a, IConditionGetter b) =>
        ConditionComparison.AreSequencesEqual([a], [b]);

    [Theory]
    [InlineData(1, 0, 0, true)]
    [InlineData(0, 9704, 0, true)]
    [InlineData(0, 0, 28795872, true)]
    [InlineData(0, 0, 0, false)]
    public void ParentHandlersDistinguishActiveChangesFromUnusedStorage(
        byte padding, ushort unknown, int unused, bool equal)
    {
        var a = CreateGraphVariableCondition(0);
        var b = CreateGraphVariableCondition(unused, equal ? "IsEquipping" : "IsMoving");
        b.Unknown1 = new byte[] { padding, 0, 0 };
        b.Unknown2 = unknown;
        Assert.Equal(equal, new ConditionsHandler().AreValuesEqual([a], [b]));
        Assert.Equal(equal, NestedEqual(a, b));

        static List<IEffectGetter> Effects(Condition row) =>
            [new Effect { Conditions = { row } }];
        static List<IMessageButtonGetter> Buttons(Condition row) =>
            [new MessageButton { Conditions = { row } }];
        static List<IAPerkEffectGetter> Tabs(Condition row) =>
            [new PerkEntryPointModifyValues { Conditions = { new PerkCondition { Conditions = { row } } } }];
        static List<IQuestAliasGetter> Aliases(Condition row) =>
            [new QuestAlias { Conditions = { row } }];
        static List<IQuestStageGetter> Stages(Condition row) =>
            [new QuestStage { LogEntries = { new QuestLogEntry { Conditions = { row } } } }];
        static List<IQuestObjectiveGetter> Objectives(Condition row) =>
            [new QuestObjective { Targets = { new QuestObjectiveTarget { Conditions = { row } } } }];

        Assert.Equal(equal, new SpellRecordHandler().PropertyHandlers["Effects"].AreValuesEqual(Effects(a), Effects(b)));
        Assert.Equal(equal, new MessageRecordHandler().PropertyHandlers["MenuButtons"].AreValuesEqual(Buttons(a), Buttons(b)));
        Assert.Equal(equal, new PerkRecordHandler().PropertyHandlers["Effects"].AreValuesEqual(Tabs(a), Tabs(b)));
        var quest = new QuestRecordHandler().PropertyHandlers;
        Assert.Equal(equal, quest["Aliases"].AreValuesEqual(Aliases(a), Aliases(b)));
        Assert.Equal(equal, quest["Stages"].AreValuesEqual(Stages(a), Stages(b)));
        Assert.Equal(equal, quest["Objectives"].AreValuesEqual(Objectives(a), Objectives(b)));
    }

    private sealed class EffectProbe : DreadsMashedPatch.PropertyHandlers.ByRecord.Spell.EffectsHandler
    {
        public void Apply(ListPropertyValueContext<IEffectGetter> selected, Effect incoming) =>
            ReplacePayload(selected, incoming, selected.Value, "Later.esp", _ => true);
    }

    [Fact]
    public void PaddingCannotTakeOwnershipOfAnEffect()
    {
        var handler = new EffectProbe();
        var original = new Effect { Conditions = { CreateGraphVariableCondition(0) } };
        var selected = new ListPropertyValueContext<IEffectGetter>(original, "Earlier.esp");
        var edited = CreateGraphVariableCondition(321);
        edited.Unknown2 = 42;
        var incoming = new Effect { Conditions = { edited } };
        handler.Apply(selected, incoming);
        Assert.Equal("Earlier.esp", selected.OwnerMod);
        Assert.Same(original, selected.Value);

        edited.ComparisonValue++;
        handler.Apply(selected, incoming);
        Assert.Equal("Later.esp", selected.OwnerMod);
        Assert.Equal(42, Assert.Single(selected.Value.Conditions).Unknown2);
    }

    [Fact]
    public void NestedConditionsPreserveActiveFieldsAndSpecializedParameters()
    {
        var first = new FormKey(SourceModKey, 0x800);
        var second = new FormKey(SourceModKey, 0x801);
        var global = CreateGlobalCondition(first);
        global.Unknown2 = 9704;
        Assert.True(NestedEqual(global, CreateGlobalCondition(first)));
        Assert.False(NestedEqual(global, CreateGlobalCondition(second)));
        var baseline = CreateGraphVariableCondition(0);
        void Check(Action<ConditionFloat> change)
        {
            var edited = CreateGraphVariableCondition(0);
            change(edited);
            Assert.False(NestedEqual(baseline, edited));
        }
        Check(c => c.CompareOperator = CompareOperator.EqualTo);
        Check(c => c.Flags = Condition.Flag.OR);
        Check(c => c.Data.UseAliases = true);
        Check(c => c.Data.UsePackageData = true);
        Check(c => c.Data.RunOnType = Condition.RunOnType.Target);
        Check(c => c.Data.RunOnTypeIndex = 5);
        Check(c => c.Data.Reference.SetTo(first));
        Check(c => c.Data = new GetGraphVariableFloatConditionData { GraphVariable = "IsEquipping" });
        Assert.False(NestedEqual(CreateGetStageCondition(first), CreateGetStageCondition(second)));
        Assert.False(NestedEqual(
            CreateEventDataCondition(GetEventDataConditionData.EventMember.CreatedObject, first),
            CreateEventDataCondition(GetEventDataConditionData.EventMember.NewLocation, first)));
        Assert.False(NestedEqual(
            CreateEventDataCondition(GetEventDataConditionData.EventMember.CreatedObject, first),
            CreateEventDataCondition(GetEventDataConditionData.EventMember.CreatedObject, second)));
    }

    [Fact]
    public void NestedConditionsRetainValuesOutsideTheGenericParameterGetters()
    {
        static ConditionFloat Row(ConditionData data) => new() { Data = data };
        Assert.False(NestedEqual(Row(new GetVMQuestVariableConditionData { VariableName = "A" }),
            Row(new GetVMQuestVariableConditionData { VariableName = "a" })));
        Assert.False(NestedEqual(Row(new UnknownConditionData { ParameterOne = 1 }),
            Row(new UnknownConditionData { ParameterOne = 2 })));
        var vats = new GetVATSValueTargetConditionData();
        vats.Value.SetTo(new FormKey(SourceModKey, 0x800));
        Assert.False(NestedEqual(Row(vats), Row(new GetVATSValueTargetConditionData())));
    }

    [Fact]
    public void GetStageReferencesIgnorePluginNameCasing()
    {
        var upperCaseReference = new FormKey(
            new ModKey("ccASVSSE001-ALMSIVI", ModType.Master),
            0x000CC3);
        var lowerCaseReference = new FormKey(
            new ModKey("ccasvsse001-almsivi", ModType.Master),
            0x000CC3);
        var handler = new ConditionsHandler();

        var upperCaseCondition = CreateGetStageCondition(upperCaseReference);
        var lowerCaseCondition = CreateGetStageCondition(lowerCaseReference);

        Assert.True(upperCaseReference.Equals(lowerCaseReference));
        Assert.True(handler.AreValuesEqual([upperCaseCondition], [lowerCaseCondition]));
    }

    [Fact]
    public void GetStageReferencesStillDistinguishDifferentFormIds()
    {
        var modKey = new ModKey("ccasvsse001-almsivi", ModType.Master);
        var handler = new ConditionsHandler();

        var firstCondition = CreateGetStageCondition(new FormKey(modKey, 0x000CC3));
        var secondCondition = CreateGetStageCondition(new FormKey(modKey, 0x000CC4));

        Assert.False(handler.AreValuesEqual([firstCondition], [secondCondition]));
    }

    [Fact]
    public void CtdaPaddingDoesNotChangeConditionIdentity()
    {
        var handler = new ConditionsHandler();
        var firstCondition = CreateFurnitureCondition(FurnitureAnimType.Sit);
        var secondCondition = CreateFurnitureCondition(FurnitureAnimType.Sit);

        firstCondition.Unknown1 = new byte[] { 1, 2, 3 };
        firstCondition.Unknown2 = 9704;
        secondCondition.Unknown1 = new byte[] { 4, 5, 6 };
        secondCondition.Unknown2 = 0;

        Assert.True(handler.AreValuesEqual([firstCondition], [secondCondition]));
    }

    [Fact]
    public void FunctionSpecificParametersChangeConditionIdentity()
    {
        var handler = new ConditionsHandler();
        var sittingCondition = CreateFurnitureCondition(FurnitureAnimType.Sit);
        var leaningCondition = CreateFurnitureCondition(FurnitureAnimType.Lean);

        Assert.False(handler.AreValuesEqual([sittingCondition], [leaningCondition]));
    }

    [Fact]
    public void UnusedFunctionParameterDoesNotChangeConditionIdentity()
    {
        var handler = new ConditionsHandler();
        var firstCondition = CreateGraphVariableCondition(28795872);
        var secondCondition = CreateGraphVariableCondition(0);

        Assert.True(handler.AreValuesEqual([firstCondition], [secondCondition]));
    }

    [Fact]
    public void ComparisonValueChangesConditionIdentity()
    {
        var handler = new ConditionsHandler();
        var firstCondition = CreateFurnitureCondition(FurnitureAnimType.Sit);
        var secondCondition = CreateFurnitureCondition(FurnitureAnimType.Sit);
        secondCondition.ComparisonValue = 2;

        Assert.False(handler.AreValuesEqual([firstCondition], [secondCondition]));
    }

    [Fact]
    public void XEditAlignmentIgnoresOperatorAndComparisonValue()
    {
        var handler = new InspectableConditionsHandler();
        var firstCondition = CreateRandomPercentCondition(
            CompareOperator.LessThanOrEqualTo,
            5);
        var secondCondition = CreateRandomPercentCondition(
            CompareOperator.EqualTo,
            -1);

        Assert.False(handler.AreValuesEqual([firstCondition], [secondCondition]));
        Assert.True(handler.AlignmentEquals(firstCondition, secondCondition));
    }

    [Fact]
    public void XEditAlignmentIncludesFunctionParameters()
    {
        var handler = new InspectableConditionsHandler();
        var firstCondition = CreateGetStageCondition(
            new FormKey(SourceModKey, 0x1704));
        var secondCondition = CreateGetStageCondition(
            new FormKey(SourceModKey, 0x1705));

        Assert.False(handler.AlignmentEquals(firstCondition, secondCondition));
    }

    [Fact]
    public void XEditAlignmentUsesCaseSensitiveStringParameters()
    {
        var handler = new InspectableConditionsHandler();
        var firstCondition = CreateGraphVariableCondition(0, "IsEquipping");
        var secondCondition = CreateGraphVariableCondition(0, "isequipping");

        Assert.False(handler.AlignmentEquals(firstCondition, secondCondition));
    }

    [Fact]
    public void DiagnosticIncludesFunctionSpecificParameters()
    {
        var handler = new InspectableConditionsHandler();

        var formatted = handler.Format(CreateFurnitureCondition(FurnitureAnimType.Lean));

        Assert.Contains("Param1:Lean", formatted, StringComparison.Ordinal);
        Assert.DoesNotContain("Unused", formatted, StringComparison.Ordinal);
        Assert.DoesNotContain("U2:", formatted, StringComparison.Ordinal);
    }

    [Fact]
    public void BinaryOverlayPaddingDoesNotChangeConditionIdentity()
    {
        var source = new SkyrimMod(SourceModKey, SkyrimRelease.SkyrimSE);
        var idle = new IdleAnimation(new FormKey(SourceModKey, 0x1700), SkyrimRelease.SkyrimSE);
        var sourceCondition = CreateFurnitureCondition(FurnitureAnimType.Sit);
        sourceCondition.Unknown1 = new byte[] { 1, 2, 3 };
        sourceCondition.Unknown2 = 9704;
        idle.Conditions.Add(sourceCondition);
        source.IdleAnimations.Add(idle);

        using var stream = new MemoryStream();
        source.WriteToBinary(stream);
        stream.Position = 0;
        using var overlay = SkyrimMod.CreateFromBinaryOverlay(stream, SkyrimRelease.SkyrimSE, SourceModKey);
        var overlayCondition = Assert.Single(Assert.Single(overlay.IdleAnimations).Conditions);

        var handler = new ConditionsHandler();
        Assert.True(handler.AreValuesEqual(
            [overlayCondition],
            [CreateFurnitureCondition(FurnitureAnimType.Sit)]));
        Assert.True(NestedEqual(overlayCondition, CreateFurnitureCondition(FurnitureAnimType.Sit)));
    }

    [Fact]
    public void BinaryOverlayUnusedFunctionParameterDoesNotChangeConditionIdentity()
    {
        var source = new SkyrimMod(SourceModKey, SkyrimRelease.SkyrimSE);
        var idle = new IdleAnimation(new FormKey(SourceModKey, 0x1701), SkyrimRelease.SkyrimSE);
        idle.Conditions.Add(CreateGraphVariableCondition(28795872));
        source.IdleAnimations.Add(idle);

        using var stream = new MemoryStream();
        source.WriteToBinary(stream);
        stream.Position = 0;
        using var overlay = SkyrimMod.CreateFromBinaryOverlay(stream, SkyrimRelease.SkyrimSE, SourceModKey);
        var overlayCondition = Assert.Single(Assert.Single(overlay.IdleAnimations).Conditions);

        var handler = new ConditionsHandler();
        Assert.True(handler.AreValuesEqual([overlayCondition], [CreateGraphVariableCondition(0)]));
        Assert.True(NestedEqual(overlayCondition, CreateGraphVariableCondition(0)));
    }

    [Fact]
    public void BinaryOverlayFormLinkParameterMatchesMutableCondition()
    {
        var quest = new FormKey(SourceModKey, 0x1703);
        var source = new SkyrimMod(SourceModKey, SkyrimRelease.SkyrimSE);
        var idle = new IdleAnimation(new FormKey(SourceModKey, 0x1702), SkyrimRelease.SkyrimSE);
        idle.Conditions.Add(CreateGetStageCondition(quest));
        source.IdleAnimations.Add(idle);

        using var stream = new MemoryStream();
        source.WriteToBinary(stream);
        stream.Position = 0;
        using var overlay = SkyrimMod.CreateFromBinaryOverlay(stream, SkyrimRelease.SkyrimSE, SourceModKey);
        var overlayCondition = Assert.Single(Assert.Single(overlay.IdleAnimations).Conditions);

        var handler = new ConditionsHandler();
        Assert.True(handler.AreValuesEqual([overlayCondition], [CreateGetStageCondition(quest)]));
        Assert.True(NestedEqual(overlayCondition, CreateGetStageCondition(quest)));
    }

    [Fact]
    public void BinaryOverlayGetEventDataUsesConcreteGeneratedParameters()
    {
        var record = new FormKey(SourceModKey, 0x1707);
        var source = new SkyrimMod(SourceModKey, SkyrimRelease.SkyrimSE);
        var idle = new IdleAnimation(new FormKey(SourceModKey, 0x1708), SkyrimRelease.SkyrimSE);
        idle.Conditions.Add(CreateEventDataCondition(
            GetEventDataConditionData.EventMember.CreatedObject,
            record));
        source.IdleAnimations.Add(idle);

        using var stream = new MemoryStream();
        source.WriteToBinary(stream);
        stream.Position = 0;
        using var overlay = SkyrimMod.CreateFromBinaryOverlay(stream, SkyrimRelease.SkyrimSE, SourceModKey);
        var overlayCondition = Assert.Single(Assert.Single(overlay.IdleAnimations).Conditions);

        var handler = new ConditionsHandler();
        Assert.True(handler.AreValuesEqual(
            [overlayCondition],
            [CreateEventDataCondition(GetEventDataConditionData.EventMember.CreatedObject, record)]));
        Assert.True(NestedEqual(overlayCondition, CreateEventDataCondition(GetEventDataConditionData.EventMember.CreatedObject, record)));
    }

    [Fact]
    public void GlobalComparisonValueChangesConditionIdentity()
    {
        var handler = new ConditionsHandler();
        var firstCondition = CreateGlobalCondition(new FormKey(SourceModKey, 0x701));
        var secondCondition = CreateGlobalCondition(new FormKey(SourceModKey, 0x702));

        Assert.False(handler.AreValuesEqual([firstCondition], [secondCondition]));
    }

    [Fact]
    public void GetEventDataUsesConcreteGeneratedParameters()
    {
        var record = new FormKey(SourceModKey, 0x1706);
        var firstCondition = CreateEventDataCondition(
            GetEventDataConditionData.EventMember.CreatedObject,
            record);
        var matchingCondition = CreateEventDataCondition(
            GetEventDataConditionData.EventMember.CreatedObject,
            record);
        var changedCondition = CreateEventDataCondition(
            GetEventDataConditionData.EventMember.NewLocation,
            record);
        var handler = new ConditionsHandler();

        Assert.True(handler.AreValuesEqual([firstCondition], [matchingCondition]));
        Assert.False(handler.AreValuesEqual([firstCondition], [changedCondition]));
    }

    private static ConditionFloat CreateGetStageCondition(FormKey quest)
    {
        var data = new GetStageConditionData();
        data.Quest.Link.SetTo(quest);

        return new ConditionFloat
        {
            CompareOperator = CompareOperator.GreaterThanOrEqualTo,
            ComparisonValue = 30,
            Data = data
        };
    }

    private static ConditionFloat CreateFurnitureCondition(FurnitureAnimType furnitureAnimType)
    {
        return new ConditionFloat
        {
            CompareOperator = CompareOperator.EqualTo,
            ComparisonValue = 1,
            Data = new IsFurnitureAnimTypeConditionData
            {
                FurnitureAnimType = furnitureAnimType
            }
        };
    }

    private static ConditionFloat CreateRandomPercentCondition(
        CompareOperator compareOperator,
        float comparisonValue)
    {
        return new ConditionFloat
        {
            CompareOperator = compareOperator,
            ComparisonValue = comparisonValue,
            Data = new GetRandomPercentConditionData()
        };
    }

    private static ConditionFloat CreateGraphVariableCondition(
        int unusedParameter,
        string graphVariable = "IsEquipping")
    {
        return new ConditionFloat
        {
            CompareOperator = CompareOperator.NotEqualTo,
            ComparisonValue = 1,
            Data = new GetGraphVariableIntConditionData
            {
                FirstUnusedIntParameter = unusedParameter,
                GraphVariable = graphVariable
            }
        };
    }

    private static ConditionGlobal CreateGlobalCondition(FormKey global)
    {
        var condition = new ConditionGlobal
        {
            CompareOperator = CompareOperator.EqualTo,
            Data = new IsPS3ConditionData()
        };
        condition.ComparisonValue.SetTo(global);
        return condition;
    }

    private static ConditionFloat CreateEventDataCondition(
        GetEventDataConditionData.EventMember member,
        FormKey record)
    {
        var data = new GetEventDataConditionData
        {
            Function = GetEventDataConditionData.EventFunction.GetIsID,
            Member = member
        };
        data.Record.SetTo(record);

        return new ConditionFloat
        {
            CompareOperator = CompareOperator.EqualTo,
            ComparisonValue = 1,
            Data = data
        };
    }

    [Fact]
    public void FloatParametersAlignByKeyWhileComparisonValueIsOnlyContent()
    {
        var handler = new InspectableConditionsHandler();
        static ConditionFloat Row(float value, float distance) => new()
        {
            ComparisonValue = value,
            Data = new GetWithinDistanceConditionData { Distance = distance }
        };
        var baseline = Row(0, 0);
        Assert.True(handler.AlignmentEquals(baseline, Row(1, 4e-7f)));
        Assert.False(handler.AreValuesEqual([baseline], [Row(1, 4e-7f)]));
        Assert.False(handler.AlignmentEquals(baseline, Row(0, 6e-7f)));
    }

    private sealed class InspectableConditionsHandler :
        AbstractConditionsHandler<IConstructibleObjectGetter, IConstructibleObject>
    {
        public string Format(IConditionGetter condition) => FormatItem(condition);
        public bool AlignmentEquals(IConditionGetter condition1, IConditionGetter condition2) =>
            IsAlignmentEqual(condition1, condition2);

        protected override void UpdateConditionsCollection(
            IConstructibleObject record,
            List<IConditionGetter> conditions)
        {
            record.Conditions.Clear();
            foreach (var condition in conditions)
            {
                record.Conditions.Add(condition.DeepCopy());
            }
        }

        protected override IEnumerable<IConditionGetter>? GetConditions(IConstructibleObjectGetter record) =>
            record.Conditions;

        protected override IEnumerable<IConditionGetter>? GetConditions(IConstructibleObject record) =>
            record.Conditions;
    }
}
