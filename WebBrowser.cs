using Firefly.Box.UI.Advanced;
using System;
using System.ComponentModel;
using System.Drawing;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    [ToolboxItem(true)]
    [ToolboxBitmap(typeof(System.Windows.Forms.WebBrowser))]
    public class WebBrowser : InputControlBase
    {
        WFWebBrowser _browser;
        public WebBrowser()
        {
            _browser = new WFWebBrowser();
            AddInnerControl(_browser);
            Controls.Add(_browser);
            _dataMonitor = new DataRecomputeMonitor<Text>(text => Firefly.Box.Context.Current.InvokeUICommand(() => _browser.Navigate(text)), "");
        }
        class WFWebBrowser : System.Windows.Forms.WebBrowser
        {

        }

        DataRecomputeMonitor<Text> _dataMonitor;
        TextControlData _data = new TextControlData(() => "");
        public TextControlData Data
        {
            get { return _data; }
            set
            {
                _data = value;
                SetData(_data);
                _dataMonitor.SetValue(_data, () => _data.GetCurrentValue());
            }
        }

        internal override void _BindProperties(PropertyBinder binder)
        {
            binder.BindProperties(_dataMonitor);
            base._BindProperties(binder);
        }

        internal override void RefreshData()
        {
            _dataMonitor.ForceRecalculationAndUpdate();
        }

        internal override void RepositionChildControls()
        {
            _browser.Bounds = ClientRectangle;
        }

        public string DocumentText
        {
            get
            {
                return _browser.DocumentText;
            }
            set
            {
                _browser.DocumentText = value;
            }
        }
    }
}