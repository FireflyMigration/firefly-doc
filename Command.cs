using System;
using System.Collections.Generic;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Doc;
using Firefly.Box.Flow;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;
using EventHandler = WizardOfOz.Witch.Engine.EventHandler;
using System.Windows.Forms;

namespace Firefly.Box
{
    [CommandDocAttribute]
    public class Command
    {
        internal static Command CreateInternalCommand(string actionName, bool defaultEnabled)
        {
            return new Command(actionName, defaultEnabled, false, true);
        }

        internal static Command CreateInternalCommand1(string actionName, bool ignoreIfUnhandledWithinBusinessProcess)
        {
            return new Command(actionName, false, false, true) { _ignoreIfUnhandledWithinBusinessProcess = ignoreIfUnhandledWithinBusinessProcess };
        }

        internal static Command CreateInternalCommand2(string actionName, bool defaultEnabled, bool ignoreIfUnhandledWithinBusinessProcess)
        {
            return new Command(actionName, defaultEnabled, false, true) { _ignoreIfUnhandledWithinBusinessProcess = ignoreIfUnhandledWithinBusinessProcess };
        }

        string _actionName;
        public static string operator +(Command a, Command b)
        {
            Text x = a;
            return x + b;
        }

        public static string operator +(Command a, System.Windows.Forms.Keys b)
        {
            Text x = a;
            return x + b;
        }
        public static string operator +(System.Windows.Forms.Keys b, Command a)
        {

            return (Text)b + a;
        }
        public static implicit operator Command(System.Windows.Forms.Keys keys)
        {
            return new KeyCombination(keys);

        }

        public static implicit operator Text(Command command)
        {
            return "[" + command._actionName + "]";
        }



        static Command()
        {

            AddStaticKeyMapping(Keys.Control | Keys.Z, Command.UndoChangesInRow);
            AddStaticKeyMapping(Keys.Control | Keys.C, Command.Copy);
            Command.Copy.AdditionalShortcuts = new Keys[] { Keys.Control | Keys.Insert };
            AddStaticKeyMapping(Keys.Control | Keys.X, Command.Cut);
            AddStaticKeyMapping(Keys.Control | Keys.V, Command.Paste);
            AddStaticKeyMapping(Keys.Control | Keys.A, Command.SelectAll);
            AddStaticKeyMapping(Keys.Alt | Keys.F4, Command.ExitApplication);
            AddStaticKeyMapping(Keys.Control | Keys.F4, Command.CloseForm);

            Command.GoToFirstRow.AdditionalShortcuts = new Keys[] { Keys.Control | Keys.Home };
            Command.GoToLastRow.AdditionalShortcuts = new Keys[] { Keys.Control | Keys.End };

            AddStaticKeyMapping(Keys.Tab, Command.GoToNextControl);
            AddStaticKeyMapping(Keys.Shift | Keys.Tab, Command.GoToPreviousControl);

            _keyMap.Add(Keys.Enter, Command.InsertNewLineInMultiline);
            _keyMap.Add(Keys.Enter, ButtonClick, false);
            _keyMap.Add(Keys.Enter,
                        context =>
                        {
                            var r = new CheckAcceptButtonExists();
                            context(r);
                            return r.Result ? AcceptButtonClick : Select;
                        }, false);

            AddStaticKeyMapping(Keys.F1, Command.Help);

            AddKeyMappingWithCheck(Keys.Left, state => state.Editing ? null : (state.RightToLeft ? Command.GoToNextControl : Command.GoToPreviousControl));
            AddKeyMappingWithCheck(Keys.Right, state => state.Editing ? null : (state.RightToLeft ? Command.GoToPreviousControl : Command.GoToNextControl));
            AddKeyMappingWithCheck(Keys.Alt | Keys.Right, state => state.RightToLeft ? Command.GoToFirstControl : Command.GoToLastControl);
            AddKeyMappingWithCheck(Keys.Alt | Keys.Left, state => state.RightToLeft ? Command.GoToLastControl : Command.GoToFirstControl);

            AddKeyMapWhichDependsOnGridOrTree(Keys.Up, Command.GoToPreviousRow, Command.GoToPreviousControl);
            AddKeyMapWhichDependsOnGridOrTree(Keys.Down, Command.GoToNextRow, Command.GoToNextControl);
            AddStaticKeyMapping(Keys.PageDown, Command.GoToNextPage);
            AddStaticKeyMapping(Keys.PageUp, Command.GoToPreviousPage);

            AddStaticKeyMapping(Keys.Control | Keys.Tab, Command.SelectNextTabPage);
            AddStaticKeyMapping(Keys.Control | Keys.Shift | Keys.Tab, Command.SelectPreviousTabPage);

            AddAlternativeKeyMapping(Keys.Control | Keys.Tab, Command.SelectNextTabPage, Command.GoToNextControl);
            AddAlternativeKeyMapping(Keys.Control | Keys.Shift | Keys.Tab, Command.SelectPreviousTabPage, Command.GoToPreviousControl);

            AddStaticKeyMapping(Keys.Control | Keys.Space, Command.ToggleCurrentRowMultiSelection);
            AddStaticKeyMapping(Keys.Shift | Keys.Down, Command.MultiSelectToNextRow);
            AddStaticKeyMapping(Keys.Shift | Keys.Up, Command.MultiSelectToPreviousRow);
            AddStaticKeyMapping(Keys.Shift | Keys.PageDown, Command.MultiSelectToNextPage);
            AddStaticKeyMapping(Keys.Shift | Keys.PageUp, Command.MultiSelectToPreviousPage);
            AddStaticKeyMapping(Keys.Control | Keys.Down, Command.GoToNextRowWhileMultiSelecting);
            AddStaticKeyMapping(Keys.Control | Keys.Up, Command.GoToPreviousRowWhileMultiSelecting);

            _keyMap.Add(Keys.Control | Keys.PageDown, Command.GoToNextPageWhileMultiSelecting);
            _keyMap.Add(Keys.Control | Keys.PageDown, Command.GoToBottomGridRow);
            _keyMap.Add(Keys.Control | Keys.PageUp, Command.GoToPreviousPageWhileMultiSelecting);
            _keyMap.Add(Keys.Control | Keys.PageUp, Command.GoToTopGridRow);

            AddStaticKeyMapping(Keys.Delete, Command.DeleteNextCharacter);
            AddStaticKeyMapping(Keys.Back, Command.DeletePreviousCharacter);

            AddKeyMappingWithCheck(Keys.Shift | Keys.Right, state => state.Editing ? Command.SelectNextCharacter : null);
            AddKeyMappingWithCheck(Keys.Shift | Keys.Left, state => state.Editing ? Command.SelectPreviousCharacter : null);

            AddStaticKeyMapping(Keys.Home, Command.PlaceCursorAtStartOfTextBox);
            AddStaticKeyMapping(Keys.End, Command.PlaceCursorAtEndOfTextBox);

            Command.GoToPreviousRow._shortcutKeysForDisplay = Keys.Up;
            Command.GoToNextRow._shortcutKeysForDisplay = Keys.Down;
        }

