using System;
using Firefly.Box.Advanced;
using Firefly.Box.Data;

namespace Firefly.Box.Advanced
{
    /// <summary>
    /// Represents the method that will be invoked by the <see cref="Handler"/>
    /// </summary>
    /// <param name="e">The event args for this delegate</param>
    /// /// <MYEXAMPLE code="HandlerScopeDemo"></MYEXAMPLE>
    public delegate void HandlerInvokeHandler(HandlerInvokeEventArgs e);

    /// <summary>
    /// Provides data for the handling of an event
    /// </summary>
    /// <MYEXAMPLE code="HandlerScopeDemo"></MYEXAMPLE>
    public class HandlerInvokeEventArgs
    {
        
        public HandlerInvokeEventArgs()
        {
        }
        bool _Propagate = true;
        /// <summary>
        /// Determines whether or not to allow other handlers to process this event. When set to false, no other handler will be activated
        /// </summary>
        public bool Handled
        {
            get { return !_Propagate; }
            set { _Propagate = !value; }
        }
    }
}

namespace Firefly.Box
{
    internal delegate void Invoker(Command trigger, bool immediate, object[] args);
}