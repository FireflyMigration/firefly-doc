using System;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using WizardOfOz.Witch.Printing;

namespace Firefly.Box.UI
{
    interface TextBoxExpandButtonState
    {
        TextBoxExpandButtonState ShowButton(Action<System.Windows.Forms.Control> addControl, Action raiseExpand);
        TextBoxExpandButtonState HideButton(Action<System.Windows.Forms.Control> removeControl);
        void Layout(Rectangle areaInsideBorder, bool textAlignedRight, bool alignBeforeText, DoLayout doLayout);
        bool BlockPaintByParent();
        bool DoNotSendMouseMessageWhenClickedOnGrid();
    }

    delegate void DoLayout(LayoutOptions options, Rectangle remainingArea);

    interface LayoutOptions
    {
        void RepositionControl();
        void Paint(IPrinterWriter p);
    }

    class TextBoxExpandButtonActiveState : TextBoxExpandButtonState
    {
        myExpandButton _expandButton;
        class myExpandButton : System.Windows.Forms.Button
        {
            TextBoxExpandButtonActiveState _parent;
            public myExpandButton(TextBoxExpandButtonActiveState parent)
            {
                _parent = parent;

                SetStyle(ControlStyles.Selectable, false);
                UseVisualStyleBackColor = true;
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                BackColor = Color.Transparent;
                FlatAppearance.MouseOverBackColor = Color.LightBlue;
                Font = new Font("Marlett", 10);
                //Text = new string(new[] { (char)0x36 });
                BackColor = Color.White;
                FlatAppearance.BorderColor = Color.Black;
                ImageAlign = System.Drawing.ContentAlignment.MiddleCenter;
            }

            protected override void OnPaint(PaintEventArgs pevent)
            {
                base.OnPaint(pevent);
                var stringFormat = new StringFormat(){ Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center}; 
                using (var p = new Pen(ForeColor))
                    pevent.Graphics.DrawString(new string(new[] { (char)0x36 }), Font, p.Brush, ClientRectangle, stringFormat);

            }
        }

        public TextBoxExpandButtonActiveState(Action<System.Windows.Forms.Control> addControl, Action raiseExpand)
        {
            _expandButton = new myExpandButton(this);
            _expandButton.Click += (sender, args) => raiseExpand();
            addControl(_expandButton);
            _expandButton.BringToFront();
        }

        public TextBoxExpandButtonActiveState()
        {
        }

        public TextBoxExpandButtonState ShowButton(Action<Control> addControl, Action raiseExpand)
        {
            return this;
        }

        public TextBoxExpandButtonState HideButton(Action<Control> removeControl)
        {
            removeControl(_expandButton);
            _expandButton.Dispose();
            return new DummyTextBoxExpandButtonState();
        }

        public void Layout(Rectangle areaInsideBorder, bool textAlignedRight, bool alignBeforeText, DoLayout doLayout)
        {
            var buttonWidth = areaInsideBorder.Width > 30 ? 15 : 0;

            var buttonSize = new Size(buttonWidth, areaInsideBorder.Height);
            var expandButtonBounds = new Rectangle(areaInsideBorder.Right - buttonSize.Width, areaInsideBorder.Y, buttonSize.Width, buttonSize.Height);

            //areaInsideBorder.Width -= expandButtonBounds.Width;
            if (textAlignedRight && !alignBeforeText || alignBeforeText)
            {
                expandButtonBounds.X = areaInsideBorder.X;
                //areaInsideBorder.X += expandButtonBounds.Width;
            }
            doLayout(new myLayoutOptions(this, expandButtonBounds), areaInsideBorder);
        }

        public bool BlockPaintByParent()
        {
            return true;
        }

        public bool DoNotSendMouseMessageWhenClickedOnGrid()
        {
            return false;
        }

        class myLayoutOptions : LayoutOptions
        {
            TextBoxExpandButtonActiveState _parent;
            Rectangle _area;

            public myLayoutOptions(TextBoxExpandButtonActiveState parent, Rectangle area)
            {
                _parent = parent;
                _area = area;
            }

            public void RepositionControl()
            {
                _parent._expandButton.Bounds = _area;
            }

            public void Paint(IPrinterWriter writer)
            {
            }
        }
    }

    class DummyTextBoxExpandButtonState : TextBoxExpandButtonState
    {
        public TextBoxExpandButtonState ShowButton(Action<Control> addControl, Action raiseExpand)
        {
            return new TextBoxExpandButtonActiveState(addControl, raiseExpand);
        }

        public TextBoxExpandButtonState HideButton(Action<Control> removeControl)
        {
            return this;
        }

        public void Layout(Rectangle areaInsideBorder, bool textAlignedRight, bool alignBeforeText, DoLayout doLayout)
        {
            doLayout(new dummyLayoutOptions(), areaInsideBorder);
        }

        public bool BlockPaintByParent()
        {
            return false;
        }

        public bool DoNotSendMouseMessageWhenClickedOnGrid()
        {
            return true;
        }
    }
    class dummyLayoutOptions : LayoutOptions
    {
        public void RepositionControl()
        {
        }

        public void Paint(IPrinterWriter p)
        {
        }
    }
}
