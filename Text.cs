using System;
using System.CodeDom;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Testing;
using WizardOfOz.Witch;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;
using WizardOfOz.Witch.UI.Designer;
using Comparer = Firefly.Box.Advanced.Comparer;

namespace Firefly.Box
{
    /// <summary>
    /// This class represents Text and all the available functionality around it.
    /// </summary>
    /// <remarks>
    /// Note that <this/> comparison is done using trim end on both values, such as "abc" and "abc   " are considered equal.</remarks>
    [System.ComponentModel.TypeConverter(typeof(Text.TypeConverter))]
    [DebuggerDisplay("{ToString()}")]
    public partial class Text : Advanced.DataTypeBase, DataType, IEnumerable<Char>
    {
        string _string;
        int _additionalSpaces = 0;
        void SetAdditionalSpaces(int spaces)
        {
            if (spaces >= 0)
                _additionalSpaces = spaces;
        }

        public Text(string s)
        {
            _string = s;
            if (_string == null) _string = "";
        }
        bool DataType.IsSpecialNullValue()
        {
            return IsSpecialNullInstance();
        }
        protected virtual bool IsSpecialNullInstance()
        {
            return false;
        }
        /// <summary>
        /// Initializes a new instance of the Text class to the value indicated by a specified text repeated a specified number of times.
        /// </summary>
        /// <param name="text">a text</param>
        /// <param name="count">The number of times text occurs.</param>
        public Text(Text text, int count)
        {
            var s = (string)text;
            var l = s.Length;
            if (l == 0 || count <= 0)
                _string = "";
            else if (l == 1)
                _string = new string(s[0], count);
            else
            {
                var result = new StringBuilder();
                for (int i = 0; i < count; i++)
                    result.Append(s);
                _string = result.ToString();
            }
        }
        /// <summary>
        /// Initializes a new instance of the Text class to the value indicated by a specified char repeated a specified number of times.
        /// </summary>
        /// <param name="c">a text</param>
        /// <param name="count">The number of times text occurs.</param>
        public Text(Char c, int count)
        {
            _string = new string(c, count);
        }


        internal static Text LeaveOnlyNumericChars(Text stringToParse)
        {
            return LeaveOnlyNumericChars(stringToParse._string);
        }

        static HashSet<char> _digits = new HashSet<char>("1234567890".ToCharArray());
        internal static string LeaveOnlyNumericChars(string stringToParse)
        {
            var result = new StringBuilder();
            bool foundDecimalSeparator = false;
            var separatorChar = Number.DecimalSeparator.Value;
            foreach (char c in stringToParse.ToString())
            {
                if (!foundDecimalSeparator && c == separatorChar)
                {
                    result.Append(c);
                    foundDecimalSeparator = true;
                }
                else if (_digits.Contains(c))
                {
                    result.Append(c);
                }
            }
            return result.ToString();
        }

        internal static string SpeedTrimEndSpace(string s)
        {
            if (s.Length == 0)
                return s;
            if (s[s.Length - 1] != ' ')
                return s;
            return s.TrimEnd(' ');
        }
        internal static string SpeedTrimEndAll(string s)
        {
            if (s.Length == 0)
                return s;

            switch (s[s.Length - 1])
            {
                case ' ':
                case '\r':
                case '\n':
                case '\t':
                    return s.TrimEnd();
                default:
                    return s;

            }

        }
        internal static string SpeedTrimSpace(string s)
        {
            if (s.Length == 0)
                return s;
            var start = s[0];
            var end = s[s.Length - 1];
            if (start != ' ' && end != ' ')
                return s;
            else if (start != ' ')
                return s.TrimEnd(' ');
            else return s.Trim(' ');

        }
        public static bool StopProcessingFormatOnCharF { get; set; }


        class TypeConverter : System.ComponentModel.TypeConverter
        {
            public override bool CanConvertFrom(System.ComponentModel.ITypeDescriptorContext context, Type sourceType)
            {
                return sourceType == typeof(string);
            }
            public override bool CanConvertTo(System.ComponentModel.ITypeDescriptorContext context, Type destinationType)
            {
                return destinationType == typeof(string);
            }
            public override object ConvertFrom(System.ComponentModel.ITypeDescriptorContext context,
                                               System.Globalization.CultureInfo culture, object value)
            {
                return Text.Cast(value);
            }
            public override object ConvertTo(System.ComponentModel.ITypeDescriptorContext context,
                                             System.Globalization.CultureInfo culture, object value, Type destinationType)
            {
                if (destinationType == typeof(string))
                    return (string)(Text)value;
                return base.ConvertTo(context, culture, value, destinationType);
            }
        }


