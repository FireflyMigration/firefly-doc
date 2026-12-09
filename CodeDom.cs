using System;
using System.Collections.Generic;
using System.Text;
using System.CodeDom;

namespace Firefly.Box.UI.Designer
{
    class CodeDom
    {
        public static bool Compare(CodeExpression a, CodeExpression b)
        {
            if (a == null || b == null) return false;
            if (a.GetType() != b.GetType()) return false;

            {
                CodeFieldReferenceExpression A = a as CodeFieldReferenceExpression;
                if (A != null)
                {
                    CodeFieldReferenceExpression B = (CodeFieldReferenceExpression)b;
                    return A.FieldName == B.FieldName && Compare(A.TargetObject, B.TargetObject);
                }
            }

            {
                CodePropertyReferenceExpression A = a as CodePropertyReferenceExpression;
                if (A != null)
                {
                    CodePropertyReferenceExpression B = (CodePropertyReferenceExpression)b;
                    return A.PropertyName == B.PropertyName && Compare(A.TargetObject, B.TargetObject);
                }
            }

            {
                CodeMethodReferenceExpression A = a as CodeMethodReferenceExpression;
                if (A != null)
                {
                    CodeMethodReferenceExpression B = (CodeMethodReferenceExpression)b;
                    return A.MethodName == B.MethodName && Compare(A.TargetObject, B.TargetObject);
                }
            }

            {
                CodeObjectCreateExpression A = a as CodeObjectCreateExpression;
                if (A != null)
                {
                    CodeObjectCreateExpression B = (CodeObjectCreateExpression)b;
                    if (A.Parameters.Count != B.Parameters.Count) return false;
                    for (int i = 0; i < A.Parameters.Count; i++)
                    {
                        if (!Compare((CodeExpression)A.Parameters[i], (CodeExpression)B.Parameters[i]))
                            return false;
                    }
                    return A.CreateType.BaseType == B.CreateType.BaseType;
                }
            }
            if (a is CodeThisReferenceExpression) return true;
            return false;
        }
    }
}
