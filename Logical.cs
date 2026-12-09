using System;
using System.CodeDom;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Firefly.Box;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Testing;
using WizardOfOz.Witch;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;
using Firefly.Box.Advanced;

namespace Firefly.Box
{
    /// <summary>
    /// Represents a basic true/false value. Also Supports Null.
    /// </summary>
    /// <MYEXAMPLE code="DemoBool">Bool behaviour</MYEXAMPLE>
    public abstract partial class Bool : Advanced.DataTypeBase, DataType
    {
        [DebuggerDisplay("true")]
        class BoolTrue : Bool
        {
            protected override bool IsTrue()
            {
                return true;
            }

            protected override Bool Not()
            {
                return False;
            }

            [System.Reflection.Obfuscation]
            public override string ToString()
            {
                return "true";
            }
        }

        [DebuggerDisplay("false")]
        class BoolFalse : Bool
        {
            protected override bool IsTrue()
            {
                return false;
            }

            protected override Bool Not()
            {
                return True;
            }

            [System.Reflection.Obfuscation]
            public override string ToString()
            {
                return "false";
            }
        }

       
        public override string ToString(string format)
        {
            return new BoolRange(null, format, null).ToText(this);
        }


        internal static Bool True = new BoolTrue(), False = new BoolFalse();
        protected Bool()
        {
        }
        bool DataType.IsSpecialNullValue()
        {
            return IsSpecialNullInstance();
        }
        protected virtual bool IsSpecialNullInstance()
        {
            return false;
        }

        internal static Bool CastFromDb(object value)
        {
            Number r2;
            if (Number.TryCast(value, out r2))
                return r2 == 1;
            string s = value as string;
            if (s != null)
                return s == "1";
            return Bool.Cast(value);

        }
        public override bool Equals(object obj)
        {
            Bool b = obj as Bool;
            if (object.ReferenceEquals(b, null))
                if (!Bool.TryCast(obj, out b))
                    return false;
            return IsTrue() == b.IsTrue();
        }
        

        protected abstract bool IsTrue();

        object DataType.ConvertTo(Type type)
        {
            if (type == typeof(bool))
                return IsTrue();
            return this;
        }

        public static bool operator ==(Bool a, Bool b)
        {
            if (ReferenceEquals(a, null))
                return ReferenceEquals(b, null);
            if (ReferenceEquals(b, null))
                return false;
            return a.Equals(b);
        }
        public static bool operator !=(Bool a, Bool b)
        {
            return !(a == b);
        }
        public static Bool operator >(Bool a, Bool b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return Comparer.Compare(a, b) > 0;
        }
        public static Bool operator <(Bool a, Bool b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return Comparer.Compare(a, b) < 0;
        }
        public static Bool operator >=(Bool a, Bool b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return Comparer.Compare(a, b) >= 0;
        }
        public static Bool operator <=(Bool a, Bool b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return Comparer.Compare(a, b) <= 0;
        }


        public static implicit operator Bool(bool b)
        {
            return b ? True : False;
        }
        public static bool operator true(Bool l)
        {
            if (l == null)
                return false;
            return l.IsTrue();
        }
        public static bool operator false(Bool l)
        {
            if (l == null)
                return false;
            return !l.IsTrue();
        }
        public static Bool operator !(Bool l)
        {
            if (ReferenceEquals(l,null))
                return null;
            return l.Not();
        }

        protected virtual Bool Not()
        {
            return !IsTrue();
        }
        
        public static implicit operator bool(Bool l)
        {
            if (l == null)
                return false;
            return l.IsTrue();
        }
        public override int CompareTo(object obj)
        {
            if (obj == null)
                return -1;
            return IsTrue().CompareTo(Cast(obj).IsTrue());
        }

        /// <summary>
        /// Converts to <see cref="System.Boolean"/> 
        /// </summary>
        /// <returns>
        /// Returns a <see cref="System.Boolean"/> representing the current value.
        /// </returns>
        public bool ToBoolean()
        {
            return IsTrue();
        }


        /// <summary>
        /// Returns <see cref="True"/>.
        /// </summary>
        internal static Func<bool> Yes = delegate { return true; };

        internal static Func<bool> No = delegate { return false; };
        [Doc.Cast]
        public static Bool Cast(object value)
        {
            Bool result;
            if (TryCast(value, out result))
                return result;
            var s = value as string;
            if (s == "")
                return False;
            return Convert.ToBoolean(value) ? True : False;
        }
        [Doc.TryCast]
        public static bool TryCast(object value, out Bool result)
        {
            if (value is bool)
            {
                result = (Bool)(bool)value;
                return true;
            }
            if (value == null || DBNull.Value.Equals(value))
            {
                result = null;
                return true;
            }
            if (value is Bool)
            {
                result = (Bool)value;
                return true;
            }

            TypedColumnBase<Bool> boolReference = value as TypedColumnBase<Bool>;
            if (boolReference != null)
            {
                result = boolReference.Value;
                return true;
            }
            
            if (value is Number)
            {
                result = ((Number)value) != 0;
                return true;
            }

            result = null;
            return false;
        }


        /// <summary>Transforms the <see cref="Bool"/> to <returnType/> </summary>
        /// <returns>returns 1 if the value is true. otherwise returns 0</returns>
        public int ToInt()
        {
            return IsTrue() ? 1 : 0;
        }

        

        void DataType.DisplayOn(DataDisplayer display, string usingThisFormat)
        {
            new BoolRange(null, usingThisFormat, "").DisplayOn(display, this, false);
        }
        bool DataType.AreYouAnInputRangeThatFits(DataType data, bool secondPass, bool forListSource)
        {
            return ((DataType)this).CompareTo(data) == 0;
        }


        internal override DataType GetDataType()
        {
            return this;
        }

        internal static Func<bool> From(Bool value)
        {
            return value ? Yes : No;
        }
    }

}