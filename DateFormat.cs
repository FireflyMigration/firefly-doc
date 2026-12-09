using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Firefly.Box;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Testing;

namespace WizardOfOz.Witch.Types
{
    interface DateFormatInterface : NumericDisplayTextFormatProvider<Date>
    {
        IEnumerable GetStructureItemsItems();
        Date Parse(string inputData, bool throwInvalidDateException);
    }
    class DateHelper
    {
        public bool _processedDays = false;
        public bool _processedMonths = false;
        public bool _processedYears = false;
        bool __gotAnyData = false, __erroredDate;
        public bool _gotAnyData { get { return __gotAnyData; } }
        public void GotData()
        {
            __gotAnyData = true;
        }

        public int _parsedDay;
        public int _parsedMonth;
        public int _parsedYear;

        public bool _erroredDate
        {
            get { return __erroredDate; }
        }
        public void ErroredDate()
        {
            __erroredDate = true;
        }

        public bool _calcDaysAsFromStartOfYear;
        public Date _currentWrittenDate = Date.Empty;
        public Action _afterAllOtherDataIsProcessedDoForYear = delegate () { };
        public bool _hasAnyYearData;
        public bool _hasAnyYearFormat;
        public string _parsedEra = "";
        internal bool __gotDays;
        internal bool _gotMonth;

        public DateTime GetHebrewWorkingDateTime()
        {
            int i = 0;
            return GetHebrewWorkingDateTime(_currentWrittenDate.ToDateTime(), out i);
        }
        public DateTime GetHebrewWorkingDateTime(out int numOfYearsAdded)
        {
            return GetHebrewWorkingDateTime(_currentWrittenDate.ToDateTime(), out numOfYearsAdded);
        }

        DateTime GetHebrewWorkingDateTime(DateTime dt, out int numOfYearsChanged)
        {
            numOfYearsChanged = 0;
            while (dt.Year > 2239)
            {
                dt = dt.AddYears(-19);
                numOfYearsChanged -= 19;
            }
            while (dt.Year < 1583)
            {
                dt = dt.AddYears(19);
                numOfYearsChanged += 19;
            }
            return dt;
        }
    }
    class DateFormat : DateFormatInterface
    {

        class DefaultDateFormatType : DateFormatInterface
        {
            DateFormat _default, _scandinavian;

            public DefaultDateFormatType(string s)
            {
                _default = new DateFormat(s);
                _scandinavian = new DateFormat(s.Replace("##-##-####", "YYYY-MM-DD").Replace("##/##/####", "YYYY/MM/DD"));
            }

            DateFormat Format
            {
                get
                {
                    if (ContextDefautFormat.StartsWith("YYYY"))
                        return _scandinavian;
                    return _default;
                }
            }
            public Date Parse(string source, Date defaultValue)
            {
                return Format.Parse(source, defaultValue);
            }

            public Date Parse(string inputData)
            {
                return Format.Parse(inputData);
            }




            public Date CropValue(Date val)
            {
                return Format.CropValue(val);
            }

            public void DisplayOn(DataDisplayer display, Date value, bool useEmptyValue, string nullDisplayText)
            {
                Format.DisplayOn(display, value, useEmptyValue, nullDisplayText);
            }

            public string ToString(Date value)
            {
                return Format.ToString(value);
            }

            public FormatInfo GetFormatInfo()
            {
                return Format.GetFormatInfo();
            }

            public Date ParseRangeInfo(string value)
            {
                return Format.ParseRangeInfo(value);
            }

            public void ParseRangeInfo(string value, Action<Date> andSendTo)
            {
                Format.ParseRangeInfo(value, andSendTo);
            }

            public Date GetValueForRangeValidation(Date parsedValue)
            {
                return Format.GetValueForRangeValidation(parsedValue);
            }

            public IEnumerable GetStructureItemsItems()
            {
                return Format.GetStructureItemsItems();
            }

            public Date Parse(string inputData, bool throwInvalidDateException)
            {
                return Format.Parse(inputData, throwInvalidDateException);
            }
        }

        static CachedFactory<DateFormatInterface> _cache = new CachedFactory<DateFormatInterface>(
            delegate (string key)
            {

                if (key.Contains("##-##-####") || key.Contains("##/##/####"))
                {
                    return new DefaultDateFormatType(key);
                }

                return new DateFormat(key);
            });

        class DBDate : DateFormatInterface
        {
            DateFormat _original = new DateFormat("YYYYMMDD");
            public Date Parse(string source, Date defaultValue)
            {
                return _original.Parse(source, defaultValue);
            }

            public Date Parse(string inputData)
            {
                if (inputData != null && inputData.Length > 8)
                    inputData = inputData.Remove(8);
                if (inputData == "00000000" || inputData == "0" || (inputData != null && Text.IsNullOrWhiteSpace(inputData)))
                    return Date.Empty;
                try
                {
                    return Date.FromDateTime(DateTime.ParseExact(inputData, "yyyyMMdd", DateTimeFormatInfo.InvariantInfo));
                }
                catch
                {
                    return _original.Parse(inputData);
                }

            }



