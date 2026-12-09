using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Testing;

namespace WizardOfOz.Witch.Types
{
    interface TimeFormatInterface : NumericDisplayTextFormatProvider<Time>
    { }
    class TimeFormat : TimeFormatInterface
    {
        static CachedFactory<TimeFormatInterface> _cache = new CachedFactory<TimeFormatInterface>(delegate (string key)
                                                                                                  {
                                                                                                      return new TimeFormat(key);
                                                                                                  });

        static DBTime _dbTime = new DBTime();
        static TimeFormat()
        {
            _cache.Add("HHMMSS", _dbTime);
        }

        class DBTime : TimeFormatInterface
        {
            TimeFormatInterface _source = new TimeFormat("HHMMSS");

            public Time Parse(string inputData, Time defaultValue)
            {
                return _source.Parse(inputData, defaultValue);
            }

            public Time Parse(string inputData)
            {
                try
                {
                    if (inputData == null || inputData == "000000" || inputData.TrimEnd() == "" || inputData.TrimEnd() == "0")
                        return Time.StartOfDay;
                    return new Time(int.Parse(inputData.Substring(0, 2)),
                        int.Parse(inputData.Substring(2, 2)),
                                    int.Parse(inputData.Substring(4, 2)));
                }
                catch
                {
                    return _source.Parse(inputData);
                }
            }

            public Time CropValue(Time val)
            {
                return _source.CropValue(val);
            }

            public void DisplayOn(DataDisplayer display, Time val, bool useEmptyValue, string nullDisplayText)
            {
                _source.DisplayOn(display, val, useEmptyValue, nullDisplayText);
            }

            public string ToString(Time value)
            {
                if (value < Time.StartOfDay)
                    return "000000";
                var sb = new StringBuilder();
                var x = value.TotalSeconds;
                long r;
                for (int i = 0; i < 2; i++)
                {

                    x = Math.DivRem(x, 60, out r);
                    sb.Insert(0, r.ToString("00"));
                }
                x = Math.DivRem(x, 100, out r);
                sb.Insert(0, r.ToString("00"));
                return sb.ToString();
            }

            public FormatInfo GetFormatInfo()
            {
                return _source.GetFormatInfo();
            }

            public Time ParseRangeInfo(string value)
            {
                return _source.ParseRangeInfo(value);
            }

            public void ParseRangeInfo(string value, Action<Time> andSendTo)
            {
                _source.ParseRangeInfo(value, andSendTo);
            }

            public Time GetValueForRangeValidation(Time parsedValue)
            {
                if (ReferenceEquals(parsedValue, null))
                    return Time.StartOfDay;
                return parsedValue;
            }
        }
        class TimeHelper
        {
            public Time _timeToProcess;

            public int _hour, _minute, _seconds;
            public bool _gotAnyValue = false;
        }
        public static TimeFormatInterface Create(string format)
        {
            if (format == "HHMMSS")
                return _dbTime;
            return _cache.GetItemFor(format);
        }
        FormatStructure<TimeHelper> _structure = new FormatStructure<TimeHelper>();
        bool _autoSkip = false;
        bool _is24H = true;
        char _zeroValueFillerChar = (char)0;
        string _formatString;
        TimeFormat(string format)
        {
            if (format == null || format == "")
                format = "HH:MM:SS";
            _formatString = format;
            FormatReader fr = new FormatReader(format);
            while (!fr.EndOfFormat)
            {
                char c = fr.ReadChar();
                switch (c)
                {
                    case 'A':
                        _autoSkip = true;
                        break;
                    case 'Z':
                        _zeroValueFillerChar = fr.ReadChar();
                        break;
                    case '\\':
                        _structure.AddConstant(fr.ReadChar(), fr.ReadNumber());
                        break;
                    case 'P':
                        if (fr.WhatNextChar() == 'M')
                        {
                            _is24H = false;
                            _structure.Add(new AmPm(this));
                            fr.ReadChar();
                        }
                        else
                            _structure.AddConstant(c, fr.ReadNumber());
                        break;
                    case 'H':
                    case 'M':
                    case 'S':
                        int length = fr.ReadRepeatOf(c);
                        while (length > 1)
                        {
                            _structure.Add(new Hour(this, c));
                            length -= 2;
                        }
                        if (length == 1) _structure.AddConstant(c, 1);
                        break;
                    default:
                        _structure.AddConstant(c, fr.ReadNumber());
                        break;
                }
            }
        }


        Time NumericDisplayTextFormatProvider<Time>.Parse(string source, Time defaultValue)
        {
            return InternalParse(source, defaultValue);
        }

        public Time Parse(string inputData)
        {
            try
            {
                return InternalParse(inputData, Time.StartOfDay);
            }
            catch { return Time.StartOfDay; }
        }

