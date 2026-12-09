using System;
using System.Drawing;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Engine;
using Firefly.Box.IO;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;
using ColumnBase=Firefly.Box.Data.Advanced.ColumnBase;
using Control=System.Windows.Forms.Control;
using Form=Firefly.Box.UI.Form;

namespace Firefly.Box.UnderConstruction.UI.Advanced
{
    internal class DummyForm : FormForUIController
    {
        DummyForm()
        {
        }

        bool FormForTask.Deactivate(bool close)
        {
            return false;
        }


        void FormForUIController.SetBrowseState(bool on)
        {
        }

        void FormForTask.Load(TaskForForm task, RecomputeManager recomputeManager, SubFormRunningState subFormRunningState)
        {
        }

        void FormForTask.SetParent(Form parent, bool lockParent)
        {
        }

        void FormForTask.MakeParentOf(Action<Form> me, Action delegateUpCallStack)
        {
            delegateUpCallStack();
        }

        

        void FormForTask.Display(FormContainer formContainer, FormsManager formsManager)
        {
        }

        void FormForTask.AddActionsTo(EventHandlerBuilder builder)
        {
        }

        IControl FormForTask.GetCurrentControl()
        {
            return null;
        }

        void FormForTask.RemoveDisplayedDataFromControls(bool entityColumnsOnly = false)
        {
            
        }

        void FormForTask.ClearDefaultDataFromControls()
        {

        }

        void FormForTask.UserAskedToPutString(string stringToPut, Action defaultAction)
        {
            defaultAction();
        }

        void FormForTask.HandleKey(Keys keyData, Action dispatchToWindows, LetFrameworkHandleKey letFrameworkHandle)
        {
            letFrameworkHandle(dispatchToWindows);
        }

        void FormForTask.CheckKeyContext(KeyContextResult result)
        {
        }

        void FormForTask.Reactivate(Action activateFormInParentTask)
        {
            activateFormInParentTask();
        }

        void FormForTask.DoOnColumns(Action<ColumnBase> selectColumn)
        {
            
        }

        void FormForUIController.UndoLastEdit()
        {
        }

        WizardOfOz.Witch.Engine.ControlForFlow FormForUIController.GetFlowChecker(ColumnBase column)
        {
            throw new InvalidOperationException("UIController with no Form");
        }

        void FormForUIController.PopulateFlow(FlowBuilderForForm flowBuilder)
        {
        }

        void FormForTask.DisplaySubForms(RecomputeManager recomputeManager, bool refresh)
        {
        }

        void FormForTask.InitializeAsSubForm(SubForm subFormControl)
        {
        }

        Form FormForTask.GetForm()
        {
            return null;
        }

        public void HandleExitCommand(Action doDefault)
        {
            doDefault();
        }

        public void SetTemplateMode(bool on)
        {
        }

        public void BeforeBindingFormToTask()
        {
        }

        public void Activate(Action activateFormInParent)
        {
            activateFormInParent();
        }

        public void AlwaysForcePaintWhileBusyProcessing(Action paint)
        {
        }

        public void SetAsSameLevelForm()
        {
        }

        public void ReturnFocusToActiveForm()
        {
        }

        void FormForTask.HandleDoubleClick(Control controlClicked, Point location, Action dispatchToWindows)
        {
        }
        void FormForTask.HandleLeftMouseUp(Control controlClicked)
        {
        }

        public void RefreshListSources()
        {
            
        }

        public bool ParkedControlIs(ControlBase controlBase)
        {
            return false;
        }

        public void BlockUIChangesWhile(Action runningThis)
        {
            runningThis();
        }

        public void PaintImmediate()
        {
        }

        public void HandleMouseDown(Control controlClicked, bool leftButtonWasUsed, Point location, Action dispatchToWindows, Action sendMouseUp)
        {
        }

        public void EndEditingDueToChangingFocus(ControlBase controlWhichMayRequireFocus, Action andDo)
        {
            andDo();
        }

        public void SendKeys(Keys keys, Action sendToContainer)
        {
            sendToContainer();
        }

        public void ShowOrHide(bool show, Action showAction)
        {
            if (show) showAction();
        }

        public void CloseSemiModal(Action close, bool closingAll)
        {
            close();
        }

        public void RefreshSubForm(Func<IControl, bool> isThisTheSubformToRefresh, Action noSubformToRefresh)
        {
            noSubformToRefresh();
        }

        void FormForTask.HandleChar(char c, Action dispatchToWindows)
        {
            dispatchToWindows();
        }

        void FormForUIController.HandleCloseFormByUser(Action handled, Action forceFormClose)
        {
        }

        public void EndEditingDueToUndo(Action andDo)
        {
            andDo();
        }

