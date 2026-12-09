using System;
using System.Collections.Generic;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch.Engine;
using EventHandler = WizardOfOz.Witch.Engine.EventHandler;

namespace Firefly.Box
{
    /// <summary>
    /// Determines the scope in which the <see cref="CustomCommand"/> can be invoked using it's <see cref="CustomCommand.Key"/>
    /// </summary>
    public enum CustomCommandAllowInvokeByKey
    {
        /// <summary>
        /// Only tasks that belong to the same <see cref="ModuleController"/> as the task to which the <see cref="Handler"/> belongs
        /// </summary>
        FromSameModuleOnly,
        /// <summary>
        /// Any task
        /// </summary>
        Always
    }
    /// <summary>
    /// This class represents a user defined command. 
    /// </summary>
    /// <remarks>This command can be raised using the <see cref="UIController.Raise(CustomCommand,object[])"/> and can be handled using the <see cref="HandlerCollection.Add(CommandBase)"/>
    /// </remarks>
    /// <MYEXAMPLE code="DeferenceBetweenRaiseAndInvoke">Demo raise and invoke of custom command</MYEXAMPLE>
    public class CustomCommand : Command
    {
        class DocumentConstructor : Doc.DocumentationAttribute
        {
            protected override void DocumentMethod(Firefly.Box.Doc.DocumentItem item, System.Reflection.MethodBase method, Firefly.Box.Doc.SpecialMethodTools tools)
            {
                if (method.IsConstructor)
                {
                    tools.DefaultConstructorSummary();
                    tools.Param("name", "The name of the <Type/>");
                    tools.Param("trigger", "The trigger that will invoke this <Type/>");
                    tools.Param("precondition",
                            "The Precondition to be met, before the <see cref=\"E:Firefly.Box.Handler.Invokes\"/> associated with this <Type/> is executed", 1);
                    tools.Param("key",
                                "A string key that will be used to invoke this <This/> when using the Raise overload that accepts key as parameter");
                    tools.Param("onlyFromSameApplication", "Limits the usage of the <par name=\"key\"/> only for Raise of <tasks/> that are associated to the same {0} as the handler",
                        item.CreateSee(typeof(ModuleController)));
                    item.AddExample(
                        "The example demonstrates the deferent overloads of the <this/> constructor and it's usage",
                        "CustomCommandDemonstration");
                }
            }
        }
        Command _trigger;
        CustomCommandPrecondition _precondition = CustomCommandPrecondition.None;

        [DocumentConstructor]
        public CustomCommand()
        {
        }


        string _key = null;
        CustomCommandAllowInvokeByKey _allowInvokeByKey = CustomCommandAllowInvokeByKey.Always;

        public CustomCommand(string name)
        {
            Name = name;
        }

        public CustomCommand(string name,Command trigger)
        {
            _trigger = trigger;
            Name = name;
        }
        public CustomCommand(Command trigger)
        {
            _trigger = trigger;
        }

        public CustomCommand(bool defaultEnabled)
            : base(defaultEnabled)
        {

        }
        public CustomCommand(string name,bool defaultEnabled)
            : base(defaultEnabled)
        {
            Name = name;
        }

        public CustomCommand(Command trigger, bool defaultEnabled):this(null,trigger,defaultEnabled)
        {
        }

        public CustomCommand(string name,Command trigger, bool defaultEnabled)
            : base(defaultEnabled)
        {
            _trigger = trigger;
            if (name!=null)
                Name = name;
        }

        internal delegate void StrategySetterDelegate(CustomCommandPrecondition precondition, System.Action<System.Action<Action>> setStrategy);

        public CustomCommandPrecondition Precondition
        {
            get { return _precondition; }
            set { _precondition = value; }
        }



        public string Key
        {
            get { return _key; }
            set { _key = value; }
        }

        public CustomCommandAllowInvokeByKey AllowInvokeByKey
        {
            get { return _allowInvokeByKey; }
            set { _allowInvokeByKey = value; }
        }

        internal override bool IsRepeatedInMultiSelection(CheckKeyContext checkKeyContext)
        {
            return true;
        }


        internal override void DefaultAction(EventHandler handler, CommandInvokationStuff stuff, Action doNothing)
        {
            var c = GetDefaultBehavior();
            if (c != null)
                c.DefaultAction(handler, stuff, doNothing);
            else
                doNothing();
        }

        protected virtual Command GetDefaultBehavior()
        {
            return null;
        }

        internal override KeyCombination GetKeys()
        {
            return null;
        }
        internal override void SendCustomCommandByNameTo(string name, Action<CustomCommand> action)
        {
            if (name == Name)
                action(this);
        }

