using System;
using System.Collections.Generic;
using System.Data;
using System.Linq.Expressions;
using System.Text;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.Testing;
using WizardOfOz.Witch.Types;

namespace WizardOfOz.Witch.DataAccess.DataProviders
{
    class CheckNull
    {
        Action<string, IFilterItem[]> _saveTo;

        public CheckNull(Action<string, IFilterItem[]> saveTo)
        {
            _saveTo = saveTo;
        }

        internal void AddNullEquality(ColumnBase column)
        {
            _saveTo("{0} is null", new[] { column });
        }
        public bool IsNull(IFilterItem item)
        {

            var x = new NullCheckerFilterItemSaver();
            item.SaveTo(x);
            return x.IsNull;
        }
        class NullCheckerFilterItemSaver : IFilterItemSaver
        {
            public bool IsNull = false;

            public void SaveInt(int value)
            {
                _value = value;
            }

            public void SaveDecimal(decimal value, byte precision, byte scale)
            {
                _value = value;
            }

            public void SaveString(string value, int length, bool fixedWidth)
            {
                IsNull = value == null;
                _value = value;
            }

            public void SaveAnsiString(string value, int length, bool fixedWidth)
            {
                SaveString(value, length,fixedWidth);
            }

            public void SaveNull()
            {
                IsNull = true;
            }

            public void SaveDateTime(DateTime value)
            {
                _value = value;
            }

            public void SaveTimeSpan(TimeSpan value)
            {
                _value = value;
            }

            public void SaveBoolean(bool value)
            {
                _value = value;

            }

            public byte[] _byteArrayValue = null;
            public object _value = null;
            public void SaveByteArray(byte[] value)
            {
                IsNull = value == null;
                _byteArrayValue = value;
            }

            public void SaveColumn(ColumnBase column)
            {
                IsNull = false;
            }

            public void SaveEmptyDateTime()
            {
                _value = Date.Empty;
            }
        }

        public void AddOperator(ColumnBase column, IFilterItem to, string op, Func<int, bool> check)
        {
            var x = new NullCheckerFilterItemSaver();
            to.SaveTo(x);
            if (x.IsNull)
            {
                if (op != "<>")
                    AddNullEquality(column);
                else
                    _saveTo("{0} is not null", new[] { column });
            }
            else if (x._byteArrayValue != null)
            {
                _conditions.Add(r => check(Comparer.Compare(r[column.Name], x._byteArrayValue)));
            }
            else if (x._value is TimeSpan)
            {
                _conditions.Add(r => check(Comparer.Compare(r[column.Name], x._value)));
            }
            else
            {
                _saveTo("{0} " + op + " {1}", new[] {column, to});
                _allConditions.Add(r => check(Comparer.Compare(r[column.Name], x._value)));
            }
        }

        List<Func<DataRow, bool>> _conditions = new List<Func<DataRow, bool>>(),
            _allConditions = new List<Func<DataRow, bool>>();
        public bool NeedManualCheck()
        {
            return _conditions.Count > 0;
        }

        public bool CheckOnlyManualConditions(DataRow dataRow)
        {

            foreach (var condition in _conditions)
            {

                if (!condition(dataRow))
                    return false;
            }
            return true;
        }

        public bool CheckAllConditions(DataRow dataRow)
        {
            if (!CheckOnlyManualConditions(dataRow))
                return false;
            foreach (var condition in _allConditions)
            {
                if (!condition(dataRow))
                    return false;
            }
            return true;

        }
    }

}
