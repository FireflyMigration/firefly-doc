using System;
using System.Globalization;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.DataAccess;
using NumberFormatInfo = Firefly.Box.Data.Advanced.NumberFormatInfo;

namespace WizardOfOz.Witch.Types
{

    class NumericFormatClass : NumericDisplayTextFormatProvider<Number>
    {
        static CachedFactory<NumericFormatClass> _cache = new CachedFactory<NumericFormatClass>(delegate (string key)
                                                                                                           {
                                                                                                               return new NumericFormatClass(key);
                                                                                                           });
        public static NumericFormatClass Create(string format)
        {
            return _cache.GetItemFor(format);
        }
        FormatStructure<Stam> _structure = new FormatStructure<Stam>(true);
        bool _autoSkip = false;
        bool _allowNegative = false;
        bool _commaSeperated = false;
        bool _leftJustified = false;
        bool _trim = false;
        char _fillerChar = ' ';
        char _zeroValueFillerChar = (char)0;
        interface PrefixAndSufix
        {
            void AddToStructure(FormatStructure<Stam> structure);
            string GetChars();
            bool CheckIfMatches(string parse);
            int PrefixLength { get; }
            int SuffixAdition { get; }
            int Length { get; }
            string DecorateNumberAndAddToStructure(string distribute);
        }

        PrefixAndSufix _minus = new ToStringClass.PrefixOnly("-")
                       ,
                       _plus = ToStringClass.NoPrefixAndSuffix.Instance;
        string _formatString;
        bool _ignoreFormat = false;

        void setNumberToMask(int length, MaskCollector collector)
        {
            collector.AddRestricted(c =>
            {

                if (_allowedChars.IndexOf(c) > -1)
                {
                    return true;
                }
                return Number.GroupSeparator.Value == c;
            }
            , length);
        }

        static PrefixAndSufix ReadPrefixAndSufix(string x)
        {
            if (x == "") return ToStringClass.NoPrefixAndSuffix.Instance;
            string[] parts = x.Split(',');
            if (parts.Length == 0)
            {
                return ToStringClass.NoPrefixAndSuffix.Instance;
            }
            if (parts.Length == 1)
            {
                return new ToStringClass.PrefixOnly(parts[0]);
            }
            return new ToStringClass.PrefixAndSuffixes(parts[0], parts[1]);
        }

