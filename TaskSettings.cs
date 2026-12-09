using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;

namespace Firefly.Box
{
    /// <summary>
    /// Determines the activity for a task
    /// </summary>
    /// <seealso cref="BusinessProcess.Activity"/>
    /// <seealso cref="UIController.Activity"/>
    public enum Activities
    {
        /// <summary>
        /// The process will show all the rows that fit the filter, and will allow the user to update them
        /// </summary>
        Update,
        /// <summary>
        /// The process will create new rows
        /// </summary>
        Insert,
       /// <summary>
       /// The process will delete the rows that fit the filter.
       /// </summary>
        Delete,
        /// <summary>
        /// The <see cref="UIController"/> will show all the rows that fit the filter but will not allow the user to update them.
        /// In this mode the user can use the Incremental search option.<br/> In a <see cref="BusinessProcess"/> it'll behave the same way as Update Activity
        /// </summary>
        Browse,
        /// <summary>
        /// The task activity will be set according to the activity of its parent (calling) task.
        /// </summary>
        AsParent
    }
}
