using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch.Types;

namespace Firefly.Box
{
    /// <summary>
    /// This class represents all the functionality concerning time.
    /// </summary>
    /// <remarks>
    /// The time is stored as the total seconds from 00:00:00
    /// </remarks>
    public class Time : DataTypeBase, DataType
    {
        bool DataType.IsSpecialNullValue()
        {
            return IsSpecialNullInstance();
        }
        protected virtual bool IsSpecialNullInstance()
        {
            return false;
        }
        /// <summary>
        /// Adds the current <this/> to the <paramref name="dateTime"/>. 

        /// </summary>
        /// <param name="dateTime">The original DateTime</param>
        /// <returns>The result DateTime</returns>
        /// <remarks>
        /// Used to associate a <this/> with a <see cref="DateTime"/></remarks>
        public System.DateTime AddToDateTime(System.DateTime dateTime)
        {
            return dateTime.AddSeconds(_value);
        }
        /// <summary>
        /// Creates a Time based on the <paramref name="hours"/>, <paramref name="minutes"/> and <paramref name="seconds"/>
        /// </summary>
        /// <param name="hours"></param>
        /// <param name="minutes"></param>
        /// <param name="seconds"></param>
        /// <returns>returns the new created date</returns>
        public Time(int hours, int minutes, int seconds)
        {
            _value = hours * 3600 + minutes * 60 + seconds;
        }
        /// <summary>
        /// Add the specified hours to the <this/>
        /// </summary>
        /// <param name="hours">the number of hours to add</param>
        /// <returns>the <this/> result after adding the hours</returns>
        public Time AddHours(double hours)
        {
            return new Time(_value + (int)(hours * 3600));
        }
        /// <summary>
        /// Add the specified minutes to the <this/>
        /// </summary>
        /// <param name="minutes">the number of minutes to add</param>
        /// <returns>the <this/> result after adding the minutes</returns>
        public Time AddMinutes(double minutes)
        {
            return new Time(_value + (int)(minutes * 60));
        }
        /// <summary>
        /// Add the specified seconds to the <this/>
        /// </summary>
        /// <param name="seconds">the number of seconds to add</param>
        /// <returns>the <this/> result after adding the seconds</returns>
        public Time AddSeconds(Number seconds)
        {
            return new Time(_value + seconds.Round());
        }
        /// <summary>
        /// Extracts the <this/> from a <see cref="DateTime"/>.
        /// </summary>
        /// <param name="date">The <returntype/> from which to extract the <this/></param>
        /// <returns>The <this/> extracted from the <see cref="DateTime"/></returns>
        public static Time FromDateTime(System.DateTime date)
        {
            return new Time((long)date.TimeOfDay.TotalSeconds);
        }
        /// <summary>
        /// Return the current time
        /// </summary>
        public static Time Now
        {
            get { return FromDateTime(DateTime.Now); }
        }
        [Doc.Cast]
        public static Time Cast(object basedOn)
        {
            Time result;
            if (TryCast(basedOn, out result))
            {
                return result;
            }
            throw new InvalidCastException(string.Format("Can't convert {0} of type {1} to Time", basedOn, basedOn.GetType()));
        }
        public static bool TryCast(object o, out Time result)
        {
            if (o is DateTime)
            {
                result = FromDateTime((DateTime)o);
                return true;
            }
            if (o is TimeSpan)
            {
                result = (TimeSpan)o;
                return true;
            }
            if (o is Time)
            {
                result = o as Time;
                return true;
            }
            if (o is TypedColumnBase<Time>)
            {
                result = ((TypedColumnBase<Time>)o).Value;
                return true;
            }

            result = Time.StartOfDay;
            return false;
        }


        [Doc.PropertyDocumentation]
        public int Hour
        {
            get { return Value / 3600; }
        }
        [Doc.PropertyDocumentation]
        public int Minute
        {
            get
            {
                int result = Value / 60;
                return result % 60;
            }
        }

