using System;
using System.Diagnostics;
using System.Globalization;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.Testing;
using WizardOfOz.Witch;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;
using NumberFormatInfo = Firefly.Box.Data.Advanced.NumberFormatInfo;

namespace Firefly.Box.Data
{
    [ColumnDoc(typeof(Number))]
    public partial class NumberColumn : TypedColumnBase<Number>
    {
        public NumberColumn()
            : base(null, null, Text.Empty, 0)
        {

        }
        public NumberColumn(string name)
            : this(name, null, null)
        {
        }

        public NumberColumn(string name, string format)
            : this(name, format, null)
        {
        }

        public NumberColumn(string name, string format, string caption)
            : base(name, format, caption, Number.Zero)
        {

        }

        internal override bool _useControlFormatOnUserInput()
        {
            return true;
        }
        internal override DisplayTextProvider<Number> _CreateDisplayTextProvider(string format, string range, string nullDisplayText)
        {
            return new NumericDisplayTextProvider<Number>(NumericFormatClass.Create(format), range, _format, nullDisplayText);
        }

        internal override Type GetBasicType()
        {
            return typeof(decimal);
        }

        public new NumberFormatInfo FormatInfo
        {
            get
            {
                return _format.GetFormatInfo();
            }
        }

        static NumericFormatClass _defaultFormat = NumericFormatClass.Create(null);
        NumericFormatClass _format = _defaultFormat;


        protected internal override Number Cast(object value)
        {
            return Number.Cast(value);
        }
        internal override Number GetDefaultValueInsteadOfNullWhenNoNullIsAllowed()
        {
            return 0;
        }

        NumericStorage _numericStorage = NumericFormatClass.UnFormattedStorate;
        class DefaultNumberStorage : IColumnStorageSrategy<Number>
        {
            NumberColumn _parent;

            public DefaultNumberStorage(NumberColumn parent)
            {
                _parent = parent;
            }

            public Number LoadFrom(IValueLoader loader)
            {
                return _parent._numericStorage.LoadValueFrom(loader);
            }

            public void SaveTo(Number value, IValueSaver saver)
            {
                _parent._numericStorage.SaveValueTo(value, saver);
            }
        }
        public void AddDeltaOf(Func<Number> expression)
        {
            this._taskFlowRunner.AddDeltaOf(this,y=>Value+=y, expression);
        }
       

        protected override void OnFormatChanged(string value)
        {
            _format = NumericFormatClass.Create(value);
            _numericStorage = _format.GetStorage();
        }

        internal override bool _disableFormatOnParameters()
        {
            return true;
        }

        internal override IColumnStorageSrategy<Number> _getDefaultStorage()
        {
            return new DefaultNumberStorage(this);
        }

        internal override void BrowseAcordingTo(string browseText, string format, Browse1 browse, Action success)
        {
            try
            {
                GetDisplayTextProvider(format, true).ParseDataAndSendItTo(browseText, _defaultValue,
                        delegate (Number data)
                        {
                            browse(() => IsEqualTo(data).GetFilterCondition(), this, () => false);
                            success();
                        }, false, delegate { });


            }
            catch (InvalidInputException)
            {
            }
        }

        internal override void InvokeStartOnRowWhereErrorOnFailedIncrementalSearch(Action obj)
        {
        }

        internal override bool AllowParkOnNextInInrementalSearch()
        {
            return true;
        }

        internal override Number _CropValue(Number value, bool fromDB)
        {
            return _format.Crop(value, fromDB);
        }
        internal override void CropAndSendTo(object value, Action<Number> to)
        {
            Number n;
            if (Number.TryCast(value, out n))
            {
                to(_CropValue(n, false));
            }
        }

        protected override bool DbAreEqual(Number a, Number b)
        {
            if (ReferenceEquals(a, null))
                return ReferenceEquals(b, null);
            if (ReferenceEquals(b, null))
                return false;
            return a.Equals(b);
        }

        protected override int Compare(Number a, Number b)
        {
            if (ReferenceEquals(a, b))
                return 0;
            if (ReferenceEquals(a, null))
                return ReferenceEquals(b, null) ? 0 : -1;
            if (ReferenceEquals(b, null))
                return 1;
            return a.CompareTo(b);
        }


    }
}

namespace Firefly.Box
{

    partial class Number
    {
        static Number _Zero = 0;

        /// <summary>
        /// Represents the <Type/> Zero
        /// </summary>
        public static Number Zero
        {
            get { return _Zero; }
        }



        internal abstract string ToNumberString();

        internal static Bool ConvertToBool(Number value)
        {
            if (value == null)
                return null;
            return value != 0;
        }
    }
}
