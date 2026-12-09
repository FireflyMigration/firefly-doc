using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing.Design;
using Firefly.Box.Advanced;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;

namespace Firefly.Box.Printing
{
    /// <summary>
    /// Used as a container for several <see cref="ReportSection"/>
    /// </summary>
    /// <remarks>
    /// <this/> is used mainly to visualize several sections of a report, within the Visual Studio's Forms designer.
    /// </remarks>
    [System.ComponentModel.ToolboxItem(false), System.ComponentModel.DesignTimeVisible(false)]
#if NET6_0_OR_GREATER
    [Designer(nameof(ReportLayout.ReportFormDesigner), typeof(IRootDesigner))]
    [System.ComponentModel.Design.Serialization.DesignerSerializer(
        nameof(WizardOfOz.Witch.UI.Designer.FormSerializer),
        typeof(System.ComponentModel.Design.Serialization.TypeCodeDomSerializer))]
#else
    [Designer(typeof(ReportLayout.ReportFormDesigner), typeof(IRootDesigner))]
    [System.ComponentModel.Design.Serialization.DesignerSerializer(
        typeof(WizardOfOz.Witch.UI.Designer.FormSerializer),
        typeof(System.ComponentModel.Design.Serialization.TypeCodeDomSerializer))]
#endif
    [TypeDescriptionProvider(typeof(ValueInheritanceTypeDescriptionProvider))]
    public class ReportLayout : System.Windows.Forms.UserControl, WizardOfOz.Witch.UI.Designer.FormForDesignerSerialization
    {


        public ReportLayout()
        {
            ExtraHeightAtBottom = 10;
        }
        [System.ComponentModel.Browsable(false)]
        public new System.Windows.Forms.Padding Padding
        {
            get
            {
                return base.Padding;
            }
        }
        protected override void OnLayout(System.Windows.Forms.LayoutEventArgs e)
        {
            RecalcSize();
            base.OnLayout(e);
        }

        internal protected virtual bool IsControlTypeSupported(Type controlType)
        {
            return IsPrintingControl(controlType);
        }

        internal static bool IsPrintingControl(Type controlType)
        {
            return Array.Exists(new[] {typeof (Shape),  typeof(Grid), typeof(TextBox), typeof(RichTextBox),
                typeof(PictureBox), typeof(Label), typeof(GroupBox), typeof(Line), typeof(GridColumn)}, type => type.IsAssignableFrom(controlType));
        }

        internal ReportSection _lastAddedControl = null;

        [ToolboxItemFilter("", ToolboxItemFilterType.Custom)]
        public class ReportFormDesigner : Firefly.Box.UI.Designer.DocumentDesigner<ReportLayout>, IRootDesigner, IToolboxUser
        {
            public override void BuildDesigner(Firefly.Box.UI.Designer.IDesignerBuilder builder)
            {
                builder.AddAction("AddSection",
                    delegate ()
                    {
                        this.CreateTool(new System.Drawing.Design.ToolboxItem(Instance.SectionType));
                    });
            }
            protected override void PostFilterProperties(IDictionary properties)
            {
                Instance.PostFilterProperties(properties);
                base.PostFilterProperties(properties);

            }
            protected override void PostFilterEvents(IDictionary events)
            {
                Instance.PostFilterEvents(events);
                base.PostFilterProperties(events);
            }
            public void AddSectionAfter(ReportSection section)
            {
                this.CreateTool(new System.Drawing.Design.ToolboxItem(Instance.SectionType));
                if (Instance._lastAddedControl != null)
                    Instance.Controls.SetChildIndex(Instance._lastAddedControl,
                                                    Instance.Controls.GetChildIndex(section) - 1);
            }

            public bool IsToolSupported(ToolboxItem tool)
            {
                var typeResolutionService = (System.ComponentModel.Design.ITypeResolutionService)GetService(
                    typeof(System.ComponentModel.Design.ITypeResolutionService));
                if (typeResolutionService == null)
                    return false;
                if (tool == null)
                    return false;
                var x = typeResolutionService.GetType(tool.TypeName);
                if (x == null)
                    return false;
                return Instance.IsControlTypeSupported(x);
            }

