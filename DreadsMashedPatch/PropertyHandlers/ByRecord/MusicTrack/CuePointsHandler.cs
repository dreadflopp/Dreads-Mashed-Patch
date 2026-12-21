using DreadsMashedPatch.Comparisons;
using System.Collections.Generic;
using System.Linq;
using Mutagen.Bethesda.Skyrim;
using DreadsMashedPatch.PropertyHandlers.Abstracts;

namespace DreadsMashedPatch.PropertyHandlers.ByRecord.MusicTrack
{
    public class CuePointsHandler : AbstractPropertyHandler<List<float>?>
    {
        public override string PropertyName => "CuePoints";

        public override List<float>? GetValue(Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter record)
        {
            return (record as IMusicTrackGetter)?.CuePoints?.ToList();
        }

        public override void SetValue(Mutagen.Bethesda.Plugins.Records.IMajorRecord record, List<float>? value)
        {
            if (record is not IMusicTrack musicTrack)
            {
                return;
            }

            if (value == null)
            {
                musicTrack.CuePoints = null;
                return;
            }

            if (musicTrack.CuePoints == null)
            {
                musicTrack.CuePoints = new Noggog.ExtendedList<float>();
            }

            musicTrack.CuePoints.Clear();
            foreach (var cuePoint in value)
            {
                musicTrack.CuePoints.Add(cuePoint);
            }
        }

        public override bool AreValuesEqual(List<float>? value1, List<float>? value2) =>
            CollectionComparisonHelper.FloatsEqual(value1, value2);
    }
}
