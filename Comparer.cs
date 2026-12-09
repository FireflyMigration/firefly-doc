using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box.Data.Advanced;

namespace Firefly.Box.Advanced
{
    /// <summary>
    /// This class is used to compare any two objects while gracefully handling null in either one of them.
    /// </summary>
    public static class Comparer
    {
        /// <summary>
        /// compare two objects, while gracefully handle null in either one of them
        /// </summary>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <returns>1 if a is greater than b, -1 if a is less then b and 0 if they are equal</returns>
        public static int Compare(object a, object b)
        {
            return Compare(a, b, false);
        }

        /// <summary>
        /// compare two objects, while gracefully handle null in either one of them
        /// </summary>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <returns>1 if a is greater than b, -1 if a is less then b and 0 if they are equal</returns>
        public static int Compare(object a, object b, bool throwExceptions)
        {
            if (ReferenceEquals(a, b))
                return 0;
            {
                var aa = a as ColumnBase;
                if (aa != null)
                    a = aa.Value;
                var bb = b as ColumnBase;
                if (bb != null)
                    b = bb.Value;
            }
            var s = a as string;
            if (s != null)
                a = new Text( s.TrimEnd(' '));
            s = b as string;
            if (s != null)
                b = s.TrimEnd(' ');

            IComparable aComparable = a as IComparable;
            if (ReferenceEquals(aComparable, null))
            {
                if (a is byte[] && b is byte[])
                {
                    var ara = a as byte[];
                    var arb = b as byte[];
                    for (int i = 0; i < ara.Length; i++)
                    {
                        if (arb.Length <= i)
                            return 1;
                        var r = Compare(ara[i], arb[i], throwExceptions);
                        if (r != 0)
                            return r;

                    }
                    if (arb.Length > ara.Length)
                        return -1;
                    return 0;
                }
                else if (a is byte[] && b == null)
                    return -1;
                else if (b is byte[] && a == null)
                    return 1;
                return ReferenceEquals(b, null) ? 0 : 1;
            }
            if (ReferenceEquals(b, null))
                return -1;
            if (a is DBNull)
            {
                if (b is DBNull)
                    return 0;
                else
                    return -1;
            }
            else if (b is DBNull)
                return 1;
            var ta = a.GetType();
            var tb = b.GetType();
            if (ta != tb)
            {
                if (a is long && b is int)
                    b = (long)(int)b;
                else if (a is decimal)
                {
                    if (b is int)
                        b = (decimal)(int)b;
                    else if (b is long)
                        b = (decimal)(long)b;
                }
                else if (a is int)
                {
                    if (b is long)
                    {
                        a = (long)(int)a;
                        aComparable = (IComparable)a;
                    }
                    else if (b is decimal)
                    {
                        aComparable = (decimal)(int)a;
                        a = aComparable;
                    }
                }
            }
            if (throwExceptions)
                return aComparable.CompareTo(b);
            try
            {
                return aComparable.CompareTo(b);
            }
            catch
            {
                return 1;
            }
        }
        internal static bool DoIfNotNull(object a, object b, Func<bool> comparer)
        {
            if (a == null)
                return b == null;
            if (b == null)
                return false;

            return comparer();
        }

        public static bool Equal(object a, object b)
        {
            if (a == null)
                return b == null;
            if (b == null)
                return false;
            var ba = a as byte[];
            if (ba != null)
            {
                var bb = b as byte[];
                if (bb == null)
                {
                    Text bs ;
                    if (Text.TryCast(b,out bs)) {
                        return ba.Length == 0 && bs.Length == 0;
                    }
                    return false;
                }
                if (ba.Length != bb.Length)
                    return false;
                for (int i = 0; i < ba.Length; i++)
                {
                    if (!ba[i].Equals( bb[i]))
                        return false;
                }
                return true;
            }
            Number nn = null;
            if (a is string)
                a = (Text)(string)a;
            else if (a is bool)
                a = (Bool)(bool)a;
            else if (Number.TryCast(a, out nn))
                a = nn;
            return a.Equals(b);
        }


    }
}