        static void AddAlternativeKeyMapping(Keys keys, Command firstChoice, Command secondChoice)
        {
            _keyMap.Add(keys, firstChoice);
            _keyMap.Add(keys, context => firstChoice.__enabled ? null : secondChoice);
        }

        static void AddStaticKeyMapping(Keys key, Command command)
        {
            command.Shortcut = key;
        }

        static void AddKeyMapWhichDependsOnGridOrTree(Keys key, Command commandForTaskWithGrid, Command commandForTaskWithoutGrid)
        {
            _keyMap.Add(key, delegate (CheckKeyContext checkKeyContext)
                                 {
                                     KeyContextResultClass result = new KeyContextResultClass(commandForTaskWithGrid, commandForTaskWithoutGrid);
                                     checkKeyContext(result);
                                     return result.GetResult();
                                 });
        }

        class KeyContextResultClass : KeyContextResult
        {
            Command _commandForTaskWithRowNavigationControl;
            Command _commandForTaskWithoutRowNavigationControl;
            Command _result = null;

            public KeyContextResultClass(Command commandForTaskWithRowNavigationControl, Command commandForTaskWithoutRowNavigationControl)
            {
                _commandForTaskWithRowNavigationControl = commandForTaskWithRowNavigationControl;
                _commandForTaskWithoutRowNavigationControl = commandForTaskWithoutRowNavigationControl;
                _result = _commandForTaskWithoutRowNavigationControl;
            }

            public void HasRowNavigationControl()
            {
                _result = _commandForTaskWithRowNavigationControl;
            }

            public void TextBoxEditing()
            {
            }

            public void RightToLeftForm()
            {
            }

            public void HasAcceptButton()
            {
            }

            public Command GetResult()
            {
                return _result;
            }
        }

        class CheckAcceptButtonExists : KeyContextResult
        {
            public bool Result;
            public void HasRowNavigationControl()
            {
            }

            public void TextBoxEditing()
            {
            }

            public void RightToLeftForm()
            {
            }

            public void HasAcceptButton()
            {
                Result = true;
            }
        }
        static void AddKeyMappingWithCheck(Keys key, Func<KeyCheckResultClass2, Command> check)
        {
            _keyMap.Add(key,
                delegate (CheckKeyContext checkKeyContext)
                {
                    var c = new KeyCheckResultClass2();
                    checkKeyContext(c);
                    return check(c);
                });
        }

        class KeyCheckResultClass2 : KeyContextResult
        {
            bool _editing = false;
            bool _rightToLeft = false;
            public void HasRowNavigationControl()
            {
            }

            public void TextBoxEditing()
            {
                _editing = true;
            }

            public void RightToLeftForm()
            {
                _rightToLeft = true;
            }

            public void HasAcceptButton()
            {
            }

            public bool Editing { get { return _editing; } }
            public bool RightToLeft { get { return _rightToLeft; } }
        }

        static Dictionary<string, Command> _actionsByName = new Dictionary<string, Command>();
        static List<Command> _actions = new List<Command>();


        bool _isRepeatedInMultiSelection;
        Command(string actionName, bool defaultEnabled, bool isRepeatedInMultiSelection, bool bindEnanabledResume)
            : this(defaultEnabled, isRepeatedInMultiSelection, bindEnanabledResume)
        {
            _actionName = actionName;
            _actionsByName.Add(actionName, this);
            _actions.Add(this);

        }
        internal Command()
            : this(true, false, false)
        {

        }

        protected Command(bool defaultEnabled)
            : this()
        {
            _defaultEnabled = defaultEnabled;
        }

        bool _bindEnabledToResume;
        bool _ignoreIfUnhandledWithinBusinessProcess;
        Command(bool defaultEnabled, bool isRepeatedInMultiSelection, bool bindEnabledToResume)
        {
            _defaultEnabled = defaultEnabled;
            _isRepeatedInMultiSelection = isRepeatedInMultiSelection;
            _bindEnabledToResume = bindEnabledToResume;
        }

        internal void OnUIFlushed()
        {
            var setShortcutKeys = _setShortcutKeys.Value;
            if (setShortcutKeys.Count > 0)
            {
                setShortcutKeys.ForEach(action => action());
                setShortcutKeys.Clear();
            }
            if (_bindEnabledToResume) UpdateUI(false);
        }
        object _suspendEnabledReference = new object();
        void UpdateUI(bool refresh)
        {
            if (!refresh)
            {
                var x = Firefly.Box.Context.Current[_suspendEnabledReference] as Bool;
                if (x == __enabled) return;
            }

            if (EnabledChanged != null)
                EnabledChanged();

            var e = __enabled;
            Context.Current.InvokeUICommand(() => _boundMenuItems.Value.ForEach(item => item.Enabled = e));
            Firefly.Box.Context.Current[_suspendEnabledReference] = (Bool)__enabled;
        }

        internal protected virtual bool AllowParentViewAccordingToHandlerContext()
        {
            return true;
        }

        public void RefreshBoundMenus()
        {
            UpdateUI(true);
        }

        public override string ToString()
        {
            return (Text)this;
        }

        object _enabledReference = new object();
        bool __enabled
        {
            get
            {
                Bool x = Firefly.Box.Context.Current[_enabledReference] as Bool;
                if (x == null)
                {
                    x = _defaultEnabled;
                    Firefly.Box.Context.Current[_enabledReference] = x;
                    return x;
                }
                return x;
            }
            set
            {
                Firefly.Box.Context.Current[_enabledReference] = (Bool)value;
            }
        }

        /// <summary>
        /// Creates an expression listener to be used by the <see cref="HandlerCollection.Add(CommandBase)"/>
        /// </summary>
        /// <param name="condition">the condition expression</param>
        /// <returns>A <see cref="CommandBase"/> that is used by the <see cref="HandlerCollection.Add(CommandBase)"/></returns>
        /// <remarks>Whenever the <par_0/> evaluates to true, the handler's <see cref="Handler.Invokes"/> event will be raised</remarks>
        public static Command Expression(Func<bool> condition)
        {
            return new ExpressionTrigger(condition);
        }
        class ExpressionTrigger : Command
        {
            Func<bool> _condition;

