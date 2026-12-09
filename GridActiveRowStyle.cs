using System;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Determines the way an active row appears in a <see cref="Grid"/>
    /// </summary>
    public enum GridActiveRowStyle
    {
        /// <summary>
        /// Nothing will appear when the row is active
        /// </summary>
        None,
        /// <summary>
        /// The active row will be surrounded by a black frame
        /// </summary>
        Border,
        RowBackColor,
        RowAndControlsColor,
        RowAndControlsBackColor
    }

    abstract class GridActiveRowStyleStrategy
    {
        public static GridActiveRowStyleStrategy GetDefault() { return new RowAndControlsColor(); }

        public static GridActiveRowStyleStrategy FromEnum(GridActiveRowStyle e)
        {
            switch (e)
            {
                case GridActiveRowStyle.None:
                    return new None();
                case GridActiveRowStyle.Border:
                    return new Border();
                case GridActiveRowStyle.RowBackColor:
                    return new RowBackColor();
                case GridActiveRowStyle.RowAndControlsColor:
                    return new RowAndControlsColor();
                case GridActiveRowStyle.RowAndControlsBackColor:
                    return new RowAndControlsBackColor();
                default:
                    return GetDefault();
            }
        }

        public abstract GridActiveRowStyle GetEnum();
        public virtual void PaintRowBackground(Action paint, Action doNothing)
        {
            paint();
        }

        public virtual void PaintBorderAroundRow(Action paint)
        {
        }

        public virtual bool AdjustControlsBackColor()
        {
            return false;
        }

        public virtual bool AdjustControlsForeColor()
        {
            return false;
        }

        class None : GridActiveRowStyleStrategy
        {
            public override GridActiveRowStyle GetEnum()
            {
                return GridActiveRowStyle.None;
            }

            public override void PaintRowBackground(Action paint, Action doNothing)
            {
                doNothing();
            }
        }
        class Border : GridActiveRowStyleStrategy
        {
            public override GridActiveRowStyle GetEnum()
            {
                return GridActiveRowStyle.Border;
            }

            public override void PaintRowBackground(Action paint, Action doNothing)
            {
                doNothing();
            }

            public override void PaintBorderAroundRow(Action paint)
            {
                paint();
            }
        }
        class RowBackColor : GridActiveRowStyleStrategy
        {
            public override GridActiveRowStyle GetEnum()
            {
                return GridActiveRowStyle.RowBackColor;
            }
        }
        class RowAndControlsColor : GridActiveRowStyleStrategy
        {
            public override GridActiveRowStyle GetEnum()
            {
                return GridActiveRowStyle.RowAndControlsColor;
            }

            public override bool AdjustControlsBackColor()
            {
                return true;
            }

            public override bool AdjustControlsForeColor()
            {
                return true;
            }
        }

        class RowAndControlsBackColor : GridActiveRowStyleStrategy
        {
            public override GridActiveRowStyle GetEnum()
            {
                return GridActiveRowStyle.RowAndControlsBackColor;
            }

            public override bool AdjustControlsBackColor()
            {
                return true;
            }
        }
    }

    /// <summary>
    /// Determines the way a selected row will appear during multi selection of rows in a <see cref="Grid"/>
    /// </summary>
    public enum GridMultiSelectRowStyle
    {
        InvertedColors,
        ActiveRowColors
    }

    abstract class GridMultiSelectRowStyleStrategy
    {
        public static GridMultiSelectRowStyleStrategy GetDefault() { return new ActiveRowColors(); }

        public static GridMultiSelectRowStyleStrategy FromEnum(GridMultiSelectRowStyle e)
        {
            switch (e)
            {
                case GridMultiSelectRowStyle.InvertedColors:
                    return new InvertedColors();
                case GridMultiSelectRowStyle.ActiveRowColors:
                    return new ActiveRowColors();
                default:
                    return GetDefault();
            }
        }

        public abstract GridMultiSelectRowStyle GetEnum();

        class InvertedColors : GridMultiSelectRowStyleStrategy
        {
            public override GridMultiSelectRowStyle GetEnum()
            {
                return GridMultiSelectRowStyle.InvertedColors;
            }

            internal override void InvertMarkedRowColors(Action invert)
            {
                invert();
            }

            internal override void PaintBorderAroundActiveRow(bool thereAreMultiSelectedRows, Action paintDashedBorder, Action doDefault)
            {
                doDefault();
            }

            internal override void SetStyleForRow(bool activeRow, bool markedRow, bool thereAreMultiSelectedRows, Action setDefaultActiveRowStyle, Action setActiveRowColorsStyle)
            {
                if (activeRow) setDefaultActiveRowStyle();
            }
        }

        class ActiveRowColors : GridMultiSelectRowStyleStrategy
        {
            public override GridMultiSelectRowStyle GetEnum()
            {
                return GridMultiSelectRowStyle.ActiveRowColors;
            }

            internal override void InvertMarkedRowColors(Action invert)
            {
            }

            internal override void PaintBorderAroundActiveRow(bool thereAreMultiSelectedRows, Action paintDashedBorder, Action doDefault)
            {
                if (thereAreMultiSelectedRows)
                    paintDashedBorder();
                else
                    doDefault();
            }

            internal override void SetStyleForRow(bool activeRow, bool markedRow, bool thereAreMultiSelectedRows, Action setDefaultActiveRowStyle, Action setActiveRowColorsStyle)
            {
                if (markedRow)
                    setActiveRowColorsStyle();
                else if (activeRow && !thereAreMultiSelectedRows)
                    setDefaultActiveRowStyle();
            }
        }

        internal abstract void InvertMarkedRowColors(Action invert);
        internal abstract void SetStyleForRow(bool activeRow, bool markedRow, bool thereAreMultiSelectedRows, Action setDefaultActiveRowStyles, Action setActiveRowColorsStyle);
        internal abstract void PaintBorderAroundActiveRow(bool thereAreMultiSelectedRows, Action paintDashedBorder, Action doDefault);
    }
}
