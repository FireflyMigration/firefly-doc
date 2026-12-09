using System;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.Data.Advanced
{
    public abstract class CustomColumnBase<dataType> : TypedColumnBase<dataType>
    {
        public CustomColumnBase(string name, string format, string caption, dataType defaultValue)
            : base(name, format, caption, defaultValue)
        {
        }

        public CustomColumnBase(string name, string format, dataType defaultValue)
            : base(name, format, defaultValue)
        {
        }

        public CustomColumnBase(string name, dataType defaultValue)
            : base(name, defaultValue)
        {
        }

        protected abstract int MaxLength { get; }

        internal override DisplayTextProvider<dataType> _CreateDisplayTextProvider(string format, string range, string nullDisplayText)
        {
          
            return new myDisplayTextProvider(this,range);
        }
        class myDisplayTextProvider : DisplayTextProvider<dataType>
        {
            CustomColumnBase<dataType> _parent;
            TextRange _range;



            public myDisplayTextProvider(CustomColumnBase<dataType> parent,string range)
            {
                _parent = parent;
                _range = new TextRange(range);
            }

            public void ParseDataAndSendItTo(string inputData, dataType defaultValue, Action<dataType> valueHandler, bool performRangeValidations, Action whatToDoIfFails)
            {
                try
                {
                    valueHandler(_parent.Parse(inputData));
                }
                catch
                {
                    whatToDoIfFails();
                }
            }

            public void DisplayOn(DataDisplayer display, dataType val, bool useEmptyValue)
            {
                display.SetDataText(ToText(val), false);
            }

            public void SendAllRangeItemsTo(Action<string> collector, Action invalidRange)
            {
                _range.SendAllRangeItemsTo(collector,invalidRange);
            }

            public FormatInfo GetFormatInfo()
            {
                return new FormatInfo(_parent.MaxLength);
            }

            public Text ToText(dataType value)
            {
                return _parent.ToString(value);
            }
        }

        internal override IColumnStorageSrategy<dataType> _getDefaultStorage()
        {
            return new DefaultStorage(this);
        }
        class DefaultStorage : IColumnStorageSrategy<dataType>
        {
            CustomColumnBase<dataType> _parent;

            public DefaultStorage(CustomColumnBase<dataType> parent)
            {
                _parent = parent;
            }

            public dataType LoadFrom(IValueLoader loader)
            {
                return _parent.LoadFromDatabase(loader);
            }

            public void SaveTo(dataType value, IValueSaver saver)
            {
                _parent.SaveValueToDatabase(value, saver);
            }
        }
        internal override dataType GetDefaultValueInsteadOfNullWhenNoNullIsAllowed()
        {
            return DefaultValueWhenNullIsNotAllowed;
        }

        protected abstract dataType DefaultValueWhenNullIsNotAllowed { get; }
        protected internal override dataType Cast(object value)
        {
            return (dataType)value;
        }

        protected abstract void SaveValueToDatabase(dataType value, IValueSaver saver);

        protected abstract dataType LoadFromDatabase(IValueLoader loader);

        protected abstract string ToString(dataType value);
        protected abstract dataType Parse(string value);
        internal override Type GetBasicType()
        {
            return typeof(dataType);
        }
    }
}