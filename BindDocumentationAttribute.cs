using System;
using System.Collections.Generic;
using System.Text;

namespace Firefly.Box.Doc
{
    class BindDocumentationAttribute : TypeMembersDocumentation
    {
        protected override void DocumentMethod(DocumentItem item, System.Reflection.MethodBase method, SpecialMethodTools tools)
        {
            if(method.Name.StartsWith("Bind"))
            {
                string propertyName = method.Name.Substring(4);
                tools.SetSummary(
                    "Binds the {0} to the value of the {0} {1} specified by the {2} parameter. When the referenced value changes, according to the <recomputerules/>, so will the property.", propertyName, "<paramtype index=\"0\"/>", "<par index=\"0\"/>");
            }
        }
    }
}