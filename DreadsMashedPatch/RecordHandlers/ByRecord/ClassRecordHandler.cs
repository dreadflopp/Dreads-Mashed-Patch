using DreadsMashedPatch.PropertyHandlers.Helpers;
using DreadsMashedPatch.PropertyHandlers.Reflection;
using System;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Synthesis;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Plugins.Cache;
using DreadsMashedPatch.PropertyHandlers.General;
using DreadsMashedPatch.PropertyHandlers.Interfaces;
using DreadsMashedPatch.PropertyHandlers.ByRecord.Class;
using DreadsMashedPatch.RecordHandlers.Abstracts;

namespace DreadsMashedPatch.RecordHandlers.ByRecord
{
    // Weight dictionaries have fixed keys and no setters; typed copying updates their contents.
    public class ClassRecordHandler : AbstractRecordHandler
    {
        public override Dictionary<string, IPropertyHandler> PropertyHandlers { get; } = new()
        {
            { "EditorID", new EditorIDHandler() },
            { "MajorRecordFlagsRaw", new MajorRecordFlagsRawHandler(typeof(SkyrimMajorRecord.SkyrimMajorRecordFlag)) },
            { "Name", new TranslatedStringReflectionPropertyHandler<IClass, IClassGetter>("Name", required: true) },
            { "Description", new SimpleReflectionPropertyHandler<string, IClass, IClassGetter>("Description") },
            { "Icon", new SimpleReflectionPropertyHandler<string, IClass, IClassGetter>("Icon", equals: AssetPathHelper.PathsEqual) },
            { "Teaches", new SimpleReflectionPropertyHandler<Skill?, IClass, IClassGetter>("Teaches") },
            { "MaxTrainingLevel", new SimpleReflectionPropertyHandler<byte, IClass, IClassGetter>("MaxTrainingLevel") },
            { "SkillWeights", new ClassWeightsHandler<Skill>("SkillWeights", record => record.SkillWeights, record => record.SkillWeights) },
            { "BleedoutDefault", new SimpleReflectionPropertyHandler<float, IClass, IClassGetter>("BleedoutDefault") },
            { "VoicePoints", new SimpleReflectionPropertyHandler<uint, IClass, IClassGetter>("VoicePoints") },
            { "StatWeights", new ClassWeightsHandler<BasicStat>("StatWeights", record => record.StatWeights, record => record.StatWeights) },
        };

        public override IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>[] GetRecordContexts(
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winningContext,
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
        {
            if (winningContext.Record is not IClassGetter classRecord)
            {
                throw new InvalidOperationException($"Expected IClassGetter but got {winningContext.Record.GetType()}");
            }

            return classRecord
                .ToLink<IClassGetter>()
                .ResolveAllContexts<ISkyrimMod, ISkyrimModGetter, IClass, IClassGetter>(state.LinkCache)
                .ToArray();
        }
    }
}
