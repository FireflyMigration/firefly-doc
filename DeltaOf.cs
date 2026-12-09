using System;
using System.Collections.Generic;
using System.Text;

namespace Firefly.Box.Doc
{
    class DeltaOf:DocumentationAttribute
    {
        protected override void DocumentMethod(DocumentItem item, System.Reflection.MethodBase method, SpecialMethodTools tools)
        {
            tools.Returns(
                "The delta between the value of <par_0/> before the {0}, and the current value of <par_0/>",
                item.CreateSee(method.DeclaringType, "EnterRow"));
            item.AddRemark("Useful for maintaining a grand total in a form");
            item.AddExample("How to use DeltaOf to maintain a grand total", "JobsTotal");
            item.AddExample("How to use DeltaOf in a business process", "DemoDeltaOf");
        }
    }
    class Update:DocumentationAttribute
    {
        protected override void DocumentMethod(DocumentItem item, System.Reflection.MethodBase method, SpecialMethodTools tools)
        {
            tools.SetSummary(
                "Update the column specified in the <par_0/> parameter, with the value that results from the <par_1/> parameter.");
            item.AddRemark(
                "If the <par_0/> is selected in this <This/> and the <paramref name=\"allowUserToCancelChangesToTheRow\"/> is set to true (it's default value), this update will not be considered as a change to row. See <rowflow/>");
        }
    }
}
