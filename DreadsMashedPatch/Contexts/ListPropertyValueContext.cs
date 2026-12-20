using DreadsMashedPatch.Contexts.Interfaces;

namespace DreadsMashedPatch.Contexts
{
    public class ListPropertyValueContext<T>(T item, string ownerMod) : IPropertyValueContext<T>
    {
        public T Value { get; set; } = item;
        public string OwnerMod { get; set; } = ownerMod;
        // Keep duplicate keyed occurrences tied to their own baseline across sorts.
        internal T? KeyedOriginal { get; init; }
        internal ReversionHistory<T, string> History;

        public bool IsRemoved
        {
            get;
            set
            {
                if (value) History = default;
                field = value;
            }
        }

        public int? AlignmentRowId { get; set; }
        public string? AlignmentOwnerMod { get; set; } = ownerMod;
    }
}
