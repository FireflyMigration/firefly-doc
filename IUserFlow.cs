using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using System;
using Firefly.Box.Flow;
using Firefly.Box.UI;
using WizardOfOz.Witch.Engine;

namespace Firefly.Box.Advanced
{
   
    

    class UserFlowAddDoc:Doc.DocumentationAttribute
    {
        protected override void DocumentMethod(Firefly.Box.Doc.DocumentItem item, System.Reflection.MethodBase method, Firefly.Box.Doc.SpecialMethodTools tools)
        {
            if (method.GetParameters()[0].ParameterType == typeof (System.Action))
            {
                item.SetSummary("Adds an {0} to the flow.", typeof (System.Action));
                item.AddRemark("The added action will be executed acording to it's position in the flow");
                tools.Param("condition", "The condition the determines if the action is performed");
                tools.Param("flowMode",
                            "Restricts the action to only be performed, if the current flow mode matches this parameter");
                tools.Param("direction",
                            "Restricts the action to only be performed if the current direction matches this parameter");
                item.AddExample("", "FlowUIControllerDemo");
                item.AddExample("", "DemoFlowMode");
            }
            else if (method.GetParameters()[0].ParameterType == typeof (CachedTask<>))
            {
                item.SetSummary("Registers a task that is stored by {0} to be executed as part of the flow.",
                                typeof (CachedTask<>));
                item.AddRemark("Used mainly for master detail scenarios. For more information see {0}",
                               typeof (CachedTask<>));
                item.AddRemark("The task to be executed is stored by {0} to be executed multiple times.",
                               typeof (CachedTask<>));
                item.AddRemark("Usually used in conjunction with the {0} of the called task.",
                               item.CreateSee(typeof (UIController), "KeepViewVisibleAfterExit"));
                tools.Param("cachedTask", "the {0} that contains the task to be executed", typeof (CachedTask<>));
                tools.Param("runTask", "The {0} that will run the task, when this flow item is reached",
                            typeof (System.Action));
                tools.Param("condition", "The condition the determines if the task is run");
                tools.Param("flowMode",
                            "Restricts the task to only be run, if the current flow mode matches this parameter");
                tools.Param("direction",
                            "Restricts the task to only be run if the current direction matches this parameter");
                item.AddExample("", "FlowUIControllerDemo");
                item.AddExample("", "DemoFlowMode");
            }
            else if (method.GetParameters()[0].ParameterType == typeof (Control))
            {
                item.SetSummary("Adds a regular windows control, as part of the flow");
                tools.Param("control", "The control to be added");
            }
        }
    }

    class StartBlockDoc:Doc.DocumentationAttribute
    {
        protected override void DocumentMethod(Firefly.Box.Doc.DocumentItem item, System.Reflection.MethodBase method, Firefly.Box.Doc.SpecialMethodTools tools)
        {
            item.SetSummary("Begins a block of flow items");
            item.AddRemark(
                "All the items added to the flow, until the <M_EndBlock/> is called, will be executed only if the block's condition is met.");
            item.AddRemark(
                "Columns that are added between the StartBlock, and the <M_EndBlock/> will only be parked if the block's condition is met");
           tools.Param("condition", "The condition the determines if the actions within this block are executed");
            tools.Param("flowMode", "Restricts the actions in this block to only be performed, if the current flow mode matches this parameter");
            tools.Param("direction", "Restricts the actions in this block to only be performed if the current direction matches this parameter");
        }
    }

    
}
