using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.Data
{
    public class ArrayColumn<dataType> : TypedColumnBase<dataType[]>, Firefly.Box.Advanced. ICanBeTranslatedToByteArray
    {
        TypedColumnBase<dataType> _Column;
        public ArrayColumn(TypedColumnBase<dataType> column)
            : this(column, "")
        {
            base.Format = column.Format;
        }

        public ArrayColumn(TypedColumnBase<dataType> column, string name)
            : base(name, null)
        {
            _Column = column;
            AllowNull = true;
            DefaultValue = null;

        }

        internal override IColumnStorageSrategy<dataType[]> _getDefaultStorage()
        {
            return null;
        }

        internal override dataType[] GetDefaultValueInsteadOfNullWhenNoNullIsAllowed()
        {
            throw new NotImplementedException();
        }

        protected internal override dataType[] Cast(object value)
        {
            var result = value as dataType[];
            if (result != null || value == null)
                return result;
            if (value is dataType)
            {
                return new[] { (dataType)value };
            }
            var objArr = value as object[];
            if (objArr != null)
            {
                var x = new List<dataType>();
                foreach (var o in objArr)
                {
                    if (!(o is dataType))
                        return null;
                    x.Add((dataType)o);
                }
                return x.ToArray();
            }
            return null;


        }

        internal override void SupplyRangeInformation(string range, AddRangeValue keyCollector, Action invalidRange)
        {
            _Column.SupplyRangeInformation(range, keyCollector, invalidRange);
        }

        internal override DisplayTextProvider<dataType[]> _CreateDisplayTextProvider(string format, string range, string nullDisplayText)
        {
            throw new NotImplementedException();
        }
        internal override WizardOfOz.Witch.UI.ListValueProvider GetListValue()
        {

            var x = GetValuePrivate();
            return (consumer,multiselect) =>
            {
                if (x == null || x.Length == 0)
                    consumer(null, false);
                else
                    foreach (var val in Value)
                    {
                        consumer(val as DataType, false);    
                    }
                    
            };

        }
        internal override DataType GetValueAsDataType()
        {
            var x = GetValuePrivate();
            if (x == null || x.Length == 0)
                return null;
            else return x[0] as DataType;
        }

        internal override Type GetBasicType()
        {
            throw new NotImplementedException();
        }

        internal override object ConvertValue(Type toThisType)
        {
            throw new NotImplementedException();
        }
        public virtual bool TrySetValue(int position, object value)
        {
            bool result = false;
            _Column.CropAndSendTo(value,
                                  delegate(dataType val)
                                  {
                                      if (val == null && !_Column.AllowNull)
                                          val = _Column.DefaultValue;

                                      dataType[] original = Value;
                                      dataType[] v = null;
                                      Action<int> fillDefaultValuesFrom = delegate(int obj)
                                                                              {
                                                                                  for (int i = obj; i < v.Length; i++)
                                                                                  {
                                                                                      v[i] = _Column.DefaultValue;
                                                                                  }
                                                                              };
                                      if (original == null)
                                      {
                                          v = new dataType[position + 1];
                                          fillDefaultValuesFrom(0);

                                      }
                                      else
                                      {
                                          v = new dataType[original.Length];
                                          for (int i = 0; i < original.Length; i++)
                                          {
                                              v[i] = original[i];
                                          }
                                          if (v.Length < position + 1)
                                          {
                                              dataType[] oldArray = v;
                                              v = new dataType[position + 1];
                                              for (int i = 0; i < oldArray.Length; i++)
                                              {
                                                  v[i] = oldArray[i];
                                              }
                                              fillDefaultValuesFrom(oldArray.Length);
                                          }
                                      }
                                      v[position] = val;
                                      Value = v;
                                      result = true;
                                  });

            return result;
        }

        public int Length
        {
            get
            {
                dataType[] v = Value;
                if (v == null)
                    return -1;
                return v.Length;
            }
        }

        internal override dataType[] _CropValue(dataType[] value, bool fromDB)
        {
            if (value == null)
                return null;
            dataType[] resultArray = new dataType[value.Length];
            for (int i = 0; i < value.Length; i++)
            {
                resultArray[i] = _Column._CropValue(value[i], fromDB);
            }
            return resultArray;
        }

        internal override void CropAndSendTo(object value, Action<dataType[]> to)
        {
            dataType[] d = value as dataType[];
            if (d == null)
            {
                var x = value as ArrayColumn<dataType>;
                if (x != null)
                    d = x.Value;
            }
            if (d != null)
                to(_CropValue(d, false));
        }

        public virtual byte[] ToByteArray()
        {
            return null;
        }

     

        object Firefly.Box.Advanced.ICanBeTranslatedToByteArray.FromByteArray(byte[] ba)
        {
            return _fromByteArray(ba);
        }
        protected virtual object _fromByteArray(byte[] ba)
        {
            return Cast(ba);
        }
    }
}