        string _allowedChars;
        NumericFormatClass(string format)
        {
            _allowedChars = NumericChars;
            _formatString = format;
            if (string.IsNullOrEmpty(format))
            {
                _ignoreFormat = true;
                _allowNegative = true;
                return;
            }
            bool _hitDecimal = false;
            FormatReader fr = new FormatReader(format);
            while (!fr.EndOfFormat)
            {
                Action<int> readANumber =
                    minNum =>
                    {
                        var length = Math.Max(minNum, fr.ReadNumber());
                        if (length < -101 || length > 102)
                            length = 101;
                        if (!_hitDecimal)
                        {
                            length = Math.Max(length, 1);
                            _wholeDigits += length;
                        }
                        else
                        {
                            _decimalDigits += length;

                        }
                        _structure.AddDataItem(length, setNumberToMask,
                        delegate (string originalString)
                        {
                            return originalString;
                        });
                    };
                Func<char, bool> processCharAndReturnTrueIfMeaningful =
                    c =>
                    {
                        switch (c)
                        {
                            case 'L':
                                _leftJustified = true;
                                break;
                            case 'A':
                                _autoSkip = true;
                                break;
                            case 'N':
                                _allowNegative = true;
                                break;
                            case 'C':
                                _commaSeperated = true;
                                break;
                            default:
                                if (c == TextFormat.CharToIndicateTrim)
                                {
                                    _trim = true;
                                    break;
                                }
                                else
                                    return false;
                        }
                        return true;
                    };
                if (fr.IsNextCharANumber)
                {
                    readANumber(0);
                }
                else
                {
                    char c = fr.ReadChar();
                    if (!processCharAndReturnTrueIfMeaningful(c))
                    {
                        switch (c)
                        {
                            case 'P':
                                _fillerChar = fr.ReadChar();
                                break;
                            case 'Z':
                                _zeroValueFillerChar = fr.ReadChar();
                                processCharAndReturnTrueIfMeaningful(_zeroValueFillerChar);
                                break;
                            case '-':
                                _minus = ReadPrefixAndSufix(fr.ReadMetaData());
                                break;
                            case '+':
                                _plus = ReadPrefixAndSufix(fr.ReadMetaData());
                                break;
                            case '.':
                                _structure.Add(new FormatStructure<Stam>.DecimalSeparator(setNumberToMask));
                                _hitDecimal = true;
                                if (fr.IsNextCharANumber)
                                {
                                    int length = fr.ReadNumber();
                                    if (length == 0)
                                        length = 1;
                                    {
                                        _decimalDigits += length;

                                        _structure.AddDataItem(length, setNumberToMask, s => s);
                                    }
                                }
                                break;
                            case '#':
                                readANumber(1);

                                break;
                            case '\\':
                                _structure.AddConstant(fr.ReadChar(), fr.ReadNumber());
                                break;
                            default:
                                {
                                    _structure.AddConstant(c, fr.ReadNumber());
                                }
                                break;
                        }
                    }
                }
            }
            _decimalDigitsForRound = _decimalDigits;
            if (_decimalDigitsForRound > 0 && _decimalDigitsForRound > 28)
                _decimalDigitsForRound = 28;
            if (_wholeDigits == 0 && _decimalDigits == 0)
                if (_structure.GetTotalLength() == 0)
                {
                    _ignoreFormat = true;
                    return;
                }
                else if (_structure.GetTotalLength() < 100)
                {
                    var x = 100 - _structure.GetTotalLength();
                    _wholeDigits = x;
                    _structure.AddDataItem(x, setNumberToMask,
                        delegate (string originalString)
                        {

                            return originalString;
                        });
                }
            if (!_allowNegative)
                _minus = new ToStringClass.PrefixAndSuffixes("", "");
            _allowedChars += _minus.GetChars() + _plus.GetChars();
            int lengthAdition = Math.Max(_minus.PrefixLength, _plus.PrefixLength);
            if (_commaSeperated)
                lengthAdition += (WholeDigits - 1) / 3;
            _structure.AddDataItemAtStart(lengthAdition, setNumberToMask);
            _structure.AddDataItem(Math.Max(_plus.SuffixAdition, _minus.SuffixAdition));

            if (DecimalDigits == 0 && WholeDigits < int.MaxValue.ToString().Length)
                _storage = new IntStorage();
            else
                _storage = new DecimalStorage((byte)(WholeDigits + DecimalDigits), (byte)DecimalDigits);
        }

        public int WholeDigits { get { return _wholeDigits; } }
        public int DecimalDigits { get { return _decimalDigits; } }

        int _decimalDigits = 0, _decimalDigitsForRound = 0;

        int _wholeDigits = 0;

        void AddCommaHandelingToStructure(FormatStructure<Stam> structure)
        {
            if (!_commaSeperated) return;
            //structure.AddDataItemAtStart((WholeDigits - 1) / 3);
        }
        class ToStringClass
        {