            public Date CropValue(Date val)
            {
                return _original.CropValue(val);
            }

            public void DisplayOn(DataDisplayer display, Date value, bool useEmptyValue, string nullDisplayText)
            {
                _original.DisplayOn(display, value, useEmptyValue, nullDisplayText);
            }
            static Date _maxDateTime = new Date(9999, 12, 31);
            public string ToString(Date value)
            {
                if (value <= Date.Empty)
                    return "00000000";
                if (value == null)
                    return null;
                if (value > _maxDateTime)
                    return "ZZZZZZZZ";
                return value.ToDateTime().ToString("yyyyMMdd");
            }

            public FormatInfo GetFormatInfo()
            {
                return _original.GetFormatInfo();
            }

            public Date ParseRangeInfo(string value)
            {
                return _original.ParseRangeInfo(value);
            }

            public void ParseRangeInfo(string value, Action<Date> andSendTo)
            {
                _original.ParseRangeInfo(value, andSendTo);
            }

            public Date GetValueForRangeValidation(Date parsedValue)
            {
                if (ReferenceEquals(parsedValue, null))
                    return Date.Empty;
                return parsedValue;
            }

            public IEnumerable GetStructureItemsItems()
            {
                return _original.GetStructureItemsItems();
            }

            public Date Parse(string inputData, bool throwInvalidDateException)
            {
                return _original.Parse(inputData, throwInvalidDateException);
            }
        }

        static DBDate _d = new DBDate();
        public static DateFormatInterface Create(string format)
        {
            if (format == "YYYYMMDD")
                return _d;
            if (format == null)
                format = "";
            if (format.Length == 0 || Text.SpeedTrimEndSpace(format).Length == 0)
                format = _processDateAcordingToLayout.Value._theFormat;

            return _cache.GetItemFor(format);
        }


        public static string SharedDefaultFormat
        {
            get { return SharedInstance._theFormat; }
            set
            {
                SharedInstance = CreateDefaultDateFormat(value);
                ContextDefautFormat = value; ;
            }
        }

        public static string ContextDefautFormat
        {
            get { return _processDateAcordingToLayout.Value._theFormat; }
            set { _processDateAcordingToLayout.Value = CreateDefaultDateFormat(value); }
        }

        static DefaultDateFormatSettings CreateDefaultDateFormat(string value)
        {
            var x = Create(value);
            var ls = "";

            foreach (FormatStructure<DateHelper>.StructureItem s in x.GetStructureItemsItems())
            {
                {
                    var y = s as Day;
                    if (y != null)
                    {
                        if (!ls.Contains("D"))
                            ls += "D";
                    }
                }
                {
                    var y = s as Month;
                    if (y != null)
                    {
                        if (!ls.Contains("M"))
                            ls += "M";
                    }
                }
                {
                    var y = s as Year;
                    if (y != null)
                    {
                        if (!ls.Contains("Y"))
                            ls += "Y";
                    }
                }
                {
                    var y = s as Digit;
                    if (y != null)
                    {
                        throw new InvalidOperationException(
                            "# cannot be used as part of a default format. Format - " + value);
                    }
                }
            }
            if (ls.Length != 3)
            {
            }
            switch (ls)
            {
                case "DMY":
                    return new DefaultDateFormatSettings(value, false,
                                                                                            delegate (Action day, Action month,
                                                                                                     Action year)
                                                                                            {
                                                                                                day();
                                                                                                month();
                                                                                                year();
                                                                                            });
                    break;
                case "MDY":
                    return new DefaultDateFormatSettings(value, false,
                                                                                            delegate (Action day, Action month,
                                                                                                     Action year)
                                                                                            {
                                                                                                month();
                                                                                                day();
                                                                                                year();
                                                                                            });
                    break;
                case "YMD":
                    return new DefaultDateFormatSettings(value, true,
                                                                                            delegate (Action day, Action month,
                                                                                                     Action year)
                                                                                            {
                                                                                                year();
                                                                                                month();
                                                                                                day();
                                                                                            });
                    break;
                default:
                    throw new InvalidOperationException("Invalid default format, Must have Day Month And Year");
            }
        }

        FormatStructure<DateHelper> _structure = new FormatStructure<DateHelper>();
        bool _trim = false;
        bool _autoSkip = false;
        bool _hebrew = false;
        bool _japanese = false;
        char _zeroFillChar = (char)0;
        string _formatString;
        static CultureInfo _jpCulture
            = new CultureInfo("ja-JP", true);



        internal static void ClearCache()
        {
            _cache.Clear();
        }

        static DateTimeFormatInfo _jpFormatInfo;
        List<Digit> _digits = new List<Digit>();
        static DateFormat()
        {
            SharedDefaultFormat = "DD/MM/YYYY";
            _cache.Add("YYYYMMDD", _d);
            _jpCulture.DateTimeFormat.Calendar = new JapaneseCalendar();
            _jpFormatInfo = _jpCulture.DateTimeFormat;
        }

