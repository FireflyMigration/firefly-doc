using System.Windows.Forms;

namespace WizardOfOz.Witch.UI
{
    class KeyMap
    {
        static System.Collections.Generic.Dictionary<Engine.KeyCombination, object> _map = 
            new System.Collections.Generic.Dictionary<Engine.KeyCombination, object>();

        public static bool InternallyHandledKey(Engine.KeyCombination keyCombination)
        {
            return _map.ContainsKey(keyCombination);
        }

        static KeyMap()
        {
            AddKeyRange(8, Keys.Control, Keys.A, Keys.Z);
            AddKeyRange(34, Keys.Alt, Keys.A, Keys.Z);
            AddKeyRange(60, Keys.Control, Keys.D0, Keys.D9);
            AddKeyRange(80, Keys.F1, Keys.F10);

            
            AddKeyRange(90, Keys.Shift, Keys.F1, Keys.F10);
            AddKeyRange(100, Keys.Control, Keys.F1, Keys.F10);
            AddKeyRange(110, Keys.Alt, Keys.F1, Keys.F10);
            AddKeys(120, Keys.None, Keys.Home, Keys.End, Keys.Up, Keys.Down, Keys.Left, Keys.Right, Keys.PageUp, Keys.PageDown, Keys.Tab, Keys.Escape);
            AddKeys(130, Keys.Shift, Keys.Home, Keys.End, Keys.Up, Keys.Down, Keys.Left, Keys.Right, Keys.PageUp, Keys.PageDown, Keys.Tab, Keys.Escape);
            AddKeys(140, Keys.Control, Keys.Home, Keys.End, Keys.Up, Keys.Down, Keys.Left, Keys.Right, Keys.PageUp, Keys.PageDown, Keys.Tab, Keys.Escape);
            AddKeys(150, Keys.Alt, Keys.Home, Keys.End, Keys.Up, Keys.Down, Keys.Left, Keys.Right, Keys.PageUp, Keys.PageDown, Keys.Tab, Keys.Escape);
            AddKeys(160, Keys.None, Keys.Delete, Keys.Back, Keys.Enter, Keys.Add, Keys.Subtract);
            AddKeys(165, Keys.Control, Keys.Space);
            AddKeys(166, Keys.None, Keys.Clear, Keys.Help);
            AddKeys(180, Keys.Shift, Keys.Insert);
            AddKeys(181, Keys.Control, Keys.Insert, Keys.Enter);
            AddKeys(183, Keys.Alt, Keys.Back);
            AddKeys(184, Keys.None, Keys.Insert);
            AddKeys(185, Keys.Shift, Keys.Delete);
            AddKeys(186, Keys.Control | Keys.Shift, Keys.Tab);
            AddKeys(188, Keys.None, Keys.F11, Keys.F12);
            AddKeys(190, Keys.Shift, Keys.F11, Keys.F12);
            AddKeys(192, Keys.Control, Keys.F11, Keys.F12);
            AddKeys(194, Keys.Alt, Keys.F11, Keys.F12);
            AddKeyRange(264, Keys.Control, Keys.Shift, Keys.A, Keys.Z);
            AddKeyRange(315, Keys.Alt, Keys.Shift, Keys.A, Keys.Z);
            AddKeyRange(306, Keys.Alt, Keys.Control, Keys.R, Keys.Z);
            AddKeyRange(290, Keys.Alt, Keys.Control, Keys.A, Keys.P);
            AddKeyRange(341, Keys.Control, Keys.Shift, Keys.F1, Keys.F12);
            
            AddKeyRange(365, Keys.Alt, Keys.Shift, Keys.F1, Keys.F12);
            AddKeys(378, Keys.Alt, Keys.Enter);
            AddKeys(196, Keys.Control, Keys.Add);
            AddKeys(197, Keys.Control, Keys.Subtract);
            AddKeys(380, Keys.Control|Keys.Shift, Keys.Space);
            
            AddKeyRange(208, Keys.Control, Keys.Shift, Keys.D0, Keys.D9);
            AddKeyRange(218, Keys.Control, Keys.Alt, Keys.D0, Keys.D9);
            AddKeyRange(353, Keys.Control, Keys.Alt, Keys.F1, Keys.F12);
            AddKeyRange(70, Keys.Alt, Keys.D0, Keys.D9);
            AddKeyRange(228, Keys.Alt, Keys.Shift, Keys.D0, Keys.D9);

        }

        static void AddKeys(int startIndex, Keys modifier, params Keys[] keys)
        {
            foreach (Keys k in keys)
            {
                _map.Add(new Engine.KeyCombination(modifier, k), null);
            }
        }

        static void AddKeyRange(int startFrom, Keys from, Keys to)
        {
            for (int i = (int)from; i <= (int)to; i++)
                Add(startFrom++, new Engine.KeyCombination((Keys)i));
        }

        static void AddKeyRange(int startFrom, Keys modifier, Keys from, Keys to)
        {
            for (int i = (int)from; i <= (int)to; i++)
                Add(startFrom++, new Engine.KeyCombination(modifier, (Keys)i));
        }
        static void AddKeyRange(int startFrom, Keys modifier, Keys modifier2, Keys from, Keys to)
        {
            for (int i = (int)from; i <= (int)to; i++)
                Add(startFrom++, new Engine.KeyCombination(modifier, modifier2, (Keys)i));
        }
        static void Add(params object[] args)
        {
            for (int i = 0; i < args.Length; i += 2)
            {
                _map.Add((Engine.KeyCombination)args[i + 1], null);
            }
        }
    }
}
