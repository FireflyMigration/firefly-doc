using System;
using System.Drawing;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    interface GridMouseActionsListener
    {
        void LeftButtonDown(Point location, StartDragOperation startDragOperation);
        void MouseLeave();
        void MouseOver(Point location, Action<System.Windows.Forms.Cursor> changeCursor);
        void LeftButtonDoubleClick(Point location);
        bool HandlesMouseFocusing(Point location);
    }

    delegate void Dragging(Point currentLocation, int leftDeltaFromDragStart);

    delegate void StartDragOperation(Dragging dragging, Action<Point> dragEnded);

    interface DraggedColumnTargetLocation
    {
        void RelocateColumn(GridColumn column);
        void DrawMarkedSeparator(Action<int> draw);
    }

    class DummyDraggedColumnTargetLocation : DraggedColumnTargetLocation
    {
        public void RelocateColumn(GridColumn column) { }

        public void DrawMarkedSeparator(Action<int> draw)
        {
        }
    }

    internal delegate void DrawDraggedColumn(DrawHeaderAgainAndMarkSeparator drawHeaderAgainAndMarkSeparator);

    internal delegate void DrawHeaderAgainAndMarkSeparator(int headerOffset, Action<Action<int>> drawMarkLocation);
    internal delegate void AddMouseHitArea(Rectangle rect, Action action, Action mouseEnter, Action mouseLeave, int index);
    delegate void AddColumnResizeArea(Rectangle rect, ResizableColumn resizableColumn, int index);

    interface ResizableColumn
    {
        void ResizingStarted();
        void Resizing(int delta);
    }
}