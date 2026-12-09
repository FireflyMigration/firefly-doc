using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box.Data.DataProvider;

namespace Firefly.Box.Doc
{
    class ConditionedTransaction:PropertyDocumentationAttribute
    {
        protected override void SendPropertyDescriptionTo(DocumentItem item, System.Reflection.PropertyInfo p, WriteSummaryForProperty to)
        {
            to("if the transaction specified by the {0} will start only in certain conditions, or always.",
                item.CreateSee(p.DeclaringType.DeclaringType,"TransactionScope"));
            item.AddRemark(
                "If set to true, the transaction will start only if a transactional entity is used in this <This/>.");
           
            item.AddRemark("If the {0} is set to {1} then it will also check if the {2} of any {3} is true.",
                           item.CreateSee(p.DeclaringType.DeclaringType, "TransactionScope"),
                           item.CreateSee(typeof (Box.TransactionScopes), "RowLocking"),
                           item.CreateSee(typeof (Firefly.Box.Data.Entity), "AllowRowLocking"),
                           item.CreateSee(typeof (Data.Entity)));
        }
    }
    class RegisterEntity:DocumentationAttribute
    {
        bool _uiController;

        public RegisterEntity(bool uiController)
        {
            _uiController = uiController;
        }

        protected override void DocumentMethod(DocumentItem item, System.Reflection.MethodBase method, SpecialMethodTools tools)
        {
            item.SetSummary("Register the <par_0/> to be included in this <This/>'s data view.");
            item.AddRemark(
                "The <par_0/> specified will be included when transactional issued are considered regarding this <This/>");
            if (!_uiController)
                item.AddRemark(
                    "This method rarely needs to be called, since it is called automatically whenever " + 
                    (!_uiController? "the {0} is set, or ":"")
                    + "a relation is added to the {1} collection",
                    (!_uiController? item.CreateSee(method.DeclaringType, "From"):null),
                item.CreateSee(method.DeclaringType, "Relations"));
        }

    }
    class LockCurrentRow:DocumentationAttribute
    {
        protected override void DocumentMethod(DocumentItem item, System.Reflection.MethodBase method, SpecialMethodTools tools)
        {
            item.SetSummary(
                "Locks the current row for the {0} specified in the <M_From/> , and all the entities specified in the <m_Relations/> collection.",
                typeof(Firefly.Box.Data.Entity));
                item.AddRemark(" The lock will be performed for entities who's {0} is set to true",
                item.CreateSee(typeof(Firefly.Box.Data.Entity), "AllowRowLocking"),
                item.CreateSee("From"),
                item.CreateSee("Relations"));
        }
    }
    
}
