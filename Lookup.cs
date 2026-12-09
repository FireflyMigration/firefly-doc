using System;
using System.Collections.Generic;
using System.Data;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;
using Type = Firefly.Box.Flow.FlowMode;

namespace Firefly.Box
{
    namespace Advanced
    {
        /// <summary>
        /// Represents the method that handles the loading of data into a relation.
        /// </summary>
        /// <param name="foundRow">Whether the row was found or not</param>
        public delegate void RelationLoadHandler(bool foundRow);
    }

    /// <summary>
    /// Determines the lookup type
    /// </summary>
    /// <MYEXAMPLE code="RelationsTypes"></MYEXAMPLE>
    public enum RelationType
    {
        /// <summary>
        /// The row will be fetched from the database. If the row doesn't exist, the columns will display default values, but any change to those default values will not be saved to the database, because there is no row.
        /// </summary>
        Find,
        /// <summary>
        /// A new row will be created. All the columns will display their default values
        /// </summary>
        Insert,
        /// <summary>
        /// The row will be fetched from the database. If the row doesn't exist, the columns will display default values and a new row will be created
        /// </summary>
        InsertIfNotFound,
        /// <summary>
        /// The lookup will fetch rows using a database inner join to the Table of the task. The result affect is that the task rows will be filtered to show only rows for which a row exist in the looked up table.
        /// </summary>
        Join,
        /// <summary>
        /// The lookup will fetch rows using a database left outer join to the Table of the task. If a row wasn't found in the looked up table, the columns will display their default values.
        /// </summary>
        OuterJoin
    }
}
