using Mutagen.Bethesda.Skyrim;

namespace DreadsMashedPatch.Contexts;

public sealed record ModelBoundsValue(object? Model, IObjectBoundsGetter? Bounds);
