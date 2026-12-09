using System;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.Data.Storage;
using Firefly.Box.Testing;
using WizardOfOz.Witch;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;
using Firefly.Box.Data.DataAccess;

namespace Firefly.Box.Data
{
    [ColumnDoc(typeof(Date))]
    public partial class DateColumn : TypedColumnBase<Date>
    {
        public DateColumn()
            : base(null, new Date())
        {

        }
        public DateColumn(string name)
            : this(name, null, null)
        {

        }

        public DateColumn(string name, string format)
            : this(name, format, null)
        {
        }

        public DateColumn(string name, string format, string caption)
            : base(name, format, caption, new Date())
        {

        }

        protected internal override Date Cast(object value)
        {
            return Date.Cast(value);
        }
        TimeColumn _timeColumnForDateTimeStorage;
        public virtual TimeColumn TimeColumnForDateTimeStorage
        {
            get
            {
                return _timeColumnForDateTimeStorage;
            }
            set
            {
                if (_timeColumnForDateTimeStorage != null)
                    _timeColumnForDateTimeStorage.DateColumnForDateTimeStorage = null;
                _timeColumnForDateTimeStorage = value;
                if (value != null)
                {
                    _timeColumnForDateTimeStorage.DateColumnForDateTimeStorage = this;
                    _timeColumnForDateTimeStorage.Name = this.Name;
                    _timeColumnForDateTimeStorage.Storage = new TimeDateTimeStorage();
                    var x = new StorageTester();
                    Storage.SaveTo(new Date(1976, 6, 16), x);
                    if (!x.SavesDateTime)
                        Storage = new DateTimeDateStorage();
                    
                }
            }

        }
        class StorageTester : IValueSaver
        {
            public void SaveAnsiString(string value, int length, bool fixedWidth)
            {
            }

            public void SaveBoolean(bool value)
            {
            }

            public void SaveByteArray(byte[] value)
            {
            }

            public void SaveDateTime(DateTime value)
            {
                SavesDateTime = true;
            }

            public void SaveDecimal(decimal value, byte precision, byte scale)
            {
            }

            public void SaveEmptyDateTime()
            {
                SavesDateTime = true;
            }

            public void SaveInt(int value)
            {
            }

            public void SaveNull()
            {
            }

            public void SaveString(string value, int length, bool fixedWidth)
            {
            }

            public void SaveTimeSpan(TimeSpan value)
            {
            }
            public bool SavesDateTime;
        }

        class TimeDateTimeStorage : IColumnStorageSrategy<Time>
        {
            public Time LoadFrom(IValueLoader loader)
            {
                if (loader.IsNull())
                    return null;
                try
                {
                    return Time.FromDateTime(loader.GetDateTime());
                }
                catch
                {
                    return Time.StartOfDay;
                }
            }

            public void SaveTo(Time value, IValueSaver saver)
            {
                if (ReferenceEquals(value, null))
                    saver.SaveNull();
                else
                {
                    if (value.TotalSeconds < 0)
                    {
                        var y = saver as DateTimeCheckFilterItemSaver;
                        if (y != null)
                        {
                            y.IvalidTime();
                        }
                    }
                    saver.SaveDateTime(DateTime.MinValue.AddSeconds(Math.Max(0, value.TotalSeconds)));
                }
            }
        }

        internal override DisplayTextProvider<Date> _CreateDisplayTextProvider(string format, string range, string nullDisplayText)
        {
            var x = DateFormat.Create(format);
            return new NumericDisplayTextProvider<Date>(x, range, x, nullDisplayText);
        }

        internal override Type GetBasicType()
        {
            return typeof(System.DateTime);
        }


        internal override Date GetDefaultValueInsteadOfNullWhenNoNullIsAllowed()
        {
            return Date.Empty;
        }


        internal override void CropAndSendTo(object value, Action<Date> to)
        {
            Date n;
            if (Date.TryCast(value, out n))
            {
                to(_CropValue(n, false));
            }
        }
        internal static void SaveDateToDb(Date d, IValueSaver db)
        {
            _defaultStorage.SaveTo(d, db);
        }

        static IColumnStorageSrategy<Date> _defaultStorage = new StringDateStorage();

        internal override IColumnStorageSrategy<Date> _getDefaultStorage()
        {
            return _defaultStorage;
        }

        public FilterBase IsEqualTo(int year, int month, int day)
        {
            return base.IsEqualTo(new Date(year, month, day));
        }
        public FilterBase IsGreaterOrEqualTo(int year, int month, int day)
        {
            return base.IsGreaterOrEqualTo(new Date(year, month, day));
        }
        public FilterBase IsLessOrEqualTo(int year, int month, int day)
        {
            return base.IsLessOrEqualTo(new Date(year, month, day));
        }
        public FilterBase IsGreaterThan(int year, int month, int day)
        {
            return base.IsGreaterThan(new Date(year, month, day));
        }
        public FilterBase IsLessThan(int year, int month, int day)
        {
            return base.IsLessThan(new Date(year, month, day));
        }





        internal override Date _CropValue(Date value, bool fromDB)
        {
            return value;
        }



        public Date AddDays(int days)
        {
            return Value.AddDays(days);
        }

        public Date AddMonths(int months)
        {
            return Value.AddMonths(months);
        }

        public Date AddYears(int years)
        {
            return Value.AddYears(years);
        }

        public Date BeginningOfMonth
        {
            get { return Value.BeginningOfMonth; }
        }

        public Date BeginningOfYear
        {
            get { return Value.BeginningOfYear; }
        }

        public int Day
        {
            get { return Value.Day; }
        }

        public DayOfWeek DayOfWeek
        {
            get { return Value.DayOfWeek; }
        }

        public Date EndOfMonth
        {
            get { return Value.EndOfMonth; }
        }

        public Date EndOfYear
        {
            get { return Value.EndOfYear; }
        }

        public int Month
        {
            get { return Value.Month; }
        }

        public DateTime ToDateTime()
        {
            return Value.ToDateTime();
        }

        public int Year
        {
            get { return Value.Year; }
        }

        public void AddDeltaOf(Func<Number> expression)
        {
            this._taskFlowRunner.AddDeltaOf(this, y => Value += y, expression);
        }
    }
}
namespace Firefly.Box.Data.Storage
{
    public class StringDateStorage : IColumnStorageSrategy<Date>
    {
        public Date LoadFrom(IValueLoader loader)
        {
            if (loader.IsNull())
                return null;
            var s = loader.GetString();
            if (s.Length > 7 && s[7] == ' ')
                s = s.TrimEnd();
            return Date.Parse(s, "YYYYMMDD");
        }

        public void SaveTo(Date value, IValueSaver saver)
        {
            if (value == null)
                saver.SaveNull();
            else

                saver.SaveAnsiString(Date.ToString(value, "YYYYMMDD"), 8, true);
        }
    }
}