            NumericFormatClass _parent;
            public string Result;
            string _originalNumber;
            PrefixAndSufix _prefixAndSuffix;
            string _wholeNumber;
            string _decimalNumber;
            int _wholeDigits;
            int _decimalDigits;
            FormatStructure<Stam> _structure;
            char _fillerChar = (char)0;
            decimal _value;
            public ToStringClass(NumericFormatClass parent, Number value)
            {
                _parent = parent;
                _structure = parent._structure;



                _wholeDigits = _parent.WholeDigits;

                _decimalDigits = _parent.DecimalDigits;
                var origValue = value.ToDecimal();
                _value = System.Math.Round(origValue, parent._decimalDigitsForRound, MidpointRounding.AwayFromZero);

                _originalNumber = _value.ToString(CultureInfo.InvariantCulture).Replace("-", "");
                if (_value == 0) _fillerChar = _parent._zeroValueFillerChar;
                if (_parent._allowNegative && origValue < 0)
                {
                    _prefixAndSuffix = _parent._minus;
                }
                else
                {
                    _prefixAndSuffix = _parent._plus;
                }
                PrepareOriginalNumber();

                if (_fillerChar != (char)0) Result = "".PadLeft(Result.Length, _fillerChar);
                if (_parent._trim)
                    Result = Result.Trim();
            }
            void PrepareOriginalNumber()
            {
                _wholeNumber = "";
                _decimalNumber = "";
                var s = _originalNumber.Split('.');
                if (s.Length > 1)
                {
                    _wholeNumber = s[0];
                    _decimalNumber = s[1];
                    if (_decimalNumber.Length > _parent.DecimalDigits)
                        _decimalNumber = _decimalNumber.Remove(_parent.DecimalDigits);
                    else if (_decimalNumber.Length < _parent.DecimalDigits)
                        _decimalNumber = _decimalNumber.PadRight(_parent.DecimalDigits, '0');
                }

                else
                {
                    _wholeNumber = _originalNumber;
                }
                if (_wholeDigits == 0)
                    _wholeNumber = "";
                else
                    if (_wholeNumber.Length > (_value < 0 ? _wholeDigits : _wholeDigits + _parent._minus.Length) && _wholeDigits > 0) _fillerChar = '*';

                ResolveCommaSeparators();
                _decimalNumber = _decimalNumber.PadRight(_decimalDigits, '0');
                _valueToDistribute = _wholeNumber + (_decimalNumber.Length > 0 ? Number.DecimalSeparator.Value + _decimalNumber : "");
                int numberLength = _wholeDigits + (_decimalNumber.Length > 0 ? 1 + _decimalDigits : 0);
                int lengthAddition = System.Math.Max(_parent._minus.Length, _parent._plus.Length) - _prefixAndSuffix.Length;
                numberLength += lengthAddition;
                // _structure.AddDataItemAtStart(lengthAddition);
                if (_parent._leftJustified)
                {
                    _valueToDistribute = _valueToDistribute.PadRight(numberLength, _parent._fillerChar);
                }
                else
                {
                    _valueToDistribute = _valueToDistribute.PadLeft(numberLength, _parent._fillerChar);
                }

                _valueToDistribute = _prefixAndSuffix.DecorateNumberAndAddToStructure(_valueToDistribute.TrimEnd());
                _valueToDistribute = _valueToDistribute.PadRight(numberLength + _prefixAndSuffix.Length);
                var suffixDif = System.Math.Max(_parent._minus.SuffixAdition, _parent._plus.SuffixAdition) - _prefixAndSuffix.SuffixAdition;
                if (suffixDif > 0)
                    _valueToDistribute = _valueToDistribute.Substring(suffixDif) + new string(' ', suffixDif);
                Result = _structure.FormatString(_valueToDistribute, Stam.Instance);
                if (suffixDif > 0)
                    Result = new string(' ', suffixDif) + Result.Remove(Result.Length - suffixDif);

            }

            void ResolveCommaSeparators()
            {
                if (!_parent._commaSeperated) return;
                //    _parent.AddCommaHandelingToStructure(_structure);
                _wholeDigits += (_wholeDigits - 1) / 3;
                int numOfCommasNeeded = (_wholeNumber.Length - 1) / 3;
                for (int i = 0; i < numOfCommasNeeded; i++)
                {
                    _wholeNumber = _wholeNumber.Insert(_wholeNumber.Length - i * 4 - 3, Number.GroupSeparator.Value.ToString());
                }
            }

            string _valueToDistribute;

            internal class NoPrefixAndSuffix : PrefixAndSufix
            {
                public static NoPrefixAndSuffix Instance = new NoPrefixAndSuffix();
                public void AddToStructure(FormatStructure<Stam> structure)
                {

                }