        internal DateFormat(string format)
        {

            _formatString = format;
            FormatReader fr = new FormatReader(format);
            while (!fr.EndOfFormat)
            {
                char c = fr.ReadChar();
                int length = 0;
                switch (c)
                {
                    case 'Z':
                        _zeroFillChar = fr.ReadChar();
                        if (_zeroFillChar == 'H')
                            _hebrew = true;
                        break;
                    case 'H':
                        _hebrew = true;
                        break;
                    case 'J':
                        if (Date.EnableJapaneseEraInFormat)
                        {
                            length = fr.ReadRepeatOf(c);
                            _structure.Add(new Era(length, this));

                            _japanese = true;
                        }
                        else
                        {
                            _structure.AddConstant(c, fr.ReadNumber());
                        }
                        break;
                    case '#':
                        var x = new Digit(fr.ReadRepeatOf('#'), this);
                        _digits.Add(x);
                        _structure.Add(x);
                        break;
                    case 'D':
                        length = fr.ReadRepeatOf(c);
                        if (length <= 1)
                            _structure.AddConstant(c, fr.ReadNumber());
                        else
                            _structure.Add(new Day(length, this));
                        break;
                    case 'M':
                        length = fr.ReadRepeatOf(c);
                        if (length <= 1)
                            _structure.AddConstant(c, fr.ReadNumber());
                        else
                            _structure.Add(new Month(length, this));
                        break;
                    case 'Y':
                        length = fr.ReadRepeatOf(c);
                        if (length <= 1)
                            _structure.AddConstant(c, fr.ReadNumber());
                        else
                            _structure.Add(new Year(length, this));
                        break;
                    case 'W':
                        length = fr.ReadRepeatOf(c);
                        _structure.Add(new WeekDay(length, this));
                        break;
                    case 'T':
                        _trim = true;
                        break;
                    case 'A':
                        _autoSkip = true;
                        break;
                    case '\\':
                        _structure.AddConstant(fr.ReadChar(), fr.ReadNumber());
                        break;
                    case '/':
                        _structure.Add(new DateSeparator());
                        break;
                    default:
                        _structure.AddConstant(c, fr.ReadNumber());
                        break;
                }

            }
        }
        class DateSeparator : FormatStructure<DateHelper>.StructureItem
        {


            public int LengthOfValue
            {
                get { return 0; }
            }
            public int Length
            {
                get { return 1; }
            }

            public string GetString(string yourShareOfTheValue, DateHelper helper)
            {
                return Date.DateSeparator.Value.ToString();
            }

            public string ProcessString(string yourShareOfTheValue, DateHelper helper)
            {
                return yourShareOfTheValue;
            }

            public void AddToMask(MaskCollector mask)
            {
                mask.AddConstant(Date.DateSeparator.Value.ToString());
            }


        }

        class Day : FormatStructure<DateHelper>.StructureItem
        {
            int _length;
            DateFormat _parent;
            public Day(int length, DateFormat parent)
            {
                _length = length;
                _parent = parent;
            }
            public int LengthOfValue
            {
                get { return _length; }
            }
            public int Length
            {
                get { return _length; }
            }
            public string GetString(string yourShareOfTheValue, DateHelper helper)
            {
                if (helper._currentWrittenDate == Date.Empty)
                {
                    if (_length < 4) return "".PadRight(_length, '0');
                    return HebrewDayOfMonth(helper);
                }
                try
                {
                    DateTime currentDate = helper._currentWrittenDate.ToDateTime();


                    if (_parent._hebrew)
                    {
                        return HebrewDayOfMonth(helper);
                    }
                    switch (_length)
                    {
                        case 2:
                            var result = helper._currentWrittenDate.Day.ToString();
                            if (result.Length < 2)
                                result = result.PadLeft(2, '0');
                            return result;
                        case 3:
                            return ((Number)currentDate.DayOfYear).ToString("3P0");
                        default:
                        case 4:
                            return DayOfMonthAsString(helper);
                    }
                }
                catch
                {
                    return "04";
                }
            }

            string HebrewDayOfMonth(DateHelper helper)
            {
                Number dayOfMonth = 0;
                var d = helper._currentWrittenDate;

                if (helper._currentWrittenDate != Date.Empty)
                    dayOfMonth = new System.Globalization.HebrewCalendar().GetDayOfMonth(helper.GetHebrewWorkingDateTime());
                string result = dayOfMonth.ToHebrewString(_length > 2).PadRight(Math.Min(3, _length), ' ');
                if (_length > 3) result = result.PadLeft(_length, 'D');
                if (_parent._trim)
                    result = Text.SpeedTrimSpace(result);
                return result;

            }


