using DreadsMashedPatch.PropertyHandlers.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Reflection;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Synthesis;
using Mutagen.Bethesda.Plugins.Cache;
using Noggog;
using DreadsMashedPatch.RecordHandlers.Abstracts;
using DreadsMashedPatch.PropertyHandlers.ByRecord.Worldspace;
using DreadsMashedPatch.PropertyHandlers.General;
using DreadsMashedPatch.PropertyHandlers.Interfaces;

namespace DreadsMashedPatch.RecordHandlers.ByRecord
{
    // Parent inheritance and fixed-dimension controls establish complete-record ownership boundaries;
    // null local values must not combine with incompatible inheritance flags. MaxHeight is generated/no-copy,
    // CanopyShadow is unused/cpIgnore, and child-group/runtime data remain outside independent forwarding.
    public class WorldspaceRecordHandler : AbstractRecordHandler
    {
        private static readonly IReadOnlySet<string> StructuralPropertyNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "Parent",
            "Climate",
            "Water",
            "LodData",
            "LandDefaults",
            "MapData",
            "Flags",
            "FixedDimensionsCenterCell"
        };

        protected override IReadOnlySet<string> AtomicOwnershipTriggerProperties => StructuralPropertyNames;

        public override Dictionary<string, IPropertyHandler> PropertyHandlers { get; } = new()
        {
            { "EditorID", new EditorIDHandler() },
            { "MajorRecordFlagsRaw", new MajorRecordFlagsRawHandler(typeof(SkyrimMajorRecord.SkyrimMajorRecordFlag), typeof(Worldspace.MajorFlag)) },
            { "Name", new TranslatedStringReflectionPropertyHandler<IWorldspace, IWorldspaceGetter>("Name") },
            { "Location", new SimpleReflectionFormLinkPropertyHandler<ILocationGetter, IWorldspace, IWorldspaceGetter>("Location") },
            { "Water", new SimpleReflectionFormLinkPropertyHandler<IWaterGetter, IWorldspace, IWorldspaceGetter>("Water") },
            { "LodData", new LodDataHandler() },
            { "Music", new SimpleReflectionFormLinkPropertyHandler<IMusicTypeGetter, IWorldspace, IWorldspaceGetter>("Music") },
            { "MapData", new GeneratedCopyReflectionPropertyHandler<IWorldspaceMapGetter, WorldspaceMap, IWorldspace, IWorldspaceGetter>("MapData", value => value.DeepCopy(), AggregateComparison.WorldspaceMapEqual) },
            { "MapImage", new MapImageHandler() },
            { "CloudModel", new CloudModelHandler() },
            { "Flags", new SimpleReflectionFlagPropertyHandler<Worldspace.Flag, IWorldspace, IWorldspaceGetter>("Flags", preserveUnknownBits: true) },
            { "WorldMapOffset", new WorldMapOffsetHandler() },
            { "DistantLodMultiplier", new DistantLodMultiplierHandler() },
            { "FixedDimensionsCenterCell", new SimpleReflectionPropertyHandler<P2Int16?, IWorldspace, IWorldspaceGetter>("FixedDimensionsCenterCell") },
            { "InteriorLighting", new SimpleReflectionFormLinkPropertyHandler<ILightingTemplateGetter, IWorldspace, IWorldspaceGetter>("InteriorLighting") },
            { "EncounterZone", new SimpleReflectionFormLinkPropertyHandler<IEncounterZoneGetter, IWorldspace, IWorldspaceGetter>("EncounterZone") },
            { "Parent", new GeneratedCopyReflectionPropertyHandler<IWorldspaceParentGetter, WorldspaceParent, IWorldspace, IWorldspaceGetter>("Parent", value => value.DeepCopy(), WorldspaceParentMixIn.Equals) },
            { "Climate", new SimpleReflectionFormLinkPropertyHandler<IClimateGetter, IWorldspace, IWorldspaceGetter>("Climate") },
            { "LandDefaults", new GeneratedCopyReflectionPropertyHandler<IWorldspaceLandDefaultsGetter, WorldspaceLandDefaults, IWorldspace, IWorldspaceGetter>("LandDefaults", value => value.DeepCopy(), AggregateComparison.WorldspaceLandDefaultsEqual) },
            { "WaterNoiseTexture", new WaterNoiseTextureHandler() },
            { "HdLodDiffuseTexture", new HdLodDiffuseTextureHandler() },
            { "HdLodNormalTexture", new HdLodNormalTextureHandler() },
            { "WaterEnvironmentMap", new WaterEnvironmentMapHandler() },
        };

        public override IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>[] GetRecordContexts(
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winningContext,
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
        {
            if (winningContext.Record is not IWorldspaceGetter worldspaceRecord)
            {
                throw new InvalidOperationException($"Expected IWorldspaceGetter but got {winningContext.Record.GetType()}");
            }
            var contexts = worldspaceRecord
                .ToLink<IWorldspaceGetter>()
                .ResolveAllContexts<ISkyrimMod, ISkyrimModGetter, IWorldspace, IWorldspaceGetter>(state.LinkCache)
                .ToArray();

            return contexts;
        }

    }
}
