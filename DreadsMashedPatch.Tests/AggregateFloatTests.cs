using DreadsMashedPatch.PropertyHandlers.ByRecord.ImageSpaceAdapter;
using DreadsMashedPatch.PropertyHandlers.ByRecord.Impact;
using DreadsMashedPatch.PropertyHandlers.Interfaces;
using DreadsMashedPatch.PropertyHandlers.ByRecord.LensFlare;
using DreadsMashedPatch.PropertyHandlers.ByRecord.Projectile;
using DreadsMashedPatch.PropertyHandlers.ByRecord.Tree;
using DreadsMashedPatch.PropertyHandlers.ByRecord.ReverbParameters;
using DreadsMashedPatch.PropertyHandlers.ByRecord.SoundDescriptor;
using DreadsMashedPatch.PropertyHandlers.ByRecord.VolumetricLighting;
using DreadsMashedPatch.RecordHandlers.ByRecord;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using Xunit;

namespace DreadsMashedPatch.Tests;

[Collection("CoverageFixes")]
public sealed class AggregateFloatTests
{
    private static readonly FormKey Key = new(ModKey.FromNameAndExtension("Test.esp"), 0x800);

    [Fact]
    public void AudioHundredthsCompareStoredCodesAndKeepCoupledMembers()
    {
        var music = new MusicTypeRecordHandler().PropertyHandlers["Data"];
        var original = new MusicTypeData { DuckingDecibel = 1 };
        Assert.True(music.AreValuesEqual(original, new MusicTypeData { DuckingDecibel = 1.004f }));
        Assert.False(music.AreValuesEqual(original, new MusicTypeData { DuckingDecibel = 1.006f }));
        Assert.False(music.AreValuesEqual(original, new MusicTypeData { DuckingDecibel = 1, Priority = 1 }));

        var volume = new SoundDescriptorVolumeHandler();
        var sound = new SoundDescriptorVolume(3, 0.125f);
        Assert.True(volume.AreValuesEqual(sound, sound with { StaticAttenuation = 0.12f }));
        Assert.False(volume.AreValuesEqual(sound, sound with { StaticAttenuation = 0.13f }));
        Assert.False(volume.AreValuesEqual(sound, sound with { Variance = 4 }));

        var reverb = new ReverbDataHandler();
        var preset = new ReverbDataValue(0, 0, 0, 0, 0, 0, 1, 0, 0, default, default, 0);
        Assert.True(reverb.AreValuesEqual(preset, preset with { DecayHfRatio = 1.004f }));
        Assert.False(reverb.AreValuesEqual(preset, preset with { DecayHfRatio = 1.006f }));
        Assert.False(reverb.AreValuesEqual(preset, preset with { Unknown = 1 }));
        Assert.False(reverb.AreValuesEqual(preset, null));
    }

    // Probe each member independently. This catches both an omitted comparison
    // and an unmasked generated comparison vetoing an equal key.
    private static void CheckSingles<T>(IPropertyHandler handler) where T : new()
    {
        var fields = typeof(T).GetProperties().Where(p => p.PropertyType == typeof(float)).ToArray();
        Assert.NotEmpty(fields);
        foreach (var field in fields)
        {
            var a = new T();
            var b = new T();
            field.SetValue(a, 0f);
            field.SetValue(b, 4e-7f);
            Assert.True(handler.AreValuesEqual(a, b), $"{typeof(T).Name}.{field.Name}");
            field.SetValue(b, 6e-7f);
            Assert.False(handler.AreValuesEqual(a, b), $"{typeof(T).Name}.{field.Name}");
        }
    }

    [Fact]
    public void GeneratedOwnersCompareAllOrdinarySingles()
    {
        CheckSingles<ActorValueSkill>(new ActorValueInformationRecordHandler().PropertyHandlers["Skill"]);
        var combat = new CombatStyleRecordHandler().PropertyHandlers;
        CheckSingles<CombatStyleMelee>(combat["Melee"]);
        CheckSingles<CombatStyleFlight>(combat["Flight"]);
        CheckSingles<CombatStyleCloseRange>(combat["CloseRange"]);
        CheckSingles<CrimeValues>(new FactionRecordHandler().PropertyHandlers["CrimeValues"]);
        var image = new ImageSpaceRecordHandler().PropertyHandlers;
        CheckSingles<ImageSpaceHdr>(image["Hdr"]);
        CheckSingles<ImageSpaceCinematic>(image["Cinematic"]);
        CheckSingles<ImageSpaceDepthOfField>(image["DepthOfField"]);
        CheckSingles<ImageSpaceTint>(image["Tint"]);
        CheckSingles<MusicTrackLoopData>(new MusicTrackRecordHandler().PropertyHandlers["LoopData"]);
        CheckSingles<Patrol>(new PlacedNpcRecordHandler().PropertyHandlers["Patrol"]);
        CheckSingles<Patrol>(new PlacedObjectRecordHandler().PropertyHandlers["Patrol"]);
        CheckSingles<PackageIdles>(new PackageRecordHandler().PropertyHandlers["IdleAnimations"]);
        CheckSingles<SoundOutputAttenuation>(new SoundOutputModelRecordHandler().PropertyHandlers["Attenuation"]);
        CheckSingles<Decal>(new TextureSetRecordHandler().PropertyHandlers["Decal"]);
        var world = new WorldspaceRecordHandler().PropertyHandlers;
        CheckSingles<WorldspaceMap>(world["MapData"]);
        CheckSingles<WorldspaceLandDefaults>(world["LandDefaults"]);
        Assert.False(image["DepthOfField"].AreValuesEqual(new ImageSpaceDepthOfField(),
            new ImageSpaceDepthOfField { Unknown = 4 }));
    }

