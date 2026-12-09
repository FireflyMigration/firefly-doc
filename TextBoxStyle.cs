using System;
using System.Collections.Generic;
using System.Text;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Used to determine the control's visual style
    /// </summary>
    public enum ControlStyle
    {
        /// <summary>
        /// The control will appear as a normal windows control using the OS visual styles when they are available
        /// </summary>
        Standard,
        /// <summary>
        /// The control will appear flat
        /// </summary>
        Flat,
        /// <summary>
        /// The control will appear with a sunken 3d affect
        /// </summary>
        Sunken,
        /// <summary>
        /// The control will appear with a raised 3d affect
        /// </summary>
        Raised
    }
    /// <summary>
    /// Used to determine a control's border style
    /// </summary>
    public enum ControlBorderStyle
    {
        /// <summary>
        /// No border
        /// </summary>
        None,
        /// <summary>
        /// Thin border
        /// </summary>
        Thin,
        /// <summary>
        /// Thick border
        /// </summary>
        Thick
    }
    
}

