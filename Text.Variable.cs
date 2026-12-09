using System;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.Testing;
using WizardOfOz.Witch;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.Data
{
    [ColumnDoc(typeof(Text))]
    public partial class TextColumn : TypedColumnBase<Text>
    {
        public TextColumn()
            : base(null, string.Empty)
        {

        }
        public TextColumn(string name)
            : this(name, null, null)
        {
        }

        public TextColumn(string name, string format)
            : this(name, format, null)
        {
        }

        public TextColumn(string name, string format, string caption)
            : base(name, format, caption, string.Empty)
        {

        }
        internal override ListValueProvider GetListValue()
        {
            if (InternalCleared)
                return (consumer, multiselect) => consumer(null, true);
            var x = Value;
            if (!Text.IsNullOrEmpty(x))
                if (x.Contains("\0"))
                    x = x.Remove(x.IndexOf('\0'));
            return (consumer, multiselect) =>
            {
                if (!multiselect)
                    consumer(x, false);
                else if (x == null)
                    consumer(null, false);
                else
                    RangeTextParser.Parse(x,
                        enumerable =>
                        {
                            var d = false;
                            foreach (var s in enumerable)
                            {
                                consumer((Text)s, false);
                                d = true;
                            }
                            if (!d)
                                consumer(x, false);
                        });
            };
        }
        internal override IColumnStorageSrategy<Text> _getDefaultStorage()
        {
            return new Firefly.Box.Data.Storage.StringTextStorage(this);
        }

        internal override bool IsSubstringLessOrEqualTo(Text valueToCompareFrom, Text valueToCompareTo)
        {
            return valueToCompareFrom.Substring(0, valueToCompareTo.Length) <= valueToCompareTo;
        }

        protected internal override Text Cast(object value)
        {
            return Text.Cast(value);
        }


        internal override FilterBase GetEqualToFilter(object value)
        {
            if (value != null)
            {
                var x = value.ToString().TrimEnd(' ');
                if (x == "*")
                    return new WizardOfOz.Witch.DataAccess.FiterConditionDelegateBridgeToCondition(
                        delegate (WizardOfOz.Witch.DataAccess.Filter f, bool supportWildCard)
                        {
                            ColumnFilterValue item = new myValueWhereMeaningFullItem(this, "*", false);
                            if (item != null)
                                f.AddEqual(this, item);
                        });
            }
            return base.GetEqualToFilter(value);
        }

        internal override bool AlwaysIncludeInNonDbFilter()
        {
            return true;
        }


        internal override DisplayTextProvider<Text> _CreateDisplayTextProvider(string format, string range, string nullDisplayText)
        {

            return new TextDisplayTextProvider(format, range, nullDisplayText, Format);
        }

        internal override Type GetBasicType()
        {
            return typeof(string);
        }

        internal override Text GetDefaultValueInsteadOfNullWhenNoNullIsAllowed()
        {
            return "";
        }

        TextFormat _textFormat = TextFormat.Create(null);

        protected override bool DbAreEqual(Text a, Text b)
        {
            if (ReferenceEquals(a, null))
                return ReferenceEquals(b, null);
            if (ReferenceEquals(b, null))
                return false;
            return a.Equals(b);
        }
        protected override bool AreEqualOrdinal(Text a, Text b)
        {
            if (ReferenceEquals(a, null))
                return ReferenceEquals(b, null);
            if (ReferenceEquals(b, null))
                return false;
            return a.EqualsOrdinal(b);
        }

        protected override int Compare(Text a, Text b)
        {
            return Text.Compare(a, b);


        }

        protected override void OnFormatChanged(string value)
        {
            _textFormat = TextFormat.Create(value);
            DefaultValue = _CropValue(DefaultValue, false);
        }

        internal FilterBase Like(Text expression)
        {
            return Like(delegate { return expression; });
        }
        internal FilterBase Like(Func<Text> expression)
        {
            return _StartsWith(new ExpressionClass<Text>(expression));
        }

        /// <summary>
        /// Returns a filter that checks if the text starts with the specified value.
        /// </summary>
        /// <param name="value">Value to check for</param>
        /// <returns>The filter</returns>
        public FilterBase StartsWith(Text value)
        {
            return StartsWith(delegate { return value; });
        }
        /// <summary>
        /// Returns a filter that checks if the text starts with the specified value.
        /// </summary>
        /// <param name="expression">A method that returns the value to check for</param>
        /// <returns>The filter</returns>
        public FilterBase StartsWith(Func<Text> expression)
        {
            return _StartsWith(new TypedColumnBase<Text>.ExpressionClass<Text>(expression));
        }
        FilterBase _StartsWith(ReferenceForFilter<Text> to)
        {
            return new WizardOfOz.Witch.DataAccess.FiterConditionDelegateBridgeToCondition(
                delegate (WizardOfOz.Witch.DataAccess.Filter f, bool supportWildCard)
                {
                    ColumnFilterValue item = _GetWhereMeaningFullItemFor(to.Value);
                    if (item != null)
                        f.AddStartsWith(this, item);
                });
        }

        char[] _filterWildCards = new char[0];
        internal protected virtual char[] FilterWildcards
        {
            get { return _filterWildCards; }
            set { _filterWildCards = value; }
        }
        protected internal bool UseBackslashToDistinguishWildcards { get; set; }
        internal override ColumnFilterValue _getMyColumnWhereMeaningfillItem(ColumnFilterValue c, ReferenceForFilter<Text> to, TypedColumnBase<Text> parent)
        {
            var baseResult = base._getMyColumnWhereMeaningfillItem(c, to, parent);
            if (FilterWildcards.Length == 0)
                return baseResult;
            return new myColumnFilterValue(baseResult, to, this);


        }
        class myColumnFilterValue : ColumnFilterValue
        {
            ColumnFilterValue _decorated;
            ReferenceForFilter<Text> _val;
            TextColumn _col;
            public myColumnFilterValue(ColumnFilterValue decorated, ReferenceForFilter<Text> val, TextColumn col)
            {
                _col = col;
                _val = val;
                _decorated = decorated;
            }

            public ColumnBase SendIdentifierTo(IdentifierProvider provider)
            {
                return _decorated.SendIdentifierTo(provider);
            }

            public void SaveYourValueToDb(IValueSaver handler)
            {
                _decorated.SaveYourValueToDb(handler);
            }

            public int CompareToCurrentValueOfColumn()
            {
                return _decorated.CompareToCurrentValueOfColumn();
            }

            public bool IsEqualToCurrentValueOfColumn(bool ignoreCase)
            {
                return _decorated.IsEqualToCurrentValueOfColumn(ignoreCase);
            }

            public bool CompareIfCurrentValueStartsWithYourValue(bool ignoreCase)
            {
                return _decorated.CompareIfCurrentValueStartsWithYourValue(ignoreCase);
            }

            public int CompareTo(object value)
            {
                return _decorated.CompareTo(value);
            }

            public int CompareTo(ColumnFilterValue value)
            {
                return _decorated.CompareTo(value);
            }

            public bool DoesValuesStartsWithYou(string s)
            {
                return _decorated.DoesValuesStartsWithYou(s);
            }

            public void FixYourValue()
            {
                _decorated.FixYourValue();
            }

            public bool IsNull()
            {
                return _decorated.IsNull();
            }

            public void Visit(ColumnFilterValueVisitor visitor)
            {
                if (!_val.CanYouBeQueried())
                    return;
                string s = _val.Value;
                if (s == null)
                    return;
                s = s.ToString().TrimEnd(' ');
                foreach (var c in _col.FilterWildcards)
                {
                    int i = s.IndexOf(c);

                    if (i > -1)
                    {
                        bool endsWithAestrc = s[s.Length - 1] == c;
                        if (i == 0)
                        {
                            visitor.AestricText("", endsWithAestrc);
                            return;
                        }
                        else
                        {
                            s = s.Remove(i);

                            visitor.AestricText(s, endsWithAestrc);
                            return;
                        }
                    }
                }
            }

            public void IfYouBelongTo(Entity referenceEntity, Action<ColumnBase, ColumnFilterValue> call)
            {
                if (_col.Entity == referenceEntity)
                    call(_col, null);
            }
        }

        internal override ColumnFilterValue _CreateValueFilterValue(Text value, bool supportWildCard)
        {
            if (supportWildCard && FilterWildcards.Length > 0)
            {
                var s = value.ToString().TrimEnd(' ');
                var s2 = s;
                var s3 = value.ToString().TrimEnd(' ', '\0');
                if (UseBackslashToDistinguishWildcards)
                    s2 = s.Replace(@"\\", @"\");
                foreach (var c in FilterWildcards)
                {
                    int i = s.IndexOf(c);

                    if (i > -1)
                    {
                        if (UseBackslashToDistinguishWildcards)
                        {
                            if (i > 0 && s[i - 1] == '\\' && !(i > 1 && s[i - 2] == '\\'))
                            {
                                s2 = s.Replace("\\"+c,c.ToString()).Replace(@"\\", @"\");
                                continue;
                            }
                        }

                        bool endsWithAestric = s3[s3.Length - 1] == c;
                        if (i == 0)
                            if (endsWithAestric)
                                return null;
                            else
                                return new AestrickColumnFilterValue(base._CreateValueFilterValue("", supportWildCard), "", this, endsWithAestric);
                        else
                        {
                            s = s3.Remove(i);
                            s2 = s;
                            if (UseBackslashToDistinguishWildcards)
                                s2 = s2.Replace(@"\\", @"\");
                            return new AestrickColumnFilterValue(base._CreateValueFilterValue(s2, supportWildCard), s2, this, endsWithAestric);
                        }
                    }
                }
                return base._CreateValueFilterValue(s2.PadRight(value.Length), supportWildCard);
            }
            return base._CreateValueFilterValue(value, supportWildCard);
        }

        internal override bool _StartsWithIgnoreCase(string value, string startsWith)
        {
            if (startsWith.Length > value.Length) return false;
            var charArr = startsWith.ToCharArray();
            for (var i = 0; i < charArr.Length; i++)
            {
                if (charArr[i] == '_')
                    charArr[i] = value[i];
            }
            return value.StartsWith(new string(charArr), StringComparison.CurrentCultureIgnoreCase);
        }

        class AestrickColumnFilterValue : ColumnFilterValue
        {
            ColumnFilterValue _cfv;
            public readonly Text Value;
            TextColumn _parent;
            myValueWhereMeaningFullItem _valueItem;
            bool _endsWithAestric;

            public AestrickColumnFilterValue(ColumnFilterValue cfv, Text value, TextColumn parent, bool endsWithAestric)
            {
                _parent = parent;
                _cfv = cfv;
                Value = value;
                _valueItem = new myValueWhereMeaningFullItem(_parent, Value, false);
                _endsWithAestric = endsWithAestric;
            }

            public ColumnBase SendIdentifierTo(IdentifierProvider provider)
            {
                return _cfv.SendIdentifierTo(provider);
            }

            public void SaveYourValueToDb(IValueSaver handler)
            {
                _parent.Storage.SaveTo(Value, handler);
            }

            public int CompareToCurrentValueOfColumn()
            {
                return _valueItem.CompareToCurrentValueOfColumn();
            }

            public bool IsEqualToCurrentValueOfColumn(bool ignoreCase)
            {
                return _valueItem.IsEqualToCurrentValueOfColumn(ignoreCase);
            }

            public bool CompareIfCurrentValueStartsWithYourValue(bool ignoreCase)
            {
                return _valueItem.CompareIfCurrentValueStartsWithYourValue(ignoreCase);
            }

            public int CompareTo(object value)
            {
                return _valueItem.CompareTo(value);
            }

            public int CompareTo(ColumnFilterValue value)
            {
                return _valueItem.CompareTo(value);
            }



            public bool DoesValuesStartsWithYou(string s)
            {
                return _valueItem.DoesValuesStartsWithYou(s);
            }

            public void FixYourValue()
            {
                _cfv.FixYourValue();
            }

            public bool IsNull()
            {
                return false;
            }

            public void Visit(ColumnFilterValueVisitor visitor)
            {
                visitor.AestricText(Value, _endsWithAestric);
            }

            public void IfYouBelongTo(Entity referenceEntity, Action<ColumnBase, ColumnFilterValue> call)
            {
                _cfv.IfYouBelongTo(referenceEntity, call);
            }
        }
        class AestricVsitor : ColumnFilterValueVisitor
        {
            public Text Value = null;
            public bool isAestric = false, EndsWithAestric;

            public void AestricText(Text value, bool endsWithAestric)
            {
                Value = value;
                isAestric = true;
                this.EndsWithAestric = endsWithAestric;
            }
        }
        internal override void _implementIsLessOrEqualTo(ColumnFilterValue item, Filter f, bool supportWildCard)
        {
            if (!supportWildCard)
            {
                base._implementIsLessOrEqualTo(item, f, supportWildCard);
                return;
            }
            var ae = new AestricVsitor();
            item.Visit(ae);
            if (ae.isAestric)
                f.AddLessOrEqualWithWildcard(this, ae.Value, new AestrickColumnFilterValue(item, ae.Value, this, ae.EndsWithAestric));
            else
                base._implementIsLessOrEqualTo(item, f, supportWildCard);
        }
        internal override void _implementIsEqualTo(ColumnFilterValue item, Filter f, bool supportWildCard)
        {
            if (!supportWildCard)
            {
                base._implementIsEqualTo(item, f, supportWildCard);
                return;
            }
            var ae = new AestricVsitor();
            item.Visit(ae);
            if (ae.isAestric)

            {
                var x = new AestrickColumnFilterValue(item, ae.Value, this, ae.EndsWithAestric);
                if (ae.EndsWithAestric)
                    f.AddStartsWith(this, x);
                else
                    f.AddEqual(this, x);
            }

            else
                base._implementIsEqualTo(item, f, supportWildCard);
        }
        internal override void _implementIsGreaterOrEqualTo(ColumnFilterValue item, Filter f, bool supportWildCard)
        {
            if (!supportWildCard)
            {
                base._implementIsGreaterOrEqualTo(item, f, supportWildCard);
                return;
            }
            var ae = new AestricVsitor();
            item.Visit(ae);
            if (ae.isAestric)
                f.AddGreaterOrEqual(this, new AestrickColumnFilterValue(item, ae.Value, this, ae.EndsWithAestric));
            else
                base._implementIsGreaterOrEqualTo(item, f, supportWildCard);
        }
        internal override void _implementBetweenValues(ColumnFilterValue fromValue, ColumnFilterValue toValue, Filter f, bool supportWildCard)
        {
            if (!supportWildCard)
            {
                base._implementBetweenValues(fromValue, toValue, f, supportWildCard);
                return;
            }
            var from = new AestricVsitor();
            var to = new AestricVsitor();

            fromValue.Visit(from);
            toValue.Visit(to);
            if (fromValue.CompareTo(toValue) == 0 && ((!from.isAestric && !to.isAestric) ))
                _implementIsEqualTo(fromValue, f, supportWildCard);
            else
                if (to.isAestric)
            {
                if (from.isAestric)
                    f.AddGreaterOrEqual(this, new AestrickColumnFilterValue(fromValue, from.Value, this, from.EndsWithAestric));
                else
                    f.AddGreaterOrEqual(this, fromValue);
                if (to.Value.Length > 0)
                    f.AddLessOrEqualWithWildcard(this, to.Value, new AestrickColumnFilterValue(toValue, to.Value, this, to.EndsWithAestric));
            }
            else if (from.isAestric && (from.Value == null || from.Value.Length == 0))
                f.AddLessOrEqual(this, toValue);

            else
                base._implementBetweenValues(fromValue, toValue, f, supportWildCard);
        }


        public new TextFormatInfo FormatInfo
        {
            get
            {
                return _textFormat.GetFormatInfo();
            }
        }

        internal override Text _CropValue(Text value, bool fromDB)
        {
            return _textFormat.CropValue(value);
        }
        internal override void CropAndSendTo(object value, Action<Text> to)
        {
            Text n;
            if (Text.TryCast(value, out n))
            {
                to(_CropValue(n, false));
            }
        }
        public Text Flip()
        {
            if (ReferenceEquals(Value, null))
                return null;
            return Value.Reverse();
        }
        public Text ToLower()
        {
            if (ReferenceEquals(Value, null))
                return null;
            return Value.ToLower();
        }
        public Text ToUpper()
        {
            if (ReferenceEquals(Value, null))
                return null;
            return Value.ToUpper();
        }
        public Text ToUpper(CultureInfo culture)
        {
            if (ReferenceEquals(Value, null))
                return null;
            return Value.ToUpper(culture);
        }
        public Text Trim()
        {
            if (ReferenceEquals(Value, null))
                return null;
            return Value.Trim();
        }
        public Text TrimEnd()
        {
            if (ReferenceEquals(Value, null))
                return null;
            return Value.TrimEnd();
        }
        public Text TrimStart()
        {
            if (ReferenceEquals(Value, null))
                return null;
            return Value.TrimStart();
        }
        public int IndexOf(Text textToLookFor)
        {
            return Value.IndexOf(textToLookFor);
        }
        public Text Right(int numOfChars)
        {
            if (ReferenceEquals(Value, null))
                return null;
            return Value.Right(numOfChars);
        }
        public Text Left(int numOfChars)
        {
            if (ReferenceEquals(Value, null))
                return null;
            return Value.Left(numOfChars);
        }
        public Text Substring(int fromPosition)
        {
            if (ReferenceEquals(Value, null))
                return null;
            return Value.Substring(fromPosition);
        }
        public Text Substring(int fromPosition, int length)
        {
            if (ReferenceEquals(Value, null))
                return null;
            return Value.Substring(fromPosition, length);
        }

        internal override bool _UseInputRangeOnIncrementalSearch()
        {
            return false;
        }
    }
}

namespace Firefly.Box
{
    public partial class Text
    {
        static Text _Empty = string.Empty;

        ///<summary>
        /// Represents an empty Text
        ///</summary>
        public static Text Empty
        {
            get { return _Empty; }
        }
    }
}