            public ExpressionTrigger(Func<bool> condition)
            {
                _condition = condition;
            }

            internal override void CheckTriggerApplies(Trigger trigger, bool ignoredEnabled, bool includeExpressions, RunListener runThis)
            {
                if (includeExpressions && _condition()) runThis(action1 => { }, action => action());
            }

            internal override void DefaultAction(EventHandler handler, CommandInvokationStuff stuff, Action defaultAction)
            {

            }

            internal override KeyCombination GetKeys()
            {
                return null;
            }



            internal override void ApplyTimerAndExpressionEvents(Action command, Func<bool> condition, Action<CustomCommand, Action> runCustomCommand)
            {
                if (condition() && _condition())
                    command();
            }

            internal override void ApplyExpressionEvents(Action action, Func<bool> condition, Action<CustomCommand, Action> runCustomCommand)
            {
                if (condition() && _condition()) action();
            }

            public override string ToString()
            {
                return "ExpressionTrigger";//don't change - used in external code
            }
        }

        internal class TimerTrigger : Command
        {
            int _seconds;
            long _lastRunTime = DateTime.Now.Ticks / 10000000;
            public TimerTrigger(int seconds)
            {
                _seconds = seconds;
            }

            internal override void CheckTriggerApplies(Trigger trigger, bool ignoredEnabled, bool includeExpressions, RunListener runThis)
            {

            }

            internal override void DefaultAction(EventHandler handler, CommandInvokationStuff stuff, Action defaultAction)
            {

            }

            internal override KeyCombination GetKeys()
            {
                return null;
            }



            internal override void ApplyTimerAndExpressionEvents(Action command, Func<bool> condition, Action<CustomCommand, Action> runCustomCommand)
            {
                var now = DateTime.Now.Ticks / 10000000;
                if (now - _lastRunTime >= _seconds)
                {
                    _lastRunTime = now;
                    if (condition())
                        command();
                }
            }
            internal void SetLastRunTime(DateTime t)
            {
                _lastRunTime = t.Ticks / 10000000;
            }
            public override string ToString()
            {
                return "TimerTrigger " + new Time(_seconds).ToString("HH:MM:SS").ToString();// _seconds.ToString();//don't change - used in external code
            }
        }

        /// <summary>
        /// Creates an time based listener to be used by the <see cref="HandlerCollection.Add(CommandBase)"/>
        /// </summary>
        /// <param name="seconds">the interval in seconds</param>
        /// <returns>A <see cref="CommandBase"/> that is used by the <see cref="HandlerCollection.Add(CommandBase)"/></returns>
        /// <remarks>
        /// When ever the interval declared in the <par_0/> parameter is reached, the handler's <see cref="Handler.Invokes"/> event will be raised
        /// </remarks>
        public static Command CreateTimer(int seconds)
        {
            return new TimerTrigger(seconds);
        }

        #region CallStack
        #region TreeView Commands
        /// <summary>
        /// Occurs when a <see cref="UI.TreeView"/> node is expanded
        /// </summary>
        public static readonly Command ExpandTreeNode = CreateInternalCommand("ExpandTreeNode", true);
        /// <summary>
        /// Occurs when a <see cref="UI.TreeView"/> node is collapsed
        /// </summary>
        public static readonly Command CollapseTreeNode = CreateInternalCommand("CollapseTreeNode", true);

        /// <summary>
        /// Inserts a new row as a child of the current row in a <see cref="UI.TreeView"/>
        /// </summary>
        public static readonly Command InsertChildNode = CreateInternalCommand("InsertChildNode", true);

        /// <summary>
        /// Selects the first child node of the current row in a <see cref="UI.TreeView"/>
        /// </summary>
        public static readonly Command GoToFirstChildNode = CreateInternalCommand("GoToFirstChildNode", true);

        /// <summary>
        /// Begins editing the caption of the currently selected <see cref="UI.TreeView"/> node
        /// </summary>
        public static readonly Command BeginEditingTreeNodeCaption = CreateInternalCommand("BeginEditingTreeNodeCaption", true);

        public static readonly Command CollapseAllTreeNodes = CreateInternalCommand("CollapseAllTreeNodes", true);

        #endregion

        #region control
        /// <summary>
        /// Happens after the <see cref="Firefly.Box.UI.Advanced.ControlBase.MouseUp"/> event
        /// </summary>
        public static readonly Command Click = CreateInternalCommand2("Click", true, true);


        public static readonly Command GridColumnClick = CreateInternalCommand("ColumnClick", true);
        /// <summary>
        /// Happens after the <see cref="Firefly.Box.UI.Advanced.ControlBase.DoubleClick"/> event
        /// </summary>
        public static readonly Command DoubleClick = CreateInternalCommand("DoubleClick", true);
        public static readonly Command ControlValueChanged = CreateInternalCommand("ControlValueChanged", true);
        /// <summary>
        /// Happens after the <see cref="Firefly.Box.UI.Advanced.ControlBase.MouseEnter"/> event
        /// </summary>
        public static readonly Command MouseEnter = CreateInternalCommand("MouseEnter", true);

        /// <summary>
        /// Happens after the <see cref="Firefly.Box.UI.Advanced.ControlBase.MouseLeave"/> event
        /// </summary>
        public static readonly Command MouseLeave = CreateInternalCommand("MouseLeave", true);
        /// <summary>
        /// Happens when the mouse is down and before the navigation to the clicked control. 
        /// </summary>
        /// <remarks>
        /// By handling this <see cref="Command"/> with <see cref="HandlerInvokeEventArgs.Handled"/> false, the clicked control will not get focus.
        /// </remarks>
        public static readonly Command BeforeControlClick = CreateInternalCommand("BeforeControlClick", true);  //check
        /// <summary>
        /// Happens when the mouse is down and before the navigation to the clicked window. /// 
        /// </summary>
        /// <remarks>
        /// By handling this <see cref="Command"/> with <see cref="HandlerInvokeEventArgs.Handled"/> false, the clicked window will not get focus.
        /// </remarks>
        public static readonly Command BeforeWindowClick = CreateInternalCommand("BeforeWindowClick", true);  //check

        public static readonly Command WindowResize = CreateInternalCommand("WindowResize", true);
        public static readonly Command WindowMove = CreateInternalCommand("WindowMove", true);
        /// <summary>
        /// Copies the value of a column in a new row, from the previous row.
        /// </summary>
        public static readonly Command SetFocusedControlValueSameAsInPreviousRow = CreateInternalCommand("SetFocusedControlValueSameAsInPreviousRow", false);