        Time InternalParse(string source, Time defaultValue)
        {
            var helper = new TimeHelper();
            helper._hour = 0; helper._minute = 0; helper._seconds = 0;
            helper._gotAnyValue = false;
            _structure.ExtractStringFrom(source, helper);
            if (!helper._gotAnyValue)
                return defaultValue;
            return new Time(Math.Abs( helper._hour),Math.Abs( helper._minute), Math.Abs(helper._seconds));
        }

        class Hour : FormatStructure<TimeHelper>.StructureItem
        {
            TimeFormat _parent;
            char _type;
            public Hour(TimeFormat parent, char type)
            {
                _parent = parent;
                _type = type;
            }
            public int LengthOfValue
            {
                get { return 2; }
            }

            public int Length
            {
                get { return 2; }
            }

            public string GetString(string yourShareOfTheValue, TimeHelper helper)
            {
                switch (_type)
                {
                    case 'H':
                        if (_parent._is24H)
                            return FormatInt(helper._timeToProcess.Hour);
                        else
                            return AmPmFormatInt(helper._timeToProcess.Hour);
                    case 'M':
                        return FormatInt(helper._timeToProcess.Minute);
                    case 'S':
                        return FormatInt(helper._timeToProcess.Second);
                    default: throw new Exception("Unknown time type in format");
                }
            }

            string AmPmFormatInt(int i)
            {
                Number number = i % 12 == 0 ? 12 : i % 12;
                return number.ToString().PadLeft(2, ' ');
            }

            private string FormatInt(int number)
            {
                string result = number.ToString().PadLeft(2, '0');
                if (result.Length > 2) result = result.Substring(result.Length - 2);
                return result;
            }

            public string ProcessString(string yourShareOfTheValue, TimeHelper helper)
            {
                if (yourShareOfTheValue.Trim().Length != 0)
                    helper._gotAnyValue = true;
                int i = Number.Parse(yourShareOfTheValue);
                switch (_type)
                {
                    case 'H':
                        helper._hour = i;
                        break;
                    case 'M':
                        helper._minute = i;
                        break;
                    case 'S':
                        helper._seconds = i;
                        break;
                }
                return yourShareOfTheValue;
            }

            public void AddToMask(MaskCollector mask)
            {
                mask.AddDigit(2);
            }

            public void AddToMask(StringBuilder mask)
            {
                mask.Append("00");
            }
        }

        class AmPm : FormatStructure<TimeHelper>.StructureItem
        {
            TimeFormat _parent;

            public AmPm(TimeFormat parent)
            {
                _parent = parent;
            }

            public int LengthOfValue
            {
                get { return 2; }
            }

            public int Length
            {
                get { return 2; }
            }

            public string GetString(string yourShareOfTheValue, TimeHelper helper)
            {
                var hour = (int)helper._timeToProcess.Hour;
                hour = hour % 24;
                if (hour < 12)
                    return "am";
                else
                    return "pm";
            }

            public string ProcessString(string yourShareOfTheValue, TimeHelper helper)
            {
                if (yourShareOfTheValue.StartsWith("PM", StringComparison.InvariantCultureIgnoreCase) && helper._hour < 12)
                    helper._hour += 12;
                else if (yourShareOfTheValue.StartsWith("AM", StringComparison.InvariantCultureIgnoreCase) && helper._hour == 12)
                    helper._hour = 0;
                return yourShareOfTheValue;

            }

            public void AddToMask(MaskCollector mask)
            {
                mask.AddChar(2); ;
            }
        }

        public Time CropValue(Time val)
        {
            return val;
        }

        public void DisplayOn(DataDisplayer display, Time value, bool useEmptyValue, string nullDisplayText)
        {
            display.SetRight2Left(false);
            display.SetMaskProvider(_structure);
            if (value == null)
                display.SetDataText(nullDisplayText, _autoSkip);
            else
                display.SetNumberText(ToString(value), _autoSkip, useEmptyValue && value == Time.StartOfDay);

        }

        public string ToString(Time value)
        {
            var helper = new TimeHelper();
            helper._timeToProcess = value > Time.StartOfDay ? value : Time.StartOfDay;
            string result = _structure.FormatString("", helper);
            if (value == Time.StartOfDay && _zeroValueFillerChar != (char)0) result = "".PadRight(result.Length, _zeroValueFillerChar);
            return result.TrimEnd(' ');
        }

        public FormatInfo GetFormatInfo()
        {
            return _structure.GetFormatInfo();
        }

        public Time ParseRangeInfo(string value)
        {
            return Parse(value);
        }

        public void ParseRangeInfo(string value, Action<Time> andSendTo)
        {
            try
            {
                andSendTo(InternalParse(value, Time.StartOfDay));
            }
            catch { }
        }

        public Time GetValueForRangeValidation(Time parsedValue)
        {
            if (ReferenceEquals(parsedValue, null))
                return Time.StartOfDay;
            return parsedValue;
        }
    }
}
