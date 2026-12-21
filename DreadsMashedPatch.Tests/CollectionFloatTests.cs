using DreadsMashedPatch.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Helpers;
using DreadsMashedPatch.PropertyHandlers.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Abstracts;
using DreadsMashedPatch.RecordHandlers.ByRecord;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using Xunit;

namespace DreadsMashedPatch.Tests;

[Collection("CoverageFixes")]
public sealed class CollectionFloatTests
{
    private static ConditionFloat Condition(float comparison, float distance = 0) => new()
    {
        ComparisonValue = comparison,
        Data = new GetWithinDistanceConditionData { Distance = distance }
    };

    [Fact]
    public void ConditionsCompareActiveValuesAndFloatParametersAtBothLevels()
    {
        var conditions = new DreadsMashedPatch.PropertyHandlers.ByRecord.ConstructibleObject.ConditionsHandler();
        foreach (var same in new Func<List<IConditionGetter>, List<IConditionGetter>, bool>[]
                 { conditions.AreValuesEqual, ConditionComparison.AreSequencesEqual })
        {
            Assert.True(same([Condition(0)], [Condition(4e-7f, 4e-7f)]));
            Assert.False(same([Condition(0)], [Condition(6e-7f)]));
            Assert.False(same([Condition(0)], [Condition(0, 6e-7f)]));
            Assert.False(same([Condition(0)], [new ConditionGlobal { Data = new GetWithinDistanceConditionData() }]));
            Assert.False(same([Condition(0), Condition(1)], [Condition(1), Condition(0)]));
        }
    }

    [Fact]
    public void NestedEffectsButtonsAndPerkTabsKeepTheirNonFloatContent()
    {
        static List<IEffectGetter> Effects(float value, int area = 0) =>
            [new Effect { Data = new EffectData { Magnitude = value, Area = area }, Conditions = { Condition(value) } }];
        var effects = new SpellRecordHandler().PropertyHandlers["Effects"];
        Assert.True(effects.AreValuesEqual(Effects(0), Effects(4e-7f)));
        Assert.False(effects.AreValuesEqual(Effects(0), Effects(6e-7f)));
        Assert.False(effects.AreValuesEqual(Effects(0), Effects(0, 1)));
        var buttons = new MessageRecordHandler().PropertyHandlers["MenuButtons"];
        static List<IMessageButtonGetter> Button(float value) =>
            [new MessageButton { Conditions = { Condition(value) } }];
        Assert.True(buttons.AreValuesEqual(Button(0), Button(4e-7f)));
        Assert.False(buttons.AreValuesEqual(Button(0), Button(6e-7f)));

        var perks = new PerkRecordHandler().PropertyHandlers["Effects"];
        static List<IAPerkEffectGetter> Perk(float? value, float condition, byte tab = 0) =>
            [new PerkEntryPointModifyValues { Value = 1, Value2 = value,
                Conditions = { new PerkCondition { RunOnTabIndex = tab, Conditions = { Condition(condition) } } } }];
        Assert.True(perks.AreValuesEqual(Perk(0, 0), Perk(4e-7f, 4e-7f)));
        Assert.False(perks.AreValuesEqual(Perk(0, 0), Perk(0, 6e-7f)));
        Assert.False(perks.AreValuesEqual(Perk(0, 0), Perk(6e-7f, 0)));
        Assert.False(perks.AreValuesEqual(Perk(0, 0), Perk(null, 0)));
        Assert.False(perks.AreValuesEqual(Perk(0, 0), Perk(0, 0, 1)));
    }