        /// <summary>
        /// Gets the Text length.
        /// </summary>
        public int Length
        {
            get
            {
                return _string.Length + _additionalSpaces;
            }
        }


        object DataType.ConvertTo(Type type)
        {
            return ConvertToPrivate(type);
        }

        object ConvertToPrivate(Type type)
        {
            if (type == typeof(string))
                return this.TrimEnd().ToString();
            return this;
        }
        public static bool operator ==(Text a, Text b)
        {
            return Comparer.Equal(a, b);
        }
        public static bool operator !=(Text a, Text b)
        {
            return !Comparer.Equal(a, b);
        }
        public static Bool operator >(Text a, Text b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return Comparer.Compare(a, b) > 0;
        }
        public static Bool operator <(Text a, Text b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return Comparer.Compare(a, b) < 0;
        }
        public static Bool operator >=(Text a, Text b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return Comparer.Compare(a, b) >= 0;
        }
        public static Bool operator <=(Text a, Text b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return Comparer.Compare(a, b) <= 0;
        }
        public override int CompareTo(object obj)
        {
            if (obj == null)
                return -1;
            Text b;
            if (TryCast(obj, out b))
            {
                return _textComparer.TrimAndCompare(_string, _additionalSpaces, b._string, b._additionalSpaces);
            }
            throw new ArgumentException("Object must be of type Text");
        }
        static ITextComparer _textComparer = new DefaultTextComparer();
        public static ITextComparer TextComparer { get { return _textComparer; } set { _textComparer = value; } }

        public class DefaultTextComparer : ITextComparer
        {
            StringComparison _comparison = StringComparison.Ordinal;


            public bool StartsWith(string theString, string theSubstring)
            {
                return theString.StartsWith(theSubstring, _comparison);
            }

            public int TrimAndCompare(string a, int additionalSpacesA, string b, int additionalSpacesB)
            {
                //       return Compare(a.TrimEnd(' '), b.TrimEnd(' '));
                int la = a.Length;
                int lb = b.Length;
                if (la >= lb)
                {
                    for (int i = 0; i < lb; i++)
                    {
                        if (a[i] == b[i])
                            continue;
                        return a[i].CompareTo(b[i]);
                    }
                    for (int i = lb; i < la; i++)
                    {
                        if (a[i] == ' ')
                            continue;
                        if (i - lb < additionalSpacesB)
                            return a[i].CompareTo(' ');
                        else
                            return 1;
                    }
                    return 0;
                }
                else
                {
                    for (int i = 0; i < la; i++)
                    {
                        if (a[i] == b[i])
                            continue;
                        return a[i].CompareTo(b[i]);
                    }
                    for (int i = la; i < lb; i++)
                    {
                        if (' ' == b[i])
                            continue;
                        if (i - la < additionalSpacesA)
                            return ' '.CompareTo(b[i]);
                        else
                            return -1;
                    }
                    return 0;
                }
            }

            public bool AreEqualTrim(string a, string b)
            {
                //        return AreEqual(a.TrimEnd(' '), b.TrimEnd(' '));
                int la = a.Length;
                int lb = b.Length;
                if (la >= lb)
                {
                    for (int i = 0; i < lb; i++)
                    {
                        if (a[i] != b[i])
                            return false;

                    }
                    for (int i = lb; i < la; i++)
                    {
                        if (a[i] != ' ')
                            return false;
                    }
                    return true;
                }
                else
                {
                    for (int i = 0; i < la; i++)
                    {
                        if (a[i] != b[i])
                            return false;

                    }
                    for (int i = la; i < lb; i++)
                    {
                        if (b[i] != ' ')
                            return false;
                    }
                    return true;
                }
            }

            public bool AreEqualOrdinalTrim(string a, string b)
            {
                return AreEqualTrim(a, b);
            }
        }
        public interface ITextComparer
        {
            bool StartsWith(string theString, string theSubstring);
            int TrimAndCompare(string a, int additionalSpacesA, string b, int additionalSpacesB);
            bool AreEqualTrim(string a, string b);
            bool AreEqualOrdinalTrim(string a, string b);
        }
        public static implicit operator string(Text t)
        {
            if ((object)t == null)
                return null;
            return t.ToString();
        }

        public static implicit operator Text(string s)
        {
            if (s == null)
                return null;
            return new Text(s);
        }
        public static implicit operator Text(char s)
        {
            return new Text(s.ToString());
        }
        public static implicit operator Text(System.Windows.Forms.Keys keys)
        {
            return WizardOfOz.Witch.Engine.KeyCombination.KeysToString(keys);

        }
        public static Text operator +(Text t, System.Windows.Forms.Keys keys)
        {
            if (object.ReferenceEquals(t, null))
                return null;
            return t + (Text)keys;
        }
        public static Text operator +(Text t, Text b)
        {
            if (object.ReferenceEquals(t, null) || object.ReferenceEquals(b, null))
                return null;
            return t.ToString() + b.ToString();
        }

