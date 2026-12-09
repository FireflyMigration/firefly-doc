using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.Types;

namespace WizardOfOz.Witch.DataAccess
{
    class ComparableFilter : Filter, IValueSaver
    {
        
        string _filter;
        public ComparableFilter(FilterCondition condition,bool supportWildCard)
        {
            condition.ApplyTo(this,supportWildCard);
            _filter = sb.ToString();
            sb = null;


        }

        StringBuilder sb = new StringBuilder();
        
        public override int GetHashCode()
        {
            return _filter.GetHashCode();
        }
        public override bool Equals(object obj)
        {
            var x = obj as ComparableFilter;
            if (x == null)
                return false;
            return _filter.Equals(x._filter);
        }
        public bool CompareTo(ComparableFilter f)
        {
            return _filter == f._filter;
        }


        

        

        public void AddBetweenCondition(ColumnBase column, ColumnFilterValue @from, ColumnFilterValue to)
        {
            sb.Append(column.Name);
            sb.Append("{B ");
            @from.SaveYourValueToDb(this);
            sb.Append(", ");
            to.SaveYourValueToDb(this);
            sb.Append("}");
        }

        public void AddEqual(ColumnBase column, ColumnFilterValue to)
        {
            
            sb.Append(column.Name);
            sb.Append("=");
            to.SaveYourValueToDb(this);
        }

        public void AddDifferent(ColumnBase column, ColumnFilterValue @from)
        {
            sb.Append(column.Name);
            sb.Append("<>");
            @from.SaveYourValueToDb(this);
            
        }

        public void AddStartsWith(ColumnBase column, ColumnFilterValue to)
        {
            sb.Append(column.Name);
            sb.Append("~");
            to.SaveYourValueToDb(this);
        }

        public void AddGreaterOrEqual(ColumnBase column, ColumnFilterValue to)
        {
            sb.Append(column.Name);
            sb.Append(">=");
            to.SaveYourValueToDb(this);
        }

        public void AddLessOrEqual(ColumnBase column, ColumnFilterValue to)
        {
            sb.Append(column.Name);
            sb.Append("<=");
            to.SaveYourValueToDb(this);
        }

        public void AddWhere(Action<TranslateToGatewayTerms, Action<string>> whereFactory)
        {
            whereFactory(z =>
                         {
                             z.SaveYourValueToDb(this);
                             return "zzz";
                         }, y => sb.Append(y));
        }

        public void AddOr(FilterCondition a, FilterCondition b)
        {
            sb.Append("{");
            a.ApplyTo(this, false);
            sb.Append("||");
            b.ApplyTo(this,false);
            sb.Append("}");
        }

        public void AddLessThan(ColumnBase column, ColumnFilterValue to)
        {
            sb.Append(column.Name);
            sb.Append("<");
            to.SaveYourValueToDb(this);
        }

        public void AddGreaterThan(ColumnBase column, ColumnFilterValue to)
        {
            sb.Append(column.Name);
            sb.Append(">");
            to.SaveYourValueToDb(this);
        }

        public void AddUserCondition(Func<bool> condition)
        {
            AddTrueCondition();

        }

        public void AddLessOrEqualWithWildcard(TextColumn column, Text value, ColumnFilterValue filterItem)
        {
            sb.Append(column.Name);
            sb.Append("<=*");
            sb.Append(value);
            
        }

        public void AddTrueCondition()
        { 
            sb.Append("1=1");
            
        }

        public void SaveInt(int value)
        {
            sb.Append(value);
        }

        public void SaveDecimal(decimal value, byte precision, byte scale)
        {
            sb.Append(value);
        }

        public void SaveString(string value, int length, bool fixedWidth)
        {
            sb.Append(value);
        }

        public void SaveAnsiString(string value, int length, bool fixedWidth)
        {
            sb.Append(value);
        }

        public void SaveNull()
        {
            sb.Append("null");
        }

        public void SaveDateTime(DateTime value)
        {
            sb.Append(value);
        }

        public void SaveTimeSpan(TimeSpan value)
        {
            sb.Append(value);
        }

        public void SaveBoolean(bool value)
        {
            sb.Append(value);
        }

        public void SaveByteArray(byte[] value)
        {
            foreach (var b in value)
            {
                sb.Append(b);
            }
        }

        public string GetCompareKey()
        {
            return _filter;
        }

        public void SaveEmptyDateTime()
        {
            sb.Append("EmptyDate");
        }
    }

    

    
}
