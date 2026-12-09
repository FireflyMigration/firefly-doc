using System;
using System.ComponentModel;
using System.Drawing;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    interface AttachableControl
    {
        void Detach(AttachedControl control);
        void Attach(AttachedControl control, int context);
        void ApplySpecialAnchorOnAttached(SpecialAnchorManager specialAnchorManager, Rectangle boundControlBounds, Action doDefault);
        bool SendBoundControlsToFrontOfZOrder();
        bool IsPseudoContainer();
    }
    interface AttachedControl
    {
        void SetVisible(bool value);
        void SetEnabled(bool value);
        void MoveLeft(int delta);
        void SetTabIndex(int tabIndex);
        void MoveTop(int delta);
        bool BoundsIntersectWith(Rectangle bounds);
        void VisitControl(Action<System.Windows.Forms.Control> visitor);
    }
    /// <summary>
    /// Creates a binding to the specified <see cref="Control"/>. 
    /// </summary>
    /// <remarks>
    /// When ever the specified <see cref="Control"/>'s <see cref="Firefly.Box.UI.Advanced.ControlBase.Visible"/> property changes, the bound control <see cref="ControlBase.Visible"/> changes as well.
    /// If the specified <see cref="Control"/> is a <see cref="ListControlBase"/> The bound control will only be visible if the <see cref="Context"/> matches the control's SelectedIndex property
    /// </remarks>
    [TypeConverter(typeof(ControlBinding.myTypeConverter))]
    public class ControlBinding
    {
        ControlBase _control;
        int _context;
        public ControlBinding(ControlBase control)
            : this(control, -1)
        {
        }

        public ControlBinding(ControlBase control, int context)
        {
            _control = control;
            _context = context;
        }

        /// <summary>
        /// The control this <This/> references
        /// </summary>
        public ControlBase Control
        {
            get { return _control; }
            set { _control = value; }
        }
        /// <summary>
        /// The context in the <see cref="Control"/> that this <This/> referenced to. When set to -1, The binding is to the <see cref="Control"/>'s Visible property. otherwise the binding is to the SelectedIndex property
        /// </summary>
        public int Context
        {
            get { return _context; }
            set { _context = value; }
        }
        public override bool Equals(object obj)
        {
            ControlBinding o = obj as ControlBinding;
            if (o != null)
                return _control == o._control && _context == o._context;
            return false;
        }
        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        internal static readonly ControlBinding Default = new ControlBinding(null, -1);
        class myTypeConverter : OurTypeConverter<ControlBinding>
        {
            protected override System.ComponentModel.Design.Serialization.InstanceDescriptor CreateInstanceDescriptor(ControlBinding item)
            {
                if (item._context == -1)
                    return new System.ComponentModel.Design.Serialization.InstanceDescriptor(
                        typeof (ControlBinding).GetConstructors()[0], new object[] {item._control});
                else return 
                    new System.ComponentModel.Design.Serialization.InstanceDescriptor(
                        typeof(ControlBinding).GetConstructors()[1], new object[] { item._control, item._context });
            }

            protected override string GetDescription(ControlBinding item)
            {
                if (item._control != null)
                    return TypeDescriptor.GetComponentName(item._control) + " (" + 
                           (item._context==-1?"visibility":"index "+item._context.ToString())
                           + ")";
                return "";
            }
            protected override string[] GetSortedPropertiesNames()
            {
                return new string[] { "Control", "Context" };
            }
            public override object CreateInstance(ITypeDescriptorContext context, System.Collections.IDictionary propertyValues)
            {
                return new ControlBinding((ControlBase)propertyValues["Control"], (int)propertyValues["Context"]);
            }
        }

        internal void Detach(AttachedControl controlBase)
        {
            if (_control != null)
                _control.GetAttachableControl().Detach(controlBase);
        }

        internal void Attach(AttachedControl controlBase)
        {
            if (_control != null)
                _control.GetAttachableControl().Attach(controlBase, _context);
        }

        internal Color GetBackColor()
        {
            return _control == null ? Color.Empty : _control._GetBackColor();
        }

        internal void ApplySpecialAnchor(SpecialAnchorManager specialAnchorManager, Rectangle boundControlBounds, Action doDefault)
        {
            if (_control != null)
                _control.GetAttachableControl().ApplySpecialAnchorOnAttached(specialAnchorManager, boundControlBounds, doDefault);
            else
                doDefault();
        }

        internal bool SendBoundControlsToFrontOfZOrder()
        {
            return _control != null && _control.GetAttachableControl().SendBoundControlsToFrontOfZOrder();
        }

        internal ControlBase GetPseudoContainer()
        {
            return _control == null ? null : (_control.GetAttachableControl().IsPseudoContainer() ? _control : _control._GetPseudoContainer());
        }
    }
}