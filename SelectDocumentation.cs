using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box.Advanced;

namespace Firefly.Box.Doc
{
    class SelectDocumentation : DocumentationAttribute
    {
        bool _uiController;
        bool _Handler;

        public SelectDocumentation(bool uiController, bool Handler)
        {
            _uiController = uiController;
            _Handler = Handler;
        }

        protected override void DocumentMethod(DocumentItem item, System.Reflection.MethodBase method, SpecialMethodTools tools)
        {
            item.SetSummary("Selects the specified <par_0/> which will be included in the <This/>'s dataview.");
            tools.Param(0, "The columns to select");
            if (_uiController)
            {
                item.AddRemark(
                    "In a <This/>, the select also controls the tab order on the form. The tab order will match the order in which the columns were selected.");
                
            }

            /*item.SetSummary(
                "Selects a <par_0/> and adds it to the data view {0}of the <This/>.", _uiController ? "and user flow " : "");
            item.AddRemark(" The selected <par_0/> will be included in the <recompute/>" + (!_Handler ?
                " and if it is bound to an {0} it'll be retrieved from the database." : ""),
                           typeof(Data.Entity));
            if (_uiController)
                item.AddRemark(
                    "The select method returns an {0} interface that determines when the user is allowed to  focus on this property",
                    typeof(Advanced.ISelectInFlow));
            if (_Handler)
                item.AddRemark(
                    "The selected property will be populated with the values sent as parameters by the {0} method",
                    item.CreateSee(typeof(UIController), "Raise"));
            tools.Param(0, "The <paramtype/> to be selected");
            tools.Param(1, "An expression to be used as the selected <par_0/>'s value");
            tools.Param(2, "Determines if the <par_1/> is reevaluated automatically");
            tools.Param(3, "The columns to monitor for changes is the <par_2/> parameter is set to false");*/
        }
    }
    class AddAllColumns : DocumentationAttribute
    {
        protected override void DocumentMethod(DocumentItem item, System.Reflection.MethodBase method, SpecialMethodTools tools)
        {
            tools.SetSummary(
                "Adds all the columns of the {0} determined in the {1}, and all the entities specified in the {2} to the <m_Columns/> collection.",
                
                typeof(Data.Entity),
                item.CreateSee(method.DeclaringType, "From"),
                item.CreateSee(method.DeclaringType, "Relations"));
            item.AddRemark("See <m_Columns/> for a detailed explanation about columns in a <this/>");
        }
    }
    
    class AddAllColumnsForRelation : DocumentationAttribute
    {
        protected override void DocumentMethod(DocumentItem item, System.Reflection.MethodBase method, SpecialMethodTools tools)
        {
            tools.SetSummary("Adds all the columns of the relations entity to the Columns collection",
                typeof(Data.Entity));
            item.AddRemark("For more information see {0}.{1} or {2}.{3}.", typeof (BusinessProcess),
                           item.CreateSee(typeof (BusinessProcess), "Columns"),
                           typeof (UIController),
                           item.CreateSee(typeof (UIController), "Columns"));
        }
    }
}