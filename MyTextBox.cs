using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Firefly.Box.Testing;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.UI
{
    class MyMaskedTextBox : System.Windows.Forms.TextBox, Mask.MaskHelper
    {
        void SetSelectionStart(int ss)
        {
            SelectionStart = ss;
            if (Multiline)
                ScrollToCaret();
        }

        bool _ignoreMask;
        protected internal bool IgnoreMask
        {
            get { return AlwaysIgnoreMask() || _ignoreMask; }
            set { _ignoreMask = value; }
        }

        protected virtual bool AlwaysIgnoreMask()
        {
            return base.Multiline;
        }
        public MyMaskedTextBox()
        {
            _mask = new Mask(new Mask.Builder(this));
        }

        Mask _mask;
        public Mask Mask
        {
            get { return _mask; }
            set
            {
                _mask = value;
                if (IgnoreMask)
                    MaxLength = _mask.MaxLength;
                else
                    MaxLength = int.MaxValue;
                if (_mask != null)
                    SetTextWithoutRaisingTextChanged(Text);
            }
        }


        bool _overrideText = false;
        public override string Text
        {
            get
            {
                return base.Text;
            }
            set
            {
                if (IgnoreMask || _overrideText)
                {
                    if (base.Text != value)
                    {
                        base.Text = value;
                    }
                    return;
                }

                bool happened = false;
                Mask.ProcessTextSet(value, _trimReadOnlyNumberData || !ReadOnly, val =>
                {
                    SetTextAndPreserveSelection(val);
                    happened = true;
                });
                if (!happened)
                    if (base.Text != value)
                        base.Text = value;
            }
        }

        bool _trimReadOnlyNumberData = true;
        protected internal bool TrimReadOnlyNumberData { get { return _trimReadOnlyNumberData; } set { _trimReadOnlyNumberData = value; } }

        public new virtual void SelectAll()
        {
            base.SelectAll();
        }

        public virtual void SelectOnEnter()
        {
            if (IgnoreMask)
                base.SelectAll();
            else
                Mask.SelectData((i, i1) => DoSelect(i, i1, true));
            if (Multiline)
                ScrollToCaret();

        }

        int CaretIndex
        {
            get
            {
                if (SelectionLength > 0 && ContainsFocus)
                {
                    Point p;
                    if (GetCaretPos(out p))
                    {
                        var x = LOWORD((int)SendMessage(new HandleRef((object)this, this.Handle), 215, 0, MAKELONG(p.X, p.Y)));
                        if (x != ushort.MaxValue)
                            return x;
                    }
                }
                return SelectionStart + SelectionLength;
            }
        }

        [DllImport("user32.dll")]
        static extern bool GetCaretPos(out Point lpPoint);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern IntPtr SendMessage(HandleRef hWnd, int msg, int wParam, int lParam);

        static int MAKELONG(int low, int high)
        {
            return high << 16 | low & (int)ushort.MaxValue;
        }


        static int LOWORD(int n)
        {
            return n & (int)ushort.MaxValue;
        }
        public virtual void DoSelect(int start, int length, bool selectingBackward)
        {
            var s = Text;
            if (s.Length > start)
                switch (s[start])
                {
                    case '\n':
                        if (selectingBackward)
                            start--;
                        else
                            start++;
                        break;
                }
            if (start >= s.Length)
            {
                try
                {
                    _overrideText = true;
                    Text = Text.PadRight(start);

                }
                finally
                {
                    _overrideText = false;
                }
            }
            Select(start, length);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x302) // WM_PASTE
            {
                var handled = true;
                PasteForTesting(Clipboard.GetText, () => handled = false);
                if (handled)
                    return;
            }
            base.WndProc(ref m);
        }

        internal void PasteForTesting(Func<string> clipboardText, Action callBasePaste)
        {
            if (ReadOnly)
                return;
            if (UserAboutToEditReturnTrueToStopHip())
                return;

            if (IgnoreMask)
            {
                callBasePaste();
                return;
            }
            else
            {
                var s = TranslatePaste(clipboardText());
                if (s != null && !Multiline)
                    s = s.Replace("\r", "").Replace("\n", "");
                Mask.Paste(s, SelectionStart, SelectionLength, c =>
                {
                    if (InvalidChar != null)
                        InvalidChar(c);
                }, (selectionStart, result) =>
                {
                    Text = result;
                    DoSelect(selectionStart, 0, false);
                });
            }



        }

        protected virtual string TranslatePaste(string text)
        {
            return text;
        }

        protected override void OnKeyPress(System.Windows.Forms.KeyPressEventArgs e)
        {

            if (IgnoreMask)
            {
                base.OnKeyPress(e);
                return;
            }


            if (e.KeyChar == '\b')
            {
                BackSpace();
                e.Handled = true;
                return;
            }

            if (char.IsControl(e.KeyChar) && !(e.KeyChar == '\r' && AcceptsReturn && IgnoreMask))
                return;
            e.Handled = true;

            if (ReadOnly)
                return;
            Action<char> processChar = (c) => { };
            processChar = (c) =>
            {
                Mask.ProcessChar(SelectionStart, SelectionLength, c, (p, r) =>
                {
                    Text = r;
                    SetSelectionStart(p);
                    _textChangedInMask();
                }, () =>
                {
                    if (SelectionStart < Mask.MaxLength)
                    {
                        if (InvalidChar != null)
                            InvalidChar(e.KeyChar);
                    }
                    if (LengthExceeded != null)
                        LengthExceeded();


                });
                if (c == '\r')
                    processChar('\n');

            };


            processChar(e.KeyChar);
        }
        internal virtual void _textChangedInMask()
        {
        }
        public event Action<char> InvalidChar;
        public event Action LengthExceeded;
        protected override void OnKeyDown(System.Windows.Forms.KeyEventArgs e)
        {
            if ((e.Control && !e.Alt && !e.Shift && !IsInputKey(e.KeyCode)) || (e.KeyCode == Keys.Enter && !AcceptsReturn))
                e.SuppressKeyPress = true;
            if (IgnoreMask)
            {
                base.OnKeyDown(e);
                return;
            }
            if (!e.Control && !e.Shift && !e.Alt)
                switch (e.KeyCode)
                {
                    case System.Windows.Forms.Keys.Right:
                        if (Application.CurrentInputLanguage.Culture.TextInfo.IsRightToLeft)
                            SelectPrevious();
                        else
                            SelectNext();
                        e.Handled = true;
                        break;
                    case System.Windows.Forms.Keys.Left:
                        if (Application.CurrentInputLanguage.Culture.TextInfo.IsRightToLeft)
                            SelectNext();
                        else
                            SelectPrevious();
                        e.Handled = true;
                        break;
                    case System.Windows.Forms.Keys.Delete:
                        e.Handled = true;

                        DeleteKey();

                        break;
                }
        }
        protected virtual bool UserAboutToEditReturnTrueToStopHip()
        {
            return false;
        }

        internal virtual void MarkingChanged()
        {
        }

        internal void UserTypedForTesting(char c)
        {
            Context.Current.UICommands.Flush(false);
            var x = new System.Windows.Forms.KeyPressEventArgs(c);
            OnKeyPress(x);
            if (!char.IsControl(c) && !x.Handled)
                base.Paste(c.ToString());
        }

        internal void ShouldBe(string text)
        {
            Text.ShouldBe(text);
        }
        bool _suppressTextChanged = false;
        protected override void OnTextChanged(EventArgs e)
        {
            if (_suppressTextChanged || _overrideText)
                return;
            if (!IgnoreMask)
            {
                _suppressTextChanged = true;
                try
                {
                    Mask.ProcessTextSet(Text, _trimReadOnlyNumberData || !ReadOnly, SetTextAndPreserveSelection);
                }
                finally
                {
                    _suppressTextChanged = false;
                }
            }
            base.OnTextChanged(e);
        }

        public void SelectNext()
        {
            if (IgnoreMask)
            {
                DoSelect(Math.Min(CaretIndex + 1, Text.Length), 0, false);
                return;
            }
            if (SelectionLength > 0)
            {
                SetSelectionStart(CaretIndex);
                SelectionLength = 0;
            }
            if (SelectionStart >= Text.Length)
                return;
            Mask.SelectNextChar(SelectionStart, false, a => DoSelect(a, 0, false));
            MarkingChanged();
        }

        public virtual void SelectPrevious()
        {
            if (IgnoreMask)
            {
                DoSelect(CaretIndex > 0 ? CaretIndex - 1 : 0, 0, true);
                return;
            }
            Mask.SelectNextChar(CaretIndex, true, a => DoSelect(a, 0, true));
            MarkingChanged();
        }

        void SetTextAndPreserveSelection(string value)
        {
            int i = SelectionStart;
            Text = value;
            SetSelectionStart(i);
        }

        public void DeleteKey()
        {
            if (ReadOnly)
                return;
            if (UserAboutToEditReturnTrueToStopHip())
                return;
            if (SelectionLength > 0)
            {
                Mask.DeleteSelection(SelectionStart, SelectionLength, (i, s) =>
                {
                    Text = s;
                    DoSelect(i, 0, true);
                });
            }
            else
                Mask.DeleteKey(SelectionStart, value =>
                {
                    int i = SelectionStart;
                    Text = value;
                    _textChangedInMask();
                    SetSelectionStart(i);
                });
        }

        public void BackSpace()
        {
            if (ReadOnly)
                return;
            if (UserAboutToEditReturnTrueToStopHip())
                return;
            if (SelectionLength > 0)
            {
                Mask.DeleteSelection(SelectionStart, SelectionLength, (i, s) =>
                {
                    Text = s;
                    DoSelect(i, 0, true);
                });
            }
            else if (SelectionStart == 0)
                _textChangedInMask();
            else
                Mask.SelectNextChar(SelectionStart, true, i =>
                {
                    Mask.DeleteKey(i, a => Text = a);
                    SetSelectionStart(i);
                });

        }

        internal virtual bool AllowNewLineWithoutCR()
        {
            return false;
        }

        bool _twoCharactersNewLine = true;
        public void SetInText(string t)
        {
            if (!AllowNewLineWithoutCR())
            {
                _twoCharactersNewLine = true;
                for (int i = t.Length - 1; i >= 0; i--)
                {
                    if (t[i] == '\n' && (i == 0 || t[i - 1] != '\r'))
                    {
                        _twoCharactersNewLine = false;
                        t = t.Insert(i, "\r");
                    }
                }
            }
            SetTextWithoutRaisingTextChanged(t);
        }
        internal string GetResultText()
        {
            var result = "";
            Context.Current.InvokeUICommand(
                () =>
                {
                    if (!_twoCharactersNewLine)
                        result = Text.Replace("\r\n", "\n");
                    else
                        result = Text;
                });
            return result;
        }

        void SetTextWithoutRaisingTextChanged(string text)
        {
            Context.Current.InvokeUICommand(
                () =>
                {
                    _suppressTextChanged = true;
                    try
                    {
                        Text = text;
                    }
                    finally
                    {
                        _suppressTextChanged = false;
                    }
                });
        }

        public virtual char CharToLower(char c)
        {
            return char.ToLowerInvariant(c);
        }

        public virtual char CharToUpper(char c)
        {
            return char.ToUpperInvariant(c);
        }
    }
    class Mask
    {
        CharInMask[] _charsInMask;
        bool _numeric;
        bool _changesTheString;
        internal Mask(Builder builder)
        {
            builder.ProvideTo(
                (a, n,changesTheString) =>
                {
                    _charsInMask = a;
                    _numeric = n;
                    _changesTheString = changesTheString;
                });
        }
        internal interface MaskHelper
        {
            char CharToLower(char c);
            char CharToUpper(char c);
        }

        internal class Builder : MaskCollector
        {

            MaskHelper _helper;
            public Builder(MaskHelper helper)
            {
                _helper = helper;
            }
            readonly List<CharInMask> _charsInMask = new List<CharInMask>();
            bool _numeric;

            void Add<T>(T c, int length) where T : DataChar, CharInMask
            {
                if (_last != null && _last.GetType() == typeof(T))
                    _last.AddLength(length);
                else
                {
                    _charsInMask.Add(c);
                    c.AddLength(length);
                    _last = c;
                }
            }
            public void AddLowerCase(int i)
            {
                Add(new LowerCase(_helper), i);
            }

            public void AddRestricted(Predicate<char> rull, int length)
            {
                Add(new PredicatedChar(rull), length);
            }

            public void MarkAsNumeric()
            {
                _numeric = true;
            }


            public void AddUpperCase(int i)
            {
                Add(new UpperCase(_helper), i);
            }

            public void AddChar(int i)
            {
                Add(new AllChar(), i);
            }
            public bool HasConstant { get; private set; }
            public void AddConstant(string s)
            {
                HasConstant = true;
                _last = null;
                foreach (var c in s)
                {
                    _charsInMask.Add(new Constant(c));
                }
            }
            class NoMaskCharInMask : DataChar
            {
                public NoMaskCharInMask()
                {
                    base.AddLength(int.MaxValue);
                }

                protected override void ValidateChar(char c, Action invalidChar, Action<char> replaceWith)
                {

                }
                public override void SendValueTo(Action<string> to)
                {
                    to(new string(_chars.ToArray()).TrimEnd(' '));
                }
            }
            abstract class DataChar : CharInMask
            {
                int _length;
                protected List<char> _chars = new List<char>();
                public void AddLength(int i)
                {
                    _length += i;
                }

                public void ProcessTypedChar(char c, int atPosition, ValidInput validInput, Action charAdded, bool startOfText)
                {
                    ProcessPasteChar(c, atPosition, () => { }, () => { }, validInput, charAdded);
                }
                public void ProcessPasteChar(char c, int atPosition, Action SendCharToNextMaskItem, Action invalidInput, ValidInput validInput, Action charAdded)
                {
                    bool validChar = true;
                    ValidateChar(c, () =>
                    {
                        validChar = false;
                        invalidInput();
                    }, x => c = x);

                    if (!validChar) return;

                    validInput(
                        () =>
                        {
                            if (_chars.Count >= _length) return;

                            for (int i = _chars.Count; i < atPosition; i++)
                            {
                                _chars.Add(' ');
                            }
                            _chars.Insert(atPosition, c);
                            charAdded();
                        });
                }

                protected abstract void ValidateChar(char c, Action invalidChar, Action<char> replaceWith);


                public void ResetValueTo(Action<Action<char>> sendCharTo, int remainingChars)
                {
                    _chars.Clear();
                    var j = Math.Min(_length, remainingChars);
                    for (int i = 0; i < j; i++)
                    {
                        sendCharTo(_chars.Add);
                    }
                    for (int i = _chars.Count - 1; i >= 0; i--)
                    {
                        if (_chars[i] == ' ')
                            _chars.RemoveAt(i);
                        else
                            break;
                    }
                }

                public int Length { get { return _length; } }

                public bool HasContent
                {
                    get { return _chars.Count > 0; }
                }

                public bool IsData
                {
                    get { return true; }
                }

                public int DataLength
                {
                    get { return _chars.Count; }
                }

                public int InputCharsLength
                {
                    get { return Length; }
                }

                public virtual void SendValueTo(Action<string> to)
                {
                    to(new string(_chars.ToArray()).PadRight(_length, ' '));
                }

                public void CanSelect(int i, Action yes)
                {
                    if (i >= _chars.Count || _chars[i] != '\n')
                        yes();
                }

                public void Delete(int position)
                {
                    if (position < _chars.Count)
                    {
                        if (_chars[position] == '\r' && position + 1 < _chars.Count && _chars[position + 1] == '\n')
                            _chars.RemoveAt(position);
                        _chars.RemoveAt(position);
                    }
                }

                public void DeleteSelection(int position, int length, Action ok)
                {
                    if (_chars.Count - position > 0)
                        _chars.RemoveRange(position, Math.Min(length, _chars.Count - position));
                    ok();
                }

                public bool CanAccept(string s)
                {
                    return true;
                }


            }
            class Digit : DataChar
            {
                protected override void ValidateChar(char c, Action invalidChar, Action<char> replaceWith)
                {
                    if (NumericFormatClass.NumericChars.IndexOf(c) == -1)
                        invalidChar();
                }
            }
            class PredicatedChar : DataChar
            {
                Predicate<char> _allowed;

                public PredicatedChar(Predicate<char> allowed)
                {
                    _allowed = allowed;
                }

                protected override void ValidateChar(char c, Action invalidChar, Action<char> replaceWith)
                {
                    if (!_allowed(c))
                        invalidChar();
                }
            }
            class AllChar : DataChar
            {


                protected override void ValidateChar(char c, Action invalidChar, Action<char> replaceWith)
                {

                }

            }
            class UpperCase : DataChar
            {
                MaskHelper _helper;
                public UpperCase(MaskHelper helper)
                {
                    _helper = helper;
                }

                protected override void ValidateChar(char c, Action invalidChar, Action<char> replaceWith)
                {
                    replaceWith(_helper.CharToUpper(c));
                    //replaceWith(  c.ToString().ToUpper(CultureInfo.InvariantCulture)[0]);
                }


            }
            class LowerCase : DataChar
            {
                MaskHelper _helper;
                public LowerCase(MaskHelper helper)
                {
                    _helper = helper;
                }

                protected override void ValidateChar(char c, Action invalidChar, Action<char> replaceWith)
                {
                    replaceWith(_helper.CharToLower(c));
                    //replaceWith(c.ToString().ToLower()[0]);
                }
            }
            class Constant : CharInMask
            {
                readonly char _c;

                public Constant(char c)
                {
                    _c = c;
                }

                public void ProcessTypedChar(char c, int atPosition, ValidInput ok, Action charAdded, bool startOfText)
                {
                    if (startOfText)
                    {
                        ok(delegate { });
                        charAdded();
                    }
                }

                public void ResetValueTo(Action<Action<char>> sendCharTo, int remainingChars)
                {
                    sendCharTo(x => { });
                }

                public int Length
                {
                    get { return 1; }
                }

                public bool HasContent
                {
                    get { return false; }
                }

                public bool IsData
                {
                    get { return false; }
                }

                public int DataLength
                {
                    get { return 0; }
                }

                public int InputCharsLength { get { return 0; } }

                public void SendValueTo(Action<string> to)
                {
                    to(_c.ToString());
                }

                public void CanSelect(int i, Action yes)
                {

                }

                public void Delete(int position)
                {

                }

                public void DeleteSelection(int position, int length, Action ok)
                {

                }

                public bool CanAccept(string s)
                {
                    return s == _c.ToString();
                }

                public void ProcessPasteChar(char c, int position, Action SendCharToNextMaskItem, Action invalidInput, ValidInput validInput, Action charAdded)
                {
                    if (c == _c)
                        validInput(charAdded);
                    else
                        SendCharToNextMaskItem();
                }
            }





            public void AddDigit(int i)
            {
                Add(new Digit(), i);
            }

            DataChar _last = null;


            public void ProvideTo(Action<CharInMask[], bool,bool> to)
            {
                if (_charsInMask.Count > 0)
                    to(_charsInMask.ToArray(), _numeric,_changingTheString);
                else
                {
                    var c = new NoMaskCharInMask();
                    to(new[] { c }, false,_changingTheString);
                }
            }
            bool _changingTheString;
            public void ChangingTheString()
            {
                _changingTheString = true;
            }
        }

        public void ProcessChar(int selectionStart, int selectionLength, char c, Action<int, string> andSetResultTo, Action invalidChar)
        {
            bool done = false;
            if (_numeric && c == '.' && Number.ReplacePeriodWithDecimalSeparatorOnUserInput.Value)
                c = Number.DecimalSeparator.Value;
            DoOnCharAtIndex(selectionStart, (position, mask) =>
                mask.ProcessTypedChar(c, position,
                addChar =>
                {
                    if (selectionLength > 0)
                        DeleteSelection(selectionStart, selectionLength, (i, s) => addChar());
                    else
                        addChar();
                },
                () =>
                {
                    done = true;
                    SendContentTo(selectionStart + 1, a =>
                                                      {

                                                          SelectNextChar(selectionStart, false, i => selectionStart = i);
                                                          _lastResult = a.PadRight(selectionStart, ' ');
                                                          andSetResultTo(selectionStart, _lastResult);
                                                      });
                }, selectionStart == 0));
            if (!done)
                invalidChar();

        }
        void DoOnCharAtIndex(int selectionStart, Action<int, CharInMask> whatToDo)
        {
            int position = selectionStart;
            foreach (var mask in _charsInMask)
            {
                if (position < mask.Length)
                {
                    whatToDo(position, mask);
                    break;
                }
                else
                    position -= mask.Length;
            }
        }

        internal delegate void ValidInput(Action addChar);

        internal interface CharInMask
        {
            void ProcessTypedChar(char c, int atPosition, ValidInput validInput, Action charAdded, bool startOfText);
            void ResetValueTo(Action<Action<char>> sendCharTo, int remainingChars);
            int Length { get; }
            bool HasContent { get; }
            bool IsData { get; }
            int DataLength { get; }
            int InputCharsLength { get; }
            void SendValueTo(Action<string> to);
            void CanSelect(int i, Action yes);
            void Delete(int position);
            void DeleteSelection(int position, int length, Action ok);
            bool CanAccept(string s);
            void ProcessPasteChar(char c, int position, Action SendCharToNextMaskItem, Action invalidInput, ValidInput validInput, Action charAdded);
        }




        public void ResetTo(string originalValue)
        {
            int i = 0;
            Action<Action<char>> sendCharTo = to =>
            {
                if (i < originalValue.Length)
                    to(originalValue[i++]);

            };
            foreach (var mask in _charsInMask)
            {
                mask.ResetValueTo(sendCharTo, originalValue.Length - i);
            }

        }

        string _lastResult = null;


        public void SendContentTo(int selectionStart, Action<string> to)
        {
            var result = new StringBuilder();
            foreach (var mask in _charsInMask)
            {
                mask.SendValueTo(a => result.Append(a));
            }
            _lastResult = result.ToString().TrimEnd(' ');
            if (_lastResult.Length < selectionStart)
                _lastResult = _lastResult.PadRight(selectionStart, ' ');


            to(_lastResult);
        }

        public void SelectNextChar(int selectionStart, bool previousChar, Action<int> setSelectionStart)
        {
            int start = selectionStart + (previousChar ? -1 : 1);
            int maxLength = 0;
            foreach (var inMask in _charsInMask)
            {
                maxLength += inMask.Length;
            }
            if (start == maxLength)
                setSelectionStart(start);
            if (start < 0)
                setSelectionStart(0);
            else
                DoOnCharAtIndex(start,
                    (i, mask) =>
                    {
                        bool done = false;
                        mask.CanSelect(i, () =>
                        {
                            done = true;
                            setSelectionStart(start);
                        });
                        if (!done)
                            SelectNextChar(start, previousChar, setSelectionStart);
                    });
        }



        public void DeleteKey(int selectionStart, Action<string> setResult)
        {
            DoOnCharAtIndex(selectionStart, (position, mask) => mask.Delete(position));
            SendContentTo(selectionStart, setResult);
        }

        public void DeleteSelection(int start, int selectionLength, Action<int, string> setResult)
        {
            int position = start;
            int length = selectionLength;
            bool wasAnyThingDone = false;
            foreach (var mask in _charsInMask)
            {
                if (position < mask.Length)
                {
                    if (length > 0)
                    {
                        int internalLength = Math.Min(length, mask.Length - position);
                        mask.DeleteSelection(position, internalLength, () => wasAnyThingDone = true);
                        length -= internalLength;
                    }
                    position = 0;
                }
                else
                {
                    position -= mask.Length;
                }
            }
            if (wasAnyThingDone)
            {
                DoOnCharAtIndex(start, (i, mask) =>
                {
                    bool ok = false;
                    mask.CanSelect(i, () => ok = true);
                    if (!ok)
                        SelectNextChar(start, false, x => start = x);
                });
                SendContentTo(start, s => setResult(start, s));
            }
        }

        public void ProcessTextSet(string text, bool trimNumeric, Action<string> setResult)
        {
            if (text == _lastResult)
                return;
            int i = 0;
            if (string.IsNullOrEmpty(text))
            {
                ResetTo(text);
                SendContentTo(0, setResult);
                return;
            }

            if (_numeric)
                text = text.PadLeft(MaxLength);

            Action done =
                () =>
                {
                    if (_numeric && !Complex && trimNumeric)
                        text = text.Trim();
                    ResetTo(text);
                    SendContentTo(0, setResult);
                };

            foreach (var mask in _charsInMask)
            {
                if (!mask.CanAccept(text.Substring(i, Math.Min(mask.Length, text.Length - i))))
                {
                    done();
                    return;
                }
                i += mask.Length;
                if (i > text.Length)
                    break;
            }
            if (i < text.Length)
                text = text.Remove(i);

            done();
        }

        public bool Complex
        {
            get { return _charsInMask.Length > 1||_changesTheString; }
        }

        public int MaxLength
        {
            get
            {
                int result = 0;
                foreach (var mask in _charsInMask)
                {
                    result += mask.Length;
                }
                return result;
            }
        }
        public int MaxInputCharsLength
        {
            get
            {
                int result = 0;
                foreach (var mask in _charsInMask)
                {
                    result += mask.InputCharsLength;
                }
                return result;
            }
        }

        public void Paste(string text, int start, int length, Action<char> invalidInput, Action<int, string> andSendResultTo)
        {

            if (length > 0)
            {
                DeleteSelection(start, length, delegate
                {
                });
            }
            foreach (var theChar in text)
            {
                var c = theChar;
                if (_numeric && c == '.' && Number.ReplacePeriodWithDecimalSeparatorOnUserInput.Value)
                    c = Number.DecimalSeparator.Value;
                bool keepOnGoing = true;
                bool breakForeach = false;
                while (keepOnGoing)
                {
                    keepOnGoing = false;
                    DoOnCharAtIndex(start, (position, mask) =>
                                           mask.ProcessPasteChar(c, position, () => keepOnGoing = true,
                                               () =>
                                               {
                                                   invalidInput(c);
                                                   breakForeach = true;
                                               }, x => x(),
                                               () => start++));
                    if (keepOnGoing)
                        start++;

                }
                if (breakForeach)
                    break;

            }
            SendContentTo(start, s => andSendResultTo(start, s));

        }

        public void SelectData(Action<int, int> doSelect)
        {
            int lastPosition = 0;
            int firstDataPosition = -1;
            int selectionLength = 0;
            foreach (var mask in _charsInMask)
            {
                if (firstDataPosition == -1 && mask.IsData)
                    firstDataPosition = lastPosition;
                if (mask.DataLength > 0)
                    selectionLength = lastPosition + mask.DataLength - firstDataPosition;
                lastPosition += mask.Length;
            }
            doSelect(Math.Max(firstDataPosition, 0), selectionLength);
        }
    }




}
