using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Testing;

namespace WizardOfOz.Witch.Types
{

    class TextFormat
    {
        static CachedFactory<TextFormat> _cache =
            new CachedFactory<TextFormat>(delegate (string key)
                {
                    return new TextFormat(key);
                });
        public static TextFormat Create(string format)
        {
            return _cache.GetItemFor(format);
        }
        internal static void Clear()
        {
            _cache.Clear();
        }
        public static char CharToIndicateTrim = '~';
        bool _trimResult = false;
        interface Formater
        {
            Text ToText(Text source, TextFormatHelper helper);
            int DataLength { get; }

            Text ExtractStringFrom(string result);
            void AffectDisplay(DataDisplayer display);
            TextFormatInfo GetFormatInfo(bool hebrew);
        }
        class SingleSimpleItemFormatter : StructureBridgeToFormater
        {
            int _length;
            public SingleSimpleItemFormatter(FormatStructure<TextFormatHelper> structure, int length)
                : base(structure)
            {
                _length = length;
            }
            public override Text ToText(Text source, TextFormatHelper helper)
            {
                if (source.Length == _length)
                    return source;
                if (source.Length > _length)
                    return source.Remove(_length);
                return source.PadRight(_length);
            }
        }
        class SingleItemFormater : StructureBridgeToFormater
        {
            int _length;
            public SingleItemFormater(FormatStructure<TextFormatHelper> structure, int length)
                : base(structure)
            {
                _length = length;
            }
            public override Text ToText(Text source, TextFormatHelper helper)
            {
                source = base.ToText(source, helper);
                if (source.Length == _length)
                    return source;

                if (source.Length > _length)
                    return source.Remove(_length);
                return source.PadRight(_length);

            }
        }
        class StructureBridgeToFormater : Formater
        {
            FormatStructure<TextFormatHelper> _structure;

            public StructureBridgeToFormater(FormatStructure<TextFormatHelper> structure)
            {
                _structure = structure;
            }

            public virtual Text ToText(Text source, TextFormatHelper helper)
            {
                return _structure.FormatString(source, helper);
            }

            public int DataLength
            {
                get { return _structure.DataLength; }
            }

            public Text ExtractStringFrom(string result)
            {
                return _structure.ExtractStringFrom(result, TextFormatHelper.Instance);
            }

            public void AffectDisplay(DataDisplayer display)
            {
                display.SetMaskProvider(_structure);
            }

            public TextFormatInfo GetFormatInfo(bool hebrew)
            {
                return new TextFormatInfo(_structure.GetTotalLength(), hebrew, _structure.DataLength);
            }
        }

