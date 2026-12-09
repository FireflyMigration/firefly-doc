using System;
using System.Windows.Forms;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    interface VirtualControlParent
    {
        bool AllowPlaceholderTextForTextBox { get; }
        bool AllowFixedBackColorForDisabledControl { get; }

        int ToVirtual(int left);
        int ToReal(int left);
        void ApplySpecialAnchor(Control realParent, SpecialAnchorManager specialAnchorManager);
        void NotifyMouseDown(Action<Action> registerMouseUpAction);
        ContextMenuStrip GetContextMenuStrip(System.Windows.Forms.Control parent);
        bool Available { get; }

        void AdjustChildHorizontalBounds(int x, int margin, Action<int> adjust);
        void ButtonClickOnNonVisibleArea(Action raiseClick);
    }

    class VirtualControlParentDummy : VirtualControlParent
    {
        public bool AllowPlaceholderTextForTextBox
        {
            get
            {
                return true;
            }
        }

        public bool AllowFixedBackColorForDisabledControl
        {
            get
            {
                return true;
            }
        }

        public bool Available
        {
            get
            {
                return true;
            }
        }

        public int ToVirtual(int left)
        {
            return left;
        }

        public int ToReal(int left)
        {
          return left;
        }

        public void ApplySpecialAnchor(Control realParent, SpecialAnchorManager specialAnchorManager)
        {
            specialAnchorManager.ApplySpecialAnchor(realParent, false, false);
        }

        public void NotifyMouseDown(Action<Action> registerMouseUpAction)
        {
        }

        public ContextMenuStrip GetContextMenuStrip(System.Windows.Forms.Control parent)
        {
            if (parent != null)
                return parent.ContextMenuStrip;
            return null;
        }

        public void AdjustChildHorizontalBounds(int x, int margin, Action<int> adjust)
        {
        }

        public void ButtonClickOnNonVisibleArea(Action value)
        {
        }
    }
}
