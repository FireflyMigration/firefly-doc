using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.Testing;
using WizardOfOz.Witch;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;

namespace Firefly.Box
{
    /// <summary>
    /// The basic numeric type. supports integer values as well as decimal values. 
    /// </summary>
    /// <remarks>It has one important oddness, When divided by 0 – it'll return 0.</remarks>
    [DebuggerDisplay(("{ToDecimal()}"))]
    [System.ComponentModel.TypeConverter(typeof(Number.TypeConverter))]
    public abstract partial class Number : DataTypeBase, DataType
    {


        bool DataType.IsSpecialNullValue()
        {
            return IsSpecialNullInstance();
        }
        protected virtual bool IsSpecialNullInstance()
        {
            return false;
        }
        public class DecimalNumber : Number
        {
#if DEBUG
            public static int constructorCount = 0;
            int testContructorCountId = constructorCount++;
#endif

            [Obfuscation]
            decimal _val;
            public DecimalNumber(decimal number)
            {
                _val = number;
            }
            public DecimalNumber(double number)
            {
                if (number < 1000000000000000 && number > -1000000000000000)
                    _val = Convert.ToDecimal(number);
                else
                {
                    decimal result;
                    if (decimal.TryParse(number.ToString("R", CultureInfo.InvariantCulture), System.Globalization.NumberStyles.AllowDecimalPoint,
                                         CultureInfo.InvariantCulture, out result))
                        _val = result;
                    else
                        _val = Convert.ToDecimal(number);
                }

            }
            public DecimalNumber(long number)
            {
                _val = number;
            }
            const decimal IntMinValue = int.MinValue, IntMaxValue = int.MaxValue;
            internal override void SaveAsInt(IValueSaver saver)
            {
                if (_val < IntMinValue || _val > IntMaxValue)
                    saver.SaveDecimal(_val, 20, 0);
                else
                    saver.SaveInt((int)_val);
            }

            internal override string ToNumberString()
            {
                return _val.ToString(CultureInfo.InvariantCulture).Replace('.', Number.DecimalSeparator.Value);
            }

            public override decimal ToDecimal()
            {
                return _val;
            }

            internal override bool IsZero()
            {
                return _val == decimal.Zero;
            }

            internal override Number PlusOne()
            {
                return new DecimalNumber(_val + 1);
            }

            internal override bool Equals(Number b)
            {
                if (ReferenceEquals(b, null))
                    return false;
                return b.Equals(_val);
            }

            internal override bool Equals(int b)
            {
                return _val.Equals(b);
            }

            internal override bool Equals(decimal b)
            {
                return _val.Equals(b);
            }

            internal override bool OpGreaterOrEqual(Number b)
            {
                return b.OpGreaterOrEqualReverse(_val);
            }

            internal override bool OpGreaterOrEqualReverse(int a)
            {
                return a >= _val;
            }

            internal override bool OpGreaterOrEqualReverse(decimal a)
            {
                return a >= _val;
            }

            internal override bool OpLessOrEqual(Number b)
            {
                return b.OpLessOrEqualReverse(_val);
            }

            internal override bool OpLessOrEqualReverse(int a)
            {
                return a <= _val;
            }

            internal override bool OpLessOrEqualReverse(decimal a)
            {
                return a <= _val;
            }

            internal override bool OpGreater(Number b)
            {
                return b.OpGreaterReverse(_val);
            }

            internal override bool OpGreaterReverse(int a)
            {
                return a > _val;
            }

            internal override bool OpGreaterReverse(decimal a)
            {
                return a > _val;
            }

            internal override bool OpLess(Number b)
            {
                return b.OpLessReverse(_val);
            }

            internal override bool OpLessReverse(int a)
            {
                return a < _val;
            }

            internal override bool OpLessReverse(decimal a)
            {
                return a < _val;
            }

            internal override int ToInt32()
            {
                return Convert.ToInt32(_val);
            }

            internal override short ToInt16()
            {
                return Convert.ToInt16(_val);
            }

            internal override int CompareTo(Number val)
            {
                return val.CompareToReversed(_val);
            }

            internal override int CompareToReversed(decimal val)
            {
                return val.CompareTo(_val);
            }

            internal override int CompareToReversed(int val)
            {
                return ((decimal)val).CompareTo(_val);
            }

