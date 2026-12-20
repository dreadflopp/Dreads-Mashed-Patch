using DreadsMashedPatch.Enums;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Xunit;

namespace DreadsMashedPatch.Tests;

[Collection("CoverageFixes")]
public sealed class ReversionHistoryTests : IDisposable
{
    private static readonly ModKey Conversion = ModKey.FromNameAndExtension("Conversion.esp");
    private static readonly FormKey OriginalAddon = CoverageTestHistory.LinkKey;
    private static readonly FormKey ExtraAddon = new(Conversion, 0x900);
    private const BipedObjectFlag Slot44 = (BipedObjectFlag)(1u << (44 - 30));
    private const BipedObjectFlag Miraak = BipedObjectFlag.Head | BipedObjectFlag.Circlet;
    private const BipedObjectFlag Nightingale = Miraak | BipedObjectFlag.Hair | BipedObjectFlag.Ears;
    private const BipedObjectFlag Converted = BipedObjectFlag.Hair | BipedObjectFlag.Circlet | Slot44;

    public void Dispose() => CoverageTestHistory.Reset();

    [Theory]
    [InlineData(false, false, 30)]
    [InlineData(true, false, 30)]
    [InlineData(true, true, 10)]
    [InlineData(false, true, 20)]
    public void ScalarReversionChecksTheCurrentOwner(bool canRevertEarlier, bool canRevertConversion, int expected)
    {
        var mods = History(10, 20, 30, 10);
        if (canRevertEarlier) AddMaster(mods[^1], CoverageTestHistory.Earlier);
        if (canRevertConversion) AddMaster(mods[^1], Conversion);

        using var state = CoverageTestHistory.State(mods);
        Program.RunPatch(state);

        if (canRevertEarlier && canRevertConversion)
        {
            // Both the value and the independent weight edit were reverted.
            Assert.Empty(state.PatchMod.Armors);
            return;
        }
        var saved = Assert.Single(state.PatchMod.Armors);
        Assert.Equal((uint)expected, saved.Value);
        Assert.Equal(canRevertEarlier ? 1f : 2f, saved.Weight);
    }

    [Fact]
    public void EqualForwardedValueDoesNotTransferOwnership()
    {
        var mods = History(10, 20, 20, 10);
        AddMaster(mods[^1], Conversion);

        Assert.Equal(20u, Run(mods).Value);
    }

