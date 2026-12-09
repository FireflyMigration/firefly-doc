using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    namespace Advanced
    {
        /// <summary>
        /// Represents the base class of all multiple choice controls
        /// </summary>
        [System.ComponentModel.ToolboxItem(false)]
        public abstract class ListControlBase : InputControlBase
        {
            internal static void BuildDesigner(IDesignerBuilder builder, Func<ListControlBase> instance)
            {
                builder.AddDataProperty();
                builder.AddProperty("Values", "Values");
                builder.AddProperty("DisplayValues", "DisplayValues");
                builder.AddAction("Next Value", delegate { instance().NextTab(); });
                builder.AddAction("Previous  Value", delegate { instance().PreviousTab(); });
            }

            internal abstract void NextTab();
            internal abstract void PreviousTab();

            internal ListControlSourceClass _source;
            internal abstract ListControlInterface _control { get; }

            internal override void _BindProperties(PropertyBinder binder)
            {
                _source.BindProperties(binder);
                base._BindProperties(binder);
            }

            internal override bool _ConsumeKey(Keys keys)
            {

                if (_ConsumeListKeys())
                    return _control.IsInputKey(keys);
                else
                    return base._ConsumeKey(keys);
            }

            internal virtual bool _ConsumeListKeys()
            {
                return false;
            }

            string[] _items;
            public string[] Items { get { return _items; } }

            internal override void YouHaveDataAndRemoveDisplayedDataFromYourControl()
            {
                _suspentSelectionChange = true;
                try
                {
                    _source.RemoveDisplayedDataFromYourControl();
                }
                finally
                {
                    _suspentSelectionChange = false;
                }
            }

            internal override string GetCurrentText()
            {
                return _source.GetTextToDisplay();
            }

            internal virtual bool _suspendSelectedAndItemsSetting
            {
                get { return true; }
            }

            class myListClient : ListControlSourceClient
            {
                ListControlBase _parent;
                ListControlInterface _control;
                Func<Action> _suspendSelectionChange;


                public myListClient(ListControlBase parent, ListControlInterface getControl, Func<Action> suspendSelectionChange)
                {
                    _parent = parent;
                    _suspendSelectionChange = suspendSelectionChange;
                    _control = getControl;
                    _lastSelectedIndices = _control.GetSelectedInices();

                    _setItemsAndSelection = new SuspendedCommandClass(() => _parent._suspendManager,
                        () =>
                        {
                            UpdateItemsAndSelected();
                        });
                }

                void UpdateItemsAndSelected()
                {
                    var resumeSelectionChange = _suspendSelectionChange();
                    try
                    {
                        _populateItems();
                        _setSelectedIndices();
                    }
                    finally
                    {
                        resumeSelectionChange();
                    }
                }

                SuspendedCommandClass _setItemsAndSelection;
                Action _setSelectedIndices = () => { };
                Action _populateItems = () => { };

                int[] _lastSelectedIndices;
                public void SetSelectedIndices(int[] value)
                {
                    var x = value;
                    CheckSelectedIndices(x, ints => x = ints, () => new[] { 0 });
                    if (Enumerable.SequenceEqual(_lastSelectedIndices, x)) return;

                    _setSelectedIndices =
                        () =>
                        {
                            _setSelectedIndices = () => { };
                            if (x[0] < _control.GetItemsCount())
                            {
                                _control.SetSelectedIndices(x);
                                _lastSelectedIndices = x;
                                _parent._attachableControl.VisibleLayerChanged(x[0]);
                                _parent.DoInvalidate();
                            }
                        };
                    _lastSelectedIndices = x;
                    _setItemsAndSelection.SetToRunOnResume();
                    if (!_parent._suspendSelectedAndItemsSetting)
                        UpdateItemsAndSelected();
                    _parent._attachableControl.VisibleLayerChanged(x[0]);
                }

                public void NotifyUserChangedData()
                {
                    _parent._ValueChangedAndCommitted();
                }

                public void PopulateItems(PopulateItems usingMe)
                {
                    _populateItems =
                        () =>
                        {
                            _populateItems = () => { };


                            var selectedInices = new List<int>(_control.GetSelectedInices());
                            var collector = new ItemPopulatorClass();
                            usingMe(collector);
                            _parent._items = collector._list.ToArray();
                            _control.ResetOptions(_parent._items);
                            selectedInices.RemoveAll(i => i >= collector._list.Count);
                            var x = selectedInices.Count > 0 ? selectedInices.ToArray() : new int[] { -1 };
                            CheckSelectedIndices(x, ints => x = ints,
                                () => _lastSelectedIndices.Length > 0 && _lastSelectedIndices[0] != -1 ? _lastSelectedIndices : new[] { 0 });
                            _control.SetSelectedIndices(x);
                            _lastSelectedIndices = x;
                            _parent._attachableControl.VisibleLayerChanged(x[0]);
                            _parent.DoInvalidate();
                        };
                    _setItemsAndSelection.SetToRunOnResume();

                }

                void CheckSelectedIndices(int[] value, Action<int[]> modifyValue, Func<int[]> useThisIfIllegalValue)
                {
                    if (_parent._visibleIndicesList != null)
                    {
                        var v = new List<int>(value);
                        v.RemoveAll(i => !_parent._visibleIndicesList.Contains(i));
                        if (v.Count < value.Length)
                        {
                            value = v.Count == 0 ? new int[] { -1 } : v.ToArray();
                            modifyValue(value);
                        }
                    }
                    if (value[0] != -1 || !_parent._checkForForceSelectedItem || !_parent._ForceSelectedItem()) return;
                    var c = useThisIfIllegalValue();
                    if (_parent._visibleIndicesList != null)
                    {
                        var v = new List<int>(c);
                        v.RemoveAll(i => !_parent._visibleIndicesList.Contains(i));
                        if (v.Count < c.Length)
                            c = v.Count == 0 ? (_parent._visibleIndicesList.Count > 0 ? new int[] { _parent._visibleIndicesList[0] } : c = new int[] { -1 }) : v.ToArray();
                    }
                    _lastSelectedIndices = new[] { -1 };
                    modifyValue(c);
                    _parent.SelectInitialIndices(c);
                }

                public string Translate(string term)
                {
                    return _parent.DoTranslate(term);
                }

                public object GetSender()
                {
                    return _parent;
                }


                public int[] GetSelectedIndices()
                {
                    return _lastSelectedIndices;
                }

                public bool AllowApplyingBoundItemsOnActivation()
                {
                    return _parent._AllowApplyingBoundItemsOnActivation();
                }

                class ItemPopulatorClass : ItemPopulator
                {
                    public System.Collections.Generic.List<string> _list = new List<string>();

                    public void AddToOptionList(string value)
                    {
                        _list.Add(value);
                    }
                }
            }

            internal virtual bool _AllowApplyingBoundItemsOnActivation()
            {
                return false;
            }

            internal virtual bool _ForceSelectedItem()
            {
                return false;
            }

            void SelectInitialIndices(int[] value)
            {
                _checkForForceSelectedItem = false;
                try
                {
                    _actionsForControls.RunInFlowContext(() => _source.SelectValue(value, DesignMode, false),
                        new Box.Advanced.FlowSectionBrideToAction(f => f.SkipBackward()));
                }
                catch (Box.Advanced.FlowAbortException e)
                {
                    e.DoYourStuff();
                }
                finally
                {
                    _checkForForceSelectedItem = true;
                }
            }

            bool _checkForForceSelectedItem;

            bool _suspentSelectionChange = false;
            internal ListControlBase()
            {

                _source = new ListControlSourceClass(new myListClient(this, _control, () =>
                                                                                          {
                                                                                              _suspentSelectionChange = true;
                                                                                              return () => _suspentSelectionChange = false;
                                                                                          }));
                _control.RegisterSelectedIndexObserver(() =>
                                                       {
                                                           if (!_suspentSelectionChange)
                                                               _actionsForControls.BeginInvoke(
                                                                    () => SelectValue(_control.GetSelectedInices()));
                                                       });
                _attachableControl.VisibleLayerChanged(_control.GetSelectedInices()[0]);
            }

            void SelectValue(int[] value)
            {
                _WrapValueChange(() => _source.SelectValue(value, DesignMode, true));
                DoInvalidate();
            }

            bool _inputLanguageByContent;
            [Doc.PropertyDocumentation("if when set to true, the input language will automatically be set to Hebrew if the values contain hebrew chars")]
            public bool InputLanguageByContent
            {
                get { return _inputLanguageByContent; }
                set { _inputLanguageByContent = value; }
            }
            internal override void _Focus()
            {
                if (_inputLanguageByContent)
                    Application.CurrentInputLanguage = InputLanguage.FromCulture(_source.GetListCulture());
                _control.Focus();
            }

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public ControlData Data
            {
                get
                {
                    return _source.Data;
                }
                set
                {
                    _source.Data = value;
                    base.SetData(value);

                }
            }





            internal override void _ReadOnlyChanged()
            {
                SetControlReadonly();
            }

            void SetControlReadonly()
            {
                bool readOnly = _IgnoreUserInput();
                _source.SetReadOnly(readOnly);
                _control.SetReadOnly(readOnly);
            }

            internal override void RefreshData()
            {
                _source.RefreshData();
            }

            internal override bool _IgnoreUserInput()
            {
                return CheckIgnoreUserInput();
            }
            public void ProvideListValues(Action<object, string> listValuesCollector)
            {
                _source.ProvideListValues(listValuesCollector);
            }

            class ValuesDoc : Doc.PropertyDocumentationAttribute
            {
                protected override void SendPropertyDescriptionTo(Firefly.Box.Doc.DocumentItem item, System.Reflection.PropertyInfo p, Firefly.Box.Doc.PropertyDocumentationAttribute.WriteSummaryForProperty to)
                {
                    to("the values that will be used to communicate with the <m_Data/> property.");
                    item.AddRemark(
                        "If no value is set to the <m_DisplayValues/> these values will also appear in the list." +
                        "\nIf no values are set to this property, the {0} is used as a default." +
                        "\nThis value is disregarded when the <m_ListSource/> property is used",
                        item.CreateSee(typeof(TypedColumnBase<>), "InputRange"));
                }
            }
            [DefaultValue(false)]
            [WizardOfOz.Witch.UI.Designer.DataCategory]
            public bool DisableValuesValidation { get { return _source.DisableValuesValidation; } set { _source.DisableValuesValidation = value; } }
            [DefaultValue(false)]
            [WizardOfOz.Witch.UI.Designer.DataCategory]
            public bool ClearListIfListSourceHasNoRowsAndDisplayValueWasSet { get { return _source.ClearListIfListSourceHasNoRowsAndDisplayValueWasSet; } set { _source.ClearListIfListSourceHasNoRowsAndDisplayValueWasSet = value; } }


            //[ValuesDoc]
            [DefaultValue(null)]
            [WizardOfOz.Witch.UI.Designer.DataCategory]
            public string Values
            {
                set
                {
                    _source.Values = value;
                }
                get { return _source.Values; }
            }



            class DisplayValuesDoc : Doc.PropertyDocumentationAttribute
            {
                protected override void SendPropertyDescriptionTo(Firefly.Box.Doc.DocumentItem item, System.Reflection.PropertyInfo p, WriteSummaryForProperty to)
                {
                    to("the values that will be displayed in the list.");
                    item.AddRemark("Should have the same number of values as <m_Values/>");
                    item.AddRemark(
                        "If no values are set to this property, the <m_Values/> property is used as a default.");
                    item.AddRemark("This value is disregarded when the <m_ListSource/> property is used");
                    base.SendPropertyDescriptionTo(item, p, to);
                }

            }
            //[DisplayValuesDoc]
            public string DisplayValues
            {
                get { return _source.DisplayValues; }
                set
                {
                    _source.DisplayValues = value;
                }
            }
            [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public Entity ListSource
            {
                get { return _source.ListSource; }
                set { _source.ListSource = value; }
            }
            [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public ColumnBase ValueColumn
            {
                get { return _source.ValueColumn; }
                set { _source.ValueColumn = value; }
            }
            [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public ColumnBase DisplayColumn
            {
                get { return _source.DisplayColumn; }
                set { _source.DisplayColumn = value; }
            }
            [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public FilterCollection ListWhere
            {
                get { return _source.ListWhere; }

            }

            [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public Sort ListOrderBy
            {
                get { return _source.ListOrderBy; }
                set { _source.ListOrderBy = value; }
            }


            public event BindingEventHandler<EventArgs> BindListSource
            {
                add { _source.BindListSource += value; }
                remove { _source.BindListSource -= value; }
            }

            internal override void _EndEditing(bool delayValueChange)
            {
                _source.CommitData();
            }

            public event BindingEventHandler<BooleanBindingEventArgs> BindAllowChangeInBrowse
            {
                add { _binding.Add("AllowChangeInBrowse", () => AllowChangeInBrowse, x => AllowChangeInBrowse = x, value); }
                remove { _binding.Remove("AllowChangeInBrowse", value); }
            }

            public bool IgnoreEmptyBoundValues
            {
                get { return _source.IgnoreEmptyBoundValues; }
                set { _source.IgnoreEmptyBoundValues = value; }
            }

            public event BindingEventHandler<StringBindingEventArgs> BindValues
            {
                add
                {
                    _source.BindValues += value;
                }
                remove
                {
                    _source.BindValues -= value;
                }
            }

            public event BindingEventHandler<StringBindingEventArgs> BindDisplayValues
            {
                add
                {
                    _source.BindDisplayValues += value;
                }
                remove { _source.BindDisplayValues -= value; }
            }

            internal class ListControlSunkenStyle : StyleDelegator
            {
                public ListControlSunkenStyle(ControlStyleInterface style)
                    : base(style)
                {
                }
                public override Color GetBackground(Color color, bool enabled, bool allowFixedColorForDisabled)
                {
                    return SystemColors.Window;
                }
                public override Color GetForeground(Color color)
                {
                    return SystemColors.WindowText;
                }
            }
            internal class ListControlStandartStyle : StyleDelegator
            {
                public ListControlStandartStyle(ControlStyleInterface style)
                    : base(style)
                {
                }
                public override Color GetBackground(Color color, bool enabled, bool allowFixedColorForDisabled)
                {
                    return color;
                }
                public override Color GetForeground(Color color)
                {
                    return color;
                }
                public override void DrawBorder(BorderDrawer drawer, Color backgroundColor)
                {

                }
                public override void HowToFitARectangle(OptionsForFittingARectangle options)
                {

                }
            }


            internal void RefreshListSources()
            {
                _source.RefreshListSources();
                if (_ForceSelectedItem())
                {
                    _source.Reset();
                    _checkForForceSelectedItem = true;
                }
            }
            public void ReloadListSource()
            {
                _source.RefreshListSources();
                _source.Reset();
                _checkForForceSelectedItem = true;
            }

            internal override bool _IsResponsibleForTabIndexOfAttachedControls()
            {
                return true;
            }

            internal List<int> _visibleIndicesList;
        }
    }

    interface ListControlInterface
    {
        int[] GetSelectedInices();
        void SetSelectedIndices(int[] values);
        void RegisterSelectedIndexObserver(Action observer);
        void Focus();
        void SetReadOnly(bool value);
        void ResetOptions(string[] options);
        bool IsInputKey(Keys keys);
        int GetItemsCount();
    }
}