            string DayOfMonthAsString(DateHelper helper)
            {
                Number day = 0;
                if (helper._currentWrittenDate != Date.Empty) day = helper._currentWrittenDate.Day;
                string result = day.ToDescriptiveString();
                if (!_parent._trim) result = result.PadLeft(4);
                if (_length > 4) result = result.PadLeft(_length, 'D');
                return result;
            }
            public string ProcessString(string yourShareOfTheValue, DateHelper helper)
            {
                if (!Text.IsNullOrWhiteSpace(yourShareOfTheValue))
                {
                    helper.GotData();
                    helper.__gotDays = true;
                }
                if (_parent._hebrew)
                {
                    if (_length > 3)
                    {
                        yourShareOfTheValue = yourShareOfTheValue.Substring(_length - 3);
                    }
                    helper._parsedDay = Number.ParseHebrewNumber(yourShareOfTheValue);
                }
                else
                {
                    if (_length > 4)
                    {
                        yourShareOfTheValue = yourShareOfTheValue.Substring(_length - 4);
                    }
                    if (Length == 3)
                    {
                        helper._calcDaysAsFromStartOfYear = true;
                    }
                    else
                    {
                        if (helper._calcDaysAsFromStartOfYear) return yourShareOfTheValue;
                    }
                    int digits;
                    if (yourShareOfTheValue == "")
                        helper._parsedDay = 1;
                    else
                        helper._parsedDay = ParseInt(yourShareOfTheValue, out digits);
                }
                if (helper._parsedDay == 0) helper.ErroredDate();
                return yourShareOfTheValue;
            }

            public void AddToMask(MaskCollector mask)
            {
                if (_parent._hebrew || _length > 3)
                    mask.AddChar(_length);
                else
                    mask.AddDigit(_length);

            }
        }



        static int ParseInt(string s, out int digits)
        {
            digits = 0;
            int result = 0;

            for (int i = 0; i < s.Length; i++)
            {
                switch (s[i])
                {
                    case '0':
                        result *= 10;
                        digits++;
                        break;
                    case '1':
                        result *= 10;
                        result += 1;
                        digits++;
                        break;
                    case '2':
                        result *= 10;
                        result += 2;
                        digits++;
                        break;
                    case '3':
                        result *= 10;
                        result += 3;
                        digits++;
                        break;
                    case '4':
                        result *= 10;
                        result += 4;
                        digits++;
                        break;
                    case '5':
                        result *= 10;
                        result += 5;
                        digits++;
                        break;
                    case '6':
                        result *= 10;
                        result += 6;
                        digits++;
                        break;
                    case '7':
                        result *= 10;
                        result += 7;
                        digits++;
                        break;
                    case '8':
                        result *= 10;
                        result += 8;
                        digits++;
                        break;
                    case '9':
                        result *= 10;
                        result += 9;
                        digits++;
                        break;
                }


            }
            return result;

        }




        class Month : FormatStructure<DateHelper>.StructureItem
        {
            DateFormat _parent;
            int _length;
            public Month(int length, DateFormat parent)
            {
                _parent = parent;
                _length = length;
            }
            public int LengthOfValue
            {
                get { return _length; }
            }

            public int Length
            {
                get { return _length; }
            }

