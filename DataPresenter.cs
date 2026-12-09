using System;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Testing;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.Advanced
{
    class InvalidInputException : Exception
    {
        public InvalidInputException()
        {
        }
        public InvalidInputException(string message)
            : base(message)
        {
        }
    }
}
namespace WizardOfOz.Witch.Types
{
    interface DataPresenterData
    {
        void SetYourValue(string value, string format, bool isUserInput);
        void BrowseAcordingTo(string value, string format, Browse locate);
        void NotifyChangeEvent();
        void DisplayFormattedDataOn(DataType dt, DataDisplayer displayer, string format);
    }
    class DataPresenter
    {
        Func<string> _formatProvider = delegate { return null; };
        class NullDataDisplayer : DataDisplayer
        {
            public void SetRight2Left(bool value) { }
            public void SetDataText(string data, bool autoSkip) { }

            public void SetNumberText(string data, bool autoSkip, bool emptyValue)
            {

            }

            public void SetMaskProvider(MaskProvider provider) { }
            public void SetImeMode(ImeMode imeMode)
            {
                
            }
        }

        public DataPresenter(Func<string> formatProvider)
            : this(formatProvider, new NullDataDisplayer())
        {
        }

        Action<DisplayTo> _whatToDo;
        public DataPresenter(Func<string> formatProvider, DataDisplayer displayer)
        {
            _formatProvider = formatProvider;
            _dataDisplayer = displayer;
            _whatToDo = delegate(DisplayTo obj)
                            {
                                if (obj == null)
                                    throw new ArgumentNullException();
                                _displayData = obj;
                                if (_displayOn)
                                    DisplayOn(_dataDisplayer);
                            };
            _dataMonitor = new DataRecomputeMonitor<DisplayTo>(
                _whatToDo, DummyDisplayTo.Instance);

        }
        

        ControlData _theData = ControlData.Null;
        Action _onDataChange = delegate { };
        public ControlData Data
        {
            get { return _theData; }
            set
            {

                _onDataChange();
                _theData = value;
                _dataMonitor.SetValue(_theData,
                                      delegate { return _theData.GetDisplayDataDelegate(); });


            }
        }

        DataRecomputeMonitor<DisplayTo> _dataMonitor;
        DisplayTo _displayData = DummyDisplayTo.Instance;

        internal void Bind(PropertyBinder binder)
        {
            binder.BindProperties(_dataMonitor);


        }

        DataDisplayer _dataDisplayer;

        public void SetYourValue(string value, bool ignoreFormat, bool suppressValueChanged)
        {
            _theData.DoOnColumn(
                delegate(ColumnBase obj)
                {
                    obj.ProcessUserInput(value,ignoreFormat?" ": _formatProvider(), suppressValueChanged);
                }, delegate
                           {
                           });
        }

        public void SetYourValue(string value, bool ignoreFormat)
        {
            SetYourValue(value, ignoreFormat, false);
        }

        internal void BrowseAcordingTo(string browseText, string format, Browse1 locate, Action success)
        {
            _theData.DoOnColumn(
                delegate(ColumnBase obj)
                {
                    obj.BrowseAcordingTo(browseText, format, locate, success);
                }, delegate
                {
                });


        }

        public void DisplayOn(DataDisplayer display)
        {
            _displayData.DisplayOn(display, _formatProvider());
        }
        public void AssertValue(string s)
        {
            _dataMonitor.ForceRecalculationAndUpdate();
            MockDataDisplayer mock = new MockDataDisplayer();
            DisplayOn(mock);
            Should.Equal(s.TrimEnd(' '), mock.result);
        }
        class MockDataDisplayer : DataDisplayer
        {
            public string result = string.Empty;
            public void SetRight2Left(bool value)
            {
            }

            public void SetDataText(string data, bool autoSkip)
            {
                result = data.ToString();
            }

            public void SetNumberText(string data, bool autoSkip, bool emptyValue)
            {
                SetDataText(data.Trim(), autoSkip);
            }

            public void SetMaskProvider(MaskProvider provider)
            {
            }

            public void SetImeMode(ImeMode imeMode)
            {
                
            }
        }

        public void ForceRecalculationAndUpdate()
        {
            _dataMonitor.ForceRecalculationAndUpdate();

        }

        public void Reset()
        {
            _displayData = DummyDisplayTo.Instance;
            _dataMonitor.Reset();
        }

        bool _displayOn = true;
        internal void DisableAutoDisplayOn()
        {
            _displayOn = false;
        }
    }
}