    [Fact]
    public void EarlierNonOriginalValueIsAnAdditionEvenWithoutPermission()
    {
        var mods = History(10, 20, 30, 20);

        Assert.Equal(20u, Run(mods).Value);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RepeatedOriginalChecksTheOwnerExposedByTheFirstReset(bool authorizeEarlier)
    {
        var mods = History(10, 20, 30, 10);
        AddMaster(mods[^1], Conversion);
        var last = NextArmor("Last.esp", 10);
        if (authorizeEarlier) AddMaster(last, CoverageTestHistory.Earlier);

        using var state = CoverageTestHistory.State([.. mods, last]);
        Program.RunPatch(state);

        if (authorizeEarlier) Assert.Empty(state.PatchMod.Armors);
        else Assert.Equal(20u, Assert.Single(state.PatchMod.Armors).Value);
    }

    [Theory]
    [InlineData(false, 30)]
    [InlineData(true, 20)]
    public void ReversionStopsAtProtectedMiddleAndPreservesItsPredecessor(bool removeMiddleLater, int expected)
    {
        var mods = History(10, 20, 30, 40);
        var reset = NextArmor("Reset.esp", 10, mods[1].ModKey, mods[3].ModKey);
        var last = NextArmor("Last.esp", 10);
        if (removeMiddleLater) AddMaster(last, Conversion);

        using var state = CoverageTestHistory.State([.. mods, reset, last]);
        Program.RunPatch(state);

        Assert.Equal((uint)expected, Assert.Single(state.PatchMod.Armors).Value);
    }

    [Fact]
    public void RevertingANewEditCannotResurrectAnAlreadyRemovedOwner()
    {
        var mods = History(10, 20, 30, 10);
        AddMaster(mods[^1], Conversion);
        var edit = NextArmor("AnotherEdit.esp", 40);
        var reset = NextArmor("Reset.esp", 10, edit.ModKey);
        PatcherSettings.Apply(new PatcherConfiguration
        {
            CompatibilityRules = [new VirtualMasterRule
            {
                TargetMod = reset.ModKey.FileName.String,
                VirtualMasters = [CoverageTestHistory.Earlier.FileName.String]
            }]
        });

        using var state = CoverageTestHistory.State([.. mods, edit, reset]);
        var report = Program.RunPatchWithReport(state);

        Assert.Empty(report.Errors);
        Assert.Empty(report.SkippedRecords);
        Assert.Empty(state.PatchMod.Armors);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void RestoringMissingCellLightingRespectsTheEarlierLightingOwner(
        bool interveningNavFix, bool canRevertLighting)
    {
        // Bonechill Passage and Sightless Pit have a lighting edit followed by
        // an absent XCLL. The cave compatibility patch supplies vanilla XCLL.
        var mods = FourMods();
        AddMaster(mods[^1], Conversion);
        if (canRevertLighting) AddMaster(mods[^1], CoverageTestHistory.Earlier);
        if (interveningNavFix)
        {
            var navFix = new SkyrimMod(ModKey.FromNameAndExtension("NavFix.esp"), SkyrimRelease.SkyrimSE);
            AddMaster(navFix, CoverageTestHistory.Original);
            mods = [.. mods[..^1], navFix, mods[^1]];
        }

        var original = new CellLighting
        {
            FogNear = 340, FogFar = 14000, FogPower = 1,
            Inherits = CellLighting.Inherit.AmbientColor | CellLighting.Inherit.ClipDistance
        };
        var earlier = original.DeepCopy();
        earlier.FogPower = 0;
        earlier.Inherits &= ~CellLighting.Inherit.ClipDistance;
        foreach (var mod in mods)
        {
            var cell = new Cell(CoverageTestHistory.RecordKey, SkyrimRelease.SkyrimSE)
            {
                Flags = Cell.Flag.IsInteriorCell,
                Lighting = mod.ModKey == Conversion ? null
                    : mod.ModKey == CoverageTestHistory.Earlier ? earlier : original.DeepCopy()
            };
            var sub = new CellSubBlock { BlockNumber = 4, GroupType = GroupTypeEnum.InteriorCellSubBlock };
            sub.Cells.Add(cell);
            var block = new CellBlock { BlockNumber = 8, GroupType = GroupTypeEnum.InteriorCellBlock };
            block.SubBlocks.Add(sub);
            mod.Cells.Add(block);
        }

        using var state = CoverageTestHistory.State(mods);
        var report = Program.RunPatchWithReport(state);
        Assert.Empty(report.Errors);
        Assert.Empty(report.SkippedRecords);
        if (canRevertLighting)
        {
            Assert.Empty(state.PatchMod.Cells);
            return;
        }

        using var stream = new MemoryStream();
        state.PatchMod.WriteToBinary(stream);
        stream.Position = 0;
        using var reloaded = SkyrimMod.CreateFromBinaryOverlay(stream, SkyrimRelease.SkyrimSE, state.PatchMod.ModKey);
        var restored = Assert.Single(reloaded.EnumerateMajorRecords<ICellGetter>());
        Assert.Equal(CoverageTestHistory.RecordKey, restored.FormKey);
        Assert.Equal<ICellLightingGetter>(earlier, restored.Lighting);
    }

    [Fact]
    public void PerkLevelChangeDiscardsAllEarlierNameOwners()
    {
        var sources = FourMods();
        var edit = new SkyrimMod(ModKey.FromNameAndExtension("Edit.esp"), SkyrimRelease.SkyrimSE);
        var reset = new SkyrimMod(ModKey.FromNameAndExtension("Reset.esp"), SkyrimRelease.SkyrimSE);
        AddMaster(edit, CoverageTestHistory.Original);
        AddMaster(reset, CoverageTestHistory.Original);
        AddMaster(reset, edit.ModKey);
        SkyrimMod[] mods = [.. sources, edit, reset];
        string[] names = ["Original", "First", "Second", "New baseline", "Edit", "New baseline"];
        for (var i = 0; i < mods.Length; i++)
            mods[i].Perks.Add(new Perk(CoverageTestHistory.RecordKey, SkyrimRelease.SkyrimSE)
            {
                Level = (byte)(i < 3 ? 1 : 2),
                Name = names[i]
            });

        using var state = CoverageTestHistory.State(mods);
        var report = Program.RunPatchWithReport(state);

        Assert.Empty(report.Errors);
        Assert.Empty(report.SkippedRecords);
        Assert.Empty(state.PatchMod.Perks);
    }

    [Fact]
    public void IgnoredIntermediateCannotGrantAuthorityOverEarlierOwner()
    {
        var mods = History(10, 20, 30, 10);
        AddMaster(mods[^1], Conversion);
        PatcherSettings.Apply(new PatcherConfiguration { IgnoredMods = [Conversion.FileName.String] });

        Assert.Equal(20u, Run(mods).Value);
    }

    [Fact]
    public void VirtualMasterCanRevertAnAtomicValueWithAnAbsentOriginal()
    {
        var mods = History(10, 10, 10, 10);
        var first = new FormKey(CoverageTestHistory.Original, 0x810);
        var second = new FormKey(CoverageTestHistory.Original, 0x811);
        mods[0].Armors.Add(new Armor(first, SkyrimRelease.SkyrimSE));
        mods[0].Armors.Add(new Armor(second, SkyrimRelease.SkyrimSE));
        ArmorOf(mods[1]).TemplateArmor.SetTo(first);
        ArmorOf(mods[2]).TemplateArmor.SetTo(second);
        PatcherSettings.Apply(new PatcherConfiguration
        {
            CompatibilityRules = [new VirtualMasterRule
            {
                TargetMod = CoverageTestHistory.Winner.FileName.String,
                VirtualMasters = [Conversion.FileName.String]
            }]
        });

        Assert.Equal(first, Run(mods).TemplateArmor.FormKey);
    }

    [Theory]
    [InlineData(Miraak, Miraak | BipedObjectFlag.Hair)]
    [InlineData(Nightingale, Nightingale)]
    public void HelmetReversionKeepsTheOriginalAddonsAndIndependentGameplayEdits(
        BipedObjectFlag original, BipedObjectFlag expected)
    {
        var mods = History(10, 20, 10, 10);
        SetWorn(mods[0], original, OriginalAddon);
        SetWorn(mods[1], original | BipedObjectFlag.Hair, OriginalAddon);
        SetWorn(mods[2], Converted, OriginalAddon, ExtraAddon);
        SetWorn(mods[3], original, OriginalAddon);
        AddMaster(mods[^1], Conversion);

        var saved = Run(mods);

        Assert.Equal(expected, saved.BodyTemplate!.FirstPersonFlags);
        Assert.Equal(OriginalAddon, Assert.Single(saved.Armature).FormKey);
        Assert.Equal(20u, saved.Value);
    }

    [Fact]
    public void ProtectedHairEditAloneCreatesAnOverrideThatSurvivesBinaryReload()
    {
        var mods = History(10, 10, 10, 10);
        ArmorOf(mods[1]).Weight = 1;
        SetWorn(mods[0], Miraak, OriginalAddon);
        SetWorn(mods[1], Miraak | BipedObjectFlag.Hair, OriginalAddon);
        SetWorn(mods[2], Converted, OriginalAddon, ExtraAddon);
        SetWorn(mods[3], Miraak, OriginalAddon);
        AddMaster(mods[3], Conversion);

        using var state = CoverageTestHistory.State(mods);
        Program.RunPatch(state);
        using var stream = new MemoryStream();
        state.PatchMod.WriteToBinary(stream);
        stream.Position = 0;
        using var reloaded = SkyrimMod.CreateFromBinaryOverlay(stream, SkyrimRelease.SkyrimSE, state.PatchMod.ModKey);

        var saved = Assert.Single(reloaded.Armors);
        Assert.Equal(Miraak | BipedObjectFlag.Hair, saved.BodyTemplate!.FirstPersonFlags);
        Assert.Equal(OriginalAddon, Assert.Single(saved.Armature).FormKey);
        Assert.Equal(Miraak, ArmorOf(mods[3]).BodyTemplate!.FirstPersonFlags);
        Assert.Equal(Converted, ArmorOf(mods[2]).BodyTemplate!.FirstPersonFlags);
    }

    [Fact]
    public void GuardReplacerDoesNotInheritSlot44FromAnUnrelatedConversion()
    {
        var mods = History(10, 10, 10, 10);
        var guardAddon = new FormKey(CoverageTestHistory.Winner, 0x901);
        const BipedObjectFlag guard = BipedObjectFlag.Hair | BipedObjectFlag.LongHair | BipedObjectFlag.Circlet;
        SetWorn(mods[0], Nightingale, OriginalAddon);
        SetWorn(mods[1], Nightingale, OriginalAddon);
        SetWorn(mods[2], Converted, ExtraAddon);
        SetWorn(mods[3], guard, OriginalAddon, guardAddon);

        var saved = Run(mods);

        Assert.Equal(guard, saved.BodyTemplate!.FirstPersonFlags);
        Assert.Equal(new[] { OriginalAddon, guardAddon }, saved.Armature.Select(link => link.FormKey));
    }

    [Fact]
    public void ArmorAddonKeepsEarlierCoverageWhenOnlyTheLaterBitsCanBeReverted()
    {
        var mods = FourMods();
        AddMaster(mods[^1], Conversion);
        const BipedObjectFlag coverage = BipedObjectFlag.Body | BipedObjectFlag.Forearms | BipedObjectFlag.Calves;
        AddAddon(mods[0], BipedObjectFlag.Body);
        AddAddon(mods[1], coverage);
        AddAddon(mods[2], coverage | BipedObjectFlag.Amulet | BipedObjectFlag.Ring);
        AddAddon(mods[3], BipedObjectFlag.Body);
        using var state = CoverageTestHistory.State(mods);

        Program.RunPatch(state);

        Assert.Equal(coverage, Assert.Single(state.PatchMod.ArmorAddons).BodyTemplate!.FirstPersonFlags);

        static void AddAddon(SkyrimMod mod, BipedObjectFlag slots) =>
            mod.ArmorAddons.Add(new ArmorAddon(OriginalAddon, SkyrimRelease.SkyrimSE)
            {
                BodyTemplate = new BodyTemplate { FirstPersonFlags = slots }
            });
    }

    [Theory]
    [InlineData(ProtectionForwardingPolicy.StandardForwarding, NpcConfiguration.Flag.Protected)]
    [InlineData(ProtectionForwardingPolicy.PreferHigherWithAuthorizedDowngrades, (NpcConfiguration.Flag)0)]
    [InlineData(ProtectionForwardingPolicy.HighestWins, NpcConfiguration.Flag.Essential)]
    public void ProtectionPolicyDeterminesWhetherAnAuthorizedDowngradeUnwindsHistory(
        ProtectionForwardingPolicy policy, NpcConfiguration.Flag expected)
    {
        var mods = FourMods();
        AddMaster(mods[3], Conversion);
        PatcherSettings.Apply(new PatcherConfiguration { Forwarding = { ProtectionPolicy = policy } });
        NpcConfiguration.Flag[] flags = [0, NpcConfiguration.Flag.Protected, NpcConfiguration.Flag.Essential, 0];
        for (var i = 0; i < mods.Length; i++)
            mods[i].Npcs.Add(new Npc(CoverageTestHistory.RecordKey, SkyrimRelease.SkyrimSE)
            {
                Configuration = { Flags = flags[i] },
                Height = i == 1 ? 1.1f : 1f
            });

        using var state = CoverageTestHistory.State(mods);
        Program.RunPatch(state);

        var patched = Assert.Single(state.PatchMod.Npcs);
        Assert.Equal(expected, patched.Configuration.Flags);
        Assert.Equal(1.1f, patched.Height);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ProtectedPayloadSurvivesOnlyForItsOwnWeatherOccurrence(bool duplicateKey)
    {
        var mods = FourMods();
        AddMaster(mods[3], Conversion);
        var weather = CoverageTestHistory.LinkKey;
        var other = duplicateKey ? weather : new FormKey(CoverageTestHistory.Original, 0x802);
        mods[0].Weathers.Add(new Weather(weather, SkyrimRelease.SkyrimSE));
        if (!duplicateKey) mods[0].Weathers.Add(new Weather(other, SkyrimRelease.SkyrimSE));
        int[] chances = [10, 20, 30, 10];
        for (var i = 0; i < mods.Length; i++)
            mods[i].Climates.Add(new Climate(CoverageTestHistory.RecordKey, SkyrimRelease.SkyrimSE)
            {
                WeatherTypes =
                [
                    new WeatherType { Weather = new FormLink<IWeatherGetter>(weather), Chance = chances[i] },
                    new WeatherType { Weather = new FormLink<IWeatherGetter>(other), Chance = i == 2 ? 80 : 50 }
                ]
            });

        using var state = CoverageTestHistory.State(mods);
        Program.RunPatch(state);

        var rows = Assert.Single(state.PatchMod.Climates).WeatherTypes!;
        Assert.Equal([(weather, 20), (other, 50)], rows.Select(row => (row.Weather.FormKey, row.Chance)));
    }

    private static SkyrimMod[] FourMods()
    {
        CoverageTestHistory.Configure();
        var sources = CoverageTestHistory.Mods();
        var middle = new SkyrimMod(Conversion, SkyrimRelease.SkyrimSE);
        AddMaster(middle, CoverageTestHistory.Original);
        return [sources[0], sources[1], middle, sources[2]];
    }

    private static SkyrimMod[] History(uint original, uint earlier, uint conversion, uint winner)
    {
        var mods = FourMods();
        uint[] values = [original, earlier, conversion, winner];
        for (var i = 0; i < mods.Length; i++)
            mods[i].Armors.Add(new Armor(CoverageTestHistory.RecordKey, SkyrimRelease.SkyrimSE)
            {
                Value = values[i],
                // Force an override even when the value being tested matches the winner.
                Weight = i == 1 ? 2 : 1
            });
        return mods;
    }

    private static SkyrimMod NextArmor(string name, uint value, params ModKey[] masters)
    {
        var mod = new SkyrimMod(ModKey.FromNameAndExtension(name), SkyrimRelease.SkyrimSE);
        AddMaster(mod, CoverageTestHistory.Original);
        foreach (var master in masters) AddMaster(mod, master);
        mod.Armors.Add(new Armor(CoverageTestHistory.RecordKey, SkyrimRelease.SkyrimSE) { Value = value, Weight = 1 });
        return mod;
    }

    private static void AddMaster(SkyrimMod mod, ModKey master) =>
        mod.ModHeader.MasterReferences.Add(new MasterReference { Master = master });

    private static Armor ArmorOf(SkyrimMod mod) => mod.Armors[CoverageTestHistory.RecordKey];

    private static void SetWorn(SkyrimMod mod, BipedObjectFlag slots, params FormKey[] addons)
    {
        var armor = ArmorOf(mod);
        armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = slots };
        foreach (var addon in addons)
        {
            if (addon.ModKey == mod.ModKey)
                mod.ArmorAddons.Add(new ArmorAddon(addon, SkyrimRelease.SkyrimSE));
            armor.Armature.Add(new FormLink<IArmorAddonGetter>(addon));
        }
    }

    private static Armor Run(SkyrimMod[] mods)
    {
        using var state = CoverageTestHistory.State(mods);
        Program.RunPatch(state);
        var saved = Assert.Single(state.PatchMod.Armors);
        Assert.Equal(2f, saved.Weight);
        return saved;
    }
}
