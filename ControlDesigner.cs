using System;
using System.CodeDom;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Text;
using System.Windows.Forms;
using Firefly.Box.Data;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.UI.Designer;

namespace Firefly.Box.UI.Designer
{
    abstract class ControlDesigner<ControlType> : System.Windows.Forms.Design.ControlDesigner, ControlDesignerHelperClient<ControlType>
        where ControlType : IComponent
    {
        ControlDeisgnerHelper<ControlType> _helper;
        public ControlDesigner()
        {
            _helper = new ControlDeisgnerHelper<ControlType>(this);
            BuildDesigner(_helper);
            _helper.AddChangeControlType();
        }

        object IServiceProvider.GetService(Type serviceType)
        {
            return base.GetService(serviceType);
        }
        public abstract void BuildDesigner(IDesignerBuilder builder);

        public override System.ComponentModel.Design.DesignerVerbCollection Verbs
        {
            get
            {
                return _helper.Verbs;
            }
        }
        public override DesignerActionListCollection ActionLists
        {
            get
            {
                return _helper.ActionLists;
            }
        }
        public ControlType Instance
        {
            get { return (ControlType)Component; }
        }

        public void SetDefaultValue(string PropertyName, string Value)
        {
            _helper.SetDefaultValue(base.Component, PropertyName, Value);
        }

        void ControlDesignerHelperClient<ControlType>.RaiseComponentChanged(PropertyDescriptor member, string oldValue, string newValue)
        {
            base.RaiseComponentChanged(member, oldValue, newValue);
        }
    }
    public abstract class ParentControlDesigner<ControlType> : System.Windows.Forms.Design.ParentControlDesigner, ControlDesignerHelperClient<ControlType>
        where ControlType : IComponent
    {
        ControlDeisgnerHelper<ControlType> _helper;
        public ParentControlDesigner()
        {
            _helper = new ControlDeisgnerHelper<ControlType>(this);
            BuildDesigner(_helper);
            _helper.AddChangeControlType();
        }

        object IServiceProvider.GetService(Type serviceType)
        {
            return base.GetService(serviceType);
        }
        public abstract void BuildDesigner(IDesignerBuilder builder);

        public override System.ComponentModel.Design.DesignerVerbCollection Verbs
        {
            get
            {
                return _helper.Verbs;
            }
        }
        public override DesignerActionListCollection ActionLists
        {
            get
            {
                return _helper.ActionLists;
            }
        }
        public ControlType Instance
        {
            get { return (ControlType)Component; }
        }
        void ControlDesignerHelperClient<ControlType>.RaiseComponentChanged(PropertyDescriptor member, string oldValue, string newValue)
        {
            base.RaiseComponentChanged(member, oldValue, newValue);
        }
    }
    public abstract class DocumentDesigner<ControlType> :
        System.Windows.Forms.Design.DocumentDesigner,
        ControlDesignerHelperClient<ControlType>
        where ControlType : IComponent
    {
        ControlDeisgnerHelper<ControlType> _helper;
        public DocumentDesigner()
        {
            _helper = new ControlDeisgnerHelper<ControlType>(this);
            Firefly.Box.UI.Form.FormDesigner.WindowsFormsDesignMode = true;
            BuildDesigner(_helper);
        }

        object IServiceProvider.GetService(Type serviceType)
        {
            return base.GetService(serviceType);
        }
        public abstract void BuildDesigner(IDesignerBuilder builder);
        public override System.ComponentModel.Design.DesignerVerbCollection Verbs
        {
            get
            {
                return _helper.Verbs;
            }
        }
        public override DesignerActionListCollection ActionLists
        {
            get
            {
                return _helper.ActionLists;
            }
        }
        public ControlType Instance
        {
            get {
                return (ControlType)Component;
            }
        }
        void ControlDesignerHelperClient<ControlType>.RaiseComponentChanged(PropertyDescriptor member, string oldValue, string newValue)
        {
            base.RaiseComponentChanged(member, oldValue, newValue);
        }
    }
    class TextActionDesigner : Designer.ControlDesigner<System.Windows.Forms.Control>
    {
        public override void BuildDesigner(IDesignerBuilder builder)
        {
            builder.AddProperty("Text", "Text");
        }
    }
    class TextFormatAndDataDesigner : InputControlDataDesigner
    {
        public override void BuildDesigner(IDesignerBuilder builder)
        {
            base.BuildDesigner(builder);
            builder.AddProperty("Text", "Text");
            builder.AddProperty("Format", "Format");

        }
    }
    class TextAndDataDesigner : InputControlDataDesigner
    {
        public override void BuildDesigner(IDesignerBuilder builder)
        {
            base.BuildDesigner(builder);
            builder.AddProperty("Text", "Text");
        }
    }

    class InputControlDataDesigner : ControlDesigner<InputControlBase>
    {
        public override void BuildDesigner(IDesignerBuilder builder)
        {
            builder.AddDataProperty();

        }



    }

}