            internal override Number Round(int decimalDigits)
            {
                return new DecimalNumber(System.Math.Round(_val, decimalDigits, MidpointRounding.AwayFromZero));
            }

            internal override void GetPrecisionAndScale(out byte p, out byte s)
            {
                string str = Math.Abs(_val).ToString(CultureInfo.InvariantCulture);
                int decimalPosition = str.IndexOf(".");
                if (decimalPosition < 0)
                {
                    s = 0;
                    p = (byte)str.Length;
                }
                else
                {
                    int length = str.Length;
                    p = (byte)(length - 1);
                    s = (byte)(length - decimalPosition - 1);
                }
            }

            internal override void SaveTo(IValueSaver saver)
            {


                if (_val < int.MaxValue && _val > int.MinValue && (int)_val == _val)
                {
                    saver.SaveInt((int)_val);
                }
                else
                {
                    byte p, s;
                    GetPrecisionAndScale(out p, out s);
                    saver.SaveDecimal(_val, p, s);
                }
            }

            internal override Number Floor()
            {
                return decimal.Floor(_val);
            }

            internal override Number Crop(bool fromDb, int decimalDigits)
            {

                return Round(decimalDigits);
            }


            public override int GetHashCode()
            {
                return _val.GetHashCode();
            }

            internal override long ToLong()
            {
                return (long)_val;
            }
        }
        public class IntNumber : Number
        {
            int _val;
            public IntNumber(int val)
            {
                _val = val;
            }
            public override int GetHashCode()
            {
                return ToDecimal().GetHashCode();
            }
            internal override long ToLong()
            {
                return _val;
            }

            public override decimal ToDecimal()
            {
                return _val;
            }

            internal override bool IsZero()
            {
                return _val == 0;
            }
            internal override int CompareTo(Number val)
            {
                return val.CompareToReversed(_val);
            }

            internal override int CompareToReversed(decimal val)
            {
                return val.CompareTo(_val);
            }

            internal override int CompareToReversed(int val)
            {
                return val.CompareTo(_val);
            }

            internal override Number PlusOne()
            {
                return new IntNumber(_val + 1);
            }

            internal override bool Equals(Number b)
            {
                if (ReferenceEquals(b, null))
                    return false;
                return b.Equals(_val);
            }

            internal override bool Equals(int b)
            {
                return b.Equals(_val);
            }

            internal override bool Equals(decimal b)
            {
                return b.Equals(_val);
            }
            internal override bool OpGreaterOrEqual(Number b)
            {
                return b.OpGreaterOrEqualReverse(_val);
            }

            internal override bool OpGreaterOrEqualReverse(int a)
            {
                return a >= _val;
            }

            internal override bool OpGreaterOrEqualReverse(decimal a)
            {
                return a >= _val;
            }

            internal override bool OpLessOrEqual(Number b)
            {
                return b.OpLessOrEqualReverse(_val);
            }

            internal override bool OpLessOrEqualReverse(int a)
            {
                return a <= _val;
            }

            internal override bool OpLessOrEqualReverse(decimal a)
            {
                return a <= _val;
            }

            internal override bool OpGreater(Number b)
            {
                return b.OpGreaterReverse(_val);
            }

            internal override bool OpGreaterReverse(int a)
            {
                return a > _val;
            }

            internal override bool OpGreaterReverse(decimal a)
            {
                return a > _val;
            }

            internal override bool OpLess(Number b)
            {
                return b.OpLessReverse(_val);
            }

            internal override bool OpLessReverse(int a)
            {
                return a < _val;
            }

            internal override bool OpLessReverse(decimal a)
            {
                return a < _val;
            }
            internal override int ToInt32()
            {
                return _val;
            }

            internal override short ToInt16()
            {
                return Convert.ToInt16(_val);
            }

            internal override Number Round(int decimalDigits)
            {
                return this;
            }

            internal override void GetPrecisionAndScale(out byte p, out byte s)
            {
                string str = Math.Abs(_val).ToString(CultureInfo.InvariantCulture);
                s = 0;
                p = (byte)str.Length;

            }

            internal override void SaveTo(IValueSaver saver)
            {
                saver.SaveInt(_val);
            }

            internal override Number Floor()
            {
                return this;
            }

            internal override Number Crop(bool fromDb, int decimalDigits)
            {
                return this;
            }

