
using System;
using Firefly.Box.Advanced;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.Data
{
    public partial class TextColumn
    {
        public static implicit operator Text(TextColumn column)
        {
            if (ReferenceEquals(column, null))
                return null;
            return column.Value;
        }
        public static bool operator ==(TextColumn a, Text b)
        {
            if (((object)a) == null)
                return b == null;
            if (ReferenceEquals(b, null))
                return false;
            return a.Value == b;
            
        }
        public static bool operator !=(TextColumn a, Text b)
        {
            if (((object)a) == null)
                return b != null;
            if (ReferenceEquals(b, null))
                return true;
            return a.Value != b;
        }
        public static Text operator +(TextColumn a, Text b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value + b;
        }
        public static Text operator +(Text a, TextColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a + b.Value;
        }
        public static Text operator +(TextColumn a, TextColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value + b.Value;
        }
        public static Bool operator >=(TextColumn a, Text b)
        {
            if (ReferenceEquals(a.Value,null)|| ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return a.Value.CompareTo(b) >= 0;
        }
        public static Bool operator <=(TextColumn a, Text b)
        {
            if (ReferenceEquals(a.Value, null) || ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return a.Value.CompareTo(b) <= 0;
        }
        public static Bool operator >=(Text a, TextColumn b)
        {
            if (ReferenceEquals(b.Value, null) || ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return a.CompareTo(b.Value) >= 0;
        }
        public static Bool operator <=(Text a, TextColumn b)
        {
            if (ReferenceEquals(b.Value, null) || ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return a.CompareTo(b.Value) <= 0;
        }
        public static Bool operator >(Text a, TextColumn b)
        {
            if (ReferenceEquals(b.Value, null) || ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return a.CompareTo(b.Value) > 0;
        }
        public static Bool operator <(Text a, TextColumn b)
        {
            if (ReferenceEquals(b.Value, null) || ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return a.CompareTo(b.Value) < 0;
        }
        public static Bool operator >=(TextColumn a, TextColumn b)
        {
            if (ReferenceEquals(a.Value, null) || ReferenceEquals(a, null) || ReferenceEquals(b, null)||ReferenceEquals(b.Value,null))
                return null;
            return a.Value.CompareTo(b.Value) >= 0;
        }
        public static Bool operator <=(TextColumn a, TextColumn b)
        {
            if (ReferenceEquals(a.Value, null) || ReferenceEquals(a, null) || ReferenceEquals(b, null) || ReferenceEquals(b.Value, null))
                return null;
            return a.Value.CompareTo(b.Value) <= 0;
        }
        public static implicit operator string (TextColumn f)
        {
            return f.Value;
        }

        public override bool Equals(object obj)
        {
            return base.Equals(obj);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        internal ButtonSource GetButtonSource()
        {
            var x = Value;
            if (IsNull(x))
                x = null;
            return new myButtonSource(InternalCleared ? Text.Empty : x, this);
        }
        class myButtonSource:ButtonSource
        {
            Text _value;
            TextColumn _parent;

            public myButtonSource(Text value, TextColumn parent)
            {
                _value = value;
                _parent = parent;
            }

            public void DisplayImageOn(ImageUser user)
            {
                user.SetImagePath(_value??_parent.NullDisplayText);
            }

            public void DisplayOn(DataDisplayer display, string usingThisFormat)
            {
                _parent.GetDisplayTextProvider(usingThisFormat, true).DisplayOn(display, _value, false);
            }
        }
    }
}

