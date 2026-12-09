using System;
using System.Collections.Generic;
using System.Text;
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
    class ColumnDoc : Doc.DocumentationAttribute
    {
        Type _type;

        public ColumnDoc(Type type)
        {
            _type = type;
        }

        public override void DoDocumentMember(Firefly.Box.Doc.DocumentItem item)
        {
            item.DoOnMember<Type>(a =>
            {
                item.SetSummary("Represents a column of type {0}", _type);
                item.AddRemark(
                    "This class manages all the interaction between the user code, and the database storage of this <this/>");
                item.AddExample("", "pubs");
            });
        }
    }
    [ColumnDoc(typeof(Bool))]
    public partial class BoolColumn : TypedColumnBase<Bool>
    {
        public BoolColumn()
            : base(null, false)
        {
            Storage = BoolStorageClass.Instance;
        }
        public BoolColumn(string name)
            : this(name, null, null)
        {
        }

        public BoolColumn(string name, string format)
            : this(name, format, null)
        {
        }

        public BoolColumn(string name, string format, string caption)
            : base(name, format, caption, false)
        {

        }

        protected internal override Bool Cast(object value)
        {
            return Bool.Cast(value);
        }
        internal override DisplayTextProvider<Bool> _CreateDisplayTextProvider(string format, string range, string nullDisplayText)
        {
            return new BoolRange(range, format, nullDisplayText);
        }

        internal override Type GetBasicType()
        {
            return typeof(bool);
        }





        class BoolStorageClass : IColumnStorageSrategy<Bool>
        {
            public static readonly BoolStorageClass Instance = new BoolStorageClass();

            public Bool LoadFrom(IValueLoader loader)
            {
                if (loader.IsNull())
                    return null;
                return loader.GetBoolean();
            }

            public void SaveTo(Bool value, IValueSaver saver)
            {
                if (value == null)
                    saver.SaveNull();
                else
                    saver.SaveBoolean(value);
            }
        }

        internal override IColumnStorageSrategy<Bool> _getDefaultStorage()
        {
            return BoolStorageClass.Instance;
        }

        internal override Bool _CropValue(Bool value, bool fromDB)
        {
            return value;
        }

        internal override void CropAndSendTo(object value, Action<Bool> to)
        {
            Bool n;
            if (Bool.TryCast(value, out n))
            {
                to(_CropValue(n, false));
            }
        }
        internal override void SupplyRangeInformation(string range, AddRangeValue keyCollector,Action invalidRange)
        {
            DisplayTextProvider<Bool> displayProvider = _CreateDisplayTextProvider(_formatString, range, NullDisplayText);
            int i = 0;
            displayProvider.SendAllRangeItemsTo(
                delegate(string obj)
                {
                    keyCollector(i++ == 0 ? Bool.True : Bool.False, obj);
                }, invalidRange);

        }

        internal Bool GetBooleanDisplayValue()
        {
            if (InternalCleared) return false;
            return _getInternalValue();
        }
    }
}