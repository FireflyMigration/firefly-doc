using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using System.CodeDom;
using Firefly.Box.Advanced;
using WizardOfOz.Witch.Engine;

namespace Firefly.Box.UI.Advanced
{
    /// <summary>
    /// Used by the form designer, data selector to identify classes that contains items that can be used as data.
    /// </summary>
    public class ContainsDataAttribute : System.Attribute
    {
    }

    class IsDataAttribute : System.Attribute
    {
    }
}
