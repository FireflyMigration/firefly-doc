using System;
using Firefly.Box.Advanced;
using Firefly.Box.Testing;
using WizardOfOz.Witch;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.Data
{
    partial class NumberColumn
    {
        public static implicit operator Number(NumberColumn v)
        {
            return v.Value;
        }
        public static implicit operator int(NumberColumn v)
        {
            return v.Value;
        }
        public static implicit operator long(NumberColumn v)
        {
            return v.Value;
        }
        public static implicit operator decimal(NumberColumn v)
        {
            return v.Value;
        }
        public static implicit operator uint(NumberColumn v)
        {
            return v.Value;
        }
        public static implicit operator ulong(NumberColumn v)
        {
            return v.Value;
        }
        public static implicit operator short(NumberColumn v)
        {
            return v.Value;
        }
        public static implicit operator double(NumberColumn v)
        {
            return v.Value;
        }
        public static implicit operator byte(NumberColumn v)
        {
            return v.Value;
        }
        public static implicit operator float(NumberColumn v)
        {
            return v.Value;
        }

        public static Number operator +(NumberColumn a, Number b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value + b;
        }
        public static Number operator -(NumberColumn a)
        {
            if (object.ReferenceEquals(a, null))
                return null;
            return -a.Value;
        }
        public static Number operator +(NumberColumn a)
        {
            if (object.ReferenceEquals(a, null))
                return null;
            return a.Value;
        }
        public static Number operator -(NumberColumn a, Number b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value - b;
        }
        public static Number operator *(NumberColumn a, Number b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value * b;
        }

        public static Number operator /(NumberColumn a, Number b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value / b;
        }
        public static Number operator %(NumberColumn a, Number b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value % b;
        }
        public static Number operator +(Number a, NumberColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a + b.Value;
        }
        public static Number operator -(Number a, NumberColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a - b.Value;
        }
        public static Number operator *(Number a, NumberColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a * b.Value;
        }
        public static Number operator /(Number a, NumberColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a / b.Value;
        }
        public static Number operator %(Number a, NumberColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a % b.Value;
        }
        public static Number operator +(NumberColumn a, NumberColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value + b.Value;
        }
        public static Number operator -(NumberColumn a, NumberColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value - b.Value;
        }
        public static Number operator *(NumberColumn a, NumberColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value * b.Value;
        }
        public static Number operator /(NumberColumn a, NumberColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value / b.Value;
        }
        public static Number operator %(NumberColumn a, NumberColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value % b.Value;
        }

        public static Bool operator >(Number a, NumberColumn b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            var bn = b.Value;
            if (ReferenceEquals(bn, null))
                return null;
            return a > bn;
        }
        public static Bool operator <(Number a, NumberColumn b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            var bn = b.Value;
            if (ReferenceEquals(bn, null))
                return null;
            return a < bn;
        }
        public static Bool operator >=(Number a, NumberColumn b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            var bn = b.Value;
            if (ReferenceEquals(bn, null))
                return null;
            return a >= bn;
        }
        public static Bool operator <=(Number a, NumberColumn b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            var bn = b.Value;
            if (ReferenceEquals(bn, null))
                return null;
            return a <= bn;
        }
    }
}

