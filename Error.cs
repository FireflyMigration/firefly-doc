using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Testing;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;
 
namespace Firefly.Box  
{
    namespace Flow  
    {
        /// <summary>
        /// Thrown if the object returned from <see cref="UIController.AdvancedSettings.UseUserFlow"/> is used 
        /// before the <see cref="UIController"/> object is constructed
        /// </summary>
        public class UserFlowDisabledException : Exception { }

        /// <summary>
        /// Occurs within the <see cref="UIController"/> when non of the associated columns can be focused.
        /// 
        /// Make sure that the needed columns are selected and are attached to an <see cref="InputControlBase"/>
        /// </summary>
        /// <remarks>
        /// This exception is raised when a <see cref="UIController"/> for which the <see cref="UIController.AdvancedSettings.UseUserFlow"/> method was called,
        ///  either because no column in the column's array is associated with a control, or the control can't be focused.
        /// </remarks>
        public class NoColumnToFocusException : Exception { }
    }

    namespace Advanced
    {
        class Error
        {

            static bool _cantParkOnAnyColumnReported = false;
            static bool _cantParkOnAnyColumnDueToErrors = false;

            internal static void CantParkOnAnyColumnBecouseOfErrors()
            {
                _cantParkOnAnyColumnDueToErrors = true;
            }

            internal static void AssertCantParkOnAnyColumnBecouseOfErrors()
            {
                Should.True(_cantParkOnAnyColumnDueToErrors);
            }
            internal static void Init()
            {
                _cantParkOnAnyColumnReported = false;
                _cantParkOnAnyColumnDueToErrors = false;
            }

            internal static void AssertEmpty()
            {
                Should.False(_cantParkOnAnyColumnReported);
            }

            internal class DidNotAnticipateThis : Exception
            {
            }

            internal class NotYetImplementedException : Exception
            {
            }

            public class ShouldntHappen : Exception
            {
                public ShouldntHappen(string what, params object[] args) : base(string.Format(what, args)) { }
            }

            public static void Report(string p, params object[] args)
            {
                ReportIt(p, args);
            }
            static void ReportIt(string p, params object[] args)
            {
                return;
                System.Diagnostics.StackFrame currentMethod = new System.Diagnostics.StackTrace().GetFrame(2);
                string result = string.Format("{0} - {1} -> {2}", currentMethod.GetMethod().DeclaringType, currentMethod.GetMethod().Name, string.Format(p, args));

            }


            public static void NotYetImplemented(string text, params object[] formatArgs)
            {
                Error.ReportIt("Not Yet implemented - " + string.Format(text, formatArgs));
            }
            public static void NotYetImplemented(object o)
            {
                Error.ReportIt("Not Yet implemented - " + string.Format("{0}", o));
            }

            public static void NotYetImplemented()
            {
                Error.ReportIt("Not Yet implemented");
            }

            internal class NotSupportedException : System.NotSupportedException
            {
            }

            static object lockme = new object();
            public static void Debug(string format, params object[] formatArgs)
            {
                lock (lockme)
                {
                    using (System.IO.StreamWriter sw = new System.IO.StreamWriter(@"C:\myVSDebug.txt", true, System.Text.Encoding.GetEncoding(1255)))
                    {
                        //System.Diagnostics.StackFrame currentMethod = new System.Diagnostics.StackTrace().GetFrame(2);
                        string result = string.Format("{0} - {1} -> {2}", "", new System.Diagnostics.StackTrace().ToString(), string.Format(format, formatArgs));

                        sw.WriteLine(result);
                    }
                }
            }
        }

        /// <summary>
        /// The base class for any error that occurs during task initialization
        /// </summary>
        public abstract class TaskInitializationException : Exception
        {
            internal TaskInitializationException(string message)
                : base(message)
            {
            }
        }
        /// <summary>
        /// Occurs when an activity is set to a task that contradicts the allowed activities.
        /// </summary>
        /// <remarks>
        /// This exception is raised when a <see cref="UIController"/>'s <see cref="UIController.Activity"/> property is set to an activity that is not allowed, by the <see cref="UIController.AllowInsert"/>, <see cref="UIController.AllowUpdate"/> and <see cref="UIController.AllowBrowse"/> properties.
        /// </remarks>
        /// <seealso cref="UIController.Activity"/>
        /// <seealso cref="Activities"/>
        public class IllegalActivityException : TaskInitializationException
        {
            Activities _activity;

            public IllegalActivityException(Activities activity)
                : base(string.Format("Activity {0} is not allowed", activity))
            {
                _activity = activity;
            }
            /// <summary>
            /// The illegal activity that caused this exception.
            /// </summary>
            public Activities Activity
            {
                get { return _activity; }
            }
        }
        /// <summary>
        /// An exception that represents the need to stop the ongoing flow. 
        /// </summary>
        /// <remarks>This exception is handled within the framework and is used to stop the normal tab order flow.
        /// It is also handled within the <see cref="UIController.SavingRow"/> event both in  <see cref="UIController"/> and in <see cref="BusinessProcess"/>
        /// and results with the row not being left.
        /// </remarks>
        public class FlowAbortException : Exception
        {
            public string Title{get; private set; }

            public FlowAbortException(string message):base(message )
            {

            }

            public FlowAbortException(string message, string title) : base(message)
            {
                Title = title;
            }

            public FlowAbortException()
            {
            }

            bool _eventsCleared;
            internal void DoYourStuff()
            {
                if (_eventsCleared) return;
                Context.Current.CallStack.ClearEvents();
                _eventsCleared = true;
            }

            public void DoNotClearEvents()
            {
                _eventsCleared = true;
            }
        }
        /// <summary>
        /// Column is used outside it's allowed scope
        /// </summary>
        /// <remarks>
        /// This exception is raised when a Column that is associated with an <see cref="Entity"/> is used, in one of the following cases:
        /// <list type="bullet">
        /// <item>
        /// The column was not added to the Columns Collection.
        /// </item></list> 
        /// Posible solution - Try adding the column to the task using the Columns.<see cref="IColumnsCollection.Add"/> method.
        /// </remarks>
        public class ColumnNotAddedToColumnCollection : Exception
        {
            internal ColumnNotAddedToColumnCollection(ColumnBase column) :
                base(string.Format("{0} was not added to any controller's ColumnCollection. Did you forget Columns.Add?", column.GetColumnDescription())) { }
        }

        /// <summary>
        /// Thrown if a <see cref="Firefly.Box.UI.Form"/> containing a <see cref="TreeView"/> 
        /// is attached to a <see cref="UIController"/> which does not have its <see cref="UIController.From"/> property set
        /// </summary>
        public class FromNotSetInTreeViewTaskException : Exception { }


        public class InUIException : Exception
        {
            public InUIException()
            {
            }

            
            public InUIException(Exception innerException) : base(innerException.Message, innerException)
            {
            }
        }

        public class StartOnRowWhereErrorEventArgs
        {
            bool _repositionToFirstRow;

            public StartOnRowWhereErrorEventArgs(bool repositionToFirstRow)
            {
                _repositionToFirstRow = repositionToFirstRow;
            }

            public bool RepositionToFirstRow{get { return _repositionToFirstRow; }}
        }

        public delegate void StartOnRowWhereErrorHandler(StartOnRowWhereErrorEventArgs args);
    }


    delegate bool Check();

    public delegate void AbortRowEventHandler(AbortRowEventArgs e);

    public class AbortRowEventArgs
    {
        public bool ContinueProcessing { get; set; }
    }

}
