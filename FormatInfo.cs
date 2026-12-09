using System;
using System.Diagnostics;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.Data.Advanced
{
    /// <summary>
    /// Used to provide extra info about a <see cref="Number"/> format
    /// </summary>
    public class NumberFormatInfo : FormatInfo
    {
        int _decimalDigits;
        int _wholeDigits;
        bool _supportsMinus;

        internal NumberFormatInfo(int maxLength, int decimalDigits, int wholeDigits, bool supportsMinus)
            : base(maxLength)
        {
            _decimalDigits = decimalDigits;
            _wholeDigits = wholeDigits;
            _supportsMinus = supportsMinus;
        }
        internal NumberFormatInfo(NumberFormatInfo b)
            : this(b.MaxLength, b._decimalDigits, b._wholeDigits, b._supportsMinus)
        {
        }

        public NumberFormatInfo(string format)
            : this(NumericFormatClass.Create(format).GetFormatInfo())
        {
        }

        /// <summary>
        /// Returns the number of decimal digits
        /// </summary>
        public int DecimalDigits
        {
            get { return _decimalDigits; }
        }
        /// <summary>
        /// Returns the number of whole digits
        /// </summary>
        public int WholeDigits
        {
            get { return _wholeDigits; }
        }
        /// <summary>
        /// Returns the total number of digits. <see cref="DecimalDigits"/> + <see cref="WholeDigits"/>
        /// </summary>
        public int TotalDigits
        {
            get
            {
                return _decimalDigits + _wholeDigits;
            }
        }
        /// <summary>
        /// Returns the total number of digits. Same as <see cref="TotalDigits"/>
        /// </summary>
        public int Precision
        {
            get
            {
                return TotalDigits;
            }
        }
        /// <summary>
        /// Returns the number of decimal digits. Same as <see cref="DecimalDigits"/>
        /// </summary>
        public int Scale
        {
            get { return DecimalDigits; }
        }

        /// <summary>
        /// Returns true if the format supports values that are less than zero.
        /// </summary>
        public bool SupportsMinus
        {
            get { return _supportsMinus; }
        }
    }

    /// <summary>
    /// Used to provide additional info about a format
    /// </summary>
    [DebuggerDisplay("MaxLength = {MaxLength}")]
    public class FormatInfo
    {
        int _maxLength;
        internal FormatInfo(int maxLength)
        {
            _maxLength = maxLength;
        }
        /// <summary>
        /// The maximum number of characters that this format can hold
        /// </summary>
        public int MaxLength
        {
            get { return _maxLength; }
        }
    }

    /// <summary>
    /// Used to provide extra info about a <see cref="Text"/> format
    /// </summary>
    public class TextFormatInfo : FormatInfo
    {
        public static int MaxTextLength = int.MaxValue;
        bool _rightToLeft;
        int _maxDataLength;

        internal TextFormatInfo(int maxLength, bool rightToLeft, int maxDataLength)
            : base(maxLength)
        {
            _rightToLeft = rightToLeft;
            _maxDataLength = maxDataLength;
        }
        internal TextFormatInfo(TextFormatInfo b)
            : this(b.MaxLength, b._rightToLeft, b._maxDataLength)
        {
        }

        public TextFormatInfo(string format)
            : this(TextFormat.Create(format).GetFormatInfo())
        {
        }
        /// <summary>
        /// The maximum number of data characters of this format
        /// </summary>
        public int MaxDataLength
        {
            get { return _maxDataLength; }
        }
        /// <summary>
        /// Returns true if this format describes a right to left text.
        /// </summary>
        public bool RightToLeft
        {
            get { return _rightToLeft; }
        }

        public static Text ToFormattedText(Text text, Text format, TextFormatHelper formatHelper)
        {
            return TextFormat.Create(format).ToText(text, formatHelper);
        }
    }
    public class TextFormatHelper
    {
        internal static TextFormatHelper Instance = new TextFormatHelper();

        public virtual string ToUpper(string x)
        {
            return x;
        }

        public virtual string ToLower(string x)
        {
            return x;
        }
    }
}