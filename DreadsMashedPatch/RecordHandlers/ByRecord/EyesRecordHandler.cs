using DreadsMashedPatch.PropertyHandlers.Reflection;
using System;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Synthesis;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Plugins.Cache;
using DreadsMashedPatch.PropertyHandlers.ByRecord.Eyes;
using DreadsMashedPatch.PropertyHandlers.General;
using DreadsMashedPatch.PropertyHandlers.Interfaces;
using DreadsMashedPatch.RecordHandlers.Abstracts;

namespace DreadsMashedPatch.RecordHandlers.ByRecord
{
    // Icon is an eye texture in xEdit and uses texture-path comparison, including for binary overlays.
    public class EyesRecordHandler : AbstractRecordHandler
    {
        public override Dictionary<string, IPropertyHandler> PropertyHandlers { get; } = new()
        {
            { "EditorID", new EditorIDHandler() },
            { "MajorRecordFlagsRaw", new MajorRecordFlagsRawHandler(typeof(SkyrimMajorRecord.SkyrimMajorRecordFlag), typeof(Eyes.MajorFlag)) },
            { "Name", new TranslatedStringReflectionPropertyHandler<IEyes, IEyesGetter>("Name", required: true) },
            { "Icon", new IconHandler() },
            { "Flags", new SimpleReflectionFlagPropertyHandler<Mutagen.Bethesda.Skyrim.Eyes.Flag, IEyes, IEyesGetter>("Flags") },

        };

        public override IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>[] GetRecordContexts(
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winningContext,
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
        {
            if (winningContext.Record is not IEyesGetter eyes)
            {
                throw new InvalidOperationException($"Expected IEyesGetter but got {winningContext.Record.GetType()}");
            }

            return eyes
                .ToLink<IEyesGetter>()
                .ResolveAllContexts<ISkyrimMod, ISkyrimModGetter, IEyes, IEyesGetter>(state.LinkCache)
                .ToArray();
        }
    }
}
