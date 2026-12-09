
using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.Interop.UI;
using Firefly.Box.Printing;
using Firefly.Box.Printing.Advanced;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.Interop.UI
{
    [Doc.DontKnowHowToDocument]
#if NET6_0_OR_GREATER
    [System.ComponentModel.Design.Serialization.DesignerSerializer(
        nameof(ControlWithDataSerializer),
        typeof(System.ComponentModel.Design.Serialization.CodeDomSerializer))]
    [System.ComponentModel.Designer(nameof(InputControlDataDesigner))]
#else
    [System.ComponentModel.Design.Serialization.DesignerSerializer(typeof(ControlWithDataSerializer),
            typeof(System.ComponentModel.Design.Serialization.CodeDomSerializer))]
    [System.ComponentModel.Designer(typeof(InputControlDataDesigner))]
#endif
    [System.ComponentModel.ToolboxItem(true)]
    public class ActiveX : InputControlBase
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ActiveXData Data
        {
            get { return _data; }
            set { _data = value; SetData(value); }
        }

        ActiveXData _data = ActiveXData.Null;
        System.Windows.Forms.Control _control;

        internal override void _Focus()
        {
            if (_control != null)
            {
                _control.Focus();
                var axHost = _control as AxHost;
                if (axHost != null)
                    axHost.DoVerb(-4);
            }
            else
                base._Focus();
        }

        internal override bool _ConsumeKey(Keys keys)
        {
            return true;
        }

        Message _lastProcessCmdKeyMsg;

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            var kk = new WizardOfOz.Witch.Engine.KeyCombination(keyData);
            if (_lastProcessCmdKeyMsg != msg && KeyMap.InternallyHandledKey(kk))
            {
                _lastProcessCmdKeyMsg = msg;
                _Raise(kk);
            }
            return false;
        }

        protected override void WndProc(ref Message m)
        {
            _lastProcessCmdKeyMsg = default(Message);
            base.WndProc(ref m);
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            return false;
        }

        internal override void InternalPaint(IPrinterWriter printerWriter, AdvancedPrinter advancedPrinter, Rectangle area, StringMeasurer measurer)
        {
            printerWriter.FillRectangle(BackColor, ClientRectangle);
            printerWriter.DrawRectangle(DefaultForeColor, 1, new Rectangle(0, 0, Width - 1, Height - 1));
            printerWriter.DrawString("ActiveX", DefaultFont, DefaultForeColor, ClientRectangle,
                                     new StringDrawingProperties(ContentAlignment.MiddleCenter, false, false, false, 0, false, false, false, false));
        }

        internal override void _BindProperties(PropertyBinder binder)
        {
            base._BindProperties(binder);

            if (_data != null)
                _data.AddActiveXControl(
                    delegate(Control obj)
                    {
                        _control = obj;
                        _control.Dock = System.Windows.Forms.DockStyle.Fill;

                        var axHost = _control as AxHost;
                        if (axHost != null && _ocxState != null)
                            axHost.OcxState = _ocxState;
                        try
                        {
                            this.Controls.Add(_control);
                        }
                        catch
                        {
                            Controls.Remove(_control);
                            _control = null;
                        }
                    });
        }

        internal override void RefreshData()
        {
        }

        internal override bool _IsSelectable()
        {
            return true;
        }

        AxHost.State _ocxState;
        [Browsable(false)]
        public AxHost.State OcxState
        {
            get { return _ocxState; }
            set { _ocxState = value; }
        }

        internal override ControlLayer _GetLayer()
        {
            return NormalControlLayer.Instance;
        }
    }
}