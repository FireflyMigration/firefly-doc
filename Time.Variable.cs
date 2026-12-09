using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;
using Firefly.Box.Data.DataAccess;

namespace Firefly.Box.Data
{
    [ColumnDoc(typeof(Time))]
    public partial class TimeColumn : TypedColumnBase<Time>
    {

        public TimeColumn()
            : base(null, Time.StartOfDay)
        {
        }
        public TimeColumn(string name)
            : this(name, null, null)
        {
        }

        public TimeColumn(string name, string format)
            : this(name, format, null)
        {
        }

        public TimeColumn(string name, string format, string caption)
            : base(name, format, caption, Time.StartOfDay)
        {
        }
        internal override IColumnStorageSrategy<Time> _getDefaultStorage()
        {
            return new TotalSecondsStorage();
        }


        internal override DisplayTextProvider<Time> _CreateDisplayTextProvider(string format, string range, string nullDisplayText)
        {
            return new NumericDisplayTextProvider<Time>(TimeFormat.Create(format), range, TimeFormat.Create(format), nullDisplayText);
        }

        internal override Type GetBasicType()
        {
            return typeof(System.DateTime);
        }

        internal override bool AlwaysMatchInMemoryFilter()
        {
            if (DateColumnForDateTimeStorage != null)
                return true;
            return false;
        }

        protected internal override Time Cast(object value)
        {
            return Time.Cast(value);
        }


        internal override Time GetDefaultValueInsteadOfNullWhenNoNullIsAllowed()
        {
            return Time.StartOfDay;
        }
        class TotalSecondsStorage : IColumnStorageSrategy<Time>
        {
            public Time LoadFrom(IValueLoader loader)
            {
                if (loader.IsNull())
                    return null;
                return new Time(loader.GetNumber());
            }

            public void SaveTo(Time value, IValueSaver saver)
            {
                if (value == null)
                    saver.SaveNull();
                else
                    saver.SaveInt((int)value.TotalSeconds);
            }
        }
        
        internal override void CropAndSendTo(object value, Action<Time> to)
        {
            Time n;
            if (Time.TryCast(value, out n))
            {
                to(_CropValue(n, false));
            }
        }

        internal override Time _CropValue(Time value, bool fromDB)
        {
            return value;
        }

        public Time AddHours(double hours)
        {
            return Value.AddHours(hours);
        }

        public Time AddMinutes(double minutes)
        {
            return Value.AddMinutes(minutes);
        }

        public Time AddSeconds(int seconds)
        {
            return Value.AddSeconds(seconds);
        }

        public int Hour
        {
            get { return Value.Hour; }
        }

        public int Minute
        {
            get { return Value.Minute; }
        }

        public int Second
        {
            get { return Value.Second; }
        }

        public long TotalSeconds
        {
            get { return Value.TotalSeconds; }
        }

        public DateColumn DateColumnForDateTimeStorage { get; internal set; }

        Bool _isDateTime = null;
        internal bool IsDateTime()
        {
            if (_isDateTime != null)
                return _isDateTime;
            var dtc = new DateTimeCheckFilterItemSaver();
            Storage.SaveTo(new Box.Time(8, 6, 16), dtc);
            _isDateTime = dtc.hasDateTime;
            return _isDateTime;

        }
        public void AddDeltaOf(Func<Number> expression)
        {
            this._taskFlowRunner.AddDeltaOf(this, y => Value += y, expression);
        }
    }
}

