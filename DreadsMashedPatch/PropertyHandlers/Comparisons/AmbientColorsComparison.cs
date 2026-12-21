using DreadsMashedPatch.Comparisons;
using Mutagen.Bethesda.Skyrim;

namespace DreadsMashedPatch.PropertyHandlers.Comparisons;

internal static class AmbientColorsComparison
{
    private static readonly AmbientColors.TranslationMask ColorsOnly = new(true) { Scale = false };

    public static bool AreEqual(IAmbientColorsGetter left, IAmbientColorsGetter right) =>
        FloatComparison.AreEqual(left.Scale, right.Scale)
        && AmbientColorsMixIn.Equals(left, right, ColorsOnly);
}