        const long MaxTime = int.MaxValue - int.MaxValue % 360000;
        [Doc.PropertyDocumentation]
        public int Second
        {
            get
            {
                int result = Value % 60;
                return result;
            }
        }

        [Doc.Parse]
        public static Time Parse(string source, string format)
        {
            var f = TimeFormat.Create(format);

            return f.Parse(source);

        }
        [DataTypeBase.ToStringDoc]
        public static string ToString(Time time, string format)
        {
            return TimeFormat.Create(format).ToString(time);
        }

        long _value;
        int Value { get { return (int) (_value % MaxTime); } }
        /// <summary>
        /// Get's the total seconds from 00:00:00 and this <this/>
        /// </summary>
        public long TotalSeconds
        {
            get { return _value; }
        }

        public Time()
        {
            _value = 0;
        }

        internal Time(long totalSeconds)
        {
            _value = totalSeconds;
        }

        internal override DataType GetDataType()
        {
            return this;
        }


        object DataType.ConvertTo(Type type)
        {
            throw new NotImplementedException();
        }



        void DataType.DisplayOn(DataDisplayer display, string usingThisFormat)
        {
            TimeFormat.Create(usingThisFormat).DisplayOn(display, this, false, "");
        }

        bool DataType.AreYouAnInputRangeThatFits(DataType data, bool secondPass, bool forListSource)
        {
            return CompareTo(data) == 0;
        }

        public override int CompareTo(object obj)
        {
            Time t = obj as Time;
            if (t != null)
                return _value.CompareTo(t._value);
            else
                throw new ArgumentException();
        }

        public override string ToString(string format)
        {
            return TimeFormat.Create(format).ToString(this);
        }

        public static bool operator ==(Time a, Time b)
        {
            return Comparer.Equal(a, b);
        }
        public static bool operator !=(Time a, Time b)
        {
            return !Comparer.Equal(a, b);
        }
        public static Bool operator <=(Time a, Time b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return Comparer.Compare(a, b) <= 0;
        }
        public static Bool operator >=(Time a, Time b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null) )
                return null;
            return Comparer.Compare(a, b) >= 0;
        }
        public static Bool operator <(Time a, Time b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return Comparer.Compare(a, b) < 0;
        }
        public static Bool operator >(Time a, Time b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return Comparer.Compare(a, b) > 0;
        }


        public static Time operator +(Time time, Number seconds)
        {
            if (object.ReferenceEquals(seconds, null) || object.ReferenceEquals(time, null))
                return null;
            return new Time(time._value + seconds.Round());
        }
        public static Time operator +(Number seconds, Time time)
        {
            if (object.ReferenceEquals(seconds, null) || object.ReferenceEquals(time, null))
                return null;
            return new Time(time._value + seconds.Round());
        }
        public static Time operator +(Time a, Time b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return new Time(a._value + b._value);
        }

        public static Time operator -(Time time, Number seconds)
        {
            if (object.ReferenceEquals(seconds, null) || object.ReferenceEquals(time, null))
                return null;
            return new Time(time._value - seconds.Round());
        }

        public static Time operator -(Time a, Time b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return new Time(a._value - b._value);
        }


        public override bool Equals(object obj)
        {
            Time b = obj as Time;
            if (object.ReferenceEquals(b, null))
                if (!Time.TryCast(obj, out b))
                    return false;
            return _value == b._value;
        }
        public override int GetHashCode()
        {
            return _value.GetHashCode();
        }
        public override string ToString()
        {
            return ToString("");
        }

        static Time _startOfDay = new Time(0);
        /// <summary>
        /// Represents the hour 00:00:00
        /// </summary>
        public static Time StartOfDay { get { return _startOfDay; } }
        public static bool IsNullOrStartOfDay(Time t)
        {
            return t == null || t == StartOfDay;
        }

        public static implicit operator TimeSpan(Time d)
        {
            return new TimeSpan(d.TotalSeconds* TimeSpan.TicksPerSecond);
        }
        public static implicit operator Time(TimeSpan d)
        {
            return new Time((int)d.TotalSeconds);
        }
    }
}