    [Fact]
    public void ShaderProjectionsHaveOneOwnerPerFloatAndKeepFlags()
    {
        var handlers = new EffectShaderRecordHandler().PropertyHandlers;
        var a = new EffectShader(Key, SkyrimRelease.SkyrimSE);
        var b = new EffectShader(Key, SkyrimRelease.SkyrimSE);
        var fields = typeof(EffectShader).GetProperties().Where(p => p.PropertyType == typeof(float)).ToArray();
        Assert.Equal(70, fields.Length);
        foreach (var field in fields)
        {
            var owner = field.Name is "FillTextureScaleU" or "FillTextureScaleV"
                ? "FillTextureCoordinates" : "EffectShaderData";
            field.SetValue(a, 0f);
            field.SetValue(b, 4e-7f);
            var handler = handlers[owner];
            Assert.True(handler.AreValuesEqual(handler.GetValue(a), handler.GetValue(b)), field.Name);
            field.SetValue(b, 6e-7f);
            foreach (var name in new[] { "FillTextureCoordinates", "EffectShaderData", "ParticleAtlas" })
            {
                var group = handlers[name];
                Assert.Equal(name != owner, group.AreValuesEqual(group.GetValue(a), group.GetValue(b)));
            }
            field.SetValue(b, 0f);
        }
        b.Flags ^= (EffectShader.Flag)1;
        var data = handlers["EffectShaderData"];
        Assert.False(data.AreValuesEqual(data.GetValue(a), data.GetValue(b)));
    }

    [Fact]
    public void ProjectileAndImpactGroupsKeepTheirNonFloatMembers()
    {
        var handlers = new ProjectileRecordHandler().PropertyHandlers;
        var t = default(ProjectileTrajectoryGroup);
        Assert.True(handlers["Trajectory"].AreValuesEqual(t, t with { ConeSpread = 4e-7f }));
        Assert.False(handlers["Trajectory"].AreValuesEqual(t, t with { Speed = 6e-7f }));
        var e = default(ProjectileExplosionGroup);
        Assert.True(handlers["ExplosionBehavior"].AreValuesEqual(e, e with { Timer = 4e-7f }));
        Assert.False(handlers["ExplosionBehavior"].AreValuesEqual(e, e with { ExplosionEnabled = true }));
        var flash = new ProjectileMuzzleFlashGroup(false, Key, 0, "test.nif", [1]);
        Assert.True(handlers["MuzzleFlashBehavior"].AreValuesEqual(flash, flash with { Duration = 4e-7f }));
        Assert.False(handlers["MuzzleFlashBehavior"].AreValuesEqual(flash, flash with { TextureHashes = [2] }));
        var c = default(ProjectileCollisionGroup);
        Assert.True(handlers["Collision"].AreValuesEqual(c, c with { Radius = 4e-7f }));
        Assert.False(handlers["Collision"].AreValuesEqual(c, c with { Layer = Key }));

        var impact = new ImpactRecordHandler().PropertyHandlers;
        var bounds = default(ImpactDecalBounds);
        Assert.True(impact["Decal.Bounds"].AreValuesEqual(bounds, bounds with { MinWidth = 4e-7f }));
        Assert.False(impact["Decal.Bounds"].AreValuesEqual(bounds, null));
        var parallax = default(ImpactDecalParallax);
        Assert.True(impact["Decal.Parallax"].AreValuesEqual(parallax, parallax with { Scale = 4e-7f }));
        Assert.False(impact["Decal.Parallax"].AreValuesEqual(parallax, parallax with { Passes = 1 }));
    }

