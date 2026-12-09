using Firefly.Box;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using System;

namespace WizardOfOz.Witch.UI.Designer
{
    abstract class ControlDataUITypeEditorBase:System.Drawing.Design.UITypeEditor
    {
        internal virtual void SelectAndSendTo(SelectTypeHelper selector)
        {
            DefaultSelect(selector);
        }

        public static void DefaultSelect(SelectTypeHelper selector)
        {
            selector.MethodAsStaticFactoryBasedOnTypeOf(typeof(ControlData), typeof(Bool), typeof(Number), typeof(Text),typeof(Date),typeof(Time));
            selector.SaveColumnIfTypeMatches(typeof(NumberColumn), typeof(DateColumn), typeof(TextColumn), typeof(TimeColumn), typeof(BoolColumn),typeof(ColumnBase));
        }

        internal virtual ControlDataUITypeEditorImplClient _GetControlDataUITypeEditorImplClient()
        {
            return new ControlDataUITypeEditorImplClient(SelectAndSendTo, typeof(object));
        }
    }

}