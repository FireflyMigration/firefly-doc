using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Engine;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;
using Button = Firefly.Box.UI.Button;
using ColumnBase = Firefly.Box.Data.Advanced.ColumnBase;
using ControlBase = Firefly.Box.UI.Advanced.ControlBase;
using ControlForFlow = WizardOfOz.Witch.Engine.ControlForFlow;
using RichTextBox = Firefly.Box.UI.RichTextBox;
using TreeView = Firefly.Box.UI.TreeView;

namespace WizardOfOz.Witch.UI
{
    interface PropertyBinder
    {
        void BindProperties(params Engine.LateBoundRecomputeItem[] properties);
    }

    interface GridClient
    {
        void Move(int targetRowIndex, Action doAfterLeavingRow, Action<GoToControl> provideGotoControl, bool multiSelectAsYouGo);
        void IHave(int thisNumberOfRows, bool lastRowIsPartial);
        void ChangeSortTo(Sort orderByCommand, Action onSuccess,bool gotoFirstRowOnSort);
        void SelectRow(int rowIndex, bool clearPreviousSelection, bool selectRange);
        bool IsRowSelected(int rowIndex);
    }

    interface IControl
    {
        void ActivateUI();
        void DoOnColumnControl(Action<ColumnControl> what);
        bool AreYou(System.Windows.Forms.Control control);
        void ResetDeferredBounds();
        void AddDataViewElements(DataViewElementsCollector toMe);
        void BindProperties(PropertyBinder binder);
        void Init(ActionsForControls actionsForControls, Suspended suspendManager);

        void BlockUIChanges();
        void UnblockUIChanges();
        bool SuppressFocusedControlValidationInNavigation { get; }
        void ApplyLoadingTimeOnlyBindings();
        void VisitSubForm(Action<ISubForm> visit);
        void ProvideMaxToleratedFormWidthReduction(Action<int> provide);
        void ReevaluateTabIndex();
        bool AllowedToCauseExpandOfOtherControls();
        bool AreYouThis(IControl checkMe);
        bool Matches(Predicate<ControlBase> ifControlMatches);
        bool TagEquals(string controlTag);
    }

    interface ISubForm
    {
        string Tag { get; }
        void RefreshSubForm();
        void DisplaySubForm(RecomputeManager recomputeManager, bool refresh);
        void BeforeBindingFormToTask();
        void ParentTaskActivityChanged();
        void ForceRefreshOnDoCompute();
        void ParentTaskRowEntered();
    }

    interface ControlBeingActivated
    {
        void DoOnColumnControl(Action<ColumnControl> what);
        Control GetWinformsControlToSetAsActiveControl();
    }

    interface DataViewElementsCollector
    {
        void AddColumnControl(ColumnBase column, ColumnControl control);
        void AddMultipleRowsControl(GridForTask control);
    }

    class WinformsControlAdapter : WinformsControl
    {
        System.Windows.Forms.Control _control;

        public WinformsControlAdapter(System.Windows.Forms.Control control)
        {
            _control = control;
        }

        public void Apply(WinformsControlAction action)
        {
            action(_control);
        }

        public void SetMultiline(bool value)
        {
            System.Windows.Forms.TextBoxBase textBox = _control as System.Windows.Forms.TextBoxBase;
            if (textBox != null)
            {
                textBox.Multiline = value;
            }
        }

        public bool ColorsAsOuterControl
        {
            get { return true; }
        }
    }

    interface WinformsControl
    {
        void Apply(WinformsControlAction action);
        void SetMultiline(bool value);
        bool ColorsAsOuterControl { get; }
    }
    
    delegate void WinformsControlAction(System.Windows.Forms.Control control);

    delegate void DoAfterEditingEnded(Action restartEditing, Action stayFocused);

    interface ColumnControl
    {
        void EndEditing(DoAfterEditingEnded andDo, bool beforeExpand, bool beforeUndo);
        void Notify(Browse browse, Action UserStartedEditing);
        void SetBrowseState(bool on);
        void VisitTextBox(Firefly.Box.UI.Advanced.DoOnTextBox doOnTextBox);
        void ToggleExpand();
        void DoColumnChange();

