using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.Advanced
{
    

    class RelationsCollectionAddDocumentation:Doc.DocumentationAttribute
    {
        protected override void DocumentMethod(Firefly.Box.Doc.DocumentItem item, MethodBase method, Firefly.Box.Doc.SpecialMethodTools tools)
        {
            item.SetSummary("Adds a relation toe this collection");
            tools.Param("entity", "The entity from which to extract the related row");
            tools.Param("type", "The type of the relation");
            tools.Param("where", "The filter that will be used to find the related row");
            tools.Param("orderBy", "The order in which the rows will be fetched");
            item.AddExample("", "FetchingRowsWithRelations");
            item.AddExample("", "RelationsTypes");
        }
    }
}