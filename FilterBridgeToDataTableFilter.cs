using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.DataAccess.DataProviders;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.Data
{

    internal class FilterBridgeToDataTableFilter : IFilterBuilder
    {
        public WizardOfOz.Witch.Types.SeperatedString Result = new SeperatedString(" And ");

        CheckNull _check;
        public FilterBridgeToDataTableFilter()
        {

            _check = new CheckNull(InternalAddWhere);
        }
        public void AddBetween(ColumnBase column, IFilterItem from, IFilterItem to)
        {
            AddGreaterOrEqualTo(column, from);
            AddLessOrEqualTo(column, to);
        }

        public void AddEqualTo(ColumnBase column, IFilterItem item)
        {
            _check.AddOperator(column, item, "=",i=>i==0);
        }

        public void AddDifferentFrom(ColumnBase column, IFilterItem item)
        {
            _check.AddOperator(column, item, "<>",i=>i!=0);
        }

        public void AddStartsWith(ColumnBase column, IFilterItem item)
        {
            if (_check.IsNull(item))
                _check.AddNullEquality(column);
            else
            {
                var x = new DataTableRowDataSaver(true,DonotWrapColumnName);
                item.SaveTo(x);
                var sb = new StringBuilder(x.Result);
                for (int i = sb.Length-1; i >=0; i--)
                {
                    switch (sb[i])
                    {
                        case '}':
                            sb.Remove(i, 1);
                            sb.Insert(i, "}}");
                            break;
                        case '{':
                            sb.Remove(i, 1);
                            sb.Insert(i, "{{");
                            break;
                        case ']':
                            sb.Remove(i, 1);
                            sb.Insert(i, "[]]");
                            break;
                        case '[':
                            sb.Remove(i, 1);
                            sb.Insert(i, "[[]");
                            break;
                    }
                }
                
                AddWhere("convert({0},System.String) Like '"+sb.ToString()+"%'", column);
            }
        }
        

        public void AddGreaterOrEqualTo(ColumnBase column, IFilterItem item)
        {
            _check.AddOperator(column, item, ">=",i=>i>=0);
        }

        public void AddLessOrEqualTo(ColumnBase column, IFilterItem item)
        {
            _check.AddOperator(column, item, "<=",i=>i<=0);
        }

        public void AddWhere(string filterText, params IFilterItem[] formatItems)
        {
            InternalAddWhere("(" + filterText + ")", formatItems);
        }
        public bool DonotWrapColumnName = false;
        void InternalAddWhere(string filterText, params IFilterItem[] formatItems)
        {
            var args = new object[formatItems.Length];
            for (int i = 0; i < formatItems.Length; i++)
            {
                var x = new DataTableRowDataSaver(false,DonotWrapColumnName);
                formatItems[i].SaveTo(x);
                args[i] = x.Result;
            }
            Result.Add(string.Format(filterText, args));
        }

        public void AddOr(IFilter a, IFilter b)
        {
            FilterBridgeToDataTableFilter aFilter = new FilterBridgeToDataTableFilter()
                                          , bFilter = new FilterBridgeToDataTableFilter();
            a.AddTo(aFilter);
            b.AddTo(bFilter);
            if (aFilter.Result != "" && bFilter.Result != "")
                Result.Add(string.Format("(({0}) or ({1}))", aFilter.Result, bFilter.Result));
            else
            {
                if (aFilter.Result != "")
                    Result.Add(aFilter.Result);
                if (bFilter.Result != "")
                    Result.Add(bFilter.Result);
            }
        }

        public void AddTrueCondition()
        {
            InternalAddWhere("1=1");
        }

        public void AddLessOrEqualWithWildcard(TextColumn column, Text value, IFilterItem filterItem)
        {
            AddLessOrEqualTo(column, new StringWithWildCard(value, column));
        }

        public void AddLessThan(ColumnBase column, IFilterItem item)
        {
            _check.AddOperator(column, item, "<",i=>i<0);
        }

        public void AddGreaterThan(ColumnBase column, IFilterItem item)
        {
            _check.AddOperator(column, item, ">",i=>i>0);
        }

       
        public DataRow[] Select(DataTable dataTable,string sortFraze)
        {
            DataRow[] r = null;
            if (sortFraze == string.Empty)
                r = dataTable.Select(Result);
            else
                r = dataTable.Select(Result, sortFraze);
            if (!_check.NeedManualCheck())
                return r;
            var l = new List<DataRow>(r.Length);
            foreach (var dataRow in r)
            {
                if (_check.CheckOnlyManualConditions(dataRow))
                    l.Add(dataRow);
            }
            return l.ToArray();
        }

        public bool CheckRow(DataRow arg)
        {
            return _check.CheckAllConditions(arg);
        }
    }

    class DataTableRowDataSaver : IFilterItemSaver
    {
        public string Result = "";
        bool _suppressGrashaim;

        public DataTableRowDataSaver(bool suppressGrashaim,bool doNotWrapColumnName)
        {
            _doNotWrapColumnName = doNotWrapColumnName;
            _suppressGrashaim = suppressGrashaim;
        }


        public void SaveInt(int value)
        {
            Result = value.ToString(CultureInfo.InvariantCulture);
        }

        public void SaveDecimal(decimal value, byte precision, byte scale)
        {
            Result = value.ToString(CultureInfo.InvariantCulture);
        }

        public void SaveString(string value, int length, bool fixedWidth)
        {
                
            Result = value.ToString().Replace("'", "''").TrimEnd(' ');
            if (!_suppressGrashaim)
                Result = "'" + Result + "'";

        }

        public void SaveAnsiString(string value, int length, bool fixedWidth)
        {
            SaveString(value, length,fixedWidth);
        }

        public void SaveNull()
        {
            Result = "null";
        }

        public void SaveDateTime(DateTime value)
        {
            Result = "'" + value + "'";
        }

        public void SaveTimeSpan(TimeSpan value)
        {
            Result = "'" + value + "'";
        }

        public void SaveBoolean(bool value)
        {
            Result = value ? "1" : "0";
        }

        public void SaveByteArray(byte[] value)
        {
            Result = value.ToString();
        }
         bool _doNotWrapColumnName = false;
        public void SaveColumn(ColumnBase column)
        {
            if (_doNotWrapColumnName)
                Result = column.Name;
            else
                Result = "["+column.Name.Replace("]","\\]")+"]";
        }

        public void SaveEmptyDateTime()
        {
            throw new NotImplementedException("Datatable does not support empty datetime");
        }
    }

    class StringWithWildCard : IFilterItem
    {
        string _s;
        TextColumn _column;

        public StringWithWildCard(string s, TextColumn column)
        {
            _s = s.TrimEnd(' ');
            _column = column;
        }

        public void SaveTo(IFilterItemSaver saver)
        {
            _column.Storage.SaveTo(_s + new string((char)(char.MaxValue - 10332), _column.FormatInfo.MaxDataLength - _s.Length), saver);

        }

        public bool IsAColumn()
        {
            return false;
        }
    }

    
    
  
}