            public string GetString(string yourShareOfTheValue, DateHelper helper)
            {
                if (_length == 2)
                {
                    if (helper._currentWrittenDate == Date.Empty) return "00";
                    try
                    {
                        return helper._currentWrittenDate.ToDateTime().ToString("MM");
                    }
                    catch
                    {
                        return "01";
                    }
                }
                string result = "";
                int maxLength;
                if (_parent._hebrew)
                {
                    if (helper._currentWrittenDate > Date.Empty) result = GetHebrewMonthName(helper);
                    maxLength = 5;
                }
                else
                {
                    if (helper._currentWrittenDate > Date.Empty)
                    {
                        result = Date.DateTimeFormatInfo.GetMonthName(helper._currentWrittenDate.Month);
                    }
                    maxLength = 10;
                }
                result = result.PadRight(Math.Min(maxLength, _length));
                if (result.Length > _length) result = result.Remove(_length);
                if (_parent._trim) result = Text.SpeedTrimSpace(result);
                if (_length > maxLength) result = result.PadLeft(_length, 'M');
                return result;
            }
            static string[] _months = new string[] { "תשרי", "חשון", "כסלו", "טבת", "שבט", "אדר", "ניסן", "אייר", "סיון", "תמוז", "אב", "אלול", "אדר א", "אדר ב" };
            string GetHebrewMonthName(DateHelper helper)
            {
                if (helper._currentWrittenDate == Date.Empty) return "     ";

                System.Globalization.HebrewCalendar cal = new System.Globalization.HebrewCalendar();
                var d = helper.GetHebrewWorkingDateTime();
                int theMonth = cal.GetMonth(d);
                if (cal.IsLeapYear(cal.GetYear(d)))
                {
                    if (theMonth > 7) theMonth--;
                    else
                        if (theMonth == 6 || theMonth == 7) theMonth += 7;
                }
                var result = _months[theMonth - 1];
                if (_parent._trim)
                    result = Text.SpeedTrimEndSpace(result);
                return result;
            }
            public string ProcessString(string yourShareOfTheValue, DateHelper helper)
            {
                if (yourShareOfTheValue.Length == 0)
                    return yourShareOfTheValue;
                if (!Text.IsNullOrWhiteSpace(yourShareOfTheValue))
                {
                    helper.GotData();
                    helper._gotMonth = true;
                }
                if (_parent._hebrew)
                {
                    if (_length > 5) yourShareOfTheValue = yourShareOfTheValue.Substring(_length - 5);
                    yourShareOfTheValue = Text.SpeedTrimSpace(yourShareOfTheValue);
                    int i = 0;
                    foreach (string s in _months)
                    {
                        i++;
                        if (s.StartsWith(yourShareOfTheValue))
                        {
                            helper._parsedMonth = i;
                            break;
                        }
                    }

                }
                else
                {
                    if (_length == 2)
                    {
                        int digits;
                        helper._parsedMonth = ParseInt(yourShareOfTheValue, out digits);
                    }
                    else
                    {
                        if (_length > 10) yourShareOfTheValue = yourShareOfTheValue.Substring(_length - 10);
                        yourShareOfTheValue = Text.SpeedTrimSpace(yourShareOfTheValue).ToUpper(CultureInfo.InvariantCulture);
                        int i = 0;
                        foreach (string s in Date.DateTimeFormatInfo.MonthNames)
                        {
                            i++;
                            if (s.ToUpper(CultureInfo.InvariantCulture).StartsWith(yourShareOfTheValue))
                            {
                                helper._parsedMonth = i;
                                return yourShareOfTheValue;
                            }
                        }
                         i = 0;
                        foreach (string s in DateTimeFormatInfo.InvariantInfo.MonthNames)
                        {
                            i++;
                            if (s.ToUpper(CultureInfo.InvariantCulture).StartsWith(yourShareOfTheValue))
                            {
                                helper._parsedMonth = i;
                                return yourShareOfTheValue;
                            }
                        }
                    }
                }
                if (helper._parsedMonth == 0) helper.ErroredDate();
                return yourShareOfTheValue;
            }

            public void AddToMask(MaskCollector mask)
            {
                if (_length > 2 || _parent._hebrew)
                    mask.AddChar(_length);
                else
                    mask.AddDigit(_length);
            }


        }
        class Era : FormatStructure<DateHelper>.StructureItem
        {
            DateFormat _parent;
            int _length;
            public Era(int length, DateFormat parent)
            {
                _parent = parent;
                _length = length;
            }
            public int LengthOfValue
            {
                get { return _length; }
            }

            public int Length
            {
                get { return _length; }
            }
            public string GetString(string yourShareOfTheValue, DateHelper helper)
            {
                try
                {
                    if (Date.IsNullOrEmpty(helper._currentWrittenDate))
                        return "?";
                    var d = helper._currentWrittenDate.ToDateTime();

                    var era = _jpCulture.DateTimeFormat.Calendar.GetEra(d);
                    switch (_length)
                    {
                        case 1:
                            switch (era)
                            {
                                case 4:
                                    return "H";
                                case 3:
                                    return "S";
                                case 2:
                                    return "T";
                                case 1:
                                    return "M";
                                default:
                                    return "?";
                            }
                        case 2:
                            return _jpFormatInfo.GetAbbreviatedEraName(era);
                        case 4:
                            return _jpFormatInfo.GetEraName(era);
                    }
                    return new string('J', _length);
                }
                catch
                {
                    return "?";
                }
            }

            public string ProcessString(string yourShareOfTheValue, DateHelper helper)
            {
                helper._parsedEra = yourShareOfTheValue;
                return yourShareOfTheValue;
            }

            public void AddToMask(MaskCollector mask)
            {
                mask.AddChar(_length);
            }


        }
        class WeekDay : FormatStructure<DateHelper>.StructureItem
        {
            DateFormat _parent;
            int _length;
            public WeekDay(int length, DateFormat parent)
            {
                _parent = parent;
                _length = length;
            }
            public int LengthOfValue
            {
                get { return _length; }
            }

            public int Length
            {
                get { return _length; }
            }
            static string[] _hebrewWeekDays = new string[] { "ראשון", "שני", "שלישי", "רביעי", "חמישי", "שישי", "שבת" };

            public string GetString(string yourShareOfTheValue, DateHelper helper)
            {
                int day = 0;
                if (helper._currentWrittenDate != Date.Empty)
                    day = (int)helper._currentWrittenDate.DayOfWeek + 1;
                if (_length == 1)
                {
                    return day.ToString();
                }
                else
                {
                    string result = "";
                    if (day > 0)
                    {
                        if (_parent._hebrew)
                        {
                            result = _hebrewWeekDays[day - 1];
                        }
                        else
                        {
                            result = Firefly.Box.Date.DateTimeFormatInfo.GetDayName((DayOfWeek)(int)day - 1);
                            result = result[0].ToString().ToUpper() + result.Substring(1);
                        }
                    }
                    result = result.PadRight(_length);
                    if (result.Length > _length)
                        result = result.Remove(_length);
                    if (_parent._trim)
                        result = Text.SpeedTrimSpace(result);
                    return result;
                }
            }