            bool IToolboxUser.GetToolSupported(ToolboxItem tool)
            {
                return IsToolSupported(tool);
            }

            void IToolboxUser.ToolPicked(ToolboxItem tool)
            {
                if (!IsToolSupported(tool))
                    throw new NotSupportedException();
            }
        }
        protected virtual void PostFilterEvents(IDictionary events)
        {

        }

        protected virtual void PostFilterProperties(IDictionary properties)
        {

        }

        protected override void OnControlAdded(System.Windows.Forms.ControlEventArgs e)
        {
            RecalcSize();
            e.Control.SizeChanged += new EventHandler(Control_SizeChanged);
            _lastAddedControl = e.Control as ReportSection;
        }

        void Control_SizeChanged(object sender, EventArgs e)
        {
            RecalcSize();

        }

        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        [System.ComponentModel.Browsable(true)]
        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new System.Drawing.Size Size { get { return base.Size; } set { base.Size = value; } }

        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public virtual new int Width
        {
            get { return base.Width; }
            set
            {

                base.Width = value;

            }
        }


        protected override void OnControlRemoved(System.Windows.Forms.ControlEventArgs e)
        {
            RecalcSize();
            e.Control.SizeChanged -= new EventHandler(Control_SizeChanged);
        }
        bool _suspendSizeNotification = false;
        void RecalcSize()
        {
            if (_suspendSizeNotification) return;

            int lastOne = 0;
            int maxWidth = 0;
            foreach (System.Windows.Forms.Control control in Controls)
            {
                control.Top = lastOne;
                lastOne = control.Bottom;
                control.Width = Width;
                control.Left = 0;
                maxWidth = Math.Max(control.Width, maxWidth);
            }

            int height = 0;
            foreach (System.Windows.Forms.Control control in Controls)
            {
                height += control.Height;
            }
            _suspendSizeNotification = true;
            //System.Diagnostics.Debug.WriteLine(string.Format("{0}, {1}",height,ExtraHeightAtBottom));
            this.ClientSize = new System.Drawing.Size(Width, height + ExtraHeightAtBottom);
            _suspendSizeNotification = false;


        }
        internal protected int ExtraHeightAtBottom { get; set; }

        protected override void OnSizeChanged(EventArgs e)
        {
            //System.Diagnostics.Debug.WriteLine(Size.Height);
            if (_suspendSizeNotification) return;
            System.Windows.Forms.Control lastControl = null;
            int heightSoFar = 0;
            foreach (System.Windows.Forms.Control control in Controls)
            {

                lastControl = control;
                heightSoFar += control.Height;
            }
            if (lastControl != null)
            {
                _suspendSizeNotification = true;
                lastControl.Height += this.ClientSize.Height - heightSoFar - ExtraHeightAtBottom;
                ;
                _suspendSizeNotification = false;
            }
            RecalcSize();
            base.OnSizeChanged(e);
        }

        bool WizardOfOz.Witch.UI.Designer.FormForDesignerSerialization._FilterTypesForChangeControlTypes(Type controlType)
        {
            return FilterTypesForChangeControlTypes(controlType);
        }
        protected virtual bool FilterTypesForChangeControlTypes(Type controlType)
        {
            return true;
        }

        Type _sectionType;
        protected Type SectionType { get { return _sectionType; } set { _sectionType = value; } }
        internal Type _SectionType { get { return SectionType; } }


        WizardOfOz.Witch.UI.Designer.ContainerSerializationHelper _helper;
        WizardOfOz.Witch.UI.Designer.ContainerSerializationHelper WizardOfOz.Witch.UI.Designer.FormForDesignerSerialization.Helper
        {
            get { return _helper; }
            set { _helper = value; }
        }




    }

}
