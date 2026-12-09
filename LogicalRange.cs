using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box;
using Firefly.Box.Data.Advanced;

namespace WizardOfOz.Witch.Types
{
    class BoolRange : RangeTextParserClient, DisplayTextProvider<Bool>
    {
        GenericRangeValidator<Text> _rangeValidators = new GenericRangeValidator<Text>();
        TextValueValidator _trueValue;
        List<TextValueValidator> _falseValue = new List<TextValueValidator>();
        string _nullDisplayText;
        public BoolRange()
            : this("", "", "")
        {
        }

        TextFormat _format;
        public BoolRange(string rangeString, string format, string nullDisplayText)
        {
            _nullDisplayText = nullDisplayText;
            RangeTextParser.Parse(rangeString, this,false);
            if (_trueValue == null && _falseValue.Count==0)
            {
                Add("True",false);
                Add("False",false);
            }
           /* else if (_falseValue.Count==0)
                Add("");*/
            _format = TextFormat.Create(format);
            return;

        }
        public void Add(string value, bool startsWithSlashSpace)
        {
            TextValueValidator validator = new TextValueValidator(value.TrimEnd(' '),startsWithSlashSpace);
            if (_trueValue == null)
                _trueValue = validator;
            else 
                _falseValue.Add(validator);
            _rangeValidators.AddValidator(validator);
        }
        public void Add(string fromValue, string toValue)
        {
            Add(fromValue,false);
            Add(toValue,false);
        }
        public void ParseDataAndSendItTo(string inputData, Bool defaultValue, Action<Bool> valueHandler, bool performRangeValidations, Action whatToDoIfFails)
        {
            
            if (inputData.Trim().Length == 0)
                valueHandler(defaultValue);
            else
            {
                string parsedInputData = _format.Parse(inputData);
                if (performRangeValidations && !_rangeValidators.Validate(parsedInputData))
                {
                    whatToDoIfFails();
                    return;
                }
                valueHandler(_trueValue.Validate(parsedInputData));
            }
        }
        public Bool CropValue(Bool val)
        {
            return val;
        }
        public Text ToText(Bool val)
        {
            string result = string.Empty;
            if (val == null)
                result = _nullDisplayText;
            else if (val)
                result = _trueValue.GetValueFor("");
            else
                foreach (var v in _falseValue)
                {
                    result = v.GetValueFor("");
                    if (!string.IsNullOrEmpty(result))
                        break;
                }
                
            return _format.ToText(result);

        }


        public void DisplayOn(DataDisplayer display, Bool val, bool emptyValue)
        {
            display.SetDataText(ToText(val), _format.GetAutoSkip());
            display.SetRight2Left(_format.Right2Left);
        }

        public void SendAllRangeItemsTo(Action<string> collector, Action invalidRange)
        {
            _trueValue.SendValueTo(collector, invalidRange);
            foreach (var v in _falseValue)
                v.SendValueTo(collector, invalidRange);
        }

        public FormatInfo GetFormatInfo()
        {
            return _format.GetFormatInfo();
        }
    }
}