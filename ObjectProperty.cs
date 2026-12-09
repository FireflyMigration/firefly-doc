using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Text;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;
using EventHandler = WizardOfOz.Witch.Engine.EventHandler;
using System.Reflection;

namespace Firefly.Box.Data.Advanced
{

    class nullDisplayTextProvider<dataType> : DisplayTextProvider<dataType>
    {
        public void ParseDataAndSendItTo(string inputData, dataType defaultValue, Action<dataType> valueHandler, bool performRangeValidations, Action whatToDoIfFails)
        {
            Error.NotYetImplemented();
        }
        public void DisplayOn(DataDisplayer display, dataType val, bool emptyValue)
        {
            Error.NotYetImplemented();
        }

        public void SendAllRangeItemsTo(Action<string> collector, Action invalidRange)
        {

        }

        public FormatInfo GetFormatInfo()
        {
            throw new NotImplementedException();
        }

        public Text ToText(dataType value)
        {
            return string.Empty;
        }
    }
}

namespace Firefly.Box.Data
{
    /// <summary>
    /// A column of type byte[]
    /// </summary>
    /// <remarks>
    /// Used to store images, richtext content, and files.
    /// </remarks>
    public class ByteArrayColumn : TypedColumnBase<byte[]>
    {
        public ByteArrayColumn(string name, string caption)
            : base(name, null, caption,null)
        {
            AllowNull = true;
            DefaultValue = null;
            
        }
        public ByteArrayColumn(string name)
            : this(name, null)
        {
        }
        public ByteArrayColumn()
            : this(null)
        {
        }
        Encoding _encoding = System.Text.Encoding.Default;
        /// <summary>
        /// Returns the text representation of the byte[] content
        /// </summary>
        /// <remarks>
        /// The conversion is done isung the default encoding.
        /// This method can be overriden, to change the way the content is converted to text.
        /// </remarks>
        /// <returns>The text representation of the byte[]</returns>
        public override string ToString()
        {
            var x = Value;
            if (IsNull())
                return null;
            return ToString(x);
        }
        public  string ToStringForRichTextBox()
        {
            var x = Value;
            if (IsNull())
                return null;
            return ToStringForRichTextBox(x);
        }

        public virtual string ToString(byte[] value)
        {
            if (value == null)
                return null;
            return new string(_encoding.GetChars(value));
        }
        protected virtual string ToStringForRichTextBox(byte[] value)
        {
            if (value == null)
                return null;
            return new string(_encoding.GetChars(value));
        }

        internal byte[] InternalFromStringForRichTextBox(string value)
        {
            return FromUIInputString(value);
        }
        protected  virtual byte[] FromUIInputString(string value)
        {
            if (value == null)
                return null;
            return _encoding.GetBytes(value);
        }

        /// <summary>
        /// Converts Text data to byte[]
        /// </summary>
        /// <remarks>
        /// The default conversion is done using the default encoding. 
        /// This method can be overriden, to change the way text is converted to byte[].
        /// </remarks>
        /// <param name="value">the text value to be converted</param>
        /// <returns>The byte[] containing the converted value</returns>
        public virtual byte[] FromString(string value)
        {
            return _encoding.GetBytes(value.ToCharArray());
        }
        /// <summary>
        /// Converts Text data to byte[]
        /// </summary>
        /// <remarks>
        /// The default conversion is done using the default encoding. 
        /// This method can be overriden, to change the way text is converted to byte[].
        /// </remarks>
        /// <param name="column">the text value to be converted</param>
        /// <returns>The byte[] containing the converted value</returns>
        public virtual byte[] FromString(Firefly.Box.Data.TextColumn column)
        {
            return FromString(column.Value);
        }

        
        class ByteArrayStorageProvider : IColumnStorageSrategy<byte[]>
        {
            public static readonly ByteArrayStorageProvider Instance = new ByteArrayStorageProvider();

            public byte[] LoadFrom(IValueLoader loader)
            {
                if (loader.IsNull())
                    return null;
                return loader.GetByteArray();
            }

            public void SaveTo(byte[] value, IValueSaver saver)
            {
                saver.SaveByteArray(value);
            }
        }

        internal override IColumnStorageSrategy<byte[]> _getDefaultStorage()
        {
            return ByteArrayStorageProvider.Instance;
        }

        internal override byte[] _CropValue(byte[] value, bool fromDB)
        {
            return value;
        }

        internal override byte[] GetDefaultValueInsteadOfNullWhenNoNullIsAllowed()
        {
            return null;
        }

        [Doc.Cast]
        protected internal override byte[] Cast(object value)
        {
            if (value is byte[])
                return value as byte[];
            if (value is ByteArrayColumn)
                return ((ByteArrayColumn)value).Value;
            if (value is TextColumn)
                return FromString((TextColumn) value);
            if (value is Text)
                return FromString(value as Text);
            if (value is string)
                return FromString(value as string);
            return (byte[])value;
        }

        internal override DisplayTextProvider<byte[]> _CreateDisplayTextProvider(string format, string range, string nullDisplayText)
        {
            return new myDisplayTextPRovider(new TextDisplayTextProvider(format, range, nullDisplayText, Format),this);
        }
        class myDisplayTextPRovider:DisplayTextProvider<byte[]>
        {
            TextDisplayTextProvider _provider;
            ByteArrayColumn _parent;
            public myDisplayTextPRovider(TextDisplayTextProvider provider,ByteArrayColumn parent)
            {
                _provider = provider;
                _parent = parent;
            }

            public void ParseDataAndSendItTo(string inputData, byte[] defaultValue, Action<byte[]> valueHandler, bool performRangeValidations, Action whatToDoIfFails)
            {
                _provider.ParseDataAndSendItTo(inputData, _parent.ToString(defaultValue),
                                               y => valueHandler(_parent.FromUIInputString(y)), performRangeValidations,
                                               whatToDoIfFails);
            }

            public void DisplayOn(DataDisplayer display, byte[] val, bool useEmptyValue)
            {
                _provider.DisplayOn(display, _parent.ToString(val), useEmptyValue);
            }

            public void SendAllRangeItemsTo(Action<string> collector, Action invalidRange)
            {
                _provider.SendAllRangeItemsTo(collector, invalidRange);
            }

            public FormatInfo GetFormatInfo()
            {
                return _provider.GetFormatInfo();
            }

            public Text ToText(byte[] value)
            {
                return _provider.ToText(_parent.ToString(value));
            }
        }


        internal override void CropAndSendTo(object value, Action<byte[]> to)
        {
            var z = value as byte[];
            if (z != null)
            {
                to(z);
                return;
            }
            var x = value as TypedColumnBase<byte[]>;
            if (x != null)
            {
                to(x);
                return;
            }
            to(Cast(value));


        }

        internal override Type GetBasicType()
        {
            return typeof(byte[]);
        }
        protected override bool AreEqualOrdinal(byte[] a, byte[] b)
        {
            if (ReferenceEquals(a, null))
                return ReferenceEquals(b, null);
            if (ReferenceEquals(b, null))
                return false;
            return Comparer.Equal(a,b);
        }
    }
}