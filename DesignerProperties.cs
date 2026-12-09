using System.ComponentModel;
using System.ComponentModel.Design;

namespace Firefly.Box.UI.Designer
{
    class DesignerPropertiesActionList : System.ComponentModel.Design.DesignerActionList
    {
        string[] _propertyNames;
        public DesignerPropertiesActionList(IComponent component, string[] propertyNames) : base(component)
        {
            _propertyNames = propertyNames;
        }
        public override System.ComponentModel.Design.DesignerActionItemCollection GetSortedActionItems()
        {
            DesignerActionItemCollection collection1 = new DesignerActionItemCollection();
            foreach (string propertyName in _propertyNames)
            {
                DesignerActionPropertyItem prop =new DesignerActionPropertyItem(
                    propertyName, propertyName, string.Empty, string.Empty);
                prop.RelatedComponent = this.Component;
                collection1.Add(prop);
            }
            return collection1;
        }
    }
}
