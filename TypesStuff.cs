using System;
using System.Collections.Generic;
using System.Text;

namespace Firefly.Box.Doc
{
    class TypesStuff
    {
    }
    class Cast:DocumentationAttribute
    {
        protected override void DocumentMethod(DocumentItem item, System.Reflection.MethodBase method, SpecialMethodTools tools)
        {
            item.SetSummary(
                "Casts the object specified in the <par_0/> parameter to a <returnType/>. If the cast fails an {0} is thrown",
                typeof(InvalidCastException));
            tools.Param(0, "The <paramType/> to cast to <returnType/>");
            item.AddExample("This example demonstrates the deferent aspects of casting", "Cast");
            
                item.SeeAlso(method.DeclaringType, "TryCast");
        }
    }
    class TryCast : DocumentationAttribute
    {
        protected override void DocumentMethod(DocumentItem item, System.Reflection.MethodBase method, SpecialMethodTools tools)
        {
            item.SetSummary(
                "Tries to cast the object specified in the <par_0/> parameter to a <returnType/>.");
            tools.Param(0, "The <paramType/> to cast to <returnType/>");
            tools.Param(1, "The <returnType/> field to update with the result");
            tools.Returns("true if successful, otherwise return false.");
            item.AddExample("This example demonstrates the deferent aspects of casting", "Cast");
            item.SeeAlso(method.DeclaringType, "Cast");
            
        }
    }
    class ShouldBe:DocumentationAttribute
    {
        protected override void DocumentMethod(DocumentItem item, System.Reflection.MethodBase method, SpecialMethodTools tools)
        {
            int numOfParams = method.GetParameters().Length;
            item.SetSummary("Verifies the <This/> is equal to "+
                (numOfParams==0?method.Name.Substring(8):"the value specified in the "
                +(numOfParams==1||numOfParams==2?"<par_0/> parameter":numOfParams==3?"<par_0/>, <par_1/> and <par_2/> parameters":""))
                +". If not, throws an exception."
                            + "\nUsed mainly for unit testing");
            if (numOfParams == 1)
                tools.Param(0, "The expected value");
            else
            {
                tools.Param("year", "The expected year");
                tools.Param("month", "The expected month");
                tools.Param("day", "The expected day");
                tools.Param("message", "A message to display if the check fails");
            }
            item.AddExample(null, "ShouldBe");
        }
    }
    class Parse:DocumentationAttribute
    {
        protected override void DocumentMethod(DocumentItem item, System.Reflection.MethodBase method, SpecialMethodTools tools)
        {
            item.SetSummary("Parses text and returns the parsed value as <returnType/>");
            tools.Param(0, "The text to parsed");
            tools.Param(1, "The format to parse the <par_0/> with");
        }
        
    }
}
