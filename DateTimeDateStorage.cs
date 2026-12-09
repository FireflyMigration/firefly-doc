using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Firefly.Box;
using Firefly.Box.Data.DataProvider;

namespace Firefly.Box.Data.Storage
{
    public class DateTimeDateStorage : IColumnStorageSrategy<Date>
    {
        public Date LoadFrom(IValueLoader loader)
        {
            if (loader.IsNull())
                return null;
                return Date.FromDateTime(loader.GetDateTime());

        }

        public void SaveTo(Date value, IValueSaver saver)
        {
            if (value == null)
                saver.SaveNull();
            else
                saver.SaveDateTime(value.ToDateTime());
        }
    }
    public class StringTextStorage : IColumnStorageSrategy<Text>
    {
        TextColumn _column;
        public StringTextStorage(TextColumn column)
        {
            _column = column;
        }

        public Text LoadFrom(IValueLoader loader)
        {
            if (loader.IsNull())
                return null;
            return loader.GetString();
        }

        public void SaveTo(Text value, IValueSaver saver)
        {
            if (ReferenceEquals(value, null))
                saver.SaveNull();
            else
                saver.SaveString(value, _column.FormatInfo.MaxDataLength,false);
        }
    }
}
