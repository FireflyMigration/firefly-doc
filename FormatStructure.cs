using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Firefly.Box;
using Firefly.Box.Data.Advanced;

namespace WizardOfOz.Witch.Types
{
    class Stam
    {
        public static Stam Instance = new Stam();
    }
    class FormatStructure<helperType> : MaskProvider
    {
        List<StructureItem> _structure;
        bool _isNumeric;
        public FormatStructure() : this(false)
        {
        }
        public FormatStructure(FormatStructure<helperType> basedOn)
        {
            _structure = new List<StructureItem>(basedOn._structure);
            _dataLength = basedOn._dataLength;
            _formatString = basedOn._formatString;
            _isNumeric = basedOn._isNumeric;
        }
        public FormatStructure(bool isNumeric)
        {
            _structure = new List<StructureItem>();
            _isNumeric = isNumeric;
        }
        public void Add(StructureItem item)
        {
            _structure.Add(item);
            AfterAdd();

        }


        interface ItemsStrategy
        {
            string GetString(string source, helperType helper);
        }
        class Non : ItemsStrategy
        {
            public static Non Instance = new Non();
            public string GetString(string source, helperType helper)
            {
                return "";
            }
        }
        class Single : ItemsStrategy
        {
            FormatStructure<helperType> _parent;

            public Single(FormatStructure<helperType> parent)
            {
                _parent = parent;
            }

            public string GetString(string s, helperType helper)
            {
                var x = _parent._structure[0];
                var r = x.LengthOfValue;
                if (s.Length < r)
                    s = s.PadRight(r);
                if (s.Length > r)
                    s = s.Remove(r);

                return x.GetString(s, helper);
            }
        }
        class Multiple : ItemsStrategy
        {
            FormatStructure<helperType> _parent;

            public Multiple(FormatStructure<helperType> parent)
            {
                _parent = parent;
            }

            public string GetString(string source, helperType helper)
            {
                var result = new StringBuilder();
                if (source.Length < _parent.DataLength)
                    source = source.PadRight(_parent.DataLength);
                for (int j = 0; j < _parent._structure.Count; j++)
                {
                    var i = _parent._structure[j];
                    var lengthOfValue = i.LengthOfValue;
                    result.Append(i.GetString(source.Substring(0, lengthOfValue), helper));
                    if (source.Length > lengthOfValue)
                        source = source.Substring(lengthOfValue);
                }
                
                return result.ToString();
            }
        }
        void AfterAdd()
        {
            _dataLength = -1;
            if (_structure.Count == 1)
            {
                _formatString = new Single(this);
            }
            else
                _formatString = new Multiple(this);
        }

        public delegate string ProcessString(string originalString);
        public void AddDataItem(int length)
        {
            if (length == 0) return;
            Add(new DataCharacter(length));
        }
        public void AddDataItem(int length, AddToCollector addToCollector, ProcessString processString,Func<string,helperType,string> formatString=null)
        {
            if (length == 0) return;
            Add(new DataCharacter(length, addToCollector, processString, formatString));
        }
        public void AddDataDigit(int length)
        {
            if (length == 0) return;
            Add(new DataDigit(length));
        }
        public void AddDataItemAtStart(int length, AddToCollector addToColector)
        {
            if (length == 0) return;
            int i = 0;
            while (_structure.Count >= i && _structure[i] is Constant)
                i++;
            _structure.Insert(i, new DataCharacter(length, addToColector, a => a,null));
            AfterAdd();
        }

        int _dataLength = -1;
        public int DataLength
        {
            get
            {
                if (_dataLength > -1)
                    return _dataLength;
                var j = 0;
                foreach (StructureItem i in _structure)
                {
                    j += i.LengthOfValue;
                }
                _dataLength = j;
                return _dataLength;
            }
        }
        public int GetTotalLength()
        {
            int result = 0;
            foreach (StructureItem i in _structure)
            {
                result += i.Length;
            }
            return result;
        }

        public bool IsEmpty { get { return _structure.Count == 0; } }
        public string ExtractStringFrom(string formattedString, helperType helper)
        {
            return ExtractStringFrom(formattedString, helper, true);
        }

        public string ExtractStringFrom(string formattedString, helperType helper, bool doNotPad)
        {
            string result = "";
            if (IsEmpty)
            {
                return formattedString;
            }
            else
            {
                foreach (StructureItem i in _structure)
                {
                    var l = i.Length;
                    string currentString = formattedString.Substring(0, Math.Min(formattedString.Length, i.LengthOfValue));
                    if (!doNotPad)
                        currentString = currentString.PadRight(i.LengthOfValue);
                    currentString = i.ProcessString(currentString, helper);
                    result += currentString;
                    formattedString = formattedString.Length > l ? formattedString.Substring(l) : string.Empty;
                }
            }
            return result;
        }

