using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Strings;

namespace DreadsMashedPatch.PropertyHandlers.Reflection;

/// <summary>
/// Copies localized strings through Mutagen's generated copy contract. This preserves
/// every available language instead of rebuilding an English-only value via reflection.
/// </summary>
public sealed class TranslatedStringReflectionPropertyHandler<TRecord, TRecordGetter>
    : GeneratedCopyReflectionPropertyHandler<ITranslatedStringGetter, TranslatedString, TRecord, TRecordGetter>
    where TRecord : class, IMajorRecord
    where TRecordGetter : class, IMajorRecordGetter
{
    private readonly bool _required;

    public TranslatedStringReflectionPropertyHandler(string propertyName, bool required = false)
        : base(propertyName, value => value.DeepCopy(), AreTranslatedStringsEqual)
    {
        _required = required;
    }

    // Required names normalize absence to empty text in Mutagen's default language.
    // Non-null values keep all translations; optional names permit removal.
    public override void SetValue(IMajorRecord record, ITranslatedStringGetter? value)
        => base.SetValue(record, value ?? (_required
            ? new TranslatedString(TranslatedString.DefaultLanguage, string.Empty)
            : null));

    private static bool AreTranslatedStringsEqual(
        ITranslatedStringGetter left,
        ITranslatedStringGetter right)
    {
        // Localized string ID zero and an empty inline string represent the same blank text.
        if (TranslatedString.DefaultLanguageComparisonOnly)
        {
            return left.TargetLanguage == right.TargetLanguage
                && string.Equals(left.String ?? string.Empty, right.String ?? string.Empty);
        }

        if (left.All(entry => string.IsNullOrEmpty(entry.Value)) &&
            right.All(entry => string.IsNullOrEmpty(entry.Value)))
        {
            return true;
        }

        return TranslatedString.AllLanguageComparer.Equals(left, right);
    }
}