            internal override void SaveAsInt(IValueSaver saver)
            {
                saver.SaveInt(_val);
            }

            internal override string ToNumberString()
            {
                return _val.ToString(CultureInfo.InvariantCulture);
            }
        }

        static Number()
        {
            var nf = System.Globalization.CultureInfo.CurrentCulture.NumberFormat;
            _decimalSeparator = new ContextAndSharedValue<char>(nf.NumberDecimalSeparator[0]);
            _groupSeparator = new ContextAndSharedValue<char>(nf.NumberGroupSeparator[0]);

        }
        public static bool TruncateMathTo18Digits { get; set; }

        internal Number()
        {
        }

        static ContextAndSharedValue<char> _decimalSeparator, _groupSeparator;

        public static ContextAndSharedValue<char> DecimalSeparator
        {
            get { return _decimalSeparator; }
        }
        [Obsolete("Had spelling mistake, use DecimalSeparator")]
        public static ContextAndSharedValue<char> DecimalSeperator
        {
            get { return _decimalSeparator; }
        }

        static ContextAndSharedValue<bool> _replacePeriodWithDecimalSeparator = new ContextAndSharedValue<bool>(false);
        public static ContextAndSharedValue<bool> ReplacePeriodWithDecimalSeparatorOnUserInput
        {
            get { return _replacePeriodWithDecimalSeparator; }

        }
        [Obsolete("Had a spelling mistake, use ReplacePeriodWithDecimalSeparatorOnUserInput")]
        public static ContextAndSharedValue<bool> ReplacePeriodWithDecimalSeperatorOnUserInput
        {
            get { return _replacePeriodWithDecimalSeparator; }

        }

        public static ContextAndSharedValue<char> GroupSeparator
        {
            get { return _groupSeparator; }
        }
        [Obsolete("Had spelling mistake, use GroupSeparator instead")]
        public static ContextAndSharedValue<char> GroupSeperator
        {
            get { return _groupSeparator; }
        }
        class TypeConverter : System.ComponentModel.TypeConverter
        {
            public override bool CanConvertFrom(System.ComponentModel.ITypeDescriptorContext context, Type sourceType)
            {
                return IsNumberType(sourceType);
            }
            static bool IsNumberType(Type type)
            {
                return
                    type == typeof(decimal) ||
                    type == typeof(double) ||
                    type == typeof(int) ||
                    type == typeof(long) ||
                    type == typeof(float);
            }
            public override bool CanConvertTo(System.ComponentModel.ITypeDescriptorContext context, Type destinationType)
            {
                return IsNumberType(destinationType);
            }
            public override object ConvertFrom(System.ComponentModel.ITypeDescriptorContext context,
                                               System.Globalization.CultureInfo culture, object value)
            {
                return Number.Cast(value);
            }
            public override object ConvertTo(System.ComponentModel.ITypeDescriptorContext context,
                                             System.Globalization.CultureInfo culture, object value, Type destinationType)
            {
                if (destinationType == typeof(decimal))
                    return (decimal)value;
                if (destinationType == typeof(double))
                    return (double)value;
                if (destinationType == typeof(int))
                    return (int)value;
                if (destinationType == typeof(float))
                    return (double)value;
                if (destinationType == typeof(long))
                    return (long)value;
                return base.ConvertTo(context, culture, value, destinationType);
            }
        }


        object DataType.ConvertTo(Type type)
        {
            if (type == typeof(decimal))
                return (decimal)this;
            if (type == typeof(int))
                return (int)this;
            if (type == typeof(long))
                return (long)this;
            if (type == typeof(double))
                return (double)this;
            return this;

        }

        void DataType.DisplayOn(DataDisplayer display, string usingThisFormat)
        {
            NumericFormatClass.Create(usingThisFormat).DisplayOn(display, this, false, "");
        }



        /// <summary>
        /// Return the value as a <see cref="decimal"/>
        /// </summary>
        /// <returns></returns>
        public abstract decimal ToDecimal();
        internal abstract long ToLong();

