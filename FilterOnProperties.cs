
using System;
using System.Collections.Generic;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;

namespace WizardOfOz.Witch.DataAccess
{
    class FilterOnColumns : Filter
    {
        RecomputeManager.RowInitializer _initializer;
        bool _ignoreCase;



        bool _matchesFilter = true;
        bool _supportWildCard = false;
        IdentifierProvider _identifier;
        public FilterOnColumns(RecomputeManager.RowInitializer initializer, bool ignoreCase, bool supportWildCard, IdentifierProvider identifierForFilterExpression)
        {
            _identifier = identifierForFilterExpression;
            _supportWildCard = supportWildCard;
            _initializer = initializer;
            _ignoreCase = ignoreCase;

        }

        public bool GetIsTrue()
        {
            _matchesFilter = true;
            for (int i = 0; i < _calculateSteps.Count; i++)
            {
                _calculateSteps[i]();
                if (!_matchesFilter)
                    return false;
            }
            return MatchesFilter;
        }

        bool MatchesFilter
        {
            get { return _matchesFilter; }
            set
            {
                if (!_matchesFilter)
                    return;
             
                if (value)
                    return;
                _matchesFilter = false;
            }
        }

        bool _isEmpty = true;
        public bool IsEmpty { get { return _isEmpty; } }
        List<Action> _calculateSteps = new List<Action>();

        void Add(Action what)
        {
            if (_isEmpty)
                _isEmpty = false;
            _calculateSteps.Add(what);
        }

        public void AddBetweenCondition(ColumnBase column, ColumnFilterValue from, ColumnFilterValue to)
        {
            Add(() =>
                {
                    InitToColumn(column);
                    MatchesFilter = column.AlwaysMatchInMemoryFilter() ||
                                    (from.CompareToCurrentValueOfColumn() <= 0 || from.IsNull()) && to.CompareToCurrentValueOfColumn() >= 0;
                });
        }

        void InitToColumn(ColumnBase column)
        {
            if (MatchesFilter)
                _initializer.ComputeUntil(column);
        }

        public void AddEqual(ColumnBase column, ColumnFilterValue to)
        {
            Add(() =>
                   {
                       InitToColumn(column);
                       MatchesFilter = column.AlwaysMatchInMemoryFilter() || to.IsEqualToCurrentValueOfColumn(_ignoreCase);
                   });
        }

        public void AddDifferent(ColumnBase column, ColumnFilterValue from)
        {
            Add(() =>
                   {
                       InitToColumn(column);
                       MatchesFilter = column.AlwaysMatchInMemoryFilter() || !from.IsEqualToCurrentValueOfColumn(_ignoreCase);
                   });
        }

        public void AddStartsWith(ColumnBase column, ColumnFilterValue to)
        {
            Add(() =>
                   {
                       InitToColumn(column);
                       MatchesFilter = column.AlwaysMatchInMemoryFilter() || to.CompareIfCurrentValueStartsWithYourValue(_ignoreCase);
                   });
        }

        public void AddGreaterOrEqual(ColumnBase column, ColumnFilterValue to)
        {
            Add(() =>
                   {
                       InitToColumn(column);
                       MatchesFilter = column.AlwaysMatchInMemoryFilter() || to.IsNull() || to.CompareToCurrentValueOfColumn() <= 0;
                   });
        }

        public void AddLessOrEqual(ColumnBase column, ColumnFilterValue to)
        {
            Add(() =>
                   {
                       InitToColumn(column);
                       MatchesFilter = column.AlwaysMatchInMemoryFilter() || to.IsNull() || to.CompareToCurrentValueOfColumn() >= 0;
                   });
        }

        public void AddWhere(Action<TranslateToGatewayTerms, Action<string>> whereFactory)
        {

        }

        public void AddOr(FilterCondition a, FilterCondition b)
        {
            FilterOnColumns filterA = new FilterOnColumns(_initializer, _ignoreCase, _supportWildCard, _identifier), filterB = new FilterOnColumns(_initializer, _ignoreCase, _supportWildCard, _identifier);
            Add(() =>
                {
                    a.ApplyTo(filterA, _supportWildCard);
                    var aa = filterA.GetIsTrue();
                    if (!aa)
                        b.ApplyTo(filterB, _supportWildCard);
                    MatchesFilter = aa || filterB.GetIsTrue();
                });
        }

        public void AddLessThan(ColumnBase column, ColumnFilterValue to)
        {
            Add(() =>
                   {
                       InitToColumn(column);
                       MatchesFilter = column.AlwaysMatchInMemoryFilter() || to.IsNull() || to.CompareToCurrentValueOfColumn() > 0;
                   });
        }

        public void AddGreaterThan(ColumnBase column, ColumnFilterValue to)
        {
            Add(() =>
                   {
                       InitToColumn(column);
                       MatchesFilter = column.AlwaysMatchInMemoryFilter() || to.IsNull() || to.CompareToCurrentValueOfColumn() < 0;
                   });
        }

        public void AddUserCondition(Func<bool> condition)
        {
            Add(() =>
                   {
                       if (MatchesFilter)
                       {
                           MatchesFilter = _initializer.ComputeExpression(condition, _identifier);
                       }

                   });
        }

        public void AddLessOrEqualWithWildcard(TextColumn column, Text value, ColumnFilterValue filterItem)
        {
            Add(() =>
                   {
                       InitToColumn(column);
                       MatchesFilter = column.AlwaysMatchInMemoryFilter() || column.Value.Substring(0, value.Length) <= value;
                   });
        }

        public void AddTrueCondition()
        {
            Add(() =>
                   {
                       MatchesFilter = true;
                   });
        }
    }

    
}
