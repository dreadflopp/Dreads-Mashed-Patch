using DreadsMashedPatch.PropertyHandlers.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Reflection;
using System;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Synthesis;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Plugins.Cache;
using DreadsMashedPatch.PropertyHandlers.General;
using DreadsMashedPatch.PropertyHandlers.Interfaces;
using DreadsMashedPatch.RecordHandlers.Abstracts;

namespace DreadsMashedPatch.RecordHandlers.ByRecord
{
    public class ImageSpaceRecordHandler : AbstractRecordHandler
    {
        public override Dictionary<string, IPropertyHandler> PropertyHandlers { get; } = new()
        {
            { "EditorID", new EditorIDHandler() },
            { "MajorRecordFlagsRaw", new MajorRecordFlagsRawHandler(typeof(SkyrimMajorRecord.SkyrimMajorRecordFlag)) },
            { "ENAM", new SimpleReflectionBinaryDataPropertyHandler<IImageSpace, IImageSpaceGetter>("ENAM") },
            { "Hdr", new GeneratedCopyReflectionPropertyHandler<IImageSpaceHdrGetter, ImageSpaceHdr, IImageSpace, IImageSpaceGetter>(
                "Hdr", value => value.DeepCopy(), AggregateComparison.ImageSpaceHdrEqual) },
            { "Cinematic", new GeneratedCopyReflectionPropertyHandler<IImageSpaceCinematicGetter, ImageSpaceCinematic, IImageSpace, IImageSpaceGetter>(
                "Cinematic", value => value.DeepCopy(), AggregateComparison.ImageSpaceCinematicEqual) },
            { "Tint", new GeneratedCopyReflectionPropertyHandler<IImageSpaceTintGetter, ImageSpaceTint, IImageSpace, IImageSpaceGetter>(
                "Tint", value => value.DeepCopy(), AggregateComparison.ImageSpaceTintEqual) },
            { "DepthOfField", new GeneratedCopyReflectionPropertyHandler<IImageSpaceDepthOfFieldGetter, ImageSpaceDepthOfField, IImageSpace, IImageSpaceGetter>(
                "DepthOfField", value => value.DeepCopy(), AggregateComparison.ImageSpaceDepthOfFieldEqual) }
        };

        public override IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>[] GetRecordContexts(
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winningContext,
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
        {
            if (winningContext.Record is not IImageSpaceGetter imageSpace)
            {
                throw new InvalidOperationException($"Expected IImageSpaceGetter but got {winningContext.Record.GetType()}");
            }

            return imageSpace
                .ToLink<IImageSpaceGetter>()
                .ResolveAllContexts<ISkyrimMod, ISkyrimModGetter, IImageSpace, IImageSpaceGetter>(state.LinkCache)
                .ToArray();
        }
    }
}