    [Fact]
    public void InventoryAndLeveledListsKeepConditionSeparateFromIdentity()
    {
        static ExtraData Data(float value) => new() { ItemCondition = value };
        foreach (float change in new[] { 4e-7f, 6e-7f, 0.00005f })
        {
            bool equal = change < 5e-7f;
            Assert.Equal(equal, new DreadsMashedPatch.PropertyHandlers.ByRecord.ConstructibleObject.ItemsHandler()
                .AreValuesEqual([new ContainerEntry { Data = Data(0) }], [new ContainerEntry { Data = Data(change) }]));
            Assert.Equal(equal, new DreadsMashedPatch.PropertyHandlers.ByRecord.LeveledItem.EntriesHandler()
                .AreValuesEqual([new LeveledItemEntry { ExtraData = Data(0) }], [new LeveledItemEntry { ExtraData = Data(change) }]));
            Assert.Equal(equal, new DreadsMashedPatch.PropertyHandlers.ByRecord.LeveledNpc.EntriesHandler()
                .AreValuesEqual([new LeveledNpcEntry { ExtraData = Data(0) }], [new LeveledNpcEntry { ExtraData = Data(change) }]));
            Assert.Equal(equal, new DreadsMashedPatch.PropertyHandlers.ByRecord.LeveledSpell.EntriesHandler()
                .AreValuesEqual([new LeveledSpellEntry { ExtraData = Data(0) }], [new LeveledSpellEntry { ExtraData = Data(change) }]));
        }
        Assert.False(OwnerTargetUtility.ExtraDataEqual(Data(0), null));
        Assert.False(OwnerTargetUtility.ExtraDataEqual(Data(float.NaN), Data(1)));
    }

    private static ScriptEntry Script(float scalar, params float[] values) => new()
    {
        Name = "Example",
        Properties =
        {
            new ScriptFloatProperty { Name = "Amount", Data = scalar },
            new ScriptFloatListProperty { Name = "Values", Data = new ExtendedList<float>(values) }
        }
    };

    [Fact]
    public void VmadPathsKeepDuplicateCountsAndArrayOrder()
    {
        var a = Script(0, 0, 1, 1);
        var b = Script(4e-7f, 4e-7f, 1, 1);
        var c = Script(0, 0, 1);
        var d = Script(0, 1, 0, 1);
        foreach (var other in new[] { b, c, d, Script(6e-7f, 0, 1, 1), Script(0, 6e-7f, 1, 1) })
        {
            bool equal = ReferenceEquals(b, other);
            Assert.Equal(equal, AbstractScriptListPropertyHandler.AreScriptsEqual(a, other));
            Assert.Equal(equal, CollectionEntryComparison.PackageAdapterEqual(
                new PackageAdapter { Scripts = { a } }, new PackageAdapter { Scripts = { other } }));
            Assert.Equal(equal, CollectionEntryComparison.PerkAdapterEqual(
                new PerkAdapter { Scripts = { a } }, new PerkAdapter { Scripts = { other } }));
            Assert.Equal(equal, new DreadsMashedPatch.PropertyHandlers.ByRecord.Quest.QuestFragmentAliasHandler()
                .AreValuesEqual([new QuestFragmentAlias { Scripts = { a } }], [new QuestFragmentAlias { Scripts = { other } }]));
        }
    }

    [Fact]
    public void OrderedFloatsAndActivationDelaysUseOrdinaryKeys()
    {
        foreach (var handler in new[] { new MusicTrackRecordHandler().PropertyHandlers["CuePoints"],
                                        new PlacedArrowRecordHandler().PropertyHandlers["DistantLodData"] })
        {
            var a = new List<float> { 0, 1, 1 };
            Assert.True(handler.AreValuesEqual(a, new List<float> { 4e-7f, 1, 1 }));
            Assert.False(handler.AreValuesEqual(a, new List<float> { 6e-7f, 1, 1 }));
            Assert.False(handler.AreValuesEqual(a, new List<float> { 1, 0, 1 }));
        }
        var parents = new PlacedObjectRecordHandler().PropertyHandlers["ActivateParents"];
        static ActivateParents Parent(float value) => new() { Parents = { new ActivateParent { Delay = value } } };
        Assert.True(parents.AreValuesEqual(Parent(0), Parent(4e-7f)));
        Assert.False(parents.AreValuesEqual(Parent(0), Parent(6e-7f)));
    }

