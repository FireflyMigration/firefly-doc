using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Firefly.Box;

namespace WizardOfOz.Witch.Types
{
    class GenericRangeValidator<baseType> : IEnumerable
        where baseType : DataType
    {
        List<Validator<baseType>> _validators = new List<Validator<baseType>>();
        public void AddValidator(Validator<baseType> validator)
        {
            _validators.Add(validator);
        }
        public bool Validate(baseType value)
        {
            if (IsEmpty()) return true;
            foreach (Validator<baseType> validator in _validators)
            {
                if (validator.Validate(value))
                    return true;
            }
            return false;
        }

        public bool IsEmpty()
        {
            return _validators.Count == 0;
        }

        public IEnumerator GetEnumerator()
        {
            return _validators.GetEnumerator();
        }

        public void SendValuesTo(Action<string> collector, Action invalidRange)
        {
            foreach (Validator<baseType> validator in _validators)
            {
                validator.SendValueTo(collector, invalidRange);
            }
        }
    }

    interface Validator<baseType> where baseType : DataType
    {
        bool Validate(baseType value);
        Text GetValueFor(Text val);
        void SendValueTo(Action<string> addRangeValue, Action invalidRangeValue);
    }
    class TextValueValidator : Validator<Text>
    {
        string _value;
        bool _startsWithSpaceSlash;
        public TextValueValidator(string value, bool startsWithSlashSpace)
        {
            _startsWithSpaceSlash = startsWithSlashSpace;
            _value = value;
        }
        public bool Validate(Text origValue)
        {
            var value = origValue.TrimEnd();
            if (value.Length == 0 )
                return _value.StartsWith(" ") || _value.Length == 0;

            if (value.Length > _value.Length)
                return false;
            if (value.Length < _value.Length && value.Length > 0)
                return value.ToUpper(CultureInfo.InvariantCulture) == _value.Remove(value.Length).ToUpper(CultureInfo.InvariantCulture);
            return value.ToUpper(CultureInfo.InvariantCulture) == _value.ToUpper(CultureInfo.InvariantCulture);
        }
        public Text GetValueFor(Text val)
        {
            if (Text.IsNullOrEmpty(val) && _value.Length > 0 && _value[0] == ' ')
                if (!_startsWithSpaceSlash)
                    return "";
            return _value;
        }

        public void SendValueTo(System.Action<string> addRangeValue, System.Action invalidRangeValue)
        {
            addRangeValue(_value);
        }
    }
    class RangeValidator<baseType> : Validator<baseType>
        where baseType : DataType
    {
        baseType _from, _to;

        public RangeValidator(baseType from, baseType to)
        {
            _from = from;
            _to = to;
        }

        public bool Validate(baseType value)
        {
            var f = _from.CompareTo(value);
            var t = _to.CompareTo(value);
            return f == 0 || t == 0 || f <= 0 && t >= 0;
        }

        public Text GetValueFor(Text val)
        {
            return val;
        }

        public void SendValueTo(Action<string> addRangeValue, Action invalidRangeValue)
        {
            invalidRangeValue();
        }
    }
    class GreaterValidator<baseType> : Validator<baseType>
      where baseType : DataType
    {
        baseType _from;

        public GreaterValidator(baseType from)
        {
            _from = from;

        }

        public bool Validate(baseType value)
        {
            var f = _from.CompareTo(value);

            return f <= 0;
        }

        public Text GetValueFor(Text val)
        {
            return val;
        }

        public void SendValueTo(Action<string> addRangeValue, Action invalidRangeValue)
        {
            invalidRangeValue();
        }
    }
}
