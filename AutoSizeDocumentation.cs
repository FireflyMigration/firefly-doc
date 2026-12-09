using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.UI.Advanced;

namespace Firefly.Box.Doc
{
    class AutoSizeAttribute : DocumentationAttribute
    {
        public override void DoDocumentMember(DocumentItem item)
        {
            item.DoOnMethod(
                delegate(MethodBase method, SpecialMethodTools tools)
                {
                    if (method.GetParameters().Length > 0)
                    {
                        tools.SetSummary("Resizes the <This/> according to the <par_0/> specified.");
                        tools.Param("text",
                                    "The string according to which this <This/>'s size will be determined.");
                        tools.Param("maxNumOfChars", "The number of chars that should fit in the <This/>'s Size");
                    }
                    else
                    {
                        tools.SetSummary("Resizes the <This/> according to its content and {0}",
                                         item.CreateSee(method.DeclaringType, "Text"));
                    }
                });
        }
    }
    class InvokeAttribute : DocumentationAttribute
    {
        protected override void DocumentMethod(DocumentItem item, MethodBase method, SpecialMethodTools tools)
        {
            object handlersSee = "<M_Handlers/>";
            if (method.DeclaringType.Namespace != "Firefly.Box")
                handlersSee = item.CreateSee(typeof(UIController), "Handlers");
            bool isRaise = method.Name == "Raise";
            bool isNotBusinessProcess = method.DeclaringType != typeof(BusinessProcess);
            tools.SetSummary(method.Name + "s a <par_0/> that will be handled by an {0}.",
                typeof(Firefly.Box.Handler));
            item.AddRemark(
                "When the {0} method is called, {1}the framework will iterate the {2} collection until it will find an {0} that matches the <par_0/>.",
                typeof(Handler),
                isRaise ? "the <par_0/> is queued, and the next time the framework is idle (usually in the calling UIController) " : ""
                , handlersSee);
            item.AddRemark(
                "If no matching {0} was found, or if the {1} was set to true, the framework will iterate the calling task's {2} collection and so on.",
                typeof(Handler), item.CreateSee(typeof(HandlerInvokeEventArgs), "Handled"), handlersSee);

            item.AddRemark(
                "The deference between Raise and Invoke, is that Raise will queue the <par_0/>, and process it the next time the framework is idle, while Invoke will process it immediately");

            if (isRaise)
                item.CreateSee("Invoke");
            else
                if (method.DeclaringType!=typeof(ButtonClickEventArgs))
                item.CreateSee("Raise");

            if (!isRaise)
                item.AddRemark("\n When invoking a {0} (for example {1}) or a Key Combination, only the relevant Handlers will execute, but the command it self will not. In order to run the command itself use <Invoke/>.");
            if (method.GetParameters()[0].ParameterType == typeof(string))
            {
                tools.Param(0, "The key that will be used to locate the {0} to invoke.", typeof(CustomCommand));
            }
            else
                tools.Param(0, "The <paramtype/> to be invoked");
            tools.Param("timing",
                        "The <paramtype/> that will determine when this command will be executed");
            tools.Param("untypedArgs",
                        "Arguments to be sent to the {0} that will handle the invoked <par_0/>",
                        typeof(Firefly.Box.Handler));
            tools.Param("condition", "The condition that will determine if the {0} is called",
                        item.CreateSee(typeof(Firefly.Box.UIController), "Invoke"));
            if (isNotBusinessProcess)
                item.AddExample("Raising and handling of events in a UI", "DemoRaiseDelete");
            item.AddExample("deference between invoke and raise", "DeferenceBetweenRaiseAndInvoke");
            item.AddExample("The example demonstrates deferent invoke scenarios", "TaskInvoke");
        }
    }
    class FilterOnColumnDocumentation : TypeMembersDocumentation
    {
        public override void DoDocumentMember(DocumentItem item)
        {
            new Named(
                obj => obj.DoOnMethod(
                           delegate(MethodBase method, SpecialMethodTools tools)
                               {
                                   obj.SetSummary(
                                       "Creates a filter that represents the {0} relation between this column and the value specified",
                                       ExtractReadableStringFromMethodName(method.Name));
                                   item.AddRemark("\nThis '{0}' filter can later be used as the {1} of a {2} a {3} a {4} etc...",
                                       ExtractReadableStringFromMethodName(method.Name),
                                       obj.CreateSee(typeof (Firefly.Box.UIController), "Where"),
                                       obj.CreateSee(typeof (Firefly.Box.BusinessProcess)),
                                       obj.CreateSee(typeof (Firefly.Box.UIController)),
                                       obj.CreateSee(typeof (Relation)));
                                   tools.Param("to", "The <returnType/> to compare to the column");
                                   tools.Param("year", "The year part of the date to compare to the column");
                                   tools.Param("month", "The month part of the date to compare to the column");
                                   tools.Param("day", "The day part of the date to compare to the column");
                                   tools.Param("dateTime", "The date to compare to the column");
                               }),
                "IsEqualTo", "IsGreaterOrEqualTo", "IsLessOrEqualTo", "IsGreaterThan", "IsLessThan").DocumentMember(item);
            new Named(
                obj => obj.DoOnMethod(
                           delegate(MethodBase method, SpecialMethodTools tools)
                               {
                                   obj.SetSummary(
                                       "Creates a filter that represents a between relation between this column and the values specified ");
                                       item.AddRemark("This filter can later be used as the {1} of a {2} a {3} a {4} etc...",
                                       ExtractReadableStringFromMethodName(method.Name),
                                       obj.CreateSee(
                                           typeof (Firefly.Box.UIController), "Where"),
                                       obj.CreateSee(
                                           typeof (Firefly.Box.BusinessProcess)),
                                       obj.CreateSee(
                                           typeof (Firefly.Box.UIController)),
                                       obj.CreateSee(typeof (Relation)));

                                   tools.Param("from",
                                               "The <returnType/> to compare as the from value to the column");
                                   tools.Param("to",
                                               "The <returnType/> to compare as the to value to the column");
                               }), "IsBetween").DocumentMember(item);
            Doc.Filter.FilterUsageExample(item);
        }
    }
    class DontKnowHowToDocument : TypeMembersDocumentation
    {
        public DontKnowHowToDocument()
            : base("To Complete documentation")
        {
        }
    }
    class MethodNameDocumentor : DocumentationAttribute
    {
        protected override void DocumentMethod(DocumentItem item, MethodBase method, SpecialMethodTools tools)
        {
            System.Reflection.MethodInfo m = method as System.Reflection.MethodInfo;
            if (m != null && m.Name.EndsWith("Of") && m.ReturnType != null && m.GetParameters().Length == 1)
            {

                item.SetSummary("Returns the " + PropertyDocumentationAttribute.ExtractReadableStringFromMethodName(method.Name) + " the " + m.GetParameters()[0].Name);
            }
        }
    }
    class UnderConstruction : DocumentationAttribute
    {
        public UnderConstruction()
            : base("This <This/> is still under construction. Please do not use it, it is not supported")
        {
        }
    }
    class ToMoveToUserCode : DontKnowHowToDocument
    { }
    class ToChangeStructure : DontKnowHowToDocument
    { }




}