                public string GetChars()
                {
                    return "";
                }

                public bool CheckIfMatches(string parse)
                {
                    return false;
                }

                public int PrefixLength
                {
                    get { return 0; }
                }

                public int SuffixAdition
                {
                    get { return 0; }
                }

                public int Length
                {
                    get { return 0; }
                }

                public string DecorateNumberAndAddToStructure(string distribute)
                {
                    return distribute;
                }
            }
            internal class PrefixOnly : PrefixAndSufix
            {
                string _prefix;
                public int SuffixAdition { get { return 0; } }

                public int PrefixLength { get { return _prefix.Length; } }


                public PrefixOnly(string prefix)
                {
                    _prefix = prefix;

                }

                public int Length
                {
                    get { return _prefix.Length; }
                }


                public void AddToStructure(FormatStructure<Stam> structure)
                {

                }

                public string DecorateNumberAndAddToStructure(string valueToDistribute)
                {
                    return (_prefix + valueToDistribute.TrimStart()).PadLeft(valueToDistribute.Length + _prefix.Length);
                }

                public bool CheckIfMatches(string stringToParse)
                {
                    return stringToParse.StartsWith(_prefix);
                }

                public string GetChars()
                {
                    return _prefix;
                }
            }
            internal class PrefixAndSuffixes : PrefixAndSufix
            {
                string _prefix;
                string _suffix;
                public int SuffixAdition { get { return _suffix.Length; } }

                public int PrefixLength { get { return _prefix.Length; } }


                public PrefixAndSuffixes(string prefix, string suffix)
                {
                    _prefix = prefix;
                    _suffix = suffix;
                }

                public int Length
                {
                    get { return _prefix.Length + _suffix.Length; }
                }


                public void AddToStructure(FormatStructure<Stam> structure)
                {
                    structure.AddDataItem(_suffix.Length);
                }

                public string DecorateNumberAndAddToStructure(string valueToDistribute)
                {
                    return (_prefix + valueToDistribute.TrimStart()).PadLeft(valueToDistribute.Length + _prefix.Length) + _suffix;
                }

                public bool CheckIfMatches(string stringToParse)
                {
                    if (string.IsNullOrEmpty(_prefix))
                        return stringToParse.Contains(_suffix);
                    return stringToParse.StartsWith(_prefix);
                }

                public string GetChars()
                {
                    return _prefix + _suffix;
                }
            }
        }
        public Number Parse(string t)
        {
            Number result;
            TryParse(t, out result);
            return result;
        }

        Number NumericDisplayTextFormatProvider<Number>.Parse(string t, Number defaultValue)
        {
            Number result;
            if (TryParse(t, out result, defaultValue, true))
                return result;
            throw new Firefly.Box.Advanced.InvalidInputException();
        }
        public bool TryParse(string t, out Number res)
        {
            return TryParse(t, out res, 0, false);
        }

        bool TryParse(string t, out Number res, Number defaultValue, bool userInput)
        {
            if (t == null )
            {
                res = defaultValue;
                return true;
            }
            FormatStructure<Stam> structure = new FormatStructure<Stam>(_structure);
            AddCommaHandelingToStructure(structure);
            if (_allowNegative)
                _minus.AddToStructure(structure);
            _plus.AddToStructure(structure);
            string stringToParse = structure.ExtractStringFrom(t, Stam.Instance, true).Trim();
            if (stringToParse.Length == 0)
            {
                res = defaultValue;
                return true;
            }
            decimal result;

            var sp = Text.LeaveOnlyNumericChars(stringToParse);
            sp = sp.Replace(Number.DecimalSeparator.Value, CultureInfo.InvariantCulture.NumberFormat.NumberDecimalSeparator[0]);


            if (!decimal.TryParse(sp, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out result))
            {
                if (sp.Length > 28)
                    res = decimal.MaxValue;
                else
                    res = 0;
                return false;
            }
            if (_allowNegative && (_minus.CheckIfMatches(stringToParse.TrimStart('0')) || stringToParse.IndexOf('-') >= 0))
            {
                result = result * -1;
            }
            if (!_ignoreFormat && userInput)
            {
                var partsOfNumber = result.ToString(CultureInfo.InvariantCulture).Replace("-", "").Split('.');
                for (int i = 0; i < partsOfNumber.Length; i++)
                {
                    if (i == 0)
                        if (partsOfNumber[i].Length > WholeDigits)
                        {
                            res = 0;
                            return false;
                        }
                    if (i == 1)
                    {
                        if (partsOfNumber[i].Length > DecimalDigits)
                        {
                            res = 0;
                            return false;
                        }

                    }

                }


            }
            res = result;
            return true;
        }


