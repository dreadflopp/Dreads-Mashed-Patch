using System;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using DreadsMashedPatch.PropertyHandlers.Abstracts;

namespace DreadsMashedPatch.PropertyHandlers.ByRecord.MiscItem
{
    public class IconsHandler : AbstractIconsHandler<IMiscItemGetter, IMiscItem>
    {
        protected override IIconsGetter? GetIcons(IMiscItemGetter record)
        {
            return record.Icons;
        }

        protected override void SetIcons(IMiscItem record, Icons? value)
        {
            record.Icons = value;
        }
    }
}
