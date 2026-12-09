using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box.Advanced;
using WizardOfOz.Witch;
using WizardOfOz.Witch.Types;
using NumberColumn=Firefly.Box.Data.NumberColumn;

namespace Firefly.Box.Data
{
    public partial class TimeColumn
    {
        public static implicit operator Time(TimeColumn column)
        {
            if (ReferenceEquals(column, null))
                return null;
            return column.Value;
        }
        public static implicit operator TimeSpan(TimeColumn column)
        {
            if (ReferenceEquals(column, null))
                return TimeSpan.MinValue;
            return column.Value;
        }
        public static Time operator + (TimeColumn a,TimeColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value + b.Value;
        }
        public static Time operator +(TimeColumn a, Number b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value + b;
        }
        public static Time operator +(Number a, TimeColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a + b.Value;
        }
        public static Time operator -(TimeColumn a, TimeColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value - b.Value;
        }
        public static Time operator -(TimeColumn a, Number b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value - b;
        }
    }
}