        Formater _formater = new StructureBridgeToFormater(new FormatStructure<TextFormatHelper>());
        bool _autoSkip = false;
        bool _hebrew = false;
        bool _ignoreFormat = false;
        ImeMode _imeMode = ImeMode.NoControl;
        static int EnforceMax(int length)
        {
            if (length > TextFormatInfo.MaxTextLength)
                return TextFormatInfo.MaxTextLength;
            return length;
        }
        TextFormat(string format)
        {
            if (string.IsNullOrEmpty(format))
            {
                _ignoreFormat = true;
                _dataLength = EnforceMax(int.MaxValue);

                return;
            }
            if (format.Length == 1 && format[0] == CharToIndicateTrim)
            {

                _ignoreFormat = true;
                _dataLength = EnforceMax(int.MaxValue);
                _trimResult = true;
                return;
            }

            FormatStructure<TextFormatHelper> structure = new FormatStructure<TextFormatHelper>();
            _formater = new StructureBridgeToFormater(structure);
            bool hassimpleSingleItem = false;
            FormatReader fr = new FormatReader(format);
            {
                while (!fr.EndOfFormat)
                {
                    if (fr.IsNextCharANumber)
                    {
                        structure.AddDataItem(EnforceMax(fr.ReadNumber(1)));
                        hassimpleSingleItem = true;
                    }
                    else
                    {
                        char c = fr.ReadChar();
                        switch (c)
                        {
                            case 'A':
                                _autoSkip = true;
                                break;
                            case '\\':
                                structure.AddConstant(fr.ReadChar(), fr.ReadNumber());
                                _hasNoConstants = false;
                                break;
                            case '#':
                                structure.AddDataDigit(EnforceMax(fr.ReadNumber(1)));
                                break;
                            case 'X':
                                structure.AddDataItem(EnforceMax(fr.ReadNumber(1)));
                                hassimpleSingleItem = true;
                                break;
                            case 'F':
                                if (Text.StopProcessingFormatOnCharF)
                                {
                                    if (structure.IsEmpty)
                                    {
                                        _ignoreFormat = true;
                                        _dataLength = int.MaxValue;
                                    }
                                    return;
                                }
                                goto default;

                            case 'U':
                                structure.AddDataItem(EnforceMax(fr.ReadNumber(1)),
                                    delegate (int length, MaskCollector collector)
                                    {
                                        collector.AddUpperCase(length);
                                    }, delegate (string originalString)
                                       {
                                           return originalString;
                                       }, (x, h) => h.ToUpper(x));
                                break;
                            case 'L':
                                structure.AddDataItem(EnforceMax(fr.ReadNumber(1)),
                                                       delegate (int length, MaskCollector collector)
                                                       {
                                                           collector.AddLowerCase(length);
                                                       },
                                                       delegate (string originalString)
                                                       {
                                                           return originalString;
                                                       }, (x, h) => h.ToLower(x));
                                break;
                            case 'H':
                                _hebrew = true;
                                break;
                            case 'K':
                                if (char.IsNumber(fr.PeekChar()))
                                {
                                    var x = EnforceMax(fr.ReadNumber());
                                    _imeMode = TranslateImeMode(x);
                                    break;
                                }
                                else
                                    goto default;
                            default:
                                if (c == CharToIndicateTrim)
                                {
                                    _trimResult = true;
                                }
                                else
                                {
                                    structure.AddConstant(c, fr.ReadNumber());
                                    _hasNoConstants = false;
                                }
                                break;
                        }
                    }
                }
            }
            if (structure.IsOnlyOneItem)
            {
                if (hassimpleSingleItem)
                    _formater = new SingleSimpleItemFormatter(structure, structure.DataLength);
                else
                    _formater = new SingleItemFormater(structure, structure.DataLength);
            }
        }

        static ImeMode TranslateImeMode(int x)
        {
            return x == 0
                ? ImeMode.Off
                : x == 1 || x == 2
                    ? ImeMode.Hiragana
                    : x == 3 || x == 4
                        ? ImeMode.Katakana
                        : x == 5 || x == 6
                            ? ImeMode.KatakanaHalf
                            : x == 7
                                ? ImeMode.AlphaFull
                                : x == 8 ? ImeMode.Alpha : ImeMode.NoControl;
        }

        public Text ToText(Text source)
        {
            return ToText(source, TextFormatHelper.Instance);
        }
        public Text ToText(Text source, TextFormatHelper helper)
        {
            var result = source;
            if (!_ignoreFormat)
            {
                result = _formater.ToText(source, helper);
            }
            if (_trimResult && result != null)
                result = result.Trim();
            return result;
        }

        int _dataLength = -1;
        public int DataLength { get { return _dataLength == -1 ? _dataLength = _formater.DataLength : _dataLength; } }
        public Text Parse(string result)
        {
            return _formater.ExtractStringFrom(result);
        }

        public Text CropValue(Text val)
        {
            if (_ignoreFormat)
                return val;
            if (ReferenceEquals(val, null))
                return null;
            Text result = val;
            var dl = DataLength;
            if (result.Length == dl)
                return result; ;
            if (result.Length < dl)
                result = result.PadRight(dl);
            else if (result.Length > dl)
                result = result.Remove(dl);
            return result;
        }
        public bool Right2Left
        {
            get { return _hebrew; }
        }

        internal readonly bool _hasNoConstants = true;



        internal void AffectDisplay(DataDisplayer display)
        {
            if (_imeMode != ImeMode.NoControl)
                display.SetImeMode(_imeMode);
            _formater.AffectDisplay(display);
        }

        TextFormatInfo _formatInfo;
        public TextFormatInfo GetFormatInfo()
        {
            if (_formatInfo == null)
                _formatInfo = _formater.GetFormatInfo(_hebrew);
            return _formatInfo;
        }