        public Number CropValue(Number val)
        {
            return val.Round(DecimalDigits);
        }

        public string GetFormatString()
        {
            return _formatString;
        }

        public string GetFormattedValue(object value)
        {
            return ToString(Number.Cast(value)).ToString().TrimStart();
        }


        public void DisplayOn(DataDisplayer display, Number value, bool useEmptyValue, string nullDisplayText)
        {
            display.SetRight2Left(false);
            display.SetMaskProvider(_structure);
            if (value == null)
            {
                display.SetDataText(nullDisplayText, _autoSkip);
            }
            else
            {
                display.SetNumberText(ToString(value), _autoSkip, useEmptyValue && value == 0);
            }



        }

        public string ToString(Number value)
        {
            if (ReferenceEquals(value, null))
                return "";
            if (_ignoreFormat) return value.ToNumberString();
            return new ToStringClass(this, value).Result;
        }

        internal static readonly UnFormattedNumericStorage UnFormattedStorate = new UnFormattedNumericStorage();
        public const string NumericChars = "1234567890/+-*., ";

        FormatInfo NumericDisplayTextFormatProvider<Number>.GetFormatInfo()
        {
            return GetFormatInfo();
        }

        public Number ParseRangeInfo(string value)
        {
            return Number.Parse(value);
        }

        public void ParseRangeInfo(string value, Action<Number> andSendTo)
        {
            Number o;
            if (new NumericFormatClass("N").TryParse(value, out o))
                andSendTo(o);
        }

        public Number GetValueForRangeValidation(Number parsedValue)
        {
            if (ReferenceEquals(parsedValue, null))
                return Number.Zero;
            return parsedValue;
        }

        public NumberFormatInfo GetFormatInfo()
        {
            return new NumberFormatInfo(_structure.GetTotalLength(), DecimalDigits, WholeDigits, _allowNegative);
        }










        public Number Crop(Number val, bool fromDb)
        {
            if (_ignoreFormat)
                return val;
            if (ReferenceEquals(val, null))
                return null;
            return val.Crop(fromDb, _decimalDigits);

        }

        NumericStorage _storage = NumericFormatClass.UnFormattedStorate;
        public NumericStorage GetStorage()
        {
            return _storage;
        }
        class IntStorage : NumericStorage
        {
            public void SaveValueTo(Number value, IValueSaver saver)
            {
                if (ReferenceEquals(value, null))
                    saver.SaveNull();

                else
                    value.SaveAsInt(saver);

            }

            public Number LoadValueFrom(IValueLoader loader)
            {
                return loader.GetNumber();
            }
        }
        class DecimalStorage : NumericStorage
        {
            byte _precision, _scale;

            public DecimalStorage(byte precision, byte scale)
            {
                _precision = precision;
                _scale = scale;
            }

            public void SaveValueTo(Number value, IValueSaver saver)
            {
                if (ReferenceEquals(value, null))
                    saver.SaveNull();
                else
                    saver.SaveDecimal(value, _precision, _scale);
            }

