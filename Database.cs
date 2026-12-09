using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Firefly.Box.Data;
using Firefly.Box.Data.DataProvider;


namespace Firefly.Box.Doc
{
    class Database
    {
    }
    class OrderBy : PropertyDocumentationAttribute
    {
        protected override void SendPropertyDescriptionTo(DocumentItem item, System.Reflection.PropertyInfo p, WriteSummaryForProperty to)
        {
            to("order in which the rows are ordered");
            PerformanceTip(item, "OrderBy", true);
            if (p.DeclaringType == typeof(BusinessProcess))
                item.AddExample("Using Sort", "DemoOrderBy");
            else
                item.AddExample("Using Sort And Reverse Row Order", "ReverseRowOrderDemo");
        }

        internal static void PerformanceTip(DocumentItem item, string operation, bool allInMemory)
        {
            item.AddRemark(
                "\nPerformance tip - Any {0} that is based only on columns that are part of the Task Main Query(*) will be performed by the database. ",
                operation);
            if (allInMemory)
                item.AddRemark("Otherwise the {0}", operation);
            else
                item.AddRemark("Parts of the {0} that are not part of the Task Main Query");
            item.AddRemark(" will be performed in memory, resulting in a performance penalty in cases where many rows are involved");
            item.AddRemark(
                "\n<b>(*)Task Main Query</b> - includes the entity defined in the <m_From/>, and any entity that is part of a relation" +
                " (as defined in the <M_Relations/> collection) that is of type {0} or {1}", RelationType.Join,
                RelationType.OuterJoin);
        }
    }
    class ReverseRowOrder : PropertyDocumentationAttribute
    {
        protected override void SendPropertyDescriptionTo(DocumentItem item, System.Reflection.PropertyInfo p, WriteSummaryForProperty to)
        {
            to("if the order defined in the {0}, should be reversed", item.CreateSee("OrderBy"));
            if (p.DeclaringType == typeof(BusinessProcess))
                item.AddExample("Usage of order by and ReverseRowOrder", "DemoOrderBy");
            else
                item.AddExample("Usage of order by and ReverseRowOrder", "ReverseRowOrderDemo");
        }
    }
    class Filter : PropertyDocumentationAttribute
    {
        protected override void SendPropertyDescriptionTo(DocumentItem item, System.Reflection.PropertyInfo p, PropertyDocumentationAttribute.WriteSummaryForProperty to)
        {
            to("the filter that will be applied on the rows of this <This/>.");
            item.AddRemark("Only rows that matches this filter will be processed by this <This/>.");
            item.AddRemark(
                "\nWhen using the overload of the Add Method that gets a {0} condition, there is a performance penalty as " +
                "this condition is evaluated in memory, and not sent to the database.",
                item.CreateSee(typeof(Func<>)));
            OrderBy.PerformanceTip(item, "Where filter", false);
            FilterUsageExample(item);
        }
        public static void FilterUsageExample(DocumentItem item)
        {
            item.AddExample("Filter Usage", "WhereUsage");
        }
        public static void AddFuncRemarks(DocumentItem item,MethodBase method,SpecialMethodTools tools)
        {
            if (method.GetParameters()[0].GetType().IsGenericType)
                item.AddRemark(
                    "This overload has a slight performance penalty, as the expression is evaluated in memory");
        }
    }
    class Relations : DocumentationAttribute
    {
        public override void DoDocumentMember(DocumentItem item)
        {
            item.SetSummary("Get this <This/> relations");
            item.AddRemark("Relations are usually used to retrieve data from lookup entities.");
            item.AddRemark(
                "Every relation that is add to the <this/>'s <m_Relations/> will be part of the reevaluation engine.");
            item.AddRemark(
                "\nRelations Cache - To improve performance, whenever a is required by the relation, " +
            "and that row was already used in other rows of this relation, it will be fetched from a cache, "
            + "if all the following rules are met:");
            item.AddRemark(item.CreateList(l =>
            {
                l.Item("The {0} of the relation's {1} is set to true,",
                       item.CreateSee(typeof(Firefly.Box.Data.Entity), "Cached"),typeof(Entity));
                l.Item(
                    "The filter of the relation points to a unique row. " +
                    "The uniqueness is defined by the {0}'s {1} collection, or if it matches " +
                    "a {2} that is part of the {0}'s {3} collection, that it's {4} is set to true."
                    , typeof(Firefly.Box.Data.Entity),
                    item.CreateSee(typeof(Entity), "PrimaryKeyColumns"),
                    typeof(Sort), item.CreateSee(typeof(Entity), "Indexes"),
                    item.CreateSee(typeof(Sort), "Unique"));
                l.Item(
                    "Such a row was already found in the relation, on previous rows");
            }));

            item.AddRemark("To find out more about the reevaluation engine, see <M_Columns/>.");
            item.AddExample("Fetching rows with relations", "FetchingRowsWithRelations");
            item.AddExample("Deferent Relation Types", "RelationsTypes");
            item.AddExample("reevaluation of relations", "ReevaluationOfRelations");

        }
    }
    class PreviewDatabaseError : DocumentationAttribute
    {
        public PreviewDatabaseError()
            : base("Occurs when a database error occurs and before all the {0} process the error.", typeof(DatabaseErrorHandler))
        {
        }
        public override void DoDocumentMember(DocumentItem item)
        {
            DatabaseErrorRemark(item);
            base.DoDocumentMember(item);
        }

        internal static void DatabaseErrorRemark(DocumentItem item)
        {
            item.AddRemark("When ever a database error happen, the following occurs:");
            item.AddRemark(item.CreateList(l =>
            {
                l.Item("The <M_PreviewDatabaseError/> is executed");
                l.Item(
                    "A database error event is sent to all the {0}s that are registered to tasks on the call stack", typeof(DatabaseErrorHandler));
                l.Item("The <M_DatabaseErrorOccurred/> is executed");
                l.Item("The strategy determined in the {0}.{1} is implemented", typeof(DatabaseErrorException),
                       item.CreateSee(typeof(DatabaseErrorEventArgs), "HandlingStrategy"));
            }));
            item.AddExample("the event flow of a database error", "DatabaseErrorHandling");
        }
    }
    class DataBaseErrorOccurred : DocumentationAttribute
    {
        public DataBaseErrorOccurred()
            : base("Occurs when a database error occurs and after all the {0} processed the error.", typeof(DatabaseErrorHandler))
        {
        }
        public override void DoDocumentMember(DocumentItem item)
        {
            PreviewDatabaseError.DatabaseErrorRemark(item);
            base.DoDocumentMember(item);
        }
    }
    class Locking : PropertyDocumentationAttribute
    {
        protected override void SendPropertyDescriptionTo(DocumentItem item, PropertyInfo p, WriteSummaryForProperty to)
        {
            to("the <this/>'s row locking strategy");

            item.AddRemark("For more information see <returnType/>");
        }
    }
    class TransactionScope : PropertyDocumentationAttribute
    {

    }
    
}