    [Fact]
    public void AppearanceChecksPresenceAndEncodedTintWithoutChangingTheSnapshot()
    {
        var handler = new NpcRecordHandler().PropertyHandlers["Appearance"];
        object? Snapshot(float weight, float? morph, float? tint)
        {
            var npc = new Npc(Key, SkyrimRelease.SkyrimSE) { Weight = weight };
            if (morph.HasValue) npc.FaceMorph = new NpcFaceMorph { EyesForwardVsBack = morph.Value };
            npc.TintLayers.Add(new TintLayer { Index = 1, InterpolationValue = tint });
            return handler.GetValue(npc);
        }
        var a = Snapshot(0, 0, 0);
        var b = Snapshot(4e-7f, 4e-7f, 0.004f);
        Assert.True(handler.AreValuesEqual(a, b));
        Assert.False(handler.AreValuesEqual(a, Snapshot(6e-7f, 0, 0)));
        Assert.False(handler.AreValuesEqual(a, Snapshot(0, 6e-7f, 0)));
        Assert.False(handler.AreValuesEqual(a, Snapshot(0, null, 0)));
        Assert.False(handler.AreValuesEqual(a, Snapshot(0, 0, null)));
        Assert.False(handler.AreValuesEqual(a, Snapshot(0, 0, 0.006f)));
        var target = new Npc(Key, SkyrimRelease.SkyrimSE);
        handler.SetValue(target, b);
        Assert.Equal(4e-7f, target.FaceMorph!.EyesForwardVsBack);
        Assert.Equal(4e-7f, target.Weight);
        Assert.Equal(0.004f, Assert.Single(target.TintLayers).InterpolationValue);
    }

    [Fact]
    public void PairedAndKeyedRaceFieldsKeepTheirIdentities()
    {
        var race = new RaceRecordHandler().PropertyHandlers;
        foreach (var key in new[] { "Height", "Weight" })
            Assert.True(race[key].AreValuesEqual(new GenderedItem<float>(1, 0), new GenderedItem<float>(1, 4e-7f)));
        foreach (var key in new[] { "Starting", "Regen" })
        {
            var stats = new Dictionary<BasicStat, float> { [BasicStat.Health] = 0 };
            Assert.True(race[key].AreValuesEqual(stats, new Dictionary<BasicStat, float> { [BasicStat.Health] = 4e-7f }));
            Assert.False(race[key].AreValuesEqual(stats, new Dictionary<BasicStat, float> { [BasicStat.Stamina] = 0 }));
        }
        var faces = race["FaceFxPhonemes"];
        var a = new FaceFxPhonemes { W = new Phoneme { AA = 0 } };
        var b = new FaceFxPhonemes { W = new Phoneme { AA = 4e-7f } };
        Assert.True(faces.AreValuesEqual(a, b));
        b.W!.AA = 6e-7f;
        Assert.False(faces.AreValuesEqual(a, b));
        Assert.False(faces.AreValuesEqual(a, new FaceFxPhonemes()));
    }

    [Fact]
    public void PresetsUseScaledChannelsAndOrdinaryParameters()
    {
        var preset = new VolumetricLightingRecordHandler().PropertyHandlers["LightingPreset"];
        var a = new LightingPresetValue(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        Assert.True(preset.AreValuesEqual(a, a with { ColorR = 0.001f, ColorB = 0.001f, ColorG = 0.001f, Intensity = 4e-7f }));
        Assert.False(preset.AreValuesEqual(a, a with { ColorB = 0.002f }));
        Assert.False(preset.AreValuesEqual(a, a with { ColorG = null }));
        Assert.False(preset.AreValuesEqual(a, a with { CustomColorContribution = 6e-7f }));
        var tree = new TreeDataValue(0, 0, new byte[32], 0, 0);
        var data = new TreeDataHandler();
        Assert.True(data.AreValuesEqual(tree, tree with { LeafFrequency = 4e-7f }));
        var bytes = new byte[32];
        bytes[0] = 1;
        Assert.False(data.AreValuesEqual(tree, tree with { Unknown = bytes }));

        var ambient = new WeatherRecordHandler().PropertyHandlers["DirectionalAmbientLightingColors"];
        var colors = new WeatherAmbientColorSet();
        colors.Day.Scale = 0;
        var changed = new WeatherAmbientColorSet();
        changed.Day.Scale = 4e-7f;
        Assert.True(ambient.AreValuesEqual(colors, changed));
        changed.Day.Scale = 6e-7f;
        Assert.False(ambient.AreValuesEqual(colors, changed));
    }

    [Fact]
    public void OrderedGroupsKeepTheirOtherData()
    {
        var words = new ShoutRecordHandler().PropertyHandlers["WordsOfPower"];
        static List<IShoutWordGetter> Word(float time) => [new ShoutWord { RecoveryTime = time }];
        Assert.True(words.AreValuesEqual(Word(0), Word(4e-7f)));
        Assert.False(words.AreValuesEqual(Word(0), Word(6e-7f)));
        var flare = new LensFlareRecordHandler().PropertyHandlers["FlareSprites"];
        static FlareDefinitionValue Sprite(float opacity) => new(null, null,
            [new LensFlareSprite { Data = new LensFlareSpriteData { Opacity = opacity } }]);
        Assert.True(flare.AreValuesEqual(Sprite(0), Sprite(4e-7f)));
        Assert.False(flare.AreValuesEqual(Sprite(0), Sprite(6e-7f)));
        var animation = new AnimationSettingsHandler();
        Assert.False(animation.AreValuesEqual(new(false, 0), new(false, 6e-7f)));
        Assert.True(ImageSpaceAdapterCurveComparison.AreEqual(
            new List<IKeyFrameGetter> { new KeyFrame() },
            new List<IKeyFrameGetter> { new KeyFrame { Time = 4e-7f, Value = 4e-7f } }));
    }
}
