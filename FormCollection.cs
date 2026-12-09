using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using Firefly.Box.IO;
using Firefly.Box.Printing;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    namespace Advanced
    {
        interface NewPageWriter
        {
            void Write(ReportSection section);
            
        }
    }
}