        protected override bool IgnoreIfUnhandledWithinBusinessProcess
        {
            get { return true; }
        }

        internal override void ApplyExpressionEvents(Action action, Func<bool> condition, Action<CustomCommand, Action> runCustomCommand)
        {
            if (_trigger != null)
                _trigger.ApplyExpressionEvents(() => runCustomCommand(this, action), condition, runCustomCommand);
        }

        internal override bool WillThisCommandTriggerYou(Command command)
        {
            return (_trigger != null && _trigger.WillThisCommandTriggerYou(command)) || base.WillThisCommandTriggerYou(command);
        }

        internal override void ApplyTimerAndExpressionEvents(Action command, Func<bool> condition, Action<CustomCommand, Action> runCustomCommand)
        {
            if (_trigger != null)
                _trigger.ApplyTimerAndExpressionEvents(() => runCustomCommand(this, command), condition, runCustomCommand);
        }

        internal override void CheckTriggerApplies(Trigger trigger, bool ignoredEnabled, bool includeExpressions, RunListener runThis)
        {
            if (!Enabled)
                return;
            bool done = false;
            trigger.DoOnCommand(
                delegate(Command obj)
                {
                    if (obj.Equals(this) || _key != null && obj.MatchesKey(_key) && ((_allowInvokeByKey == CustomCommandAllowInvokeByKey.Always) || trigger.WasInvokedFromSameApplication()))
                    {
                        trigger.RunCustomCommand(_precondition,

                            delegate
                            {
                                runThis(action => action(this), delegate(Action cmd)
                                                  {
                                                      cmd();
                                                  });
                            }, CancelTrigger);
                        done = true;
                    }
                });
            if (!done)
                base._CheckIfTriggerApplies(trigger, ignoredEnabled, (command, context) =>
                                                               {
                                                                   done = true;
                                                                   trigger.RunCustomCommand(_precondition, delegate
                                                                                                               {
                                                                                                                   runThis(command, context);
                                                                                                               }, CancelTrigger);
                                                               });
            if (!done)
            {
                if (_trigger != null)
                {
                    _trigger.CheckTriggerApplies(trigger, ignoredEnabled, includeExpressions,
                        delegate(Action<Action<Command>> switchCommand, RunWithinContext runWithContext)
                        {
                            trigger.RunCustomCommand(_precondition, delegate
                                                                        {
                                                                            runThis(action => action(this), runWithContext);
                                                                        }, CancelTrigger);
                        });
                }
            }
        }

        public bool CancelTrigger { get; set; }

    }

    /// <summary>
    /// Used by <see cref="CustomCommand"/> for determining what to do before a <see cref="CustomCommand"/> is handled
    /// </summary>
    public enum CustomCommandPrecondition
    {
        /// <summary>
        /// Nothing
        /// </summary>
        None,
        /// <summary>
        /// Saves the current control's data to the column
        /// </summary>
        SaveControlDataToColumn,
        /// <summary>
        /// Leave the current control and make sure that the column is updated with the current data in the control. 
        /// After the handler is Executed return to the current control.
        /// </summary>
        LeaveControl,
        /// <summary>
        /// Leave the current row and make sure that the Database is updated with it's current values.
        /// after the handler is Executed return to the current row.
        /// </summary>
        LeaveRow,
        /// <summary>
        /// Leave the current control, perform the <see cref="UIController.SavingRow"/> event, and the perform the handler.
        /// After the handler is executed the row is saved to the database, and reEnters.
        /// </summary>
        LeaveRowAndSaveToDatabaseAfterHandlerInvokation,

    }
    public interface IParameterBase
    {
        ColumnBase GetColumn();
        object GetRawValue();
    }
    public class CommandWithArgs
    {
        internal readonly CustomCommand _trigger;
        internal readonly object[] _args;
        public CustomCommand Command { get { return _trigger; } }
        public object[] Argmuents { get { return _args; } }

        public CommandWithArgs(CustomCommand command, params object[] args)
        {
            _trigger = command;
            _args = TranslateParameters(args);
        }

        static object[] TranslateParameters(params object[] args)
        {
            var result = new List<object>();
            for (int i = 0; i < args.Length; i++)
            {
                var x = args[i];
                var pb = x as IParameterBase;
                if (pb != null)
                {
                    var c = pb.GetColumn();
                    if (c != null)
                        x = c;
                    else
                        x = pb.GetRawValue();

                }
                result.Add(x);
            }
            while (result.Count > 0 && result[result.Count - 1] == null)
                result.RemoveAt(result.Count - 1);
            if (result.Count == 0)
                return null;
            return result.ToArray();
        }
    }
}

