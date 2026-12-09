using System;
using System.Collections.Generic;
using System.Text;

namespace WizardOfOz.Witch.UI.Designer
{
    class BehaviorCategoryAttribute : System.ComponentModel.CategoryAttribute
    {
        public BehaviorCategoryAttribute()
            : base("Behavior")
        {
        }
    }
    class AppearanceCategoryAttribute : System.ComponentModel.CategoryAttribute
    {
        public AppearanceCategoryAttribute()
            : base("Appearance")
        {
        }
    }
    class DesignCategoryAttribute : System.ComponentModel.CategoryAttribute
    {
        public DesignCategoryAttribute()
            : base("Design")
        {
        }
    }

    class WindowStyleCategoryAttribute : System.ComponentModel.CategoryAttribute
    {
        public WindowStyleCategoryAttribute()
            : base("Window Style")
        {
        }
    }

    class LayoutCategoryAttribute : System.ComponentModel.CategoryAttribute
    {
        public LayoutCategoryAttribute()
            : base("Layout")
        {
        }
    }
    class DataCategoryAttribute : System.ComponentModel.CategoryAttribute
    {
        public DataCategoryAttribute()
            : base("Data")
        {
        }
    }
    class ListSourceCategoryAttribute : System.ComponentModel.CategoryAttribute
    {
        public ListSourceCategoryAttribute()
            : base("List Sourse")
        {
        }
    }
 
}