        public void NotifySubformsOfActivitySwitch()
        {
        }

        public void ForceRefreshOfSubformsOnDoCompute()
        {
        }

        public void NotifySubformsOfEnteringRow()
        {
        }

        internal static readonly FormForUIController Instance = new DummyForm();
    }
}

namespace WizardOfOz.Witch.Engine
{
    internal interface FormForTask
    {
        void Load(TaskForForm task, RecomputeManager recomputeManager, SubFormRunningState subFormRunningState);

        bool Deactivate(bool close);
        void MakeParentOf(Action<Form> me, Action delegateUpCallStack);
        void AddActionsTo(EventHandlerBuilder handler);
        
        void Display(FormContainer formContainer, FormsManager formsManager);
        void SetParent(Form parent, bool lockParent);

        IControl GetCurrentControl();
        void RemoveDisplayedDataFromControls(bool entityColumnsOnly = false);
        void UserAskedToPutString(string stringToPut, Action defaultAction);

        void HandleKey(Keys keyData, Action dispatchToWindows, LetFrameworkHandleKey letFrameworkHandle);
        void CheckKeyContext(KeyContextResult result);
        void Reactivate(Action activateFormInParentTask);
        void DoOnColumns(Action<ColumnBase> selectColumn);
        void DisplaySubForms(RecomputeManager recomputeManager, bool refresh);
        void InitializeAsSubForm(SubForm subFormControl);
        Form GetForm();
        void HandleDoubleClick(Control controlClicked, Point location, Action dispatchToWindows);
        void RefreshListSources();
        bool ParkedControlIs(ControlBase controlBase);
        void BlockUIChangesWhile(Action runningThis);
        void PaintImmediate();

        void HandleMouseDown(System.Windows.Forms.Control controlClicked, bool leftButtonWasUsed, Point location, Action dispatchToWindows, Action sendMouseUp);
        void EndEditingDueToChangingFocus(ControlBase controlWhichMayRequireFocus, Action andDo);
        void SendKeys(Keys keys, Action sendToContainer);
        void ShowOrHide(bool show, Action showAction);
        void CloseSemiModal(Action close, bool closingAll);
        void RefreshSubForm(Func<IControl, bool> isThisTheSubformToRefresh, Action noSubformToRefresh);
        void HandleChar(char c, Action dispatchToWindows);
        void BeforeBindingFormToTask();
        void Activate(Action activateFormInParent);
        void AlwaysForcePaintWhileBusyProcessing(Action paint);
        void ClearDefaultDataFromControls();
        void NotifySubformsOfActivitySwitch();
        void ForceRefreshOfSubformsOnDoCompute();
        void NotifySubformsOfEnteringRow();
        void HandleLeftMouseUp(Control controlClicked);
    }

    interface FormForUIController : FormForTask
    {
        void SetBrowseState(bool on);
        void UndoLastEdit();
        void PopulateFlow(FlowBuilderForForm flowBuilder);
        ControlForFlow GetFlowChecker(ColumnBase column);
        void HandleExitCommand(Action doDefault);
        void SetTemplateMode(bool on);
        void SetAsSameLevelForm();
        void ReturnFocusToActiveForm();
        void HandleCloseFormByUser(Action handled, Action forceFormClose);
        void EndEditingDueToUndo(Action andDo);
    }

    interface RowInitializer
    {
        void InitRow(DataProviderRow row, Action rowShouldBeRemoved);
    }

    interface FormsManager
    {
        void GoTo(Action<GoToControl> cmd, AllowUserToHandleEventBefore allowUserToHandleEventBefore, ControlBase controlWhichMayRequireFocus);
        void RefreshSubForm(Func<IControl, bool> isThisTheSubformToRefresh);
        void ReturnFocusToActiveForm();
        void RequestReactivation(Form form, Action reactivate);
    }

    delegate void LetFrameworkHandleKey(Action dispatchToWindows);

    interface FormContainer
    {
        void AddChildForm(Form form, Form callingForm, bool dock, bool floatingWindow, bool modal, bool forceTopLevel);
    }

    class NullFormContainer : FormContainer
    {
        public void AddChildForm(Form form, Form callingForm, bool dock, bool floatingWindow, bool modal, bool forceTopLevel)
        {
        }
    }

    interface FormKeyContextResult
    {
        void TextBoxEditing();
    }
    
    delegate bool InteractiveLoopEndCondition();

    internal delegate void InternalFormCollector(FormForTask internalForm);

    interface FlowBuilderForForm
    {
        void AddColumn(ColumnBase column, ControlForFlow controlForFlow);
        void AddTask(Func<Task> task, FlowForRunTask flowForRunTask, Action runCommand);
        void AddControl(ControlForFlow controlForFlow);
        void Clear();
    }
}
