using System;
using System.Drawing;
using Firefly.Box.Printing.Advanced;
using WizardOfOz.Witch.Printing;

namespace Firefly.Box.UI
{
    public class GridColumnHeaderButton
    {
        EnabledDisbaledState _state = new DisabledState();
        GridColumnHeaderButtonContainer _container;
        bool _pinned;

        internal GridColumnHeaderButton(GridColumnHeaderButtonContainer container)
        {
            _container = container;
            BackColor = SystemColors.MenuBar;
            HotTrackBackColor = SystemColors.HotTrack;
            HotTrackBorderColor = BorderColor = ForeColor = SystemColors.HotTrack;
            HotTrackForeColor = SystemColors.ControlLight;
        }

        public bool Enabled
        {
            get { return _state.IsEnabled(); }
            set { _state = value ? (EnabledDisbaledState)new EnabledState(this) : new DisabledState(); }
        }

        public Rectangle Bounds
        {
            get { return _container.Bounds; }
        }

        public bool Pinned
        {
            get
            {
                return _pinned;
            }
            set
            {
                _pinned = value;
                _state.UpdateUI();
            }
        }

        public event EventHandler Click;

        interface EnabledDisbaledState
        {
            bool IsEnabled();
            void Draw(bool isMouseOverHeader, bool isLeftAligned, Action<PrintableItemDelegate> draw);
            void LeftMouseDown();
            void UpdateUI();
        }

        class EnabledState : EnabledDisbaledState
        {
            GridColumnHeaderButton _parent;

            public EnabledState(GridColumnHeaderButton parent)
            {
                _parent = parent;
            }

            public bool IsEnabled()
            {
                return true;
            }

            public void Draw(bool isMouseOverHeader, bool isLeftAligned, Action<PrintableItemDelegate> draw)
            {
                if (!isMouseOverHeader && !_parent._pinned) return;

                draw(
                    (writer, area) =>
                    {
                        writer.FillRectangle(_parent._isMouseHoveringButton ? _parent.HotTrackBackColor : _parent.BackColor, area);
                        if (_parent.SeparatorInsteadOfBorder)
                            writer.DrawLine(_parent._isMouseHoveringButton ? _parent.HotTrackBorderColor : _parent.BorderColor, isLeftAligned ? area.Right : area.Left, area.Top, isLeftAligned ? area.Right : area.Left, area.Bottom);
                        else
                            writer.DrawRectangle(_parent._isMouseHoveringButton ? _parent.HotTrackBorderColor : _parent.BorderColor, 1, area);
                        if (!_parent._pinned)
                            area.Offset(1, -1);
                        var f = new Font("Marlett", 7 + area.Width / 8);
                        var s = (_parent._pinned ? (char)0x61 : (char)0x36).ToString();
                        var sdp = new StringDrawingProperties(ContentAlignment.MiddleCenter, false, false, false, 0, false, false, false, false);
                        writer.ProvideAdvancedGUIItems(x =>
                        {
                            var size = x.MeasureString(s, f, int.MaxValue, sdp);
                            area.Inflate(-Math.Max(0, (area.Width - size.Width) / 2), -Math.Max(0, (area.Height - size.Height) / 2));
                        });
                        writer.DrawString(s, f, _parent._isMouseHoveringButton ? _parent.HotTrackForeColor : _parent.ForeColor, area, sdp);
                    });
            }

            public void LeftMouseDown()
            {
                if (_parent.Click != null)
                    _parent.Click(_parent, new EventArgs());
            }

            public void UpdateUI()
            {
                _parent._container.UpdateUI();
            }
        }

        class DisabledState : EnabledDisbaledState
        {
            public bool IsEnabled()
            {
                return false;
            }

            public void Draw(bool isMouseOverHeader, bool isLeftAligned, Action<PrintableItemDelegate> draw)
            {
            }

            public void LeftMouseDown()
            {
            }

            public void UpdateUI()
            {
            }
        }

        internal void Draw(bool isMouseOverColumnHeader, bool isLeftAligned, Action<PrintableItemDelegate> draw)
        {
            _state.Draw(isMouseOverColumnHeader, isLeftAligned, draw);
        }

        internal void LeftMouseDown()
        {
            _state.LeftMouseDown();
        }

        bool _isMouseHoveringButton;
        internal void CurrentMouseHoverState(bool isHovering)
        {
            if (_isMouseHoveringButton != isHovering)
            {
                _isMouseHoveringButton = isHovering;
                _state.UpdateUI();
            }
        }

        internal Size GetPreferredSize()
        {
            return _preferredSize;
        }

        Size _preferredSize = new Size(8, 8);
        public Size PreferredSize { get { return _preferredSize; } set { _preferredSize = value; } }

        public Color BackColor { get; set; }
        public Color HotTrackBackColor { get; set; }
        public Color HotTrackForeColor { get; set; }
        public Color ForeColor { get; set; }
        public bool HideSortStateIndicator { get; set; }

        public Color HotTrackBorderColor { get; set; }
        public Color BorderColor { get; set; }
        [Obsolete("Had spelling mistake, use SeparatorInsteadOfBorder")]
        public bool SeperatorInsteadOfBorder
        {
            get
            {
                return SeparatorInsteadOfBorder;
            }
            set
            {
                SeparatorInsteadOfBorder = value;
            }
        }
        public bool SeparatorInsteadOfBorder { get; set; }
    }

    interface GridColumnHeaderButtonContainer
    {
        Rectangle Bounds { get; }
        void UpdateUI();
    }
}