        internal bool Equals(Text obj, StringComparison comparison)
        {
            return string.Equals(_string.TrimEnd(' '), obj._string.TrimEnd(' '), comparison);
        }

        public IEnumerator<char> GetEnumerator()
        {
            return ToString().GetEnumerator();
        }

        public override string ToString()
        {
            if (_additionalSpaces == 0)
                return _string;
            return _string + new string(' ', _additionalSpaces);
        }
        public override int GetHashCode()
        {
            return _string.GetHashCode();
        }
        public override bool Equals(object obj)
        {

            return EqualsOrdinal(obj);
        }
        internal bool EqualsOrdinal(object obj)
        {
            Text b = obj as Text;
            if (object.ReferenceEquals(obj, null))
                return false;
            if (object.ReferenceEquals(b, null))
                if (!Text.TryCast(obj, out b))
                    return false;
            return _textComparer.AreEqualOrdinalTrim(_string, b._string);
        }
        internal bool Equals(object obj, StringComparison comparison)
        {
            Text b = obj as Text;
            if (object.ReferenceEquals(obj, null))
                return false;
            if (object.ReferenceEquals(b, null))
                if (!Text.TryCast(obj, out b))
                    return false;
            return Equals(b, comparison);
        }
        public bool Equals(Text b)
        {
            return _textComparer.AreEqualTrim(_string, b._string);

        }

        [Doc.Cast]
        public static Text Cast(object basedOn)
        {
            Text result;
            if (TryCast(basedOn, out result))
                return result;
            try
            {


                Number n;
                if (Number.TryCast(basedOn, out n))
                    return n.ToDecimal().ToString(CultureInfo.InvariantCulture);


                return Convert.ToString(basedOn);
            }
            catch
            {
                throw new InvalidOperationException(string.Format("Can't convert from {0} to text", basedOn.GetType()));
            }

        }
        [Doc.TryCast]
        public static bool TryCast(object basedOn, out Text result)
        {
            if (basedOn == null || DBNull.Value.Equals(basedOn))
            {
                result = null;
                return true;
            }
            if (basedOn is Text)
            {
                result = (Text)basedOn;
                return true;
            }
            if (basedOn is string)
            {
                result = (string)basedOn;
                return true;
            }
            TypedColumnBase<Text> reference = basedOn as TypedColumnBase<Text>;
            if (reference != null)
            {
                result = reference.Value;
                return true;
            }
            result = null;
            return false;
        }
        internal Text LeaveOnlyCharactersWithin(string charsToInclude)
        {
            string result = "";
            foreach (char c in _string)
            {
                if (charsToInclude.IndexOf(c) > -1)
                {
                    result += c;
                }
            }
            return result;

        }

        System.Collections.IEnumerator IEnumerable.GetEnumerator()
        {
            return ToString().GetEnumerator();
        }
        /// <summary>
        /// Replaces all the occurrences of the <paramref name="textToLookFor"/> with the <paramref name="textToReplace"/>
        /// </summary>
        /// <param name="textToLookFor">The text to look for and replace</param>
        /// <param name="textToReplace">The text to replace to</param>
        /// <returns>The Text after replacing all the occurrences of the <paramref name="textToLookFor"/> with the <paramref name="textToReplace"/></returns>
        public Text Replace(Text textToLookFor, Text textToReplace)
        {
            return ToString().Replace(textToLookFor, textToReplace);
        }


        public int IndexOf(char p)
        {
            if (p == ' ')

                return ToString().IndexOf(p);
            else
                return _string.IndexOf(p);
        }

        /// <summary>
        /// Checks if the Text contains the <paramref name="textToLookFor"/>
        /// </summary>
        /// <param name="textToLookFor">The text to look for</param>
        /// <returns>True if the text is found, otherwise false</returns>
        public bool Contains(Text textToLookFor)
        {
            return ToString().Contains(textToLookFor);
        }


        /// <summary>
        /// Returns a trimmed version of the text.
        /// </summary>
        /// <returns></returns>
        public Text Trim()
        {
            return Trim(' ');
        }
        public Text Trim(char c)
        {
            return _string.Trim(c);
        }
        public Text PadRight(int totalWidth)
        {

            var r = new Text(_string);
            r.SetAdditionalSpaces(totalWidth - _string.Length);
            return r;
        }
        public Text Remove(int fromPosition)
        {
            if (fromPosition < _string.Length)
                return _string.Remove(fromPosition);
            else
            {
                Text result = new Text(_string);
                result.SetAdditionalSpaces(fromPosition - _string.Length);
                return result;
            }
        }