        public static readonly Command DragStart = new Command("DragStart", true, true, true);
        public static readonly Command DragDrop = CreateInternalCommand("DragDrop", true);

        public static readonly Command ButtonClick = CreateInternalCommand("ButtonClick", true);
        public static readonly Command AcceptButtonClick = CreateInternalCommand("AcceptButtonClick", true);

        #region TextBox
        /// <summary>
        /// Places the cursor after the last character of a textbox
        /// </summary>
        public static readonly Command PlaceCursorAtEndOfTextBox = CreateInternalCommand("PlaceCursorAtEndOfTextBox", false);

        /// <summary>
        /// Places the cursor before the first character of a textbox
        /// </summary>
        public static readonly Command PlaceCursorAtStartOfTextBox = CreateInternalCommand("PlaceCursorAtStartOfTextBox", false);

        /// <summary>
        /// Places the cursor before the first character of the current line in a multiline textbox
        /// </summary>
        public static readonly Command PlaceCursorAtStartOfLine = CreateInternalCommand("PlaceCursorAtStartOfLine", false);

        /// <summary>
        /// Places the cursor after the last character of the current line in a multiline textbox
        /// </summary>
        public static readonly Command PlaceCursorAtEndOfLine = CreateInternalCommand("PlaceCursorAtEndOfLine", false);


        /// <summary>
        /// Places the cursor after the next character of a textbox
        /// </summary>
        public static readonly Command PlaceCursorAfterNextCharacter = CreateInternalCommand("PlaceCursorAfterNextCharacter", false);
        /// <summary>
        /// Places the cursor before the previous character of a textbox
        /// </summary>
        public static readonly Command PlaceCursorBeforePreviousCharacter = CreateInternalCommand("PlaceCursorBeforePreviousCharacter", false);

        /// <summary>
        /// Places the cursor before the next word of a textbox
        /// </summary>
        public static readonly Command PlaceCursorBeforeNextWord = CreateInternalCommand("PlaceCursorBeforeNextWord", false);
        /// <summary>
        /// Places the cursor before the current word of a textbox
        /// </summary>
        public static readonly Command PlaceCursorBeforeWord = CreateInternalCommand("PlaceCursorBeforeWord", false);

        /// <summary>
        /// Selects the following character of a textbox
        /// </summary>
        public static readonly Command SelectNextCharacter = CreateInternalCommand("SelectNextCharacter", false);

        public static readonly Command SelectPreviousCharacter = CreateInternalCommand("SelectPreviousCharacter", false);

        /// <summary>
        /// Selects all characters of a textbox until the current carret position
        /// </summary>
        public static readonly Command SelectToFirstCharacter = CreateInternalCommand("SelectToFirstCharacter", false);

        /// <summary>
        /// Selects all characters of a textbox from the current carret position until the last character
        /// </summary>
        public static readonly Command SelectToLastCharacter = CreateInternalCommand("SelectToLastCharacter", false);

        /// <summary>
        /// Deletes the following character of a textbox
        /// </summary>
        public static readonly Command DeleteNextCharacter = CreateInternalCommand("DeleteNextCharacter", false);

        public static readonly Command DeletePreviousCharacter = CreateInternalCommand("DeletePreviousCharacter", false);

        public static readonly Command PlaceCursorAtNextLineInMultiline = CreateInternalCommand("PlaceCursorAtNextLineInMultiline", false);
        public static readonly Command PlaceCursorAtPreviousLineInMultiline = CreateInternalCommand("PlaceCursorAtPreviousLineInMultiline", false);
        public static readonly Command InsertNewLineInMultiline = CreateInternalCommand("InsertNewLineInMultiline", false);

        /*
        
        [ShouldBePublic] public static readonly Action PlaceCursorAtBeginningOfLine = new Action("PlaceCursorAtBeginningOfLine");
        [ShouldBePublic] public static readonly Action NewLine = new Action("NewLine");
        */
        /// <summary>
        /// Returns the data in the control to the state it was before the control was entered
        /// </summary>
        public static readonly Command UndoEditing = CreateInternalCommand("UndoEditing", false);
        /// <summary>
        /// Performs copy
        /// </summary>
        public static readonly Command Copy = CreateInternalCommand("Copy", false);
        /// <summary>
        /// Performs Paste
        /// </summary>
        public static readonly Command Paste = CreateInternalCommand("Paste", false);
        /// <summary>
        /// Performs Cut
        /// </summary>
        public static readonly Command Cut = CreateInternalCommand("Cut", false);
        /// <summary>
        /// Selects all the characters in a textbox
        /// </summary>
        public static readonly Command SelectAll = CreateInternalCommand("SelectAll", false);
        /// <summary>
        /// Displays a small form enabling the user to edit the textbox with more room.
        /// </summary>
        public static readonly Command ExpandTextBox = new Command("ExpandTextBox", false, true, true);

        public static readonly Command AlignRichTextBoxLeft = CreateInternalCommand("AlignRichTextBoxLeft", true);
        public static readonly Command AlignRichTextBoxRight = CreateInternalCommand("AlignRichTextBoxRight", true);
        public static readonly Command AlignRichTextBoxCenter = CreateInternalCommand("AlignRichTextBoxCenter", true);
        public static readonly Command ToggleRichTextBoxBullet = CreateInternalCommand("ToggleRichTextBoxBullet", true);
        public static readonly Command ChangeColor = CreateInternalCommand("ChangeColor", true);
        public static readonly Command ChangeFont = CreateInternalCommand("ChangeFont", true);
        public static readonly Command Indent = CreateInternalCommand("Indent", true);
        #endregion

        public static readonly Command Help = CreateInternalCommand("Help", true);
        public static readonly Command ShowContextMenu = CreateInternalCommand("ShowContextMenu", true);