        ControlBase GetControlBase();
        void HandleKey(Keys keys, Action dispatchToWindows, Action raiseKey, Action invokeKey);
        void CheckKeyContext(KeyContextResult result);
        void UndoEditing();
        ControlForFlow GetFlowChecker();
        void HandleExitCommand(Action doDefault);
        void DoOnColumn(Action<ColumnBase> action);
        void VisitTreeView(Action<TreeView> action);
        void RefreshData();
        void SetTemplateMode(bool on);
        void Reactivate();
        void VisitButton(Action<Button> doOnButton);
        void VisitRichTextBox(Action<System.Windows.Forms.RichTextBox> doOnTextBox);
        void HandleChar(char c, Action dispatchToWindows);
        void ClearDefaultData();
        void InvokeHelpRequested(Action invokeOnForm);
        void ValueChangedFromExpand();
        IControl GetIControl();
    }

    class DummyColumnControl : ColumnControl
    {
        public void EndEditing(DoAfterEditingEnded andDo, bool beforeExpand, bool beforeUndo)
        {
            andDo(() => { }, () => { });
        }

        public void Notify(Browse browse, Action UserStartedEditing)
        {
        }

        public void SetBrowseState(bool on)
        {
        }

        public void VisitTextBox(Firefly.Box.UI.Advanced.DoOnTextBox doOnTextBox)
        {
        }

        public void ToggleExpand()
        {
        }

        public void DoColumnChange()
        {
        }

        public ControlBase GetControlBase()
        {
            return null;
        }

        public void HandleKey(Keys keys, Action dispatchToWindows, Action raiseKey, Action invokeKey)
        {
            raiseKey();
        }

        public void CheckKeyContext(KeyContextResult result)
        {
        }

        public void UndoEditing()
        {
            
        }

        public ControlForFlow GetFlowChecker()
        {
            return null;
        }

        public void HandleExitCommand(Action doDefault)
        {
            doDefault();
        }

        public void DoOnColumn(Action<ColumnBase> action)
        {
        }

        public void VisitTreeView(Action<TreeView> action)
        {
        }

        public void RefreshData()
        {
            
        }

        public void SetTemplateMode(bool on)
        {
        }

        public void Reactivate()
        {
        }

        public void VisitButton(Action<Button> doOnButton)
        {
            
        }

        public void VisitRichTextBox(Action<System.Windows.Forms.RichTextBox> doOnTextBox)
        {
        }

        public void HandleChar(char c, Action dispatchToWindows)
        {
            dispatchToWindows();
        }

        public void ClearDefaultData()
        {
        }

        public void InvokeHelpRequested(Action invokeOnForm)
        {
            invokeOnForm();
        }

        public void ValueChangedFromExpand()
        {
        }

        public IControl GetIControl()
        {
            return GetControlBase();
        }
    }

    delegate void RequestFocus(Action runIfSucceded);

    delegate void Browse(Func<FilterCondition> filter,ColumnBase column);
    delegate void Browse1(Func<FilterCondition> filter, ColumnBase column, Func<bool> currentValueFitsFilter);

    class GridClientWrapperForUIThread : GridClient
    {
        GridClient _wrapped;
        Action<Action> _invokeOnLogicThread;
        public GridClientWrapperForUIThread(GridClient wrapped, Action<Action> invokeOnLogicThread)
        {
            _wrapped = wrapped;
            _invokeOnLogicThread = invokeOnLogicThread;
        }

        public void Move(int targetRowIndex, Action doAfterLeavingRow, Action<GoToControl> provideGotoControl, bool multiSelectAsYouGo)
        {
            _invokeOnLogicThread(() =>
                _wrapped.Move(targetRowIndex, doAfterLeavingRow, provideGotoControl, multiSelectAsYouGo));
        }

        public void IHave(int thisNumberOfRows, bool lastRowIsPartial)
        {
            _invokeOnLogicThread(() =>
                _wrapped.IHave(thisNumberOfRows, lastRowIsPartial));
        }

        public void ChangeSortTo(Sort orderByCommand, Action onSuccess, bool gotoFirstRowOnSort)
        {
            _invokeOnLogicThread(() =>
                _wrapped.ChangeSortTo(orderByCommand, onSuccess,gotoFirstRowOnSort));
        }

        public void SelectRow(int rowIndex, bool clearPreviousSelection, bool selectRange)
        {
            _wrapped.SelectRow(rowIndex, clearPreviousSelection, selectRange);
        }

        public bool IsRowSelected(int rowIndex)
        {
            return _wrapped.IsRowSelected(rowIndex);
        }
    }
}