        public static Number operator *(Number a, Number b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null)) return null;
            return a.ToDecimal() * b.ToDecimal();
        }

        public static Number operator /(Number a, Number b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null)) return null;
            if (b.IsZero()) return 0;
            var r = a.ToDecimal() / b.ToDecimal();

            if (!TruncateMathTo18Digits)
                return r;
            var x = r.ToString(CultureInfo.InvariantCulture).ToCharArray();
            var z = 0;
            bool happened = false;
            for (int i = 0; i < x.Length; i++)
            {
                if (x[i] != '.' && x[i] != '-')
                    z++;
                if (z > 17 && x[i] != '0')
                {
                    x[i] = '0';
                    happened = true;
                }
            }
            if (!happened)
                return r;
            return decimal.Parse(new string(x), CultureInfo.InvariantCulture);

        }

        internal abstract bool IsZero();

        public static Number operator -(Number a, Number b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null)) return null;
            return new DecimalNumber(a.ToDecimal() - b.ToDecimal());
        }
        public static Number operator +(Number a, Number b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null)) return null;

            return new DecimalNumber(a.ToDecimal() + b.ToDecimal());
        }

        public static Number operator -(Number a)
        {
            return a * -1;
        }
        public static Number operator +(Number a)
        {
            return a;
        }

        public static Number operator --(Number a)
        {
            return a - 1;
        }
        public static Number operator ++(Number a)
        {
            if (ReferenceEquals(a, null))
                return null;
            return a.PlusOne();
        }

        internal abstract Number PlusOne();


        public static bool operator ==(Number a, Number b)
        {
            if (ReferenceEquals(a, null))
                return ReferenceEquals(b, null);
            if (ReferenceEquals(b, null))
                return false;
            return a.Equals(b);
        }
        public static bool operator !=(Number a, Number b)
        {
            if (ReferenceEquals(a, null))
                return !ReferenceEquals(b, null);
            if (ReferenceEquals(b, null))
                return true;
            return !a.Equals(b);
        }

        internal abstract bool Equals(Number b);
        internal abstract bool Equals(int b);
        internal abstract bool Equals(decimal b);
        public static Bool operator >=(Number a, Number b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return a.OpGreaterOrEqual(b);
        }
        internal abstract bool OpGreaterOrEqual(Number b);
        internal abstract bool OpGreaterOrEqualReverse(int a);
        internal abstract bool OpGreaterOrEqualReverse(decimal a);
        public static Bool operator <=(Number a, Number b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return a.OpLessOrEqual(b);
        }

        internal abstract bool OpLessOrEqual(Number b);
        internal abstract bool OpLessOrEqualReverse(int a);
        internal abstract bool OpLessOrEqualReverse(decimal a);
        public static Bool operator >(Number a, Number b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return a.OpGreater(b);
        }
        internal abstract bool OpGreater(Number b);
        internal abstract bool OpGreaterReverse(int a);
        internal abstract bool OpGreaterReverse(decimal a);
        public static Bool operator <(Number a, Number b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return a.OpLess(b);
        }
        internal abstract bool OpLess(Number b);
        internal abstract bool OpLessReverse(int a);
        internal abstract bool OpLessReverse(decimal a);
        public static Number operator %(Number a, Number b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null)) return null;
            if (b == 0) return 0;
            return a.ToDecimal() % b.ToDecimal();
        }


        public static implicit operator float(Number n)
        {
            if (n == null)
                return 0;
            return (float)n.ToDecimal();
        }
        public static implicit operator Number(decimal i)
        {
            return new DecimalNumber(i);
        }
        public static implicit operator int(Number n)
        {
            if (n == null)
                return 0;
            return n.ToInt32();
        }

        internal abstract int ToInt32();


        public static implicit operator Number(int i)
        {
            return new IntNumber(i);
        }
        public static implicit operator short(Number n)
        {
            if (n == null)
                return 0;
            return n.ToInt16();
        }

        internal abstract short ToInt16();


        public static implicit operator Number(short i)
        {
            return new IntNumber(i);
        }
        public static implicit operator double(Number n)
        {
            return Convert.ToDouble(n.ToDecimal());
        }
        static double doubleZero = 0;
        public static implicit operator Number(double i)
        {
            if (i == doubleZero)
                return Number.Zero;
            return new DecimalNumber(i);
        }
        static long longZero = 0;
        public static implicit operator Number(long l)
        {
            if (l == longZero)
                return Number.Zero;
            return new DecimalNumber((decimal)l);
        }
        public static implicit operator long(Number n)
        {
            if (n == null)
                return 0;
            return (long)n.ToLong();
        }



        public static implicit operator Number(ulong l)
        {
            return new DecimalNumber((decimal)l);
        }
        public static implicit operator ulong(Number n)
        {
            if (n == null)
                return 0;
            return (ulong)n.ToDecimal();
        }
        static uint uintZero = 0;
        public static implicit operator Number(uint l)
        {
            if (l == uintZero)
                return Number.Zero;
            return new DecimalNumber((decimal)l);
        }
        public static implicit operator uint(Number n)
        {
            if (n == null)
                return 0;
            return (uint)n.ToDecimal();
        }
        public static implicit operator Number(ushort l)
        {
            return new IntNumber(l);
        }
        public static implicit operator ushort(Number n)
        {
            if (n == null)
                return 0;
            return (ushort)n.ToInt32();
        }
        public static implicit operator Number(byte l)
        {
            return new IntNumber(l);
        }
        public static implicit operator byte(Number n)
        {
            if (n == null)
                return 0;
            return (byte)n.ToInt32();
        }
        public static implicit operator decimal(Number n)
        {
            if (n == null)
                return 0;
            return n.ToDecimal();
        }
        public override bool Equals(object obj)
        {
            Number b = obj as Number;
            if (object.ReferenceEquals(b, null))
                if (!Number.TryCast(obj, out b))
                    return false;
            return ToDecimal() == b.ToDecimal();
        }

        public override string ToString()
        {
            return ToString("");
        }

        internal abstract int CompareTo(Number val);
        internal abstract int CompareToReversed(decimal val);
        internal abstract int CompareToReversed(int val);
        public override int CompareTo(object obj)
        {
            Number b;
            if (TryCast(obj, out b))
            {
                if (b != null)
                    return ToDecimal().CompareTo(b.ToDecimal());
                else
                    return -1;
            }
            else return ToDecimal().CompareTo(obj);
        }
        [Doc.Cast]
        public static Number Cast(object basedOn)
        {

            Number result;
            if (TryCast(basedOn, out result))
                return result;

            throw new InvalidCastException(string.Format("Can't convert {0} of type {1} to Number", basedOn, basedOn.GetType()));
        }
        [Doc.TryCast]
        public static bool TryCast(object basedOn, out Number n)
        {
            if (basedOn is System.Int16)
            {
                n = new IntNumber((System.Int16)basedOn);
                return true;
            }

            if (basedOn is int)
            {
                n = new IntNumber((int)basedOn);
                return true;
            }
            if (basedOn is decimal)
            {
                n = new DecimalNumber((decimal)basedOn);
                return true;
            }

            if (basedOn is Number)
            {
                n = ((Number)basedOn);
                return true;
            }
            if (DBNull.Value.Equals(basedOn) || basedOn == null)
            {
                n = null;
                return true;
            }
            if (basedOn is TypedColumnBase<Number>)
            {
                n = ((TypedColumnBase<Number>)basedOn).Value;
                return true;
            }

            if (basedOn is System.Single)
            {
                n = new DecimalNumber(Convert.ToDecimal((System.Single)basedOn));
                return true;
            }

            if (basedOn is System.Int64)
            {
                n = new DecimalNumber((System.Int64)basedOn);
                return true;
            }
            if (basedOn is double)
            {
                if (double.IsNaN((double)basedOn)||double.IsInfinity((double)basedOn))
                    n = Number.Zero;
                else
                    n = new DecimalNumber((double)basedOn);
                return true;
            }

            if (basedOn is byte)
            {
                n = new IntNumber((byte)basedOn);
                return true;
            }
            n = null;
            return false;

        }
        [Doc.Parse]
        public static Number Parse(string s)
        {
            return NumericFormatClass.Create("N").Parse(s);
        }
        [Doc.Parse]
        public static Number Parse(string text, string format)
        {
            return NumericFormatClass.Create(format).Parse(text);
        }
        public override string ToString(string format)
        {
            return NumericFormatClass.Create(format).ToString(this);
        }


        internal string ToDescriptiveString()
        {
            int value = ToInt32();
            string adition = "th";
            switch (value % 10)
            {
                case 1:
                    if (value % 100 != 11) adition = "st";
                    break;
                case 2:
                    if (value % 100 != 12) adition = "nd";
                    break;
                case 3:
                    if (value % 100 != 13) adition = "rd";
                    break;
            }
            return value + adition;
        }
        const string hebOnes = "אבגדהוזחט";
        const string hebTens = "יכלמנסעפצ";
        const string hebHundreds = "קרשת";
        static Dictionary<char, char> _finalLetters = new Dictionary<char, char>() {
            { 'פ','ף' },
            { 'צ','ץ' },
            { 'מ','ם' },
            { 'כ','ך' },
            { 'נ','ן' }

        };
        internal string ToHebrewString(bool includeGrashaim)
        {
            int value = ToInt32();


            if (value >= 1000) throw new Exception("Only Numbers under 1000 are currently handled");

            string result = "";
            while (value >= 400)
            {
                result += hebHundreds[3];
                value -= 400;
            }
            int ones = value % 10;
            int tens = (value / 10) % 10;
            int hundreds = value / 100;
            if (hundreds > 0)
            {
                result += hebHundreds[hundreds - 1];
            }
            if (tens > 0)
            {
                result += hebTens[tens - 1];
            }
            if (ones > 0)
            {
                result += hebOnes[ones - 1];
            }
            switch (result)
            {
                case "יה":
                    result = "טו";
                    break;
                case "יו":
                    result = "טז";
                    break;
            }
            if (includeGrashaim)
            {
                if (result.Length == 1)
                    result += "'";
                else
                    if (result.Length > 1)
                    result = result.Insert(result.Length - 1, "\"");
            }
            if (result.Length > 1)
            {
                char x;
                if (_finalLetters.TryGetValue(result[result.Length - 1], out x)){
                    result = result.Substring(0, result.Length - 1) + x;
                }
            }
            return result;
        }

        internal static Number ParseHebrewNumber(string yourShareOfTheValue)
        {
            yourShareOfTheValue = ((Text)yourShareOfTheValue).LeaveOnlyCharactersWithin(hebTens + hebOnes + hebHundreds);
            Number result = 0;
            yourShareOfTheValue = yourShareOfTheValue.Replace("טו", "יה").Replace("טז", "יו");
            bool tens = false, ones = false;
            foreach (char c in yourShareOfTheValue.ToString())
            {
                if (hebOnes.IndexOf(c) > -1)
                {
                    ones = true;
                    result += hebOnes.IndexOf(c) + 1;
                }
                if (hebTens.IndexOf(c) > -1)
                {
                    if (ones) throw new Exception("Hebrew number not valid");
                    tens = true;
                    result += (hebTens.IndexOf(c) + 1) * 10;
                }
                if (hebHundreds.IndexOf(c) > -1)
                {
                    if (tens || ones) throw new Exception("Hebrew number not valid");
                    result += (hebHundreds.IndexOf(c) + 1) * 100;
                }
            }
            return result;
        }
        internal Number Round()
        {
            return Round(0);
        }

        internal abstract Number Round(int decimalDigits);


        internal override DataType GetDataType()
        {
            return this;
        }

        internal static Number CastFromDb(object o)
        {
            Number result;
            if (TryCast(o, out result))
            {
                return result;
            }
            string s = o as string;
            try
            {
                if (s != null)
                    return decimal.Parse(s, CultureInfo.InvariantCulture);
            }
            catch
            {
            }
            return 0;
        }
        bool DataType.AreYouAnInputRangeThatFits(DataType data, bool secondPass, bool forListSource)
        {
            return CompareTo(data) == 0;
        }

        internal abstract void GetPrecisionAndScale(out byte p, out byte s);

        internal abstract void SaveTo(IValueSaver saver);

        internal abstract Number Floor();


        internal abstract Number Crop(bool fromDb, int decimalDigits);

        public static Number Create(decimal value)
        {
            return new DecimalNumber(value);
        }
        public static Number Create(double value)
        {
            return new DecimalNumber(value);
        }
        public static Number Create(float value)
        {
            return new DecimalNumber(value);
        }
        public static Number Create(long value)
        {
            return new DecimalNumber(value);
        }
        public static Number Create(int value)
        {
            return new IntNumber(value);
        }
        public static Number Create(short value)
        {
            return new IntNumber(value);
        }

        internal abstract void SaveAsInt(IValueSaver saver);
        public static bool IsNullOrZero(Number n)
        {
            return n == null || n == Zero;
        }




    }
}