        #endregion
        #region row and control Navigation
        /// <summary>
        /// Moves the cursor to the first row that fits the <see cref="UIController.Where"/>
        /// </summary>
        public static readonly Command GoToFirstRow = CreateInternalCommand("GoToFirstRow", false);
        /// <summary>
        /// Navigates to the first control acording to the <see cref="Firefly.Box.UI.Advanced.ControlBase.TabIndex"/>
        /// </summary>
        public static readonly Command GoToFirstControl = CreateInternalCommand("GoToFirstControl", false);
        /// <summary>
        /// Inserts a new row after the currently parked row
        /// </summary>
        public static readonly Command InsertRow = CreateInternalCommand("InsertRow", false);
        /// <summary>
        /// Deletes the current parked row
        /// </summary>
        /// <MYEXAMPLE code="DemoRaiseDelete">Raising and handling of delete command</MYEXAMPLE>
        public static readonly Command DeleteRow = new Command("DeleteRow", false, true, true);
        /// <summary>
        /// Moves the cursor to the last row that fits the <see cref="UIController.Where"/>
        /// </summary>
        public static readonly Command GoToLastRow = CreateInternalCommand("GoToLastRow", false);
        /// <summary>
        /// Navigates to the last control acording to the <see cref="Firefly.Box.UI.Advanced.ControlBase.TabIndex"/>
        /// </summary>
        public static readonly Command GoToLastControl = CreateInternalCommand("GoToLastControl", false);
        /// <summary>
        /// Navigates to the next control acording to the <see cref="Firefly.Box.UI.Advanced.ControlBase.TabIndex"/>
        /// </summary>
        public static readonly Command GoToNextControl = CreateInternalCommand("GoToNextControl", true);
        /// <summary>
        /// Moves the cursor to the next row that fits the <see cref="UIController.Where"/>
        /// </summary>
        public static readonly Command GoToNextRow = CreateInternalCommand("GoToNextRow", false);
        /// <summary>
        /// Moves the cursor to the last row on the grid. If already parked on that row, advances to view by the number of visible rows on the grid
        /// </summary>
        public static readonly Command GoToNextPage = CreateInternalCommand("GoToNextPage", false);
        /// <summary>
        /// Navigates to the previous control acording to the <see cref="Firefly.Box.UI.Advanced.ControlBase.TabIndex"/>
        /// </summary>
        public static readonly Command GoToPreviousControl = CreateInternalCommand("GoToPreviousControl", false);
        /// <summary>
        /// Moves the cursor to the previous row that fits the <see cref="UIController.Where"/>
        /// </summary>
        public static readonly Command GoToPreviousRow = CreateInternalCommand("PreviousRow", false);
        /// <summary>
        /// Moves the cursor to the first row on the grid. If already parked on that row, advances to view by the number of visible rows on the grid
        /// </summary>
        public static readonly Command GoToPreviousPage = CreateInternalCommand("GoToPreviousPage", false);

        public static readonly Command MultiSelectToNextRow = CreateInternalCommand("MultiSelectToNextRow", false);
        public static readonly Command MultiSelectToPreviousRow = CreateInternalCommand("MultiSelectToPreviousRow", false);
        public static readonly Command MultiSelectToNextPage = CreateInternalCommand("MultiSelectToNextPage", false);
        public static readonly Command MultiSelectToPreviousPage = CreateInternalCommand("MultiSelectToPreviousPage", false);
        public static readonly Command ToggleCurrentRowMultiSelection = CreateInternalCommand("MultiSelectCurrentRow", false);
        public static readonly Command GoToNextRowWhileMultiSelecting = CreateInternalCommand("GoToNextRowWhileMultiSelecting", false);
        public static readonly Command GoToPreviousRowWhileMultiSelecting = CreateInternalCommand("GoToPreviousRowWhileMultiSelecting", false);
        public static readonly Command GoToNextPageWhileMultiSelecting = CreateInternalCommand("GoToNextPageWhileMultiSelecting", false);
        public static readonly Command GoToPreviousPageWhileMultiSelecting = CreateInternalCommand("GoToPreviousPageWhileMultiSelecting", false);
        public static readonly Command GoToFirstRowWhileMultiSelecting = CreateInternalCommand("GoToFirstRowWhileMultiSelecting", false);
        public static readonly Command GoToLastRowWhileMultiSelecting = CreateInternalCommand("GoToLastRowWhileMultiSelecting", false);
        public static readonly Command MultiSelectAllRows = CreateInternalCommand("MultiSelectAllRows", false);
        public static readonly Command CancelMultiSelection = CreateInternalCommand("CancelMultiSelection", false);

        public static readonly Command GoToBottomGridRow = CreateInternalCommand("GoToBottomGridRow", false);
        public static readonly Command GoToTopGridRow = CreateInternalCommand("GoToTopGridRow", false);

        #endregion
        #region userBehaviour
        /// <summary>
        /// Undo all the changes performed to the current row, since it was loaded.
        /// </summary>
        /// <remark>
        /// After the event, the row will then re enter performing the <see cref="Firefly.Box.UIController.EnterRow"/> event
        /// </remark>
        public static readonly Command UndoChangesInRow = CreateInternalCommand("Cancel", false);
        /// <summary>
        /// Ends the task
        /// </summary>
        public static readonly Command Exit = CreateInternalCommand("ExitTask", true);
        /// <summary>
        /// The user tries to close the form
        /// </summary>
        public static readonly Command CloseForm = CreateInternalCommand("CloseForm", false);
        /// <summary>
        /// Undo all the changes and ends the task. 
        /// </summary>
        /// <remarks>
        /// Similar to raisung the <see cref="UndoChangesInRow"/> <see cref="Command"/> and then the <see cref="Exit"/> <see cref="Command"/>. 
        /// The only deference is that the <see cref="UIController.EnterRow"/> event will not happen between the undo, and the exit.
        /// </remarks>
        public static readonly Command UndoChangesInRowAndExit = CreateInternalCommand("UndoChangesInRowAndExitTask", false);
        /// <summary>
        /// Sets the value of the currently edited control to null.
        /// </summary>
        public static readonly Command SetFocusedControlValueToNull = CreateInternalCommand("SetFocusedControlValueToNull", false);
        /// <summary>
        /// Used to display additional data on a certain control, or to display a selection list. 
        /// </summary>
        /// <remarks>
        /// Triggered by the keyboard shortcut or double clicking a control.
        /// </remarks>
        /// <seealso cref="ColumnBase.Expand"/>
        /// <seealso cref="FlowMode.ExpandAfter"/>
        /// <seealso cref="FlowMode.ExpandBefore"/>
        public static readonly Command Expand = new Command("Expand", false, true, true) { _ignoreIfUnhandledWithinBusinessProcess = true };
        /// <summary>
        /// Exit all open tasks and terminate the application.
        /// </summary>
        public static readonly Command ExitApplication = CreateInternalCommand("ExitApplication", true);
        #endregion

        #region taskFlow
        /// <summary>
        /// Switches the current Activity to <see cref="Activities.Insert"/>
        /// </summary>
        /// <MYEXAMPLE code="DemoSwitchActivities">Switch Activities</MYEXAMPLE>
        public static readonly Command SwitchToInsertActivity = CreateInternalCommand1("SwitchToInsertActivity", true);
        /// <summary>
        /// Switches the current Activity to <see cref="Activities.Browse"/>
        /// </summary>
        /// <MYEXAMPLE code="DemoSwitchActivities">Switch Activities</MYEXAMPLE>
        public static readonly Command SwitchToBrowseActivity = CreateInternalCommand1("SwitchToBrowseActivity", true);

