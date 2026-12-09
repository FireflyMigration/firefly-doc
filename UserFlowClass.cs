using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Engine;
using Firefly.Box.UI;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.Flow
{
    /// <summary>
    /// Used to determine the user flow within the <see cref="UIController"/>
    ///</summary>
    /// <remarks>
    /// This interface is returned by calling the <see cref="UIController.AdvancedSettings.UseUserFlow"/> method.<br/>
    /// For more information see <see cref="UIController.AdvancedSettings.UseUserFlow"/>.
    /// 
    /// Each <see cref="Action"/>s added to the flow will be executed according to the order in which they were added, and according to the user navigation between the selected columns.
    /// </remarks>
    /// <seealso cref="UIController"/>
    /// <seealso cref="UIController.AdvancedSettings.UseUserFlow"/>
    /// <seealso cref="Direction"/>
    /// <seealso cref="FlowMode"/>
    /// <MyExample code="FlowUIControllerDemo">Basic usage of Flow UIController</MyExample>
    /// <MYEXAMPLE code="DemoFlowMode"></MYEXAMPLE>
    [DebuggerDisplay("Items = {_flow.Count}")]
    public class UserFlow : UIControllerFlow
    {
        [Obfuscation]
        Func<TaskForFlow> _taskForFlowFactory;
        TaskForFlow _task
        {
            get { return _taskForFlowFactory(); }
        }
        Stack<BlockInFlow> _blocks = new Stack<BlockInFlow>();
        List<UserFlowConditionalItem> _dataAndUserFlowFlow = new List<UserFlowConditionalItem>();

        internal UserFlow(Func<TaskForFlow> task)
        {
            _taskForFlowFactory = () =>
                                      {
                                          var result = task();
                                          _taskForFlowFactory = () => result;
                                          return result;
                                      };
        }

        class DelegateCommand : UserFlowItem
        {
            private Action _delegate;

            public DelegateCommand(Action del)
            {
                _delegate = del;
            }

            public void ActivateFlow(UserFlowItemActivationResult result)
            {
                _delegate.Invoke();
            }
        }
        [StartBlockDoc]
        public void StartBlock(Func<bool> condition, FlowMode flowMode, Direction direction)
        {
            StartBlock(
                delegate(FlowClass obj)
                    {
                        obj.CanFocusWhen(condition, flowMode, direction);
                    });
        }
        public void StartBlock(Func<bool> condition, FlowMode flowMode)
        {
            StartBlock(
                delegate(FlowClass obj)
                    {
                        obj.CanFocusWhen(condition, flowMode);
                    });
        }
        public void StartBlock(Func<bool> condition, Direction direction)
        {
            StartBlock(
                delegate(FlowClass obj)
                    {
                        obj.CanFocusWhen(condition, direction);
                    });
        }
        public void StartBlock(Func<bool> condition)
        {
            StartBlock(
                delegate(FlowClass obj)
                    {
                        obj.CanFocusWhen(condition);
                    });
        }
        public void StartBlock(FlowMode flowMode, Direction direction)
        {
            StartBlock(
                delegate(FlowClass obj)
                    {
                        obj.CanFocusWhen(flowMode, direction);
                    });
        }
        public void StartBlock(Direction direction)
        {
            StartBlock(
                delegate(FlowClass obj)
                    {
                        obj.CanFocusWhen(direction);
                    });
        }
        public void StartBlock(FlowMode flowMode)
        {
            StartBlock(
                delegate(FlowClass obj)
                    {
                        obj.CanFocusWhen(flowMode);
                    });
        }
        public void StartBlock()
        {
            StartBlock(
                delegate(FlowClass obj)
                    {

                    });
        }

        void StartBlock(Action<FlowClass> condition)
        {
            BlockInFlow b = new BlockInFlow();
            AddUserFlowConditionalItem(b.GetBlocksConditionalItem());
            condition(b.GetFlowSettings());
            _blocks.Push(b);
        }

        /// <summary>
        /// Begins an else section of the block. This section will only be executed if the previous <see cref="StartBlock"/>'s or <see cref="StartBlockElse(Func{bool})"/>'s condition returned false.
        /// <seealso cref="StartBlock"/>
        /// <seealso cref="EndBlock"/>
        /// </summary>
        /// <param name="condition">The condition that will determine if the block will be executed</param>
        public void StartBlockElse(Func<bool> condition)
        {
            AddUserFlowConditionalItem(_blocks.Peek().AddElseBlock(condition));
        }
        /// <summary>
        /// Ends a block started by the <see cref="StartBlock"/> method or the <see cref="StartBlockElse()"/> method
        /// </summary>
        public void EndBlock()
        {
            AddUserFlowConditionalItem(_blocks.Pop().CreateEndBlockUserFlowItem());
        }


        [UserFlowAddDoc]
        public void Add(Action action)
        {
            Add(action, delegate { });
        }
        public void Add(Action action, Func<bool> condition, FlowMode flowMode, Direction direction)
        {
            Add(action,
                delegate(FlowClass obj)
                    {
                        obj.CanFocusWhen(condition, flowMode, direction);

                    });
        }
        public void Add(Action action, Func<bool> condition)
        {
            Add(action,
                delegate(FlowClass obj)
                    {
                        obj.CanFocusWhen(condition);

                    });
        }
        public void Add(Action action, Func<bool> condition, FlowMode flowMode)
        {
            Add(action,
                delegate(FlowClass obj)
                    {
                        obj.CanFocusWhen(condition, flowMode);

                    });
        }
        public void Add(Action action, Func<bool> condition, Direction direction)
        {
            Add(action,
                delegate(FlowClass obj)
                    {
                        obj.CanFocusWhen(condition, direction);

                    });
        }
        public void Add(Action action, FlowMode flowMode, Direction direction)
        {
            Add(action,
                delegate(FlowClass obj)
                    {
                        obj.CanFocusWhen(flowMode, direction);

                    });
        }
        public void Add(Action action, Direction direction)
        {
            Add(action,
                delegate(FlowClass obj)
                    {
                        obj.CanFocusWhen(direction);

                    });
        }
        public void Add(Action action, FlowMode flowMode)
        {
            Add(action,
                delegate(FlowClass obj)
                    {
                        obj.CanFocusWhen(flowMode);

                    });
        }


        void Add(Action action, Action<FlowClass> condition)
        {
            FlowClass result = new FlowClass(new DelegateCommand(action));
            AddUserFlowConditionalItem(result);
            condition(result);
        }

        /// <summary>
        /// Begins an else section of the block. This section will only be executed if the previous <see cref="StartBlock"/>'s or <see cref="StartBlockElse(Func{bool})"/>'s condition returned false.
        /// <seealso cref="StartBlock"/>
        /// <seealso cref="EndBlock"/>
        /// </summary>
        public void StartBlockElse()
        {
            StartBlockElse(Bool.Yes);
        }


        public void Add<taskType>(CachedTask<taskType> cachedTask, Action runTask, Func<bool> condition, FlowMode flowMode, Direction direction) where taskType : class
        {
            RunTask(cachedTask, runTask, delegate(FlowClass obj)
                                             {
                                                 obj.CanFocusWhen(condition, flowMode, direction);
                                             });
        }
        public void Add<taskType>(CachedTask<taskType> cachedTask, Action runTask, Func<bool> condition, FlowMode flowMode) where taskType : class
        {
            RunTask(cachedTask, runTask, delegate(FlowClass obj)
                                             {
                                                 obj.CanFocusWhen(condition, flowMode);
                                             });
        }
        public void Add<taskType>(CachedTask<taskType> cachedTask, Action runTask, Func<bool> condition, Direction direction) where taskType : class
        {
            RunTask(cachedTask, runTask, delegate(FlowClass obj)
                                             {
                                                 obj.CanFocusWhen(condition, direction);
                                             });
        }
        public void Add<taskType>(CachedTask<taskType> cachedTask, Action runTask, Func<bool> condition) where taskType : class
        {
            RunTask(cachedTask, runTask, delegate(FlowClass obj)
                                             {
                                                 obj.CanFocusWhen(condition);
                                             });
        }
        public void Add<taskType>(CachedTask<taskType> cachedTask, Action runTask, FlowMode flowMode, Direction direction) where taskType : class
        {
            RunTask(cachedTask, runTask, delegate(FlowClass obj)
                                             {
                                                 obj.CanFocusWhen(flowMode, direction);
                                             });
        }
        public void Add<taskType>(CachedTask<taskType> cachedTask, Action runTask, Direction direction) where taskType : class
        {
            RunTask(cachedTask, runTask, delegate(FlowClass obj)
                                             {
                                                 obj.CanFocusWhen(direction);
                                             });
        }
        public void Add<taskType>(CachedTask<taskType> cachedTask, Action runTask, FlowMode flowMode) where taskType : class
        {
            RunTask(cachedTask, runTask, delegate(FlowClass obj)
                                             {
                                                 obj.CanFocusWhen(flowMode);
                                             });
        }

        public void Add(Control control)
        {

            AddUserFlowConditionalItem(new ColumnInUserFlow(new WinFormsControlForFlowWrapper(control)));
        }

      

        public void Add(SubForm subForm)
        {
            subForm.AddToFlow(new myFlowBuilderForForm(this));
        }

        class myFlowBuilderForForm : FlowBuilderForForm
        {
            UserFlow _parent;

            public myFlowBuilderForForm(UserFlow parent)
            {
                _parent = parent;
            }

            public void AddColumn(ColumnBase column, ControlForFlow controlForFlow) { }

            public void AddControl(ControlForFlow controlForFlow) { }
            public void Clear()
            {
            }

            public void AddTask(Func<Task> task, FlowForRunTask flowForRunTask, Action runCommand)
            {
                _parent.AddUserFlowConditionalItem(new RunTaskUserFlowItem(task, flowForRunTask, runCommand));
            }
        }
        /// <summary>
        /// Registers a task that is stored by <see cref="CachedTask{TaskBase}"/> to be executed as part of the flow.
        /// </summary>
        /// <remarks>
        /// The task to be executed is stored by <see cref="CachedTaskBase"/> to be executed multiple times.
        /// Usually used in conjunction with the <see cref="UIController.KeepViewVisibleAfterExit"/> property of the sub task.
        /// Used mainly for Master details scenarios.
        /// </remarks>
        /// <param name="cachedTask">The <returnType/> that contains the task to be executed</param>
        /// <param name="runTask">The <see cref="Action"/> that runs the specified task</param>
        public void Add<taskType>(CachedTask<taskType> cachedTask, Action runTask) where taskType : class
        {
            RunTask(cachedTask, runTask, delegate(FlowClass obj)
                                             {
                                             });
        }


        void RunTask(CachedTaskBase cachedTask, Action runTask, Action<FlowClass> condition)
        {
            RunTaskUserFlowItem item = new RunTaskUserFlowItem(cachedTask, runTask);
            AddUserFlowConditionalItem(item);
            condition(item.GetFlow());

        }


        int UIControllerFlow.GetItemCount()
        {
            return _dataAndUserFlowFlow.Count;
        }

        internal void AddUserFlowConditionalItem(UserFlowConditionalItem item)
        {
            _dataAndUserFlowFlow.Add(item);
        }

        UserFlowItemActivationResult UIControllerFlow.CreateUserFlowItemActivationResult(UserFlowItemActivationResultHelper helper)
        {
            return new myUserFlowItemActivationResult(this, helper);
        }

        UserFlowConditionalItem UIControllerFlow.GetUserConditionalItemAtIndex(int index)
        {
            return _dataAndUserFlowFlow[index];
        }

        int UIControllerFlow.FindIndex(Predicate<UserFlowConditionalItem> predicate)
        {
            return new List<UserFlowConditionalItem>(_dataAndUserFlowFlow).FindIndex(predicate);
        }

        int UIControllerFlow.GetLastColumnPosition()
        {
            return _lastColumnPosition;
        }

        int UIControllerFlow.GetFirstColumnPosition()
        {
            return _firstColumnPosition;
        }
        public void AddMandatoryColumns(Action doit)
        {
            try
            {
                _suppressAddColumns = true;
                doit();
            }
            finally
            { _suppressAddColumns = false; }
        }
        bool _suppressAddColumns = false;
        void UIControllerFlow.AColumnWasSelected(ColumnBase column)
        {
            if (_suppressAddColumns)
                return;
            ColumnInUserFlow select =
                new ColumnInUserFlow(column,
                                     _task.GetFlowFromUI(column));
            if (!_firstColumnPositionSet)
            {
                _firstColumnPosition = _dataAndUserFlowFlow.Count;
                _firstColumnPositionSet = true;
            }
            _lastColumnPosition = _dataAndUserFlowFlow.Count;
            AddUserFlowConditionalItem(select);
        }

        void UIControllerFlow.AboutToRun(Action<FlowBuilderForForm> haveFormPopulateFlow)
        {
        }

        void UIControllerFlow.NoControlFoundToFocus(bool isNewRow, Action exitTask)
        {
            exitTask();
        }

        void UIControllerFlow.ProcessSingleEventSpecialAfterNavigatedTaskCloses(Action process)
        {
            process();
        }

        public void RunExpandEventOfParkedColumnEvenIfRaisedByOtherControls(Action runExpandEvent)
        {
        }

        void UIControllerFlow.NavigateToOutOfFlowControl(int position, Predicate<UserFlowConditionalItem> control, Action<Direction> skipInDirection)
        {
        }

        void UIControllerFlow.TabOrderChanged(Action<FlowBuilderForForm> rePopulateFlow)
        {
        }

        bool UIControllerFlow.AllowFlowWhenNoRows()
        {
            return false;
        }

        public bool SuppressSavingRowInExitAsSoonAsPossibleBeforeFirstControlFocused()
        {
            return true;
        }

        class myUserFlowItemActivationResult : UserFlowItemActivationResult
        {
            UserFlow _parent;
            UserFlowItemActivationResultHelper _helper;

            public myUserFlowItemActivationResult(UserFlow parent, UserFlowItemActivationResultHelper helper)
            {
                _parent = parent;
                _helper = helper;
            }

            public void ParkedOnColumn(FocusedColumn column)
            {
                _helper.ParkedOnColumn(column);
            }

            int GetIndexOf(UserFlowConditionalItem item)
            {
                int result = _parent._dataAndUserFlowFlow.IndexOf(item);
                if (result == -1) throw new Error.DidNotAnticipateThis();
                return result;
            }
            public void MovePositionTo(UserFlowConditionalItem myEndBlock)
            {
                _helper.MovePositionTo(GetIndexOf(myEndBlock));
            }
            public void SwitchToStepModeIfYouAreTryingToMoveInFastModeToBetween(UserFlowConditionalItem a, UserFlowConditionalItem b)
            {
                _helper.SwitchToStepModeIfYouAreTryingToMoveInFastModeToBetween(GetIndexOf(a), GetIndexOf(b));
            }

            public void WrapRunnedTask(Action runTask, bool andParkOnTask)
            {
                _helper.WrapRunnedTask(runTask, andParkOnTask);
            }
        }

        bool _firstColumnPositionSet = false;
        int _firstColumnPosition = 0;
        int _lastColumnPosition = 0;
    }

    class MissingEndBlockException : Exception
    {
        public MissingEndBlockException()
            : base("Missing End Block. The Flow contains a StartBlock without a matching EndBlock")
        {
        }
    }
}

namespace Firefly.Box.Engine
{
    internal interface TaskForFlow 
    {
        WizardOfOz.Witch.Engine.ControlForFlow GetFlowFromUI(ColumnBase column);
        bool ColumnInDataView(ColumnBase column);
    }
}
