using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Firefly.Box.Doc
{
    class DocSelect : Doc.PropertyDocumentationAttribute
    {
        protected override void SendPropertyDescriptionTo(Firefly.Box.Doc.DocumentItem item, PropertyInfo p, WriteSummaryForProperty to)
        {
            to("If the {0} {1} is enabled for the <this/>", item.CreateSee(typeof(Command), "Select"), typeof(Command));
           
        }
        public override void DoDocumentMember(DocumentItem item)
        {
            base.DoDocumentMember(item);
            bool isProperty = item.Member is PropertyInfo;

            if (!isProperty)
                item.SetSummary("Selects the current value in a {0}.", typeof (UIController));

            item.AddRemark("Mostly used to implement selection lists");
            item.AddRemark(
               "When the {0} {1} is enabled, and raised, the {2} will perform this <M_SavingRow/>, and exit.",
               item.CreateSee(typeof(Command), "Select"), typeof(Command), typeof(UIController));

            item.AddRemark(
                "The {0} {1} can be triggered by double clicking on any control on the form, or by it's keyboard shortcut (the default is the Enter key).",
                item.CreateSee(typeof(Command), "Select"), typeof(Command));
            item.AddExample("using select", "DemoSelect");
        }
    }
}