        ItemsStrategy _formatString = Non.Instance;
        public bool IsOnlyOneItem { get { return _structure.Count == 1&&DataLength>0 && DataLength == this.GetTotalLength(); } }

        public string FormatString(string source, helperType helper)
        {
            return _formatString.GetString(source, helper);
        }

        internal interface StructureItem
        {
            int LengthOfValue { get; }
            int Length { get; }
            string GetString(string yourShareOfTheValue, helperType helper);
            string ProcessString(string yourShareOfTheValue, helperType helper);

            void AddToMask(MaskCollector mask);
        }
        class DataDigit : StructureItem
        {
            int _length;
            public DataDigit(int length)
            {
                _length = System.Math.Max(1, length);
            }
            public int LengthOfValue
            {
                get { return _length; }
            }
            public int Length
            {
                get { return _length; }
            }
            public string GetString(string yourShareOfTheValue, helperType helper)
            {
                return yourShareOfTheValue;
            }
            public string ProcessString(string yourShareOfTheValue, helperType helper)
            {
                return yourShareOfTheValue;
            }

            public void AddToMask(MaskCollector mask)
            {
                mask.AddDigit(_length);
            }
        }

        public delegate void AddToCollector(int length, MaskCollector collector);
        class DataCharacter : StructureItem
        {
            int _length;
            AddToCollector _doOnCollector;
            Func<string, helperType, string> _formatString;
            public DataCharacter(int length)
                : this(length, delegate(int l, MaskCollector collector) { collector.AddChar(l); }, delegate(string originalString) { return originalString; },null)
            {

            }

            ProcessString _processString;
            bool _changingTheString = false;
            public DataCharacter(int length, AddToCollector doOnCollector, ProcessString processString, Func<string, helperType, string> formatString)
            {
                _formatString = formatString;
                if (_formatString == null)
                    _formatString = (x, y) => x;
                else
                    _changingTheString = true;
                _length = System.Math.Max(1, length);
                _doOnCollector = doOnCollector;
                _processString = processString;
            }

            public int LengthOfValue
            {
                get { return _length; }
            }
            public int Length
            {
                get { return _length; }
            }
            public string GetString(string yourShareOfTheValue, helperType helper)
            {
                return _formatString (yourShareOfTheValue,helper);
            }
            public string ProcessString(string yourShareOfTheValue, helperType helper)
            {
                return _processString(yourShareOfTheValue);
            }

            public void AddToMask(MaskCollector mask)
            {
                _doOnCollector(_length, mask);
                if (_changingTheString)
                    mask.ChangingTheString();
            }
        }
        class Constant : StructureItem
        {
            string _constant;

            public Constant(char constant, int times)
            {
                times = Math.Min(Math.Max(1, times), 32000);
                _constant = new string(constant, times);

            }
            public int LengthOfValue
            {
                get { return 0; }
            }
            public int Length
            {
                get { return _constant.Length; }
            }

            public string GetString(string yourShareOfTheValue, helperType helper)
            {
                return _constant;
            }

            public string ProcessString(string yourShareOfTheValue, helperType helper)
            {
                return yourShareOfTheValue;
            }

            public void AddToMask(MaskCollector mask)
            {
                mask.AddConstant(_constant);
            }


        }

        internal class DecimalSeparator : StructureItem
        {
            AddToCollector _addToCollector;

            public DecimalSeparator(AddToCollector addToCollector)
            {
                _addToCollector = addToCollector;
            }

            public int LengthOfValue
            {
                get { return 1; }
            }
            public int Length
            {
                get { return 1; }
            }

            public string GetString(string yourShareOfTheValue, helperType helper)
            {
                return yourShareOfTheValue;
            }
            public string ProcessString(string yourShareOfTheValue, helperType helper)
            {
                return yourShareOfTheValue;
            }

            public void AddToMask(MaskCollector mask)
            {
                _addToCollector(1, mask);
            }
        }

        internal void AddConstant(char c, int numOfTimes)
        {
            Add(new Constant(c, numOfTimes));
        }

        public void ProvideMaskTo(MaskCollector collector)
        {
            foreach (StructureItem item in _structure)
            {
                item.AddToMask(collector);
            }
            if (_isNumeric)
                collector.MarkAsNumeric();
        }


        public FormatInfo GetFormatInfo()
        {
            return new FormatInfo(this.GetTotalLength());
        }

        public IEnumerable GetItems()
        {
            return _structure;
        }
    }
}
