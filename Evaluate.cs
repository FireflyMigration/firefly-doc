using System.Drawing;
using System.Windows.Forms;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.UI.Advanced;

namespace Firefly.Box.UI.Advanced
{
    public class IButtonControlBindingEventArgs : BindingEventArgs<IButtonControl>
    {
        public IButtonControlBindingEventArgs(IButtonControl value)
            : base(value)
        {
        }
    }
    public class ContextMenuStripBindingEventArgs : BindingEventArgs<ContextMenuStrip>
    {
        public ContextMenuStripBindingEventArgs(ContextMenuStrip value)
            : base(value)
        {
        }
    }
    public class ControlStyleBindingEventArgs : BindingEventArgs<ControlStyle>
    {
        public ControlStyleBindingEventArgs(ControlStyle value)
            : base(value)
        {
        }
    }
    public class ImeModeBindingEventArgs : BindingEventArgs<ImeMode>
    {
        public ImeModeBindingEventArgs(ImeMode value)
            : base(value)
        {
        }
    }

    public delegate void BindingEventHandler<T>(object sender, T e);

    public class BooleanBindingEventArgs : BindingEventArgs<bool>
    {
        public BooleanBindingEventArgs(bool value)
            : base(value)
        {
        }
    }
    public class RefreshHiddenSubformBindingEventArgs : BindingEventArgs<RefreshHiddenSubform>
    {
        public RefreshHiddenSubformBindingEventArgs(RefreshHiddenSubform value)
            : base(value)
        {
        }
    }

    public class StringBindingEventArgs : BindingEventArgs<string>
    {
        public StringBindingEventArgs(string value)
            : base(value)
        {
        }
    }

    public class IntBindingEventArgs : BindingEventArgs<int>
    {
        public IntBindingEventArgs(int value)
            : base(value)
        {
        }
    }
    public class FloatBindingEventArgs : BindingEventArgs<float>
    {
        public FloatBindingEventArgs(float value)
            : base(value)
        {
        }
    }

    public class ColorSchemeBindingEventArgs : BindingEventArgs<ColorScheme>
    {
        public ColorSchemeBindingEventArgs(ColorScheme value)
            : base(value)
        {
        }
    }

    public class FontSchemeBindingEventArgs : BindingEventArgs<FontScheme>
    {
        public FontSchemeBindingEventArgs(FontScheme value)
            : base(value)
        {
        }
    }

    public class ColorBindingEventArgs : BindingEventArgs<Color>
    {
        public ColorBindingEventArgs(Color value)
            : base(value)
        {
        }
    }

    public class FontBindingEventArgs : BindingEventArgs<Font>
    {
        public FontBindingEventArgs(Font value)
            : base(value)
        {
        }
    }
}