            public Number LoadValueFrom(IValueLoader loader)
            {
                if (loader.IsNull())
                    return null;
                return loader.GetNumber();
            }
        }
    }
    interface NumericDisplayTextFormatProvider<Type>
    {
        Type Parse(string inputData, Type defaultValue);
        Type Parse(string inputData);
        Type CropValue(Type val);
        void DisplayOn(DataDisplayer display, Type val, bool useEmptyValue, string nullDisplayText);
        string ToString(Type value);
        FormatInfo GetFormatInfo();
        Type ParseRangeInfo(string value);
        void ParseRangeInfo(string value, Action<Type> andSendTo);
        Type GetValueForRangeValidation(Type parsedValue);
    }


    class NumericDisplayTextProvider<Type> : DisplayTextProvider<Type>
        where Type : DataType
    {
        NumericDisplayTextFormatProvider<Type> _format;
        NumericRange _range;
        string _nullDisplayText;

        public NumericDisplayTextProvider(NumericDisplayTextFormatProvider<Type> format, string range, NumericDisplayTextFormatProvider<Type> rangeOriginalFormat, string nullDisplayText)
        {
            _format = format;
            _range = new NumericRange(range, rangeOriginalFormat);
            _nullDisplayText = nullDisplayText;
        }
        public void ParseDataAndSendItTo(string inputData, Type defaultValue, Action<Type> valueHandler, bool performRangeValidations, Action whatToDoIfFails)
        {
            Type parsedValue = _format.Parse(inputData, defaultValue);
            if (performRangeValidations && !_range.Validate(_format.GetValueForRangeValidation(parsedValue)))
            {
                whatToDoIfFails();
                return;
            }
            valueHandler(parsedValue);
        }
        public Type Crop(Type val)
        {
            return _format.CropValue(val);
        }
        public void DisplayOn(DataDisplayer display, Type val, bool emptyValue)
        {

            _format.DisplayOn(display, val, emptyValue, _nullDisplayText);

        }

        public void SendAllRangeItemsTo(Action<string> collector, Action invalidRange)
        {
            _range.SendAllRangeItemsTo(collector, invalidRange);
        }

        public FormatInfo GetFormatInfo()
        {
            return _format.GetFormatInfo();
        }

        public Text ToText(Type value)
        {
            return _format.ToString(value);
        }

        class NumericRange : RangeTextParserClient
        {
            GenericRangeValidator<Type> _rangeValidator = new GenericRangeValidator<Type>();
            NumericDisplayTextFormatProvider<Type> _formatProvider;
            public NumericRange(string rangeString, NumericDisplayTextFormatProvider<Type> formatProvider)
            {
                _formatProvider = formatProvider;
                RangeTextParser.Parse(rangeString, this, false);
            }
            class ValueValidator : Validator<Type>
            {
                Type _value;
                string _originalString;
                public ValueValidator(Type value, string originalString)
                {
                    _value = value;
                    _originalString = originalString;
                }

                public bool Validate(Type value)
                {
                    return Comparer.Compare(_value, value) == 0;
                }

                public Text GetValueFor(Text val)
                {
                    throw new Error.DidNotAnticipateThis();
                }

                public void SendValueTo(Action<string> addRangeValue, Action invalidRangeValue)
                {
                    addRangeValue(_originalString);
                }
            }
            public void Add(string value, bool startsWithSlashSpace)
            {
                _rangeValidator.AddValidator(new ValueValidator(_formatProvider.ParseRangeInfo(value.Trim()), value));
            }

            public void Add(string fromValue, string toValue)
            {
                Type from = default(Type);
                bool done = false;
                from = _formatProvider.ParseRangeInfo(fromValue.Trim());
                _formatProvider.ParseRangeInfo(toValue.Trim(),
                    to =>
                    {
                        _rangeValidator.AddValidator(new RangeValidator<Type>(
                              from
                              , to));
                        done = true;
                    });

                if (!done)
                    _rangeValidator.AddValidator(new GreaterValidator<Type>(from));


            }
            public bool Validate(Type value)
            {
                return _rangeValidator.Validate(value);
            }

            public void SendAllRangeItemsTo(Action<string> collector, Action invalidRange)
            {
                _rangeValidator.SendValuesTo(collector, invalidRange);
            }
        }
    }
}