        public bool GetAutoSkip()
        {
            return _autoSkip;
        }
    }
    class TextDisplayTextProvider : DisplayTextProvider<Text>
    {
        TextFormat _format;
        TextRange _range;
        string _nullDisplayText = "";

        bool _sendRangeAsIs;
        bool _ignoreRange;
        public TextDisplayTextProvider(string format, string range, string nullDisplayText, string columnFormat)
        {
            _nullDisplayText = nullDisplayText ?? string.Empty;
            _format = TextFormat.Create(format);
            _sendRangeAsIs = false;
            if (!string.IsNullOrEmpty(range) && _format._hasNoConstants && format != columnFormat && !string.IsNullOrEmpty(format))
            {
                var cf = TextFormat.Create(columnFormat);
                _sendRangeAsIs = cf.DataLength != _format.DataLength;
                _ignoreRange = range.StartsWith(",");
            }

            _range = new TextRange(range);
        }

        public TextDisplayTextProvider(string format)
            : this(format, "", "", "")
        {
        }
        public void ParseDataAndSendItTo(string inputData, Text defaultValue, Action<Text> valueHandler, bool performRangeValidations, Action whatToDoIfFails)
        {
            Text parsedData = _format.Parse(inputData);
            if (!performRangeValidations)
            {
                if (parsedData.Length > _format.DataLength)
                    parsedData = parsedData.Remove(_format.DataLength);
            }
            if (performRangeValidations && !_range.Validate(parsedData))
            {
                whatToDoIfFails();
                return;
            }
            if (!performRangeValidations || _ignoreRange)
                valueHandler(parsedData);
            else
                valueHandler(_range.GetValueFor(parsedData));
        }


        public Text Crop(Text val)
        {
            return _format.CropValue(val);
        }

        public void DisplayOn(DataDisplayer display, Text val, bool useEmptyValue)
        {
            display.SetDataText(ToText(val).TrimEnd(), _format.GetAutoSkip());
            display.SetRight2Left(_format.Right2Left);
            _format.AffectDisplay(display);
        }

        public void SendAllRangeItemsTo(Action<string> collector, Action invalidRange)
        {
            _range.SendAllRangeItemsTo(collector, invalidRange);
        }

        public FormatInfo GetFormatInfo()
        {
            return _format.GetFormatInfo();
        }

        public Text ToText(Text value)
        {
            if (object.ReferenceEquals(value, null))
            {
                var x = _nullDisplayText;
                var l = _format.GetFormatInfo().MaxLength;
                if (x.Length > l && l > 0)
                    x = x.Remove(l);
                return x;
            }
            if (_ignoreRange)
                return value;
            if (_sendRangeAsIs)
                return _range.GetValueFor(value);
            return _format.ToText(_range.GetValueFor(value));
        }
    }
    class TextRange : RangeTextParserClient
    {
        GenericRangeValidator<Text> _rangeValidators = new GenericRangeValidator<Text>();
        public TextRange(string rangeString)
        {
            RangeTextParser.Parse(rangeString, this, false);
        }
        public bool Validate(string value)
        {
            return _rangeValidators.Validate(value);
        }
        public void Assert(string value, bool shouldBe)
        {
            Should.Equal(shouldBe, Validate(value), value);
        }
        public Text GetValueFor(Text val)
        {
            if (_rangeValidators.IsEmpty())
                return val;
            foreach (Validator<Text> validator in _rangeValidators)
            {
                if (validator.Validate(val))
                    return validator.GetValueFor(val);
            }
            return val;
        }
        public void Add(string value, bool startsWithSlashSpace)
        {
            _rangeValidators.AddValidator(new TextValueValidator(value.TrimEnd(' '), startsWithSlashSpace));
        }
        public void Add(string fromValue, string toValue)
        {
            _rangeValidators.AddValidator(new RangeValidator<Text>(fromValue.TrimEnd(' '), toValue.Trim(' ')));
        }

        public void SendAllRangeItemsTo(Action<string> collector, Action invalidRange)
        {
            _rangeValidators.SendValuesTo(collector, invalidRange);
        }
    }
}
