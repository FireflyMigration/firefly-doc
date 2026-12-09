using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Testing;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;

namespace WizardOfOz.Witch.Engine
{

    class KeyCombination : Command
    {
        static Dictionary<Keys, string> _map = new Dictionary<Keys, string>();
        static KeyCombination()
        {
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.A), "<Ctrl+A>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.B), "<Ctrl+B>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.C), "<Ctrl+C>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.D), "<Ctrl+D>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.E), "<Ctrl+E>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F), "<Ctrl+F>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.G), "<Ctrl+G>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.H), "<Ctrl+H>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.I), "<Ctrl+I>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.J), "<Ctrl+J>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.K), "<Ctrl+K>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.L), "<Ctrl+L>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.M), "<Ctrl+M>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.N), "<Ctrl+N>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.O), "<Ctrl+O>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.P), "<Ctrl+P>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Q), "<Ctrl+Q>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.R), "<Ctrl+R>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.S), "<Ctrl+S>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.T), "<Ctrl+T>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.U), "<Ctrl+U>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.V), "<Ctrl+V>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.W), "<Ctrl+W>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.X), "<Ctrl+X>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Y), "<Ctrl+Y>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Z), "<Ctrl+Z>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.A), "<Alt+A>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.B), "<Alt+B>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.C), "<Alt+C>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.D), "<Alt+D>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.E), "<Alt+E>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F), "<Alt+F>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.G), "<Alt+G>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.H), "<Alt+H>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.I), "<Alt+I>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.J), "<Alt+J>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.K), "<Alt+K>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.L), "<Alt+L>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.M), "<Alt+M>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.N), "<Alt+N>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.O), "<Alt+O>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.P), "<Alt+P>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Q), "<Alt+Q>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.R), "<Alt+R>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.S), "<Alt+S>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.T), "<Alt+T>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.U), "<Alt+U>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.V), "<Alt+V>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.W), "<Alt+W>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.X), "<Alt+X>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Y), "<Alt+Y>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Z), "<Alt+Z>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.D0), "<Ctrl+0>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.D1), "<Ctrl+1>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.D2), "<Ctrl+2>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.D3), "<Ctrl+3>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.D4), "<Ctrl+4>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.D5), "<Ctrl+5>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.D6), "<Ctrl+6>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.D7), "<Ctrl+7>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.D8), "<Ctrl+8>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.D9), "<Ctrl+9>");
            _map.Add(System.Windows.Forms.Keys.F1, "<F1>");
            _map.Add(System.Windows.Forms.Keys.F2, "<F2>");
            _map.Add(System.Windows.Forms.Keys.F3, "<F3>");
            _map.Add(System.Windows.Forms.Keys.F4, "<F4>");
            _map.Add(System.Windows.Forms.Keys.F5, "<F5>");
            _map.Add(System.Windows.Forms.Keys.F6, "<F6>");
            _map.Add(System.Windows.Forms.Keys.F7, "<F7>");
            _map.Add(System.Windows.Forms.Keys.F8, "<F8>");
            _map.Add(System.Windows.Forms.Keys.F9, "<F9>");
            _map.Add(System.Windows.Forms.Keys.F10, "<F10>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F1), "<Shift+F1>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F2), "<Shift+F2>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F3), "<Shift+F3>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F4), "<Shift+F4>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F5), "<Shift+F5>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F6), "<Shift+F6>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F7), "<Shift+F7>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F8), "<Shift+F8>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F9), "<Shift+F9>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F10), "<Shift+F10>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F1), "<Ctrl+F1>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F2), "<Ctrl+F2>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F3), "<Ctrl+F3>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F4), "<Ctrl+F4>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F5), "<Ctrl+F5>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F6), "<Ctrl+F6>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F7), "<Ctrl+F7>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F8), "<Ctrl+F8>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F9), "<Ctrl+F9>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F10), "<Ctrl+F10>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F1), "<Alt+F1>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F2), "<Alt+F2>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F3), "<Alt+F3>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F4), "<Alt+F4>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F5), "<Alt+F5>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F6), "<Alt+F6>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F7), "<Alt+F7>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F8), "<Alt+F8>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F9), "<Alt+F9>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F10), "<Alt+F10>");
            _map.Add(System.Windows.Forms.Keys.Home, "<Home>");
            _map.Add(System.Windows.Forms.Keys.End, "<End>");
            _map.Add(System.Windows.Forms.Keys.Up, "<Up>");
            _map.Add(System.Windows.Forms.Keys.Down, "<Down>");
            _map.Add(System.Windows.Forms.Keys.Left, "<Left>");
            _map.Add(System.Windows.Forms.Keys.Right, "<Right>");
            _map.Add(System.Windows.Forms.Keys.PageUp, "<PgUp>");
            _map.Add(System.Windows.Forms.Keys.Next, "<PgDn>");
            _map.Add(System.Windows.Forms.Keys.Tab, "<Tab>");
            _map.Add(System.Windows.Forms.Keys.Escape, "<Esc>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Home), "<Shift+Home>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.End), "<Shift+End>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Up), "<Shift+Up>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Down), "<Shift+Down>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Left), "<Shift+Left>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Right), "<Shift+Right>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.PageUp), "<Shift+PgUp>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Next), "<Shift+PgDn>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Tab), "<Shift+Tab>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Escape), "<Shift+Escape>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Home), "<Ctrl+Home>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.End), "<Ctrl+End>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Up), "<Ctrl+Up>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Down), "<Ctrl+Down>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Left), "<Ctrl+Left>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Right), "<Ctrl+Right>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.PageUp), "<Ctrl+PgUp>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Next), "<Ctrl+PgDn>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Tab), "<Ctrl+Tab>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Escape), "<Ctrl+Escape>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Home), "<Alt+Home>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.End), "<Alt+End>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Up), "<Alt+Up>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Down), "<Alt+Down>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Left), "<Alt+Left>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Right), "<Alt+Right>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.PageUp), "<Alt+PgUp>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Next), "<Alt+PgDn>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Tab), "<Alt+Tab>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Escape), "<Alt+Escape>");
            _map.Add(System.Windows.Forms.Keys.Delete, "<Del>");
            _map.Add(System.Windows.Forms.Keys.Back, "<Back>");
            _map.Add(System.Windows.Forms.Keys.Return, "<Enter>");
            _map.Add(System.Windows.Forms.Keys.Add, "<Add>");
            _map.Add(System.Windows.Forms.Keys.Subtract, "<Subtract>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Space), "<Ctrl+Space>");
            _map.Add(System.Windows.Forms.Keys.Clear, "<Clear>");
            _map.Add(System.Windows.Forms.Keys.Help, "<Help>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Insert), "<Shift+Ins>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Insert), "<Ctrl+Ins>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Return), "<Ctrl+Enter>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Back), "<Alt+Back>");
            _map.Add(System.Windows.Forms.Keys.Insert, "<Ins>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Delete), "<Shift+Del>");
            _map.Add((System.Windows.Forms.Keys.Shift| System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Tab),"<Ctrl+Shift+Tab>");
            _map.Add(System.Windows.Forms.Keys.F11, "<F11>");
            _map.Add(System.Windows.Forms.Keys.F12, "<F12>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F11), "<Shift+F11>");
            _map.Add((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F12), "<Shift+F12>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F11), "<Ctrl+F11>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F12), "<Ctrl+F12>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F11), "<Alt+F11>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F12), "<Alt+F12>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.A), "<Ctrl+Shift+A>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.B), "<Ctrl+Shift+B>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.C), "<Ctrl+Shift+C>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.D), "<Ctrl+Shift+D>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.E), "<Ctrl+Shift+E>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F), "<Ctrl+Shift+F>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.G), "<Ctrl+Shift+G>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.H), "<Ctrl+Shift+H>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.I), "<Ctrl+Shift+I>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.J), "<Ctrl+Shift+J>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.K), "<Ctrl+Shift+K>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.L), "<Ctrl+Shift+L>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.M), "<Ctrl+Shift+M>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.N), "<Ctrl+Shift+N>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.O), "<Ctrl+Shift+O>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.P), "<Ctrl+Shift+P>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Q), "<Ctrl+Shift+Q>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.R), "<Ctrl+Shift+R>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.S), "<Ctrl+Shift+S>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.T), "<Ctrl+Shift+T>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.U), "<Ctrl+Shift+U>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.V), "<Ctrl+Shift+V>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.W), "<Ctrl+Shift+W>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.X), "<Ctrl+Shift+X>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Y), "<Ctrl+Shift+Y>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Z), "<Ctrl+Shift+Z>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.A), "<Alt+Shift+A>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.B), "<Alt+Shift+B>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.C), "<Alt+Shift+C>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.D), "<Alt+Shift+D>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.E), "<Alt+Shift+E>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F), "<Alt+Shift+F>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.G), "<Alt+Shift+G>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.H), "<Alt+Shift+H>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.I), "<Alt+Shift+I>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.J), "<Alt+Shift+J>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.K), "<Alt+Shift+K>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.L), "<Alt+Shift+L>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.M), "<Alt+Shift+M>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.N), "<Alt+Shift+N>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.O), "<Alt+Shift+O>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.P), "<Alt+Shift+P>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Q), "<Alt+Shift+Q>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.R), "<Alt+Shift+R>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.S), "<Alt+Shift+S>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.T), "<Alt+Shift+T>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.U), "<Alt+Shift+U>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.V), "<Alt+Shift+V>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.W), "<Alt+Shift+W>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.X), "<Alt+Shift+X>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Y), "<Alt+Shift+Y>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Z), "<Alt+Shift+Z>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.R), "<Ctrl+Alt+R>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.S), "<Ctrl+Alt+S>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.T), "<Ctrl+Alt+T>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.U), "<Ctrl+Alt+U>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.V), "<Ctrl+Alt+V>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.W), "<Ctrl+Alt+W>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.X), "<Ctrl+Alt+X>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Y), "<Ctrl+Alt+Y>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Z), "<Ctrl+Alt+Z>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.A), "<Ctrl+Alt+A>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.B), "<Ctrl+Alt+B>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.C), "<Ctrl+Alt+C>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.D), "<Ctrl+Alt+D>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.E), "<Ctrl+Alt+E>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F), "<Ctrl+Alt+F>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.G), "<Ctrl+Alt+G>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.H), "<Ctrl+Alt+H>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.I), "<Ctrl+Alt+I>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.J), "<Ctrl+Alt+J>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.K), "<Ctrl+Alt+K>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.L), "<Ctrl+Alt+L>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.M), "<Ctrl+Alt+M>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.N), "<Ctrl+Alt+N>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.O), "<Ctrl+Alt+O>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.P), "<Ctrl+Alt+P>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F1), "<Ctrl+Shift+F1>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F2), "<Ctrl+Shift+F2>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F3), "<Ctrl+Shift+F3>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F4), "<Ctrl+Shift+F4>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F5), "<Ctrl+Shift+F5>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F6), "<Ctrl+Shift+F6>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F7), "<Ctrl+Shift+F7>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F8), "<Ctrl+Shift+F8>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F9), "<Ctrl+Shift+F9>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F10), "<Ctrl+Shift+F10>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F11), "<Ctrl+Shift+F11>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F12), "<Ctrl+Shift+F12>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F9), "<Ctrl+Alt+F9>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F10), "<Ctrl+Alt+F10>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F11), "<Ctrl+Alt+F11>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F12), "<Ctrl+Alt+F12>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F1), "<Alt+Shift+F1>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F2), "<Alt+Shift+F2>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F3), "<Alt+Shift+F3>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F4), "<Alt+Shift+F4>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F5), "<Alt+Shift+F5>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F6), "<Alt+Shift+F6>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F7), "<Alt+Shift+F7>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F8), "<Alt+Shift+F8>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F9), "<Alt+Shift+F9>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F10), "<Alt+Shift+F10>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F11), "<Alt+Shift+F11>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F12), "<Alt+Shift+F12>");
            _map.Add((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.Return), "<Alt+Enter>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Add), "<Ctrl+Add>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Subtract), "<Ctrl+Subtract>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Space), "<Ctrl+Shift+Space>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.D0), "<Ctrl+Shift+0>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.D1), "<Ctrl+Shift+1>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.D2), "<Ctrl+Shift+2>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.D3), "<Ctrl+Shift+3>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.D4), "<Ctrl+Shift+4>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.D5), "<Ctrl+Shift+5>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.D6), "<Ctrl+Shift+6>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.D7), "<Ctrl+Shift+7>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.D8), "<Ctrl+Shift+8>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.D9), "<Ctrl+Shift+9>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.D0), "<Ctrl+Alt+0>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.D1), "<Ctrl+Alt+1>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.D2), "<Ctrl+Alt+2>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.D3), "<Ctrl+Alt+3>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.D4), "<Ctrl+Alt+4>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.D5), "<Ctrl+Alt+5>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.D6), "<Ctrl+Alt+6>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.D7), "<Ctrl+Alt+7>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.D8), "<Ctrl+Alt+8>");
            _map.Add((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.D9), "<Ctrl+Alt+9>");

        }

        System.Windows.Forms.Keys _key;

        public KeyCombination()
        {
            _key = System.Windows.Forms.Keys.None;
        }

        public KeyCombination(Keys keyData)
            : this()
        {
            _key = keyData;
        }

        bool _sendKeysToHandler;
        bool _ignoreMappedCommand;
        public KeyCombination(Keys keyData, bool sendKeysToHandler, bool ignoreMappedCommand)
            : this(keyData)
        {
            _sendKeysToHandler = sendKeysToHandler;
            _ignoreMappedCommand = ignoreMappedCommand;
        }

        public KeyCombination(Keys keyData, bool sendKeysToHandler)
            : this(keyData, sendKeysToHandler, false)
        {
        }

        public KeyCombination(params Keys[] keys)
            : this()
        {
            foreach (Keys key in keys)
            {
                _key = _key | key;
            }

        }
        public KeyCombination Control
        {
            get
            {
                _key = _key | System.Windows.Forms.Keys.Control;
                return this;
            }
        }
        public KeyCombination Alt
        {
            get
            {
                _key = _key | System.Windows.Forms.Keys.Alt;
                return this;
            }
        }
        public KeyCombination Shift
        {
            get
            {
                _key = _key | System.Windows.Forms.Keys.Shift;
                return this;
            }
        }
        public KeyCombination Key(System.Windows.Forms.Keys key)
        {
            _key = _key | key;
            return this;
        }
        public KeyCombination Enter
        {
            get
            {
                return Key(System.Windows.Forms.Keys.Enter);
            }
        }
        public KeyCombination Delete
        {
            get
            {
                return Key(System.Windows.Forms.Keys.Delete);
            }
        }
        public KeyCombination Tab
        {
            get
            {
                return Key(System.Windows.Forms.Keys.Tab);
            }
        }
        public KeyCombination Left
        {
            get
            {
                return Key(System.Windows.Forms.Keys.Left);
            }
        }
        public KeyCombination Right
        {
            get
            {
                return Key(System.Windows.Forms.Keys.Right);
            }
        }
        public KeyCombination Up
        {
            get
            {
                return Key(System.Windows.Forms.Keys.Up);
            }
        }
        public KeyCombination Down
        {
            get
            {
                return Key(System.Windows.Forms.Keys.Down);
            }
        }
        public override string ToString()
        {
            return string.Format("KeyCombination ({0})", _key.ToString());
        }

        public static implicit operator Text(KeyCombination k)
        {
            return k._key;
        }
        public static string KeysToString(System.Windows.Forms.Keys k)
        {

            string r;
            if (_map.TryGetValue(k, out r))
                return r;
            switch (k)
            {
                case Keys.None:
                    return "<>";
                default:
                    return "<" + new System.Windows.Forms.KeysConverter().ConvertToString(k).Replace("Inicio", "Home").Replace("Fin", "End") + ">";
            }

        }

        public override bool Equals(object obj)
        {
            KeyCombination k = obj as KeyCombination;
            if (k != null && k._key == _key)
                return true;
            return base.Equals(obj);
        }
        public override int GetHashCode()
        {
            return _key.GetHashCode();
        }
        public static implicit operator string(KeyCombination k)
        {
            return (Text)k;
        }

        internal override bool IsRepeatedInMultiSelection(CheckKeyContext checkKeyContext)
        {
            if (_ignoreMappedCommand) return true;
            var cmd = Command.GetActionFor(_key, checkKeyContext);
            if (cmd != null)
                return cmd.IsRepeatedInMultiSelection(checkKeyContext);
            return true;
        }

        internal override void CheckTriggerApplies(Trigger trigger, bool ignoredEnabled, bool includeExpressions, RunListener runThis)
        {
            trigger.DoOnCommand(delegate(Command obj)
                                    {
                                        if (obj.Equals(this))
                                        {
                                            runThis(action1 => action1(this), action => action());
                                        }

                                    });
        }


        internal override Command _GetCommandFromKeys(Action<KeyContextResult> checkKeyContext)
        {
            if (_ignoreMappedCommand) return null;
            return GetActionFor(GetWinformsKey(), result => checkKeyContext(result));
        }

        internal override void DefaultAction(EventHandler handler, CommandInvokationStuff stuff, Action defaultAction)
        {
            var commandAcordingToKey = Firefly.Box.Command.GetActionFor(GetWinformsKey(), handler.CheckKeyContext);
            if (commandAcordingToKey != null && !_ignoreMappedCommand)
            {
                ((Command)commandAcordingToKey).DefaultAction(handler, stuff, defaultAction);
            }
            else
            {
                if (_sendKeysToHandler)
                    handler.ProcessUnhandledCommand(this, () => handler.SendKeys(GetWinformsKey()));
                else
                    defaultAction();
            }
        }

        internal override KeyCombination GetKeys()
        {
            return this;
        }

        public Keys GetWinformsKey()
        {
            return _key;
        }

        internal override string GetKeyText()
        {
            return (Text)this;
        }

        internal override void _DoWhileCurrentHandledKeyIs(Action<string, Action> doWhileCurrentHandledKeyIs, Action action)
        {
            doWhileCurrentHandledKeyIs((Text)this, action);
        }

        internal override void TranslateKey(Command ifMatchesThisCommand, Action<Command> runThis, CheckKeyContext checkKeyContext)
        {
            if (_ignoreMappedCommand) return;
            if (Firefly.Box.Command.DoesKeyMatchAction(GetWinformsKey(), ifMatchesThisCommand, checkKeyContext))
                runThis(this);
        }
    }

    static class KeyBoard
    {
        public static KeyCombination Control
        {
            get
            {
                return new KeyCombination().Control;
            }
        }
        public static KeyCombination Alt
        {
            get
            {
                return new KeyCombination().Alt;
            }
        }
        public static KeyCombination Shift
        {
            get
            {
                return new KeyCombination().Shift;
            }
        }
        public static KeyCombination Enter
        {
            get
            {
                return Key(System.Windows.Forms.Keys.Enter);
            }
        }
        public static KeyCombination Delete
        {
            get
            {
                return Key(System.Windows.Forms.Keys.Delete);
            }
        }
        public static KeyCombination Tab
        {
            get
            {
                return Key(System.Windows.Forms.Keys.Tab);
            }
        }
        public static KeyCombination Left
        {
            get
            {
                return Key(System.Windows.Forms.Keys.Left);
            }
        }
        public static KeyCombination Right
        {
            get
            {
                return Key(System.Windows.Forms.Keys.Right);
            }
        }
        public static KeyCombination Up
        {
            get
            {
                return Key(System.Windows.Forms.Keys.Up);
            }
        }
        public static KeyCombination Down
        {
            get
            {
                return Key(System.Windows.Forms.Keys.Down);
            }
        }
        public static KeyCombination Key(System.Windows.Forms.Keys k)
        {
            return new KeyCombination(k);
        }
    }
}