            public string ProcessString(string yourShareOfTheValue, DateHelper helper)
            {
                return yourShareOfTheValue;
            }

            public void AddToMask(MaskCollector mask)
            {
                if (Length == 1)
                    mask.AddDigit(_length);
                else
                    mask.AddChar(_length);
            }


        }
        class Year : FormatStructure<DateHelper>.StructureItem
        {
            int _length;
            DateFormat _parent;

            public Year(int length, DateFormat parent)
            {
                _length = length;
                _parent = parent;
            }
            public int LengthOfValue
            {
                get { return _length; }
            }
            public int Length
            {
                get { return _length; }
            }
            public string GetString(string yourShareOfTheValue, DateHelper helper)
            {
                string result = "";
                if (_parent._hebrew)
                {

                    if (_length < 4) return "".PadLeft(_length, 'Y');
                    if (helper._currentWrittenDate == Date.Empty)
                        return "".PadRight(_length);
                    int yearsAdded;
                    Number n =
                        new System.Globalization.HebrewCalendar().GetYear(helper.GetHebrewWorkingDateTime(out yearsAdded));
                    n -= yearsAdded;
                    n = n % 1000;
                    if (helper._currentWrittenDate != Date.Empty) result = n.ToHebrewString(_length >= 6);
                    result = result.PadRight(6);
                }
                else if (_parent._japanese)
                {
                    string year = "00";
                    if (!Date.IsNullOrEmpty(helper._currentWrittenDate))
                    {
                        try
                        {
                            var d = helper._currentWrittenDate.ToDateTime();
                            year = d.ToString("yy", _jpCulture);

                        }
                        catch
                        {

                        }
                    }
                    switch (_length)
                    {
                        case 2:
                            return year;
                        case 3:
                            return "Y" + year;
                        default:
                            return new string('Y', _length);
                    }

                }
                else
                {
                    if (helper._currentWrittenDate == Date.Empty)
                    {
                        result = _length < 4 ? "00" : "0000";
                    }
                    else
                    {
                        try
                        {
                            result = helper._currentWrittenDate.Year.ToString();
                            if (result.Length < 4)
                                result = result.PadLeft(4, '0');
                            if (_length < 4)
                                result = result.Substring(2);
                        }
                        catch
                        {
                            result = _length < 4 ? "08" : "7908";
                        }
                    }
                }
                result = result.PadLeft(_length, 'Y');
                if (result.Length > _length) result = result.Remove(_length);
                if (_parent._trim) result = Text.SpeedTrimSpace(result);
                return result;

            }
            public string ProcessString(string yourShareOfTheValue, DateHelper helper)
            {
                if (yourShareOfTheValue == "")
                    return yourShareOfTheValue;


                {
                    helper.GotData();
                    helper._hasAnyYearData = true;
                }
                if (_length > 1)
                {
                    helper._hasAnyYearFormat = true;
                    if (!helper._gotAnyData)
                        helper._parsedYear = DateTime.Now.Year;
                }

                if (_parent._hebrew)
                {
                    if (_length > 6) yourShareOfTheValue = yourShareOfTheValue.Substring(_length - 6);
                    helper._parsedYear = Number.ParseHebrewNumber(yourShareOfTheValue) + 5000;
                    if (helper._parsedYear == 0) helper.ErroredDate();
                }
                else
                {
                    if (_length == 3)
                    {
                        yourShareOfTheValue = yourShareOfTheValue.Substring(1);

                    }
                    if (_length > 4)
                    {
                        yourShareOfTheValue = yourShareOfTheValue.Substring(_length - 4);

                    }
                    int digits = 0;

                    helper._parsedYear = ParseInt(yourShareOfTheValue, out digits);
                    //_parent._parsedYear = Number.Parse(yourShareOfTheValue);
                    if (digits < 3||digits==3&&yourShareOfTheValue.Length==4 && Char.IsDigit(yourShareOfTheValue[3]))
                    {
                        helper._afterAllOtherDataIsProcessedDoForYear =
                            delegate
                            {
                                var y = Date.TwoDigitYearMax;
                                var z = y % 100;

                                helper._parsedYear += helper._parsedYear <= z ? y - z : y - z - 100;
                            };
                    }
                }
                return yourShareOfTheValue;
            }


            public void AddToMask(MaskCollector mask)
            {
                if (_parent._hebrew)
                    mask.AddChar(_length);
                else
                    mask.AddDigit(_length);
            }


        }



        class DefaultDateFormatSettings
        {
            internal readonly string _theFormat;
            internal readonly Action<Action, Action, Action> _processDateAcordingToLayout;
            internal readonly bool _defaultFormatStartsWithYear;
            public DefaultDateFormatSettings(string theFormat, bool startWithYear, Action<Action, Action, Action> processDateAcordingToLayout)
            {
                _theFormat = theFormat;
                _defaultFormatStartsWithYear = startWithYear;
                _processDateAcordingToLayout = processDateAcordingToLayout;
            }

        }

