using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Firefly.Box;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Flow;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;

namespace Firefly.Box.Flow
{
    /// <summary>
    /// Used to determine the current user state in the <see cref="UIController"/>'s <see cref="UIController.Flow"/>
    /// </summary>
    /// <remarks>
    /// Rarely, if ever, used.
    /// </remarks>
    public interface IFlowVisitor
    {
        /// <summary>
        /// Will be called if the user is currently navigating the <see cref="UserFlow"/> using the <see cref="Command.GoToNextControl"/> <see cref="Command"/>
        /// </summary>
        void TabForward();
        /// <summary>
        /// Will be called if the user is currently navigating the <see cref="UserFlow"/> using the <see cref="Command.GoToPreviousControl"/> <see cref="Command"/>
        /// </summary>
        void TabBackward();
        /// <summary>
        /// will be called if the user is currently navigating the <see cref="UserFlow"/> using the mouse to click on another column or before the <see cref="UIController.SavingRow"/> event is performed
        /// </summary>
        void SkipForward();
        /// <summary>
        /// will be called if the user is currently navigating the <see cref="UserFlow"/> using the mouse to click on another column 
        /// </summary>
        void SkipBackward();
        /// <summary>
        /// Will be called if the user has invoked the <see cref="Command.Select"/> <see cref="Command"/>
        /// </summary>
        void Select();
        /// <summary>
        /// Will be called if the user has invoked the <see cref="Command.UndoChangesInRow"/> <see cref="Command"/>
        /// </summary>
        void Cancel();
        /// <summary>
        /// Will be called if the user is in an unknown state
        /// </summary>
        void None();
    }
}

namespace Firefly.Box.Advanced
{
  
   
    /// <summary>
    /// Represent a task in the tasks call stack
    /// </summary>
    public interface ITask
    {
        /// <summary>
        /// The <This/>'s <returnType/>
        /// </summary>
        Form View { get; }

        /// <summary>
        /// Returns the <This/>'s Activity
        /// </summary>
        Activities Activity { get; }
        /// <summary>
        /// Returns the <This/>'s title
        /// </summary>
        string Title { get; }
        /// <summary>
        /// Return an <returnType/> that contains all the columns selected in the <see cref="ITask"/>
        /// </summary>
        ColumnCollection Columns { get; }
        
        [Doc.PropertyDocumentation()]
        EntityCollection Entities { get; }

        [Doc.PropertyDocumentation("if the task is within a transaction")]
        bool InTransaction { get; }

        /// <summary>
        /// Return the currently handled command
        /// </summary>
        /// <returns></returns>
        Command CurrentHandledCommand { get; }
        /// <summary>
        /// Return the currently handled key combination
        /// </summary>
        /// <returns></returns>
        string CurrentHandledKey { get; }

        /// <summary>
        /// Return the currently handled control
        /// </summary>
        /// <returns></returns>
        ControlBase CurrentHandledControl { get; }

        [Doc.Locking]
        LockingStrategy RowLocking { get; }
    }

    interface FlowActionVisitor
    {
        void Visit(IFlowVisitor what);
    }
    static class FlowSectionVisitorTypes
    {
        public static FlowActionVisitor Select = new SelectFlowAction();
        public static FlowActionVisitor None = new NoneFlowAction();
        public static FlowActionVisitor Cancel = new CancelFlowAction();

        class SelectFlowAction : FlowActionVisitor
        {
            
            public void Visit(IFlowVisitor what)
            {
                what.Select();
            }
        }
        class NoneFlowAction : FlowActionVisitor
        {
            
            public void Visit(IFlowVisitor what)
            {
                what.None();
            }
        }
        class CancelFlowAction : FlowActionVisitor
        {

            public void Visit(IFlowVisitor what)
            {
                what.Cancel();
            }
        }
    }
    class FlowSectionBrideToAction:FlowActionVisitor
    {
        Action<IFlowVisitor> _action;

        public FlowSectionBrideToAction(Action<IFlowVisitor> action)
        {
            _action = action;
        }

        public void Visit(IFlowVisitor what)
        {
            _action(what);
        }
    }
    
}
