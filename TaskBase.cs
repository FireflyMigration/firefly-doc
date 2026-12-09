using System;
using System.Collections.Generic;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Flow;

namespace Firefly.Box
{
    namespace Flow
    {
        /// <summary>
        /// Stores a task for multiple execution. 

        /// </summary>
        /// <remarks>
        /// <H1>remember register associated task</H1>
        /// Usually used in conjunction with the <see cref="UIController.KeepViewVisibleAfterExit"/> property of the sub task.
        /// Used mainly for Master details scenarios.
        /// This class is used to create and preserve the task that stayed open, and makes sure that when the user clicks on the open form, the framework will navigate to it.
        /// This class is intended for tasks that has parameters for their constructor.
        /// </remarks>
        /// <typeparam name="taskClass">The type of the task to be cached</typeparam>
        public class CachedTask<taskClass> : CachedTaskBase where taskClass : class
        {
            Func<taskClass> _create;
            Func<taskClass, Task> _getTask;
            bool _shareInstanceWithOtherCachedTasksOfTheSameType = true;
            Func<Type> _getTaskClass;


            /// <param name="createInstance">A methods that creates a new task instance.</param>
            public CachedTask(Func<taskClass> createInstance, Func<taskClass, UIController> getTask)
                : this(createInstance, x => getTask(x).GetEngine(), null)
            {
            }
            public CachedTask(Func<taskClass> createInstance, Func<taskClass, BusinessProcess> getTask)
                : this(createInstance, x => getTask(x).GetEngine(), null)
            {
            }
            public CachedTask(Func<taskClass> createInstance, Func<taskClass, ITask> getTask)
                : this(createInstance, getTask, null)
            {}
            
            public CachedTask(Func<taskClass> createInstance, Func<taskClass, ITask> getTask, Func<Type> getTaskClass)
                : this(createInstance, x =>
                                       {
                                           var t = getTask(x);
                                           var bp = t as BusinessProcess;
                                           if (bp != null)
                                               return bp.GetEngine();
                                           var uic = t as UIController;
                                           if (uic != null)
                                               return uic.GetEngine();
                                           return null;
                                       }, getTaskClass)
            {
            }

            CachedTask(Func<taskClass> createInstance, Func<taskClass, Task> getTask, Func<Type> getTaskClass)
            {
                _getTask = getTask;
                _create = createInstance;
                _getTaskClass = getTaskClass;
            }

            Type GetTaskType()
            {
                return _getTaskClass != null ? _getTaskClass() : typeof (taskClass);
            }

            bool CachedTaskBase.CreatedThisTask(Task task)
            {
                var t = Instance;
                return t != null && _getTask(t) == task;
            }

            void CachedTaskBase.IfYourTaskIsOfTheSameTypeAs(object thisTask, Action runThis)
            {
                if (GetTaskType().IsAssignableFrom(thisTask.GetType()))
                {
                    runThis();
                }
            }

            /// <summary>
            /// This property is used to get the instance of the task.
            /// </summary>
            public taskClass Instance
            {
                get
                {
                    return Context.Current.CallStack.GetCachedTaskInstanceForCurrentContext<taskClass>(_create, _getTask, _GetUniqeIdentifier(), GetGroupIdentifier(), IsForKeepViewVisibleAfterExitOnly());
                }
            }

            public bool ShareInstanceWithOtherCachedTasksOfTheSameType
            {
                get { return _shareInstanceWithOtherCachedTasksOfTheSameType; }
                set { _shareInstanceWithOtherCachedTasksOfTheSameType = value; }
            }

            internal virtual object _GetUniqeIdentifier()
            {
                if (_shareInstanceWithOtherCachedTasksOfTheSameType)
                    return GetUniqueIdentifier();
                return this;
            }
            protected virtual object GetUniqueIdentifier()
            {
                return GetTaskType();
            }

            internal virtual object GetGroupIdentifier()
            {
                return GetTaskType();
            }

            protected virtual bool IsForKeepViewVisibleAfterExitOnly() { return false; }
        }
    }

    namespace Advanced
    {
        /// <summary>
        /// The base class for <see cref="CachedTask{taskClass}"/> and <see cref="CachedTask{TaskBase}"/>
        /// See them for more information.
        /// </summary>
        interface CachedTaskBase
        {
            bool CreatedThisTask(Task task);
            void IfYourTaskIsOfTheSameTypeAs(object thisTask, Action runThis);
        }
    }
}