        /// <summary>
        /// Switches the current Activity to <see cref="Activities.Update"/>
        /// </summary>
        /// <MYEXAMPLE code="DemoSwitchActivities">Switch Activities</MYEXAMPLE>
        public static readonly Command SwitchToUpdateActivity = CreateInternalCommand1("SwitchToUpdateActivity", true);
        /// <summary>
        /// Saves the current row to the database
        /// </summary>
        public static readonly Command SaveCurrentRow = CreateInternalCommand1("SaveCurrentRow", true);
        [Doc.DocSelect]
        public static readonly Command Select = new Command("Select", false, true, true) { _ignoreIfUnhandledWithinBusinessProcess = true };
        /// <summary>
        /// Causes the Form to invalidate, and it's entire content redrawn.
        /// </summary>
        public static readonly Command RepaintForm = CreateInternalCommand("RepaintForm", false);

        public static readonly Command RefreshSubForm = CreateInternalCommand1("RefreshSubForm", true);
        /// <summary>
        /// Reload the data of the task from the database.
        /// </summary>
        /// <remarks> This action can accept parameters when raised by the <see cref="UIController.Raise(Command ,  object[] )"/> method.
        /// The Only parameter is of type <see cref="Number"/>.<br/>
        /// It's allowed values are:
        /// <list type="table">
        /// <listheader>
        /// <term>Value</term>
        /// <description>Behaviour</description>
        /// </listheader>
        /// <item><term>1</term><description> Reload data and park on row according to the filter in  <see cref="UIController.StartOnRowWhere"/>.</description></item>
        /// <item><term>2</term><description> Reload data and park to the first row.</description></item>
        /// <item><term>Default</term><description> Reload data and park on current row.</description></item>
        /// </list>
        /// </remarks>
        /// <MYEXAMPLE code="DemoReloadData">Reload data behaviour</MYEXAMPLE>
        public static readonly Command ReloadData = CreateInternalCommand1("ReloadData", true);

        public static readonly Command NoData = CreateInternalCommand("NoData", true);
        /// <summary>
        /// Reloads all the rows displayed on the current form.
        /// </summary>
        /// <MyExample code="DocReloadDisplayDataAfterLeaveRow" pubs="Y" UITools = "Y"></MyExample>
        public static readonly Command RefreshDisplayedData = CreateInternalCommand1("ReloadDisplayedData", true);

        //public static readonly Action FindNextRow = new Action("FindNextRow");
        // public static readonly Action FindRow = new Action("FindRow");
        /// <summary>
        /// Selects the next tab page of a <see cref="Firefly.Box.UI.TabControl"/> that is on the current Form
        /// </summary>
        public static readonly Command SelectNextTabPage = CreateInternalCommand("SelectNextTabPage", false);
        /// <summary>
        /// Selects the previous tab page of a <see cref="Firefly.Box.UI.TabControl"/> that is on the current Form
        /// </summary>
        public static readonly Command SelectPreviousTabPage = CreateInternalCommand("SelectPreviousTabPage", false);


        #endregion

        #endregion

        internal virtual Command _GetCommandFromKeys(Action<KeyContextResult> checkKeyContext)
        {
            return this;
        }

        internal virtual void DefaultAction(EventHandler handler, CommandInvokationStuff stuff, Action defaultAction)
        {
            if (__enabled)
                handler.Handle(this, stuff, defaultAction);
            else
                defaultAction();
        }
        internal virtual bool IsRepeatedInMultiSelection(CheckKeyContext checkKeyContext)
        {
            return _isRepeatedInMultiSelection;
        }

        internal virtual KeyCombination GetKeys()
        {
            return null;
        }

        /// <summary>
        /// Gets a value indicating whether the <Type/> is Enabled.
        /// </summary>
        public bool Enabled
        {
            get { return __enabled; }
            set
            {
                if (__enabled == value)
                    return;
                __enabled = value;
                if (!_bindEnabledToResume) UpdateUI(false);
            }
        }
        /// <summary>
        /// Occurs when the <see cref="Enabled"/> property has changed.
        /// </summary>
        public event Action EnabledChanged;

        /// <summary>
        /// The <see cref="Command"/> Name
        /// </summary>
        public string Name
        {
            get { return _actionName; }
            set { _actionName = value; }
        }

        internal virtual void CheckTriggerApplies(Trigger trigger, bool ignoredEnabled, bool includeExpressions, RunListener runThis)
        {
            if (!ignoredEnabled && !Enabled)
                return;

            _CheckIfTriggerApplies(trigger, ignoredEnabled, runThis);
        }

        internal void _CheckIfTriggerApplies(Trigger trigger, bool ignoredEnabled, RunListener runThis)
        {
            bool done = false;
            trigger.DoOnCommand(
                delegate (Command obj)
                {
                    if (obj.Equals(this))
                    {
                        runThis(action1 => action1(this), action => action());
                        done = true;
                    }
                });
            if (!done)
            {
                trigger.TranslateKey(this,
                                     delegate (Command newAction)
                                     {
                                         runThis(action1 => action1(this),
                                                 delegate (Action cmd)
                                                 {
                                                     newAction.CheckTriggerApplies(trigger, ignoredEnabled, false,
                                                                                   delegate (Action<Action<Command>> switchCommand, RunWithinContext runWithContext1)
                                                                                   {
                                                                                       runWithContext1(cmd);
                                                                                   });
                                                 });
                                     });
            }
        }

        internal virtual void ApplyTimerAndExpressionEvents(Action command, Func<bool> condition, Action<CustomCommand, Action> runCustomCommand)
        {

        }
        internal virtual void SendCustomCommandByNameTo(string name, Action<CustomCommand> action)
        {

        }
        internal virtual bool MatchesKey(string key)
        {
            return false;
        }
        internal virtual bool BelongsTo(ModuleController app)
        {
            return false;
        }


        /// <summary>
        /// Returns a <see cref="Command"/> that matches the <paramref name="commandName"/>
        /// If none is found, return null.
        /// </summary>
        /// <param name="commandName">The command name</param>
        /// <returns>The found command</returns>
        internal static Command FindCommandByName(string commandName)
        {
            Command result;
            if (_actionsByName.TryGetValue(commandName, out result))
            {
                return result;
            }
            return null;
        }

        class KeyMap
        {
            interface Node
            {
                Command GetCommand(CheckKeyContext checkKeyContext);
                bool IsCommand(Command command);
                bool MatchKeyWithSubsequentCommand();
            }

