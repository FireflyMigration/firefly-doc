using System;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;

namespace Firefly.Box.Data
{
    public class DateTimeColumn : CustomColumnBase<DateTime>
    {
        public DateTimeColumn():this(null)
        {
        }


        public DateTimeColumn(string name)
            : base(name, DateTime.MinValue)
        {
        }
        public DateTimeColumn(string name,string caption)
            : base(name,null,caption, DateTime.MinValue)
        {
        }
        protected override DateTime DefaultValueWhenNullIsNotAllowed
        {
            get { return DateTime.MinValue; ; }
        }

        protected override int MaxLength
        {
            get { return 30; }
        }

        protected override void SaveValueToDatabase(DateTime value, IValueSaver saver)
        {
            saver.SaveDateTime(value);
        }

        protected override DateTime LoadFromDatabase(IValueLoader loader)
        {
            return loader.GetDateTime();
        }

        protected override string ToString(DateTime value)
        {
            return value.ToString(Format);
        }

        protected override DateTime Parse(string value)
        {
            return DateTime.Parse(value);
        }
    }
}