using DreadsMashedPatch.PropertyHandlers.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Reflection;
using System;
using System.Drawing;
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
    // DATADataTypeState controls serializer layout and is not an independently forwarded field.
    public class LightingTemplateRecordHandler : AbstractRecordHandler
    {
        public override Dictionary<string, IPropertyHandler> PropertyHandlers { get; } = new()
        {
            { "EditorID", new EditorIDHandler() },
            { "MajorRecordFlagsRaw", new MajorRecordFlagsRawHandler(typeof(SkyrimMajorRecord.SkyrimMajorRecordFlag)) },
            { "AmbientColor", new SimpleReflectionPropertyHandler<Color, ILightingTemplate, ILightingTemplateGetter>("AmbientColor") },
            { "DirectionalColor", new SimpleReflectionPropertyHandler<Color, ILightingTemplate, ILightingTemplateGetter>("DirectionalColor") },
            { "FogNearColor", new SimpleReflectionPropertyHandler<Color, ILightingTemplate, ILightingTemplateGetter>("FogNearColor") },
            { "FogNear", new SimpleReflectionPropertyHandler<float, ILightingTemplate, ILightingTemplateGetter>("FogNear") },
            { "FogFar", new SimpleReflectionPropertyHandler<float, ILightingTemplate, ILightingTemplateGetter>("FogFar") },
            { "DirectionalRotationXY", new SimpleReflectionPropertyHandler<int, ILightingTemplate, ILightingTemplateGetter>("DirectionalRotationXY") },
            { "DirectionalRotationZ", new SimpleReflectionPropertyHandler<int, ILightingTemplate, ILightingTemplateGetter>("DirectionalRotationZ") },
            { "DirectionalFade", new SimpleReflectionPropertyHandler<float, ILightingTemplate, ILightingTemplateGetter>("DirectionalFade") },
            { "FogClipDistance", new SimpleReflectionPropertyHandler<float, ILightingTemplate, ILightingTemplateGetter>("FogClipDistance") },
            { "FogPower", new SimpleReflectionPropertyHandler<float, ILightingTemplate, ILightingTemplateGetter>("FogPower") },
            { "AmbientColors", new GeneratedCopyReflectionPropertyHandler<IAmbientColorsGetter, AmbientColors, ILightingTemplate, ILightingTemplateGetter>(
                "AmbientColors", value => value.DeepCopy(), AmbientColorsComparison.AreEqual) },
            { "FogFarColor", new SimpleReflectionPropertyHandler<Color, ILightingTemplate, ILightingTemplateGetter>("FogFarColor") },
            { "FogMax", new SimpleReflectionPropertyHandler<float, ILightingTemplate, ILightingTemplateGetter>("FogMax") },
            { "LightFadeStartDistance", new SimpleReflectionPropertyHandler<float, ILightingTemplate, ILightingTemplateGetter>("LightFadeStartDistance") },
            { "LightFadeEndDistance", new SimpleReflectionPropertyHandler<float, ILightingTemplate, ILightingTemplateGetter>("LightFadeEndDistance") },
            { "DirectionalAmbientColors", new GeneratedCopyReflectionPropertyHandler<IAmbientColorsGetter, AmbientColors, ILightingTemplate, ILightingTemplateGetter>(
                "DirectionalAmbientColors", value => value.DeepCopy(), AmbientColorsComparison.AreEqual) },
        };

        public override IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>[] GetRecordContexts(
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winningContext,
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
        {
            if (winningContext.Record is not ILightingTemplateGetter lightingTemplate)
            {
                throw new InvalidOperationException($"Expected ILightingTemplateGetter but got {winningContext.Record.GetType()}");
            }

            return lightingTemplate
                .ToLink<ILightingTemplateGetter>()
                .ResolveAllContexts<ISkyrimMod, ISkyrimModGetter, ILightingTemplate, ILightingTemplateGetter>(state.LinkCache)
                .ToArray();
        }
    }
}