        static DefaultDateFormatSettings SharedInstance;
        static ContextStatic<DefaultDateFormatSettings> _processDateAcordingToLayout
            = new ContextStatic<DefaultDateFormatSettings>(() => SharedInstance);



        class Digit : FormatStructure<DateHelper>.StructureItem
        {
            int _length;
            DateFormat _parent;
            public Digit(int length, DateFormat parent)
            {
                _length = length;
                _parent = parent;
            }
            public int LengthOfValue
            {
                get { return Length; }
            }

            public int Length
            {
                get
                {
                    if (_processDateAcordingToLayout.Value._defaultFormatStartsWithYear)
                    {
                        if (_parent._digits.Count == 3 && _parent._digits[0]._length == 2 && _parent._digits[2]._length == 4)
                        {
                            if (_parent._digits[0] == this)
                                return 4;
                            else if (_parent._digits[2] == this)
                                return 2;
                        }
                    }
                    return _length;
                }
            }


            public string GetString(string yourShareOfTheValue, DateHelper helper)
            {
                if (_parent._hebrew) return "";
                string result = null;

                _processDateAcordingToLayout.Value._processDateAcordingToLayout(
                    delegate
                    {
                        if (!helper._processedDays && result == null)
                        {
                            if (Length == 2)
                            {
                                helper._processedDays = true;
                                result = new Day(2, _parent).GetString(yourShareOfTheValue, helper);
                            }
                            else
                                result = "";
                        }
                    },
                    delegate
                    {
                        if (!helper._processedMonths && result == null)
                        {
                            if (Length == 2)
                            {
                                helper._processedMonths = true;
                                result = new Month(2, _parent).GetString(yourShareOfTheValue, helper);
                            }
                            else if (Length == 4)
                            {
                                helper._processedMonths = true;
                                result = "";
                            }
                            else
                                result = "";
                        }
                    },
                    delegate
                    {
                        if (!helper._processedYears && result == null)
                        {
                            if (Length == 2 || Length == 4)
                            {
                                helper._processedYears = true;
                                result = new Year(Length, _parent).GetString(yourShareOfTheValue, helper);
                            }
                            else
                                result = "";
                        }

                    });
                return result ?? "";



                return "";
            }
            public string ProcessString(string yourShareOfTheValue, DateHelper helper)
            {
                if (!Text.IsNullOrWhiteSpace(yourShareOfTheValue))
                    helper.GotData();
                if (_parent._hebrew) return yourShareOfTheValue;
                bool done = false;

                _processDateAcordingToLayout.Value._processDateAcordingToLayout(
                    delegate
                    {
                        if (!helper._processedDays && !done)
                        {
                            done = true;
                            if (Length == 2)
                            {
                                helper._processedDays = true;
                                new Day(2, _parent).ProcessString(yourShareOfTheValue, helper);
                            }
                        }
                    },
                    delegate
                    {
                        if (!helper._processedMonths && !done)
                        {
                            done = true;
                            if (Length == 2)
                            {
                                helper._processedMonths = true;
                                new Month(2, _parent).ProcessString(yourShareOfTheValue, helper);
                            }
                            else if (Length == 4)
                            {
                                helper._processedMonths = true;
                            }
                        }
                    },
                    delegate
                    {
                        if (!helper._processedYears & !done)
                        {
                            done = true;
                            if (Length == 2 || Length == 4)
                            {
                                helper._processedYears = true;
                                new Year(Length, _parent).ProcessString(yourShareOfTheValue, helper);
                            }
                        }

                    });
                return yourShareOfTheValue;





            }
            public void AddToMask(MaskCollector mask)
            {
                mask.AddDigit(_length);
            }
        }

        public Date Parse(string source, Date defaultValue)
        {
            return InternalParse(source, defaultValue, false);
        }
        public Date Parse(string inputData, bool throwInvalidDateException)
        {
            if (throwInvalidDateException)
                return InternalParse(inputData, Date.Empty, throwInvalidDateException);
            else
                return Parse(inputData);
        }

        public Date Parse(string inputData)
        {
            try
            {
                return InternalParse(inputData, Date.Empty, false);
            }
            catch { return Date.Empty; }
        }