        /// <summary>
        /// Returns the text without space characters at the end
        /// </summary>
        /// <returns>The text without space characters at the end</returns>
        public Text TrimEnd()
        {
            return _string.TrimEnd(' ');
        }
        public Text TrimEnd(char c)
        {
            return _string.TrimEnd(c);
        }

        /// <summary>
        /// Returns the text without space characters at the start
        /// </summary>
        /// <returns>The text without space characters at the start</returns>
        public Text TrimStart()
        {
            return TrimStart(' ');
        }
        public Text TrimStart(char c)
        {
            var x = _string.TrimStart(c);
            if (x.Length == 0)
                return Text.Empty;
            return x + new string(' ', _additionalSpaces);
        }
        /// <summary>
        /// Returns the <paramref name="numOfChars"/> characters from the start of the text
        /// </summary>
        /// <param name="numOfChars">The number of chars to extract</param>
        /// <returns>The <paramref name="numOfChars"/> left characters</returns>
        public Text Left(int numOfChars)
        {
            return Substring(0, numOfChars);
        }
        /// <summary>
        /// Returns a copy of the text in lowercase
        /// </summary>
        /// <returns>a copy of the text in lowercase</returns>
        public Text ToLower()
        {
            return _string.ToLower() + new string(' ', _additionalSpaces);
        }
        /// <summary>
        /// Returns a flipped copy of this text
        /// </summary>
        /// <returns>a flipped copy of this text</returns>
        public Text Reverse()
        {
            var result = new StringBuilder(_string);
            int i = 0;
            foreach (char c in _string)
                result[_string.Length - (++i)] = c;
            return new string(' ', _additionalSpaces) + result.ToString();

        }
        public override string ToString(string format)
        {
            return ToText(format);
        }
        public Text ToText(string format)
        {
            return TextFormat.Create(format).ToText(this);
        }

        /// <summary>
        /// Returns a copy of the text in uppercase
        /// </summary>
        /// <returns>a copy of the text in uppercase</returns>
        public Text ToUpper()
        {
            return _string.ToUpper();
        }
        /// <summary>
        /// Returns a copy of the text in uppercase
        /// </summary>
        /// <returns>a copy of the text in uppercase</returns>
        public Text ToUpper(CultureInfo culture)
        {
            return _string.ToUpper(culture);
        }
        /// <summary>
        /// Returns the index of the first occurrence of the <paramref name="textToLookFor"/>
        /// </summary>
        /// <remarks>
        /// If no value is found -1 is returned</remarks>
        /// <param name="textToLookFor">The text to look for</param>
        /// <returns>the index of the first occurrence of the <paramref name="textToLookFor"/></returns>
        public int IndexOf(Text textToLookFor)
        {
            if (textToLookFor.Length == 0)
                return 0;
            if (textToLookFor._additionalSpaces == 0)
            {
                if (_additionalSpaces == 0 || textToLookFor._string[textToLookFor._string.Length - 1] != ' ')
                    return _string.IndexOf(textToLookFor._string, StringComparison.Ordinal);
                else
                {
                    var s = textToLookFor._string.TrimEnd(' ');
                    if (s.Length == 0)
                    {
                        if (_string.Length == 0)
                            if (_additionalSpaces >= textToLookFor._string.Length)
                            {
                                return 0;
                            }
                            else return -1;
                        else
                        {
                        }
                    }
                }
            }


            return ToString().IndexOf(textToLookFor, StringComparison.Ordinal);
        }


        /// <summary>
        /// Returns the <paramref name="numOfChars"/> characters from the end of the text.
        /// </summary>
        /// <param name="numOfChars">The number of chars to extract</param>
        /// <returns>The <paramref name="numOfChars"/> characters from the end of the text</returns>
        public Text Right(int numOfChars)
        {
            return Substring(Length - numOfChars);
        }


        /// <summary>
        /// Gets the character at a specified character position in this instance.
        /// </summary>
        /// <param name="index">A character position in this instance. </param>
        /// <returns>A Unicode character.</returns>
        public char this[int index]
        {
            get
            {
                if (index < _string.Length)
                    return _string[index];
                return ' ';

            }
        }