    [Fact]
    public void StoryTimersMatchScaledSseEditKeysIncludingMidpoints()
    {
        var quests = new StoryManagerQuestNodeRecordHandler().PropertyHandlers["Quests"];
        static List<IStoryManagerQuestGetter> Quest(float? hours) =>
            [new StoryManagerQuest { HoursUntilReset = hours }];
        Assert.True(quests.AreValuesEqual(Quest(0), Quest(4e-7f)));
        Assert.False(quests.AreValuesEqual(Quest(0), Quest(6e-7f)));
        Assert.False(quests.AreValuesEqual(Quest(0), Quest(null)));
        Assert.Equal(41667, FloatComparison.ResetHoursKey(1f / 24f));

        // SSEEdit 4.1.5f probe.py --timers, set bits round up.
        var up = Convert.FromHexString(
            "220aaa00a8aa0200a8aaaaaa0a00000080aaaaaaaaaaaaaaaa00000000000000" +
            "00a0aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa0000000000000000000000000000");
        for (int i = 0; i < 512; i++)
        {
            int odd = 2 * i + 1;
            int expected = odd * 15_625 / 2 + ((up[i / 8] >> (i % 8)) & 1);
            Assert.Equal(expected, FloatComparison.ResetHoursKey(odd / 128f));
            Assert.Equal(-expected, FloatComparison.ResetHoursKey(-odd / 128f));
        }
    }

    [Fact]
    public void RacePresetsMovementSpeedsAndAttacksUseOrdinaryKeys()
    {
        var race = new RaceRecordHandler().PropertyHandlers;
        static HeadData Head(float? value) => new()
        {
            TintMasks = { new TintAssets { Presets = { new TintPreset { DefaultValue = value } } } }
        };
        var tints = race["HeadData.Female.Tints"];
        Assert.True(tints.AreValuesEqual(Head(0), Head(4e-7f)));
        Assert.False(tints.AreValuesEqual(Head(0), Head(6e-7f)));
        Assert.False(tints.AreValuesEqual(Head(0), Head(null)));
        static List<IRaceMovementTypeGetter> Movement(float speed) =>
            [new RaceMovementType { Overrides = new SpeedOverrides { RotateRun = speed } }];
        Assert.True(race["MovementTypes"].AreValuesEqual(Movement(0), Movement(4e-7f)));
        Assert.False(race["MovementTypes"].AreValuesEqual(Movement(0), Movement(MathF.Tau)));
        static List<IAttackGetter> AttackRow(float angle) =>
            [new Attack { AttackEvent = "swing", AttackData = new AttackData { StrikeAngle = angle } }];
        Assert.True(race["Attacks"].AreValuesEqual(AttackRow(0), AttackRow(4e-7f)));
        Assert.False(race["Attacks"].AreValuesEqual(AttackRow(0), AttackRow(MathF.Tau)));
    }

    [Fact]
    public void WeatherSpeedsUseByteCodesWhileAlphaRemainsOrdinary()
    {
        var clouds = new WeatherRecordHandler().PropertyHandlers["Clouds"];
        static ICloudLayerGetter[] Layer(float? speed, float alpha = 0) =>
            [new CloudLayer { XSpeed = speed, Alphas = new WeatherAlpha { Day = alpha } }];
        Assert.True(clouds.AreValuesEqual(Layer(0), Layer(0.0003f, 4e-7f)));
        Assert.False(clouds.AreValuesEqual(Layer(0), Layer(0.0005f)));
        Assert.False(clouds.AreValuesEqual(Layer(0), Layer(0, 6e-7f)));
        Assert.False(clouds.AreValuesEqual(Layer(0), Layer(null)));
    }

    [Fact]
    public void RegionDataAndSceneActionsPreservePresence()
    {
        var region = new RegionRecordHandler().PropertyHandlers;
        static RegionObjects Objects(float value) => new() { Objects = [new RegionObject { Density = value }] };
        static RegionSounds Sounds(float value) => new() { Sounds = [new RegionSound { Chance = value }] };
        Assert.True(region["Objects"].AreValuesEqual(Objects(0), Objects(4e-7f)));
        Assert.False(region["Objects"].AreValuesEqual(Objects(0), Objects(6e-7f)));
        Assert.True(region["Sounds.Sounds"].AreValuesEqual(Sounds(0), Sounds(4e-7f)));
        Assert.False(region["Sounds.Sounds"].AreValuesEqual(Sounds(0), Sounds(6e-7f)));
        var actions = new SceneRecordHandler().PropertyHandlers["Actions"];
        static List<ISceneActionGetter> Action(float? timer) => [new SceneAction { TimerSeconds = timer }];
        Assert.True(actions.AreValuesEqual(Action(0), Action(4e-7f)));
        Assert.False(actions.AreValuesEqual(Action(0), Action(6e-7f)));
        Assert.False(actions.AreValuesEqual(Action(0), Action(null)));
    }
}