        Date InternalParse(string source, Date defaultValue, bool throwErrorDate)
        {
            if (source == null)
                return null;


            var s = Date.DateSeparator.Value;
            if (source.TrimEnd(' ').Length < GetFormatInfo().MaxLength)// the trim end is only valid after v9 - if a bug will come from v9 and we need it, we'll need to add a flag W6540
            {
                int i = source.IndexOf(s);
                if (i > -1 && (source.IndexOf(s, i + 1)) > -1)
                {
                    if (i < 2)
                    {
                        source = " " + source;
                    }
                    i = source.IndexOf(s);
                    var i2 = source.IndexOf(s, i + 1);
                    if (i2 - i < 3)
                    {
                        source = source.Insert(i + 1, " ");
                        if (source.Length - i2 <= 4)
                            source = source.Remove(i2 + 1, 2);
                    }
                }
            }
            var helper = new DateHelper();
            helper._parsedDay = 0;
            helper._parsedMonth = 0;
            helper._parsedYear = 0;
            helper._processedDays = false;
            helper._processedMonths = false;
            helper._processedYears = false;

            helper._hasAnyYearData = false;
            helper._hasAnyYearFormat = false;
            helper._afterAllOtherDataIsProcessedDoForYear = delegate () { };



            helper._calcDaysAsFromStartOfYear = false;
            _structure.ExtractStringFrom(source, helper, true);

            if (!helper._gotAnyData) return defaultValue;
            if (!helper._hasAnyYearData && !helper._hasAnyYearFormat && (helper._parsedDay != 0 || helper._parsedMonth != 0))
                helper._parsedYear = DateTime.Now.Year;

            var returnErrorDate = (throwErrorDate && (helper.__gotDays || helper._gotMonth || helper._hasAnyYearData) && !(helper._gotMonth && helper.__gotDays && helper._hasAnyYearData));

            if (helper._parsedDay == 0 && helper._parsedMonth == 0 && helper._parsedYear == 0)
            {
                if (source.Trim() == "")
                    return Date.Empty;
                if (returnErrorDate)
                    throw new ArgumentOutOfRangeException("Invalid date " + source);
                if (helper.__gotDays)
                    return Date.Empty;
                return defaultValue;


            }
            if (helper._erroredDate) return defaultValue;
            if (helper._parsedDay == 0) helper._parsedDay = 1;
            if (helper._parsedMonth == 0) helper._parsedMonth = 1;
            helper._afterAllOtherDataIsProcessedDoForYear();

            if (helper._parsedYear == 0) return Date.Empty;

            if (_hebrew)
            {
                if (helper._parsedYear < 5343 || helper._parsedYear > 5999)
                    return Date.Empty;
                System.Globalization.HebrewCalendar cal = new System.Globalization.HebrewCalendar();
                int myYear = helper._parsedYear;
                if (cal.IsLeapYear(myYear))
                {
                    if (helper._parsedMonth > 6 && helper._parsedMonth < 12) helper._parsedMonth++;
                    if (helper._parsedMonth >= 12) helper._parsedMonth -= 7;
                }
                return Date.FromDateTime(cal.ToDateTime(helper._parsedYear, helper._parsedMonth, helper._parsedDay, 0, 0, 0, 0));
            }
            else if (_japanese)
            {

                return Date.FromDateTime(DateTime.ParseExact(_jpFormatInfo.GetEraName(_jpFormatInfo.GetEra(helper._parsedEra)) + " " + (helper._parsedYear % 100).ToString() + "/" + helper._parsedMonth + "/" + helper._parsedDay, "gg y/M/d", _jpCulture));

            }
            else
            {
                if (helper._calcDaysAsFromStartOfYear)
                {
                    return Date.FromDateTime(new DateTime(helper._parsedYear, 1, 1).AddDays(helper._parsedDay - 1));
                }

                return Date.FromDateTime(new DateTime(helper._parsedYear, helper._parsedMonth, helper._parsedDay));
            }

        }

        public Date CropValue(Date val)
        {
            return val;
        }

        public void DisplayOn(DataDisplayer display, Date value, bool useEmptyValue, string nullDisplayText)
        {
            display.SetMaskProvider(_structure);
            display.SetRight2Left(_hebrew);
            if (value == null)
                display.SetDataText(nullDisplayText, _autoSkip);
            else
            {
                display.SetNumberText(ToString(value), _autoSkip, useEmptyValue && value == Date.Empty);
            }

        }

        public string ToString(Date value)
        {
            if (value == null)
                return null;
            var x = new DateHelper();
            x._currentWrittenDate = value > Date.Empty ? value : Date.Empty;
            string result = _structure.FormatString("", x);
            if (value == Date.Empty && _zeroFillChar != (char)0)
                return "".PadRight(result.Length, _zeroFillChar);
            return Text.SpeedTrimEndSpace(result);
        }

        public FormatInfo GetFormatInfo()
        {
            return _structure.GetFormatInfo();
        }

        public Date ParseRangeInfo(string value)
        {
            return Parse(value);
        }

        public void ParseRangeInfo(string value, Action<Date> andSendTo)
        {
            try
            {
                andSendTo(InternalParse(value, Date.Empty, false));
            }
            catch
            {
            }
        }

        public Date GetValueForRangeValidation(Date parsedValue)
        {
            if (ReferenceEquals(parsedValue, null))
                return Date.Empty;
            return parsedValue;
        }

        public IEnumerable GetStructureItemsItems()
        {
            return _structure.GetItems();
        }
    }

}