        /// <summary>
        /// Retrieves a substring from this instance.
        /// </summary>
        /// <param name="fromPosition">from position</param>
        /// <returns>a substring from this instance.</returns>
        public Text Substring(int fromPosition)
        {
            return Substring(fromPosition, System.Math.Max(Length - fromPosition + 1, 0));
        }
        /// <summary>
        /// Retrieves a substring from this instance.
        /// </summary>
        /// <param name="fromPosition">from position</param>
        /// /// <param name="length">length</param>
        /// <returns>a substring from this instance.</returns>

        public Text Substring(int fromPosition, int length)
        {
            var stringLength = _string.Length;
            if (fromPosition < 0) fromPosition = 0;
            if (length < 0) length = 0;
            if (fromPosition >= stringLength)
            {
                var r = new Text(string.Empty);
                r.SetAdditionalSpaces(Math.Max(0, Math.Min(stringLength + _additionalSpaces - fromPosition, length)));
                return r;
            }
            var spaces = 0;
            if (fromPosition + length > stringLength)
            {
                spaces = Math.Max(0, Math.Min(_additionalSpaces, fromPosition + length - stringLength));
                length = stringLength - fromPosition;
            }
            var res = new Text(_string.Substring(fromPosition, length));
            res.SetAdditionalSpaces(spaces);
            return res;
        }

        void FixFromAndLength(ref int fromPosition, ref int length)
        {
            fromPosition = FixFromPosition(fromPosition);
            length = System.Math.Max(System.Math.Min(Length - fromPosition, length), 0);
        }

        int FixFromPosition(int fromPosition)
        {
            fromPosition = System.Math.Max(0, System.Math.Min(fromPosition, Length));
            return fromPosition;
        }
        /// <summary>
        /// Inserts a specified instance of Text at a specified index position in this instance
        /// </summary>
        /// <param name="textToInsert">text to insert</param>
        /// <param name="position">position</param>
        /// <param name="length">length</param>
        /// <returns></returns>
        public Text Insert(Text textToInsert, int position, int length)
        {
            return ToString().Insert(FixFromPosition(position), textToInsert.Substring(0, length));
        }


        internal static bool CheckWhiteList(string stringToCheck, string allowedChars)
        {
            foreach (char c in stringToCheck)
            {
                if (allowedChars.IndexOf(c) == -1) return false;
            }
            return true;
        }

        /// <summary>
        /// Removes characters from the string.
        /// </summary>
        /// <param name="fromPosition"></param>
        /// <param name="length"></param>
        /// <returns></returns>
        public Text Remove(int fromPosition, int length)
        {
            if (fromPosition > Length)
                return ToString();
            FixFromAndLength(ref fromPosition, ref length);
            return ToString().Remove(fromPosition, length);
        }
        bool DataType.AreYouAnInputRangeThatFits(DataType data, bool secondPass, bool forListSource)
        {
            Text d = data as Text;
            if (d == null || d.Length == 0)
                return _string.Trim().Length == 0;
            if (d.Trim().Length == 0)
            {
                return Trim().Length == 0;
                //return _string.StartsWith(d);
            }
            if (!secondPass)
                return this == d;

            var result = false;
            var s = ToString().TrimEnd(' ');
            RangeTextParser.Parse(d.TrimEnd(),
                enumerable =>
                {
                    foreach (var s1 in enumerable)
                    {
                        var b = s1.TrimEnd(' ');
                        if (b == string.Empty)
                            continue;

                        var m = forListSource ? b.Length : Math.Min(b.Length, s.Length);
                        var a = s;
                        if (a.Length > m)
                            a = a.Remove(m);
                        if (b.Length > m)
                            b = b.Remove(m);
                        if (!a.Equals(b))
                            continue;
                        result = true;
                        return;
                    }
                });
            return result;
        }





        void DataType.DisplayOn(DataDisplayer display, string usingThisFormat)
        {
            new TextDisplayTextProvider(usingThisFormat).DisplayOn(display, this, false);
        }




        internal override DataType GetDataType()
        {
            return this;
        }
        public static bool IsNullOrEmpty(Text t)
        {
            if (ReferenceEquals(t, null))
                return true;
            return IsNullOrWhiteSpace(t._string);
        }

        public static bool IsNullOrWhiteSpace(string s)
        {
            if (ReferenceEquals(s, null))
                return true;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] != ' ')
                    return false;
            }
            return true;
        }

        public bool StartsWith(string value)
        {
            return _string.StartsWith(value);
        }

        public static int Compare(Text a, Text b)
        {

            if (ReferenceEquals(a, null))
                if (ReferenceEquals(b, null))
                    return 0;
                else
                    return -1;
            else if (ReferenceEquals(b, null))
                return 1;
            return _textComparer.TrimAndCompare(a._string, a._additionalSpaces, b._string, b._additionalSpaces);

        }
    }

}
