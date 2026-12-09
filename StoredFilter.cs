using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.Types;

namespace WizardOfOz.Witch.DataAccess
{
    class StoredFilter 
    {
        
        class myFilter : Filter
        {
            Entity _referenceEntity;
            bool _supportWildCard;
            public myFilter(Entity referenceEntity, bool supportWildCard)
            {
                _supportWildCard = supportWildCard;
                _referenceEntity = referenceEntity;
            }

            FilterCollection _filter = new FilterCollection();
            public void AddBetweenCondition(ColumnBase column, ColumnFilterValue from, ColumnFilterValue to)
            {
                from.FixYourValue();
                to.FixYourValue();
                _filter.Add(delegate(Filter filter, bool supportWildCard)
                                {
                                    filter.AddBetweenCondition(column, from, to);
                                });
            }
            public void AddEqual(ColumnBase column, ColumnFilterValue to)
            {
                if (_referenceEntity != null && column.Entity != _referenceEntity)
                {
                    to.IfYouBelongTo(_referenceEntity, (x, t) =>
                                                           {
                                                               to = t;
                                                               column = x;
                                                           });
                }
                to.FixYourValue();
                _filter.Add(new AddEqualFilterBase(column, to));
            }
            class AddEqualFilterBase : FilterBase, FilterCondition
            {
                ColumnBase _column;
                ColumnFilterValue _to;

                public AddEqualFilterBase(ColumnBase column, ColumnFilterValue to)
                {
                    _column = column;
                    _to = to;
                }

                internal override FilterCondition GetFilterCondition()
                {
                    return this;
                }
                public bool IsEmpty { get { return false; } }
                public void ApplyTo(Filter filter, bool supportWildCard)
                {
                    filter.AddEqual(_column, _to);
                }
            }

            public void AddDifferent(ColumnBase column, ColumnFilterValue from)
            {
                from.FixYourValue();
                _filter.Add(delegate(Filter filter, bool supportWildCard)
                {
                    filter.AddDifferent(column, from);
                });
            }

            public void AddStartsWith(ColumnBase column, ColumnFilterValue to)
            {
                to.FixYourValue();
                _filter.Add(delegate(Filter filter, bool supportWildCard)
                                {
                                    filter.AddStartsWith(column, to);
                                });
            }

            public void AddGreaterOrEqual(ColumnBase column, ColumnFilterValue to)
            {
                to.FixYourValue();
                _filter.Add(delegate(Filter filter, bool supportWildCard)
                                {
                                    filter.AddGreaterOrEqual(column, to);
                                });
            }
            public void AddLessOrEqual(ColumnBase column, ColumnFilterValue to)
            {
                to.FixYourValue();
                _filter.Add(delegate(Filter filter, bool supportWildCard)
                                {
                                    filter.AddLessOrEqual(column, to);
                                });
            }



            public void AddWhere(Action<TranslateToGatewayTerms, Action<string>> whereFactory)
            {
                var r = new List<WhereMeaningfullItem>();
                string result = null;
                whereFactory(item =>
                                 {
                                     var i = item;
                                     var z = i as ColumnBase;
                                     if (z != null)
                                     {
                                         var x = z.GetYourColumnFilterValue();
                                         x.FixYourValue();
                                         i = x;
                                     }
                                     r.Add(i);
                                     return '\0' + (r.Count - 1).ToString() + '\0';
                                 }, s => { result = s; });
                _filter.Add(delegate(Filter filter, bool supportWildCard)
                {
                    if (result != null)
                        filter.AddWhere((terms, action) =>
                                            {
                                                var whereString = result;
                                                int i = 0;
                                                foreach (var item in r)
                                                {
                                                    whereString = whereString.Replace('\0' + i++.ToString() + '\0',
                                                                                      terms(item));
                                                }
                                                action(whereString);
                                            });
                });
            }

            public void AddOr(FilterCondition a, FilterCondition b)
            {
                StoredFilter myA = new StoredFilter(a, _referenceEntity, _supportWildCard),
                myB = new StoredFilter(b, _referenceEntity, _supportWildCard);
                _filter.Add(delegate(Filter filter, bool supportWildCard)
                                {
                                    filter.AddOr(myA.GetInnerFilter(), myB.GetInnerFilter());
                                });

            }
            public void AddLessThan(ColumnBase column, ColumnFilterValue to)
            {
                to.FixYourValue();
                _filter.Add(delegate(Filter filter, bool supportWildCard)
                                {
                                    filter.AddLessThan(column, to);
                                });
            }
            public void AddGreaterThan(ColumnBase column, ColumnFilterValue to)
            {
                to.FixYourValue();
                _filter.Add(delegate(Filter filter, bool supportWildCard)
                                {
                                    filter.AddGreaterThan(column, to);
                                });
            }

            public void AddUserCondition(Func<bool> condition)
            {
                _filter.Add(delegate(Filter filter, bool supportWildCard)
                    {
                        filter.AddUserCondition(condition);
                    });
            }

            public void AddLessOrEqualWithWildcard(TextColumn column, Text value, ColumnFilterValue filterItem)
            {
                _filter.Add(delegate(Filter filter, bool supportWildCard)
                {
                    filter.AddLessOrEqualWithWildcard(column, value, filterItem);
                });
            }

            public void AddTrueCondition()
            {
                _filter.Add((x, s) => x.AddTrueCondition());
            }

            public void ApplyTo(Filter filter, bool supportWildCard)
            {
                _filter.ApplyTo(filter, supportWildCard);
            }

            public FilterCondition GetInnerFilter()
            {
                return _filter;
            }
        }

        public FilterCondition GetInnerFilter()
        {
            return _filter.GetInnerFilter();
        }

        myFilter _filter;
        public StoredFilter(FilterCondition condition, Entity referenceEntity, bool supportWildCard)
        {
            _filter = new myFilter(referenceEntity, supportWildCard);
            condition.ApplyTo(_filter, supportWildCard);
        }
        public void ApplyTo(Filter filter, bool supportWildCard)
        {
            _filter.ApplyTo(filter, supportWildCard);
        }
    }
}
