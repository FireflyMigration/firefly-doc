using System;
using System.Globalization;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Testing;
using WizardOfOz.Witch;
using WizardOfOz.Witch.Types;

namespace Firefly.Box
{
    /// <summary>
    /// This class represents all the functionality concerning dates.
    /// </summary>
    /// <remarks>
    /// The Date value type represents dates with values ranging from January 1, 0001 Anno Domini (Common Era) through December 31, 9999 A.D. (C.E.) 
    /// A date could also accept null values, and the <see cref="Empty"/> value.<br/>
    /// Arithmatic operations can be done on dates, to add or subtract days to them.
    /// Subtracting one date from another, will return the number of days in between.
    /// </remarks>
    public class Date : DataTypeBase, DataType
    {
        static Date()
        {

        }
        bool DataType.IsSpecialNullValue()
        {
            return IsSpecialNullInstance();
        }
        protected virtual bool IsSpecialNullInstance()
        {
            return false;
        }

        public static bool EnableJapaneseEraInFormat { get; set; }

        static DateTimeFormatInfo _dateTimeFormatInfo = DateTimeFormatInfo.InvariantInfo;
        public static DateTimeFormatInfo DateTimeFormatInfo { get { return _dateTimeFormatInfo; } set { _dateTimeFormatInfo = value; } }
        static ContextAndSharedValue<char> _dateSeparator = new ContextAndSharedValue<char>(DateTimeFormatInfo.CurrentInfo.DateSeparator[0]);
        public static ContextAndSharedValue<char> DateSeparator { get { return _dateSeparator; } }
        [Obsolete("Had spelling mistake, use DateSeparator instead")]
        public static ContextAndSharedValue<char> DateSeperator { get { return _dateSeparator; } }

        static int _twoDigitYearMax = -1;
        public static int TwoDigitYearMax
        {
            get
            {
                if (_twoDigitYearMax == -1)
                    return System.Globalization.CultureInfo.CurrentCulture.Calendar.TwoDigitYearMax;
                return _twoDigitYearMax;
            }
            set
            {
                _twoDigitYearMax = value;
            }
        }
        long _value;
        internal override DataType GetDataType()
        {
            return this;
        }
        public static implicit operator DateTime(Date d)
        {
            return d.ToDateTime();
        }
        public static implicit operator Date(DateTime d)
        {
            return FromDateTime(d);
        }

        public override int CompareTo(object obj)
        {
            Date d = obj as Date;
            if (d != null)
                return _value.CompareTo(d._value);
            else
                throw new ArgumentException(string.Format("Should be of type {0}", typeof(Date)));
        }

        public override string ToString(string format)
        {
            try
            {
                return DateFormat.Create(format).ToString(this);
            }
            catch (Exception e)
            {
                throw new Exception(
                    "Failed to fomat date: " + _value.ToString() + " with format: (" + format + "). The problem was: " +
                    e.Message, e);
            }
        }


        object DataType.ConvertTo(Type type)
        {
            if (type == typeof(DateTime))
                return ToDateTime();
            throw new Error.DidNotAnticipateThis();
        }
        void DataType.DisplayOn(DataDisplayer display, string usingThisFormat)
        {
            DateFormat.Create(usingThisFormat).DisplayOn(display, this, false, "");
        }

        bool DataType.AreYouAnInputRangeThatFits(DataType data, bool secondPass, bool forListSource)
        {
            return CompareTo(data) == 0;
        }

        internal Date(long numberDate)
        {
            _value = numberDate;
        }
        public Date() : this(0) { }


        public static Date operator +(Date date, Number days)
        {
            if (object.ReferenceEquals(date, null) || object.ReferenceEquals(days, null))
                return null;
            return new Date(date._value + days);
        }
        public static Date operator +(Number days, Date date)
        {
            if (object.ReferenceEquals(date, null) || object.ReferenceEquals(days, null))
                return null;
            return new Date(date._value + days);
        }

        public static Date operator -(Date date, Number days)
        {
            if (object.ReferenceEquals(date, null) || object.ReferenceEquals(days, null))
                return null;
            return new Date(date._value - days);
        }

        public static Number operator -(Date a, Date b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a._value - b._value;
        }
        public static bool operator ==(Date a, Date b)
        {
            return Comparer.Equal(a, b);

        }
        public static bool operator !=(Date a, Date b)
        {
            return !Comparer.Equal(a, b);
        }
        
