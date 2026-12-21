using DreadsMashedPatch.Comparisons;
using DreadsMashedPatch.Diagnostics;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Strings;
using DreadsMashedPatch.PropertyHandlers.Abstracts;

namespace DreadsMashedPatch.PropertyHandlers.ByRecord.Spell
{
    public class DescriptionHandler : AbstractPropertyHandler<ITranslatedStringGetter>
    {
        public override string PropertyName => "Description";

        public override void SetValue(IMajorRecord record, ITranslatedStringGetter? value)
        {
            if (record is ISpell spellRecord)
            {
                if (value == null)
                {
                    var emptyDescription = new TranslatedString(Language.English);
                    emptyDescription.String = "";
                    spellRecord.Description = emptyDescription;
                }
                else
                {
                    var newDescription = new TranslatedString(Language.English);
                    newDescription.String = value.String;
                    spellRecord.Description = newDescription;
                }
            }
            else
            {
                LogCollector.AddError(PropertyName, $"Error: Record does not implement ISpell for {PropertyName}");
            }
        }

        public override ITranslatedStringGetter? GetValue(IMajorRecordGetter record)
        {
            if (record is ISpellGetter spellRecord)
            {
                return spellRecord.Description;
            }
            else
            {
                LogCollector.AddError(PropertyName, $"Error: Record does not implement ISpellGetter for {PropertyName}");
            }
            return null;
        }

        public override bool AreValuesEqual(ITranslatedStringGetter? value1, ITranslatedStringGetter? value2)
        {
            if (value1 == null && value2 == null) return true;
            if (value1 == null || value2 == null) return false;

            return StringComparisonHelper.EqualsNormalized(value1.String, value2.String);
        }

        public override string FormatValue(object? value)
        {
            if (value is not ITranslatedStringGetter translatedString)
            {
                return value?.ToString() ?? "null";
            }

            var text = translatedString.String ?? "null";
            return text.Length > 50 ? $"{text.Substring(0, 50)}..." : text;
        }
    }
}