            class CommandNode : Node
            {
                Command _command;
                bool _matchKeyWithSubsequentCommand;

                public CommandNode(Command command, bool matchKeyWithSubsequentCommand)
                {
                    _command = command;
                    _matchKeyWithSubsequentCommand = matchKeyWithSubsequentCommand;
                }

                public Command GetCommand(CheckKeyContext checkKeyContext)
                {
                    return _command;
                }

                public bool IsCommand(Command command)
                {
                    return _command.Equals(command);
                }

                public bool MatchKeyWithSubsequentCommand()
                {
                    return _matchKeyWithSubsequentCommand;
                }
            }
            class GetActionNode : Node
            {
                GetAction _getAction;
                bool _matchKeyWithSubsequentCommand;

                public GetActionNode(GetAction getAction, bool matchKeyWithSubsequentCommand)
                {
                    _getAction = getAction;
                    _matchKeyWithSubsequentCommand = matchKeyWithSubsequentCommand;
                }

                public Command GetCommand(CheckKeyContext checkKeyContext)
                {
                    return _getAction(checkKeyContext);
                }

                public bool IsCommand(Command command)
                {
                    return false;
                }

                public bool MatchKeyWithSubsequentCommand()
                {
                    return _matchKeyWithSubsequentCommand;
                }
            }


            Dictionary<Keys, List<Node>> _map = new Dictionary<Keys, List<Node>>();
            public void Add(Keys keys, GetAction getAction, bool matchKeyWithSubsequentCommand = true)
            {
                Add(keys, new GetActionNode(getAction, matchKeyWithSubsequentCommand));
            }

            void Add(Keys keys, Node node)
            {
                lock (this)
                {
                    List<Node> actionList;
                    if (!_map.TryGetValue(keys, out actionList))
                    {
                        actionList = new List<Node>();
                        _map.Add(keys, actionList);
                    }
                    actionList.Add(node);
                }
            }
            public bool DoesKeyMatchAction(Keys keys, Command command, CheckKeyContext checkKeyContext)
            {
                List<Node> actionList;
                if (_map.TryGetValue(keys, out actionList))
                {
                    foreach (var node in actionList)
                    {
                        var cmd = node.GetCommand(checkKeyContext);
                        if (cmd != null && cmd.__enabled)
                        {
                            if (command.Equals(cmd)) return true;
                            if (!node.MatchKeyWithSubsequentCommand()) return false;
                        }
                    }
                }
                return false;
            }

            public Command GetActionFor(Keys keys, CheckKeyContext checkKeyContext)
            {
                List<Node> actionList;
                if (_map.TryGetValue(keys, out actionList))
                {
                    foreach (var node in actionList)
                    {
                        var cmd = node.GetCommand(checkKeyContext);
                        if (cmd != null && cmd.__enabled)
                        {
                            return cmd;
                        }
                    }
                }
                return null;
            }

            public void Add(Keys keys, Command command, bool matchKeyWithSubsequentCommand = true)
            {
                Add(keys, new CommandNode(command, matchKeyWithSubsequentCommand));
            }

            public void Remove(Keys keys, Command command)
            {
                List<Node> actionList;
                lock (this)
                {
                    if (_map.TryGetValue(keys, out actionList))
                        actionList.RemoveAll(node => node.IsCommand(command));
                }
            }


        }

        static KeyMap _keyMap = new KeyMap();

        Keys _mappedKey = Keys.None;

        internal static bool DoesKeyMatchAction(Keys keys, Command command, CheckKeyContext checkKeyContext)
        {
            return _keyMap.DoesKeyMatchAction(keys, command, checkKeyContext);
        }

        internal static Command GetActionFor(Keys keys, CheckKeyContext checkKeyContext)
        {
            return _keyMap.GetActionFor(keys, checkKeyContext);
        }

        internal static void ForEach(System.Action<Command> doOnAction)
        {
            foreach (Command value in _actions)
                doOnAction(value);
        }

        bool _defaultEnabled;

        public override int GetHashCode()
        {
            return _actionName != null ? _actionName.GetHashCode() : base.GetHashCode();
        }

        class BindMenuItemDoc : Doc.DocumentationAttribute
        {
            public override void DoDocumentMember(Firefly.Box.Doc.DocumentItem item)
            {
                item.SetSummary("Used to bind between the <Type/> and a <par_0/>.");
                item.AddRemark("This method binds the Key shortcut and the <par_0/> Enabled property");
            }
        }
        [BindMenuItemDoc]
        public void BindMenuItem(ToolStripButton menuItem, params object[] args)
        {
            BindToolStripItem(menuItem, args);
        }
        public void UnbindMenuItem(ToolStripItem item)
        {
            var x = _boundMenuItems.Value.IndexOf(item);
            if (x >= 0)
                _boundMenuItems.Value.RemoveAt(x);
        }

        ContextStatic<List<Action>> _setShortcutKeys = new ContextStatic<List<Action>>(() => new List<Action>());
        public void BindMenuItem(ToolStripMenuItem menuItem, params object[] args)
        {
            Keys keysForDisplayString = Keys.None;

            Action setShortcutKeys = null;
            switch (_mappedKey)
            {
                case Keys.End:
                case Keys.Escape:
                case Keys.None:
                    break;
                default:
                    keysForDisplayString = _mappedKey;
                    break;
            }
            if (keysForDisplayString == Keys.None)
            {
                if (_additionalShortcuts.Length > 0)
                    keysForDisplayString = _additionalShortcuts[0];
                else
                    keysForDisplayString = _shortcutKeysForDisplay;
            }
            if (keysForDisplayString != Keys.None)
            {
                setShortcutKeys =
                    () => Context.Current.InvokeUICommand(
                        () =>
                        {
                            try
                            {
                                menuItem.ShortcutKeyDisplayString = System.ComponentModel.TypeDescriptor.GetConverter(typeof(Keys)).ConvertToString(keysForDisplayString);
                            }
                            catch (ArgumentException)
                            {
                            }
                        });
                if (_bindEnabledToResume)
                    _setShortcutKeys.Value.Add(setShortcutKeys);
                else setShortcutKeys();
            }
            BindToolStripItem(menuItem, args);
        }

        ContextStatic<List<ToolStripItem>> _boundMenuItems = new ContextStatic<List<ToolStripItem>>(() => new List<ToolStripItem>());

