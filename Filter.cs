using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms.VisualStyles;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.Data
{
    namespace Advanced
    {
        /// <summary> 
        /// Represents a filter or a part of a filter.  
        /// </summary>
        ///// <remarks> 
        /// This filter can later be used as the <see cref="UIController.Where"/> of a <see cref="UIController"/>, a <see cref="BusinessProcess"/> a <see cref="Relation"/> etc... <demo/>
        /// </remarks>
        /// <MYEXAMPLE code="WhereUsage" pubs="Y">filter usage</MYEXAMPLE> 
        public abstract class FilterBase
        {
            internal FilterBase()
            {
            }
            public static FilterBase CreateConditionedFilter(Func<bool> condition, FilterBase filter)
            {

                return new DynamicFilter(where =>
                                             {
                                                 if (condition())
                                                     where.Add(filter);
                                                 else
                                                     filter.ApplyTo(new DummyDataRowFitler(), false);
                                             });
            }
            public static bool IsTrue(FilterBase filter)
            {
                return IsTrue(filter, false);
            }

            public static bool IsTrue(FilterBase filter, bool ignoreWildCards)
            {
                return FilterCollection.IsTrue(filter.GetFilterCondition(), false, !ignoreWildCards);
            }




            internal abstract FilterCondition GetFilterCondition();

            class OrAndDoc : Doc.DocumentationAttribute
            {
                protected override void DocumentMethod(Firefly.Box.Doc.DocumentItem item, System.Reflection.MethodBase method, Firefly.Box.Doc.SpecialMethodTools tools)
                {
                    item.SetSummary("Represents an {0} operator in a filter", method.Name);
                    tools.Param(0, "The right side of the {0} operator", method.Name);
                    tools.Returns("A filter that represents this {0}", method.Name);
                    Doc.Filter.AddFuncRemarks(item, method, tools);
                    Doc.Filter.FilterUsageExample(item);
                }
            }
            [OrAndDoc]
            public FilterBase Or(FilterBase filter)
            {
                return new OrFilterCondition(GetFilterCondition(), filter.GetFilterCondition());
            }

            [OrAndDoc]
            public FilterBase And(FilterBase filter)
            {
                return new AndFilterCondition(GetFilterCondition(), filter.GetFilterCondition());
            }

            internal void ApplyTo(Filter condition, bool supportWildCard)
            {
                GetFilterCondition().ApplyTo(condition, supportWildCard);
            }

            public static IFilter GetIFilter(FilterBase filter, bool supportWildCard, params Entity[] entities)
            {
                foreach (var e in entities)
                {
                    if (e != null)
                    {
                        var ef = e.GetPreFilter();
                        if (ef != null)
                        {
                            if (filter != null)
                                filter = ef.And(filter);
                            else
                                filter = ef;
                        }
                    }
                }
                if (filter == null)
                    return null;

                return new FilterConditionBridgeToIFilter(filter.GetFilterCondition(), new MyIdentifierProvider(entities), supportWildCard);
            }
            class MyIdentifierProvider : IdentifierProvider
            {
                HashSet<ColumnBase> _columns;
                bool _containsAllColumns;

                public MyIdentifierProvider(Entity[] entities)
                {
                    _columns = new HashSet<ColumnBase>();
                    if (entities != null)
                        foreach (var entity in entities)
                        {
                            if (entity != null)
                                foreach (var column in entity.Columns)
                                {
                                    _columns.Add(column);
                                }
                        }
                    if (_columns.Count == 0)
                        _containsAllColumns = true;
                }



                public bool Contains(ColumnBase column)
                {
                    if (_containsAllColumns)
                        return column.Entity != null;
                    return _columns.Contains(column);
                }
            }




        }
        /// <summary>
        /// Encapsulates a custom filter.
        /// </summary>
        /// <remarks>Used in advanced custom filter situation, in which there is a need for a custom filter and a will to encapsulate it to prevent misuse.
        /// </remarks>
        /// <MYEXAMPLE code="CustomFilterMemberDemo" pubs="Y">CustomMemberFilter</MYEXAMPLE>
        public interface ICustomFilterMember
        {
            /// <summary>
            /// Provides the filter of this <this/>
            /// </summary>
            /// <param name="sendFilterString">The filterCollector that recieves the filter</param>
            /// <MYEXAMPLE code="CustomFilterMemberDemo" pubs="Y">CustomMemberFilter</MYEXAMPLE>
            void SendFilterTo(CustomFilterCollector sendFilterString);
        }
        class SendFilterToDoc : Doc.DocumentationAttribute
        {
            protected override void DocumentMethod(Firefly.Box.Doc.DocumentItem item, System.Reflection.MethodBase method, Firefly.Box.Doc.SpecialMethodTools tools)
            {
                item.SetSummary("Used to send an advanced custom filter to the database");
                FilterCollection.AddDoc.CustomFilterComments(item);
            }
        }
        /// <summary>Used to send a custom filter to the database</summary>
        /// <remarks>For a complete explanation see <see cref="ICustomFilterMember.SendFilterTo(CustomFilterCollector)"/></remarks>
        /// <MYEXAMPLE code="CustomFilterMemberDemo" pubs="Y">CustomMemberFilter</MYEXAMPLE>
        public delegate void CustomFilterCollector(string filter, params object[] args);



        public class DynamicFilter : FilterBase, FilterCondition
        {
            Action<FilterCollection> _createFilter;

            public DynamicFilter(Action<FilterCollection> addToInnerWhere)
            {
                _createFilter = addToInnerWhere;
            }

            internal override FilterCondition GetFilterCondition()
            {
                return this;
            }

            void FilterCondition.ApplyTo(Filter filter, bool supportWildCard)
            {
                var fc = new FilterCollection();
                _createFilter(fc);
                fc.ApplyTo(filter, supportWildCard);
            }

            public bool IsEmpty { get { return false; } }
        }
    }

}