        public static Bool operator >(Date a, Date b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return Comparer.Compare(a, b) > 0;
        }
        public static Bool operator <(Date a, Date b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return Comparer.Compare(a, b) < 0;
        }
        public static Bool operator >=(Date a, Date b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return Comparer.Compare(a, b) >= 0;
        }
        public static Bool operator <=(Date a, Date b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return Comparer.Compare(a, b) <= 0;
        }

        /// <summary>
        /// Converts a <this/> to <see cref="DateTime"/>
        /// </summary>
        public DateTime ToDateTime()
        {
            if (_value == 0)
                return new DateTime(1901, 1, 1);
                //throw new InvalidOperationException("Can't convert empty date to DateTime");
            var y = _value % 3652425;
            if (y > 3652059)
                y -= 3652059;
            return new DateTime().AddDays(y - 1);

            //System.DateTime result = new DateTime(1901, 1, 1, 0, 0, 0, 0);
            //result = result.AddDays(Math.Max(0,_value - 693961));
        }

        static readonly Date _empty = new Date(0);
        /// <summary>
        /// Represents an empty <this/>
        /// </summary>
        public static Date Empty { get { return _empty; } }

        static System.DateTime baseDate = new System.DateTime(1901, 1, 1);
        /// <summary>
        /// Converts a <see cref="DateTime"/> to a <this/>.
        /// </summary>
        /// <param name="date"></param>
        /// <returns></returns>
        public static Date FromDateTime(System.DateTime date)
        {
            return new Date(date.Year, date.Month, date.Day);
        }
        public static void Log(string name, string s)
        {
        }



        /// <summary>
        /// Return the current date
        /// </summary>
        public static Date Now
        {
            get
            {
                return FromDateTime(DateTime.Now);
            }
        }
        /// <summary>
        /// Creates a Date based on the <paramref name="year"/>, <paramref name="month"/> and <paramref name="day"/>
        /// </summary>
        /// <param name="year"></param>
        /// <param name="month"></param>
        /// <param name="day"></param>
        public Date(int year, int month, int day)
        {
            if (year == 0)
            {
                _value = 0;
                return;
            }
            try
            {
                if (year >= 1 && year <= 9999 && month >= 1 && month <= 12)
                {
                    int[] days = IsLeapYear(year) ? DaysToMonth366 : DaysToMonth365;
                    if (day >= 1 && day <= days[month] - days[month - 1])
                    {
                        int y = year - 1;
                        _value = y * 365 + y / 4 - y / 100 + y / 400 + days[month - 1] + day;

                    }
                }

            }
            catch { _value = 0; }
        }
        static bool IsLeapYear(int year)
        {
            return year % 4 == 0 && (year % 100 != 0 || year % 400 == 0);
        }
        private static readonly int[] DaysToMonth365 = {
            0, 31, 59, 90, 120, 151, 181, 212, 243, 273, 304, 334, 365};
        private static readonly int[] DaysToMonth366 = {
            0, 31, 60, 91, 121, 152, 182, 213, 244, 274, 305, 335, 366};


        [DataTypeBase.ToStringDoc]
        public static string ToString(Date date, string format)
        {
            return DateFormat.Create(format).ToString(date);
        }
        /// <summary>
        /// Add the specified years to the <this/>
        /// </summary>
        /// <param name="years">the number of years to add</param>
        /// <returns>the <this/> result after adding the years</returns>
        /// <remarks>
        /// Years cannot be added the Date.<see cref="Empty"/> value.
        /// </remarks>
        public Date AddYears(int years)
        {
            if (_value == 0)
                throw new InvalidOperationException("Adding years is not allowed for empty date");
            DateTime d = ToDateTime();
            d = d.AddYears(years);
            return FromDateTime(d);
        }
        /// <summary>
        /// Add the specified months to the <this/>
        /// </summary>
        /// <param name="months">the number of months to add</param>
        /// <returns>the <this/> result after adding the months</returns>
        /// <remarks>
        /// Months cannot be added the Date.<see cref="Empty"/> value.
        /// </remarks>
        public Date AddMonths(int months)
        {
            if (_value == 0)
                throw new InvalidOperationException("Adding months is not allowed for empty date");
            DateTime d = ToDateTime();
            d = d.AddMonths(months);
            return FromDateTime(d);
        }
        /// <summary>
        /// Add the specified days to the <this/>
        /// </summary>
        /// <param name="days">the number of days to add</param>
        /// <returns>the <this/> result after adding the days</returns>

        public Date AddDays(int days)
        {
            return new Date(Math.Max((long)0, _value + days));
        }
        delegate DateTime DoInDateAndReturnDate(DateTime d);
        Date DoOnDateResultDate(DoInDateAndReturnDate d)
        {
            if (_value == 0)
                return Date.Empty;
            return Date.FromDateTime(d(ToDateTime()));
        }