        void BindToolStripItem(ToolStripItem item, params object[] untypedArgs)
        {
            if (item == null)
                return;
            _boundMenuItems.Value.Add(item);
            item.Disposed += delegate { UnbindMenuItem(item); };
            item.Enabled = __enabled;

            item.Click +=
                (sender, args) =>
                { //workarround bug introduced by microsoft to windows forms menu in .net 4.5 and affects all applications built in .net 4 that are run on machines that installed .net 4.5
                    // when the bug will be fixed, the first if will return false, and the workarround will cease to exist.
                    {
                        if (
                            (bool)
                            System.Reflection.Assembly.GetAssembly(typeof(System.Windows.Forms.ToolStripManager)).
                                GetType(
                                    "System.Windows.Forms.ToolStripManager+ModalMenuFilter").GetProperty(
                                        "InMenuMode",
                                        System.Reflection.BindingFlags.NonPublic |
                                        System.Reflection.BindingFlags.Static).GetValue(null, new object[0]))
                            System.Reflection.Assembly.GetAssembly(typeof(System.Windows.Forms.ToolStripManager)).
                                GetType(
                                    "System.Windows.Forms.ToolStripManager+ModalMenuFilter").GetMethod(
                                        "ExitMenuMode",
                                        System.Reflection.BindingFlags.NonPublic |
                                        System.Reflection.BindingFlags.Static).Invoke(null, new object[0]);
                    }
                    Firefly.Box.UI.Form.RunInActiveLogicContext(
                        () =>
                        {
                            if (Context.Current.ActiveTasks.Count > 0)
                            {
                                var x = Context.Current.ActiveTasks[Context.Current.ActiveTasks.Count - 1];
                                {
                                    var uic = x as UIController;
                                    if (uic != null)
                                        uic.Raise(this, untypedArgs);
                                }
                                {
                                    var uic = x as BusinessProcess;
                                    if (uic != null)
                                        uic.Raise(this, untypedArgs);
                                }
                                {
                                    var uic = x as ModuleController;
                                    if (uic != null)
                                        uic.Raise(this, untypedArgs);
                                }
                            }
                        });
                };
        }

        /// <summary>
        /// Gets or sets a value indicating the shortcut key for this command.
        /// </summary>
        public Keys Shortcut
        {
            get
            {
                return _mappedKey;
            }
            set
            {
                _keyMap.Remove(_mappedKey, this);
                _mappedKey = value;
                _keyMap.Add(_mappedKey, this, false);
            }
        }


        Keys[] _additionalShortcuts = new Keys[] { };


        /// <summary>
        /// Gets or sets an array of additional shortcut keys for this command.
        /// </summary>
        public Keys[] AdditionalShortcuts
        {
            get
            {
                return _additionalShortcuts;
            }
            set
            {
                foreach (Keys shortcut in _additionalShortcuts)
                {
                    _keyMap.Remove(shortcut, this);
                }
                _additionalShortcuts = value;
                foreach (Keys shortcut in _additionalShortcuts)
                {
                    _keyMap.Add(shortcut, this, false);
                }
            }
        }

        protected virtual bool IgnoreIfUnhandledWithinBusinessProcess
        {
            get { return _ignoreIfUnhandledWithinBusinessProcess; }
        }


        public static Command InputText(string s)
        {
            return new InputTextCommand(s);
        }
        class InputTextCommand : Command
        {
            string _s;
            internal InputTextCommand(string s)
                : base(true, false, false)
            {
                _s = s;
            }
            internal override void DefaultAction(EventHandler handler, CommandInvokationStuff stuff, Action defaultAction)
            {
                try
                {
                    handler.UserAskedToPutString(_s, defaultAction);
                }
                catch
                {
                }
            }
        }

        internal virtual void ApplyExpressionEvents(Action action, Func<bool> condition, Action<CustomCommand, Action> runCustomCommand)
        {
        }

        internal virtual string GetKeyText()
        {
            return "";
        }

        internal bool GetDefaultEnabled()
        {
            return _defaultEnabled;
        }

        public void UnhandledWithinBusinessProcess(Action rerunAfterBPEnds)
        {
            if (!IgnoreIfUnhandledWithinBusinessProcess)
                rerunAfterBPEnds();
        }

        internal virtual bool WillThisCommandTriggerYou(Command command)
        {
            return command == this;
        }

        internal void WrapInvokingFromQueue(Action<Command, IControl, Action> doWhileCurrentCommandIs, Action<KeyContextResult> checkKeyContext,
            Action<string, Action> doWhileCurrentHandledKeyIs, IControl controlBase, Action action)
        {
            doWhileCurrentCommandIs(_GetCommandFromKeys(checkKeyContext), controlBase,
                () => _DoWhileCurrentHandledKeyIs(doWhileCurrentHandledKeyIs, action));
        }

        internal virtual void _DoWhileCurrentHandledKeyIs(Action<string, Action> doWhileCurrentHandledKeyIs,
            Action action)
        {
            action();
        }

        internal virtual void TranslateKey(Command ifMatchesThisCommand, Action<Command> runThis, CheckKeyContext checkKeyContext)
        {
        }

        public virtual void SendObjectColumnEventName(ColumnBase objectColumn, Action<string> doThis)
        {
        }

        Keys _shortcutKeysForDisplay = Keys.None;
    }

    delegate Command GetAction(CheckKeyContext checkKeyContext);
    delegate void CheckKeyContext(KeyContextResult result);
    interface KeyContextResult
    {
        void HasRowNavigationControl();
        void TextBoxEditing();
        void RightToLeftForm();
        void HasAcceptButton();
    }
    class ThreadSpecificValue<T>
    {
        Func<T> _factory;

        public ThreadSpecificValue(Func<T> factory)
        {
            _factory = factory;

        }




        public T ThreadValue
        {
            get
            {
                object o = Firefly.Box.Context.Current[this];
                if (o != null)
                    return (T)o;

                var x = _factory();
                Firefly.Box.Context.Current[this] = x;
                return x;

            }
            set
            {
                Firefly.Box.Context.Current[this] = value;
            }
        }
    }
    class CommandDocAttribute : DocumentationAttribute
    {
        public override void DoDocumentMember(DocumentItem item)
        {
            item.DoOnMember<Type>(a => item.SetSummary("Provides a standard set of application related commands."));
            item.AddRemark(
                "The <this/> class is the base class of all the framework commands.\n" +
                "These commands represent basic framework behavior like <m_GoToFirstControl/>\n" +
                "They can be invoked by the programmer using the Raise method.\n" +
                "The default behavior of these commands can be overridden by using the {0}.", item.CreateSee(typeof(HandlerCollection), "Add"));
            item.AddExample("Raising and handling of delete command", "DemoRaiseDelete");
        }
    }
}