        Number DoOnDate(Func<DateTime, Number> d)
        {
            if (_value <= 0)
                return 0;
            return d(ToDateTime());
        }

        public System.DayOfWeek DayOfWeek
        {
            get
            {

                if (_value == 0)
                {
                    int i = -1;
                    return (System.DayOfWeek)i;
                }
                return ToDateTime().DayOfWeek;

            }
        }
        /// <summary>
        /// Returns a <this/> representing the first day of the month of the <this/>
        /// </summary>
        public Date BeginningOfMonth
        {
            get { return DoOnDateResultDate(delegate (DateTime d) { return d.AddDays(-d.Day + 1); }); }
        }
        /// <summary>
        /// Returns a <this/> representing the first day of the year of the <this/>
        /// </summary>
        public Date BeginningOfYear
        {
            get { return new Date(Year, 1, 1); }
        }
        /// <summary>
        /// Returns a <this/> representing the last day of the month of the <this/>
        /// </summary>
        public Date EndOfMonth
        {
            get
            {
                return DoOnDateResultDate(delegate (DateTime d)
                                              {
                                                  if (d.Year == 9999 && d.Month == 12)
                                                      return new DateTime(9999, 12, 31);
                                                  return d.AddMonths(1).AddDays(-d.AddMonths(1).Day);
                                              });
            }
        }
        /// <summary>
        /// Returns a <this/> representing the last day of the year of the <this/>
        /// </summary>
        public Date EndOfYear
        {
            get { return new Date(Year + 1, 1, 1) - 1; }
        }
        /// <summary>
        /// Gets the year component of the date represented by this instance.
        /// </summary>
        public int Year
        {
            get { return DoOnDate(delegate (DateTime d) { return d.Year; }); }
        }
        /// <summary>
        /// Gets the day of the month represented by this instance.
        /// </summary>
        public int Day
        {
            get { return DoOnDate(delegate (DateTime d) { return d.Day; }); }
        }
        /// <summary>
        /// Gets the month component of the date represented by this instance.
        /// </summary>
        public int Month
        {
            get { return DoOnDate(delegate (DateTime d) { return d.Month; }); }
        }

        [Doc.Parse]
        public static Date Parse(string date, string format)
        {
            return DateFormat.Create(format).Parse(date);
        }
        [Doc.Parse]
        public static Date Parse(string date, string format, bool throwInvalidDateException)
        {
            return DateFormat.Create(format).Parse(date, throwInvalidDateException);
        }
        [Doc.Cast]
        public static Date Cast(object o)
        {
            Date result;
            if (TryCast(o, out result))
                return result;
            if (o is Text) o = ((Text)o).ToString();
            string s = o as string;
            if (s == null || s.Length != 8) throw new Exception("Unknown date data");
            if (s == "00000000") return Date.Empty;
            return FromDateTime(new DateTime(
                                    int.Parse(s.Substring(0, 4)),
                                    int.Parse(s.Substring(4, 2)),
                                    int.Parse(s.Substring(6, 2))));
        }
        [Doc.TryCast]
        public static bool TryCast(object o, out Date result)
        {
            if (o == null || DBNull.Value.Equals(o))
            {
                result = null;
                return true;
            }
            if (o is DateTime)
            {
                result = FromDateTime((DateTime)o);
                return true;
            }
            if (o is Date)
            {
                result = o as Date;
                return true;
            }
            if (o is TypedColumnBase<Date>)
            {
                result = ((TypedColumnBase<Date>)o).Value;
                return true;
            }
            result = null;
            return false;
        }




        public static string ContextDefaultFormat
        {
            get { return DateFormat.ContextDefautFormat; }
            set { DateFormat.ContextDefautFormat = value; DateFormat.ClearCache(); }
        }

        public static string SharedDefaultFormat
        {
            get { return DateFormat.SharedDefaultFormat; }
            set
            {
                DateFormat.SharedDefaultFormat = value;
                DateFormat.ClearCache();

            }
        }


        public override string ToString()
        {
            return ToString("");
        }
        public override bool Equals(object obj)
        {
            Date b = obj as Date;
            if (object.ReferenceEquals(b, null))
                if (!Date.TryCast(obj, out b))
                    return false;
                else if (ReferenceEquals(b, null))
                    return false;
            return _value == b._value;

        }
        public override int GetHashCode()
        {
            return _value.GetHashCode();
        }

        internal static Date FromInt32(int value)
        {
            return new Date(value);
        }
        public static bool IsNullOrEmpty(Date d)
        {
            return d == null || d == Empty;
        }



    }


}

