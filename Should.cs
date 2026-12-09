using System;
using System.Collections;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using Firefly.Box.Data.Advanced;
using Comparer = Firefly.Box.Advanced.Comparer;
using System.Linq.Expressions;

namespace Firefly.Box.Testing
{
    public static class Should
    {
        static bool _showMessageAnyway;
        public static Size __sizeForMeasureStringForTesting;

        static void DoAssert(bool condition, string message, params object[] args)
        {
            if (!condition)
            { 
                if (message == null)
                {
                    message = string.Empty;
                }
                else if ((args != null) && (args.Length > 0))
                {
                    message = string.Format(message, args);
                }
                System.Diagnostics.Trace.WriteLine(message);
                throw new Exception(message);
            }  
            if (_showMessageAnyway)
                Debug.WriteLine(message);  
        }
        static bool _deleted = false;
        static bool TestAreEqual(object expected, object actual, StringBuilder errorMessage)
        {
            if ((expected != null) || (actual != null))
            {
                if ((expected == null) || (actual == null))
                {
                    if (expected == null && actual.ToString() != "null")
                    {
                        expected = "null";
                    }
                    else if (actual == null && expected.ToString() != "null")
                        actual = "null";
                    else
                    {
                        errorMessage.AppendFormat("The {0} is null\r\n", expected == null ? "expected" : "actual");
                        return false;
                    }
                }
                if (expected.GetType().IsArray && actual.GetType().IsArray)
                {
                    return CompareArrays(expected, actual, errorMessage);

                }
                if (!actual.Equals(expected))
                {
                    string newMessage = "";
                    if (!expected.ToString().Equals(actual.ToString()))
                    {
                        int diffIndex = GetDiffIndex(expected.ToString(), actual.ToString());
                        //newMessage += string.Format("Expected \"{1}\" but got \"{2}\"\r\n The different is in position {0} \r\n", diffIndex, expected, actual);
                        newMessage += "The expected - " + expected.ToString().Replace("\r", "\\r").Replace("\n", "\\n").Replace("\f", "\\f").Replace("\0", "\\0") + "\r\n";
                        newMessage += "The actual   - " + actual.ToString().Replace("\r", "\\r").Replace("\n", "\\n").Replace("\f", "\\f").Replace("\0", "\\0") + "\r\n";
                        newMessage += new string('-', diffIndex + 15) + "^ (" + diffIndex.ToString() + ")";
                    }
                    else
                        newMessage += "The expected and the actual are not equal" + "\r\n";
                    errorMessage.Append(newMessage);
                    if (!_deleted)
                        System.IO.File.Delete("LastAssert.txt");
                    _deleted = true;
                    using (var sw = new StreamWriter("LastAssert.txt", true))
                    {
                        sw.WriteLine(errorMessage.ToString());
                        
                        sw.WriteLine();
                        
                    }
                    return false;
                }
            }
            return true;
        }

        static int GetDiffIndex(string expected, string actual)
        {
            string strLong, strShort;
            if (expected.Length > actual.Length)
            {
                strLong = expected;
                strShort = actual;
            }
            else
            {
                strLong = actual;
                strShort = expected;
            }

            int diffIndex = 0;
            foreach (char c in strShort)
            {
                if (c != strLong[diffIndex])
                    return diffIndex;
                diffIndex++;
            }
            return strShort.Length;
        }

        static bool CompareArrays(object expected, object actual, StringBuilder errorMessage)
        {
            var expectedArray = (Array)expected;
            var actualArray = (Array)actual;
            if (expectedArray.Rank > 1 || actualArray.Rank > 1)
            {
                errorMessage.AppendLine("Doe's not support Equal test for more than one-dimensional array");
                return false;
            }


            if (expectedArray.Length != actualArray.Length)
            {
                errorMessage.AppendFormat("Expected for {0} items in the array but was actual {1} items in the array\r\n", expectedArray.Length, actualArray.Length);
                return false;
            }
            for (int i = 0; i < expectedArray.Length; i++)
            {
                if (!TestAreEqual(expectedArray.GetValue(i), actualArray.GetValue(i), errorMessage))
                {
                    errorMessage.AppendFormat("The data was diffrent in item {0} in the Array\r\n", i);
                    return false;
                }
            }
            return true;
        }

        internal static void EqualWithSource(Text expected, Text actual, Text source)
        {
            Equal(expected, actual, "\r\nThe Source   - " + source + "\r\n");
        }

        internal static void EqualAsArray(Text expected, Text actual, Text source)
        {
            if (expected.Length != actual.Length)
            {
                EqualWithSource(expected, actual, source);
            }
            else
            {
                Text tempSource = source;
                if (expected.Length != source.Length)
                    tempSource += new Text(" ", expected.Length - source.Length);

                string message = "\r\nI Sou I Exp I Act I Err I Pos I\r\nI-----I-----I-----I-----I-----I\r\n";
                for (int i = 0; i < expected.Length; i++)
                {
                    int mod = i % 100;
                    message += string.Format("I  {0}  I  {1}  I  {2}  I  {3}  I {4}  I\r\n", tempSource[i], expected[i], actual[i], actual[i] == expected[i] ? " " : "X", (mod < 10 ? " " : "") + mod.ToString("0"));
                }

                Equal(expected.ToString(), actual.ToString(), message);
            }
        }

        internal static void Equal(object expected, object actual)
        {
            Equal(expected, actual, string.Empty);
        }

        internal static void Equal(object expected, object actual, string message)
        {
            TestAreEqual(expected, actual, message);
        }

        private static void TestAreEqual(object expected, object actual, string message)
        {
            var erorrMessage = new StringBuilder();
            erorrMessage.AppendLine(message);
            bool condition = TestAreEqual(expected, actual, erorrMessage);
            DoAssert(condition, erorrMessage.ToString());
        }

        #region True
        internal static void True(bool condition)
        {
            True(condition, "Should Be True", null);
        }

        internal static void True(bool condition, string message)
        {
            True(condition, message, null);
        }

        internal static void True(bool condition, string message, params object[] args)
        {
            DoAssert(condition, message, args);
        }
        #endregion

        #region False
        internal static void False(bool condition)
        {
            False(condition, "Should Be False", null);
        }

        internal static void False(bool condition, string message)
        {
            False(condition, message, null);
        }

        internal static void False(bool condition, string message, params object[] args)
        {
            DoAssert(!condition, message, args);
        }
        #endregion

        #region Fail
        internal static void Fail()
        {
            Fail("Was Fail", null);
        }

        internal static void Fail(string message)
        {
            Fail(message, null);
        }
        internal static void Fail(Action whatShouldFail)
        {
            try
            {
                whatShouldFail();
                Fail();
            }
            catch
            {
            }
        }

        internal static void Fail(string message, params object[] args)
        {
            DoAssert(false, message, args);
        }
        #endregion

        #region Instance of a type
        internal static void InstanceOfType(Type expected, object actual)
        {
            InstanceOfType(expected, actual, string.Empty, null);
        }

        internal static void InstanceOfType(Type expected, object actual, string message)
        {
            InstanceOfType(expected, actual, message, null);
        }

        internal static void InstanceOfType(Type expected, object actual, string message, params object[] args)
        {
            bool condition = expected.IsInstanceOfType(actual);
            DoAssert(condition, message, args);
        }
        #endregion

        #region not null
        internal static void NotNull(object anObject)
        {
            NotNull(anObject, string.Empty, null);
        }

        internal static void NotNull(object anObject, string message)
        {
            NotNull(anObject, message, null);
        }

        internal static void NotNull(object anObject, string message, params object[] args)
        {
            bool condition = anObject != null;
            DoAssert(condition, message, args);
        }
        #endregion

        internal static bool ShowMessageAnyway
        {
            set { _showMessageAnyway = value; }
        }

        class DocShouldBe : Doc.DocumentationAttribute
        {
            protected override void DocumentMethod(Firefly.Box.Doc.DocumentItem item, System.Reflection.MethodBase method, Firefly.Box.Doc.SpecialMethodTools tools)
            {
                item.SetSummary("Verifies that the actual value matches the expected value");
                tools.Param(0, "the value to check");
                tools.Param(1, "the expected value");
                tools.Param(2, "A message to put in the exception, if the values doesn't match");
                item.AddRemark("Used mainly for Unit Testing.");
                item.AddRemark("If the value doesn't match the expected value, an exception is thrown");
                item.AddExample("", "DemoBusinessProcess");
            }
        }
        [DocShouldBe]
        public static void ShouldBe<T>(this T value, T expectedValue)
        {
            ShouldBe(value, expectedValue, null);
        }

        public static void ShouldContain(this string text, string value)
        {
            if (text.Contains(value))
                return;
            for (int i = value.Length - 1; i >= 0; i--)
            {
                var j = text.IndexOf(value.Remove(i));
                if (j > -1)
                {
                    ShouldBe(text.Substring(j), value, "Contain failed");

                    return;
                }
            }
            text.Contains(value).ShouldBe(true, string.Format("Did not find:\r\n{0} \r\nin:\r\n{1}", value, text));
        }


        public static void ShouldBeArray(this IEnumerable value, object expected,string message=null)
        {
            var eValue = value.GetEnumerator();
            var eExpected = ((IEnumerable)expected).GetEnumerator();
            bool problem = false;
            using (var sw = new StringWriter())
            {
                sw.WriteLine();
                sw.WriteLine("Expected:".PadRight(40) + "Actual:");
                int i = 0;
                while (eExpected.MoveNext())
                {
                    i++;
                    var result = "Empty";
                    if (eValue.MoveNext())
                        result = (eValue.Current ?? "null").ToString();
                    if (!Comparer.Equal((eExpected.Current??"null").ToString(), result))
                    {
                        problem = true;
                        sw.Write("! ");
                    }
                    else
                    {
                        sw.Write("  ");
                    }
                    sw.WriteLine((eExpected.Current ?? "null").ToString().PadRight(40) + result);
                }
                while (eValue.MoveNext())
                {
                    problem = true;
                    sw.WriteLine("! Empty".PadRight(40) + (eValue.Current ?? "null").ToString());
                }

                if (problem)
                    throw new Exception(sw.ToString());
            }
        }

        public static void ShouldBe(this string value, Text expectedValue)
        {
            ShouldBe<string>(value, expectedValue);
        }

        public static void ShouldBe(this StringBuilder value, string expectedValue)
        {
            ShouldBe(value.ToString(), expectedValue, null);
        }

        public static void ShouldBe<T>(this T value, T expectedValue, string message)
        {
            var c1 = value as ColumnBase;
            var c2 = expectedValue as ColumnBase;
            if (c1 != null && c2 == null)
                Should.Equal(expectedValue, c1.Value, message);
            else
                Should.Equal(expectedValue, value, message);
        }



        public static void ShouldBe<T>(this TypedColumnBase<T> column, T value)
        {
            ShouldBe<T>(column.Value, value, column.Caption);
        }
        public static void ShouldBe(this TypedColumnBase<Bool> column, bool value)
        {
            ShouldBe<Bool>(column, value);
        }

        public static void ShouldBe(this TypedColumnBase<Number> column, int value)
        {
            ShouldBe<Number>(column, value);
        }
        public static void ShouldBe(this TypedColumnBase<Number> column, decimal value)
        {
            ShouldBe<Number>(column, value);
        }
        public static void ShouldBe(this TypedColumnBase<Number> column, double value)
        {
            ShouldBe<Number>(column, value);
        }
        public static void ShouldBe(this TypedColumnBase<Text> column, string value)
        {
            ShouldBe(column, value, column.Caption);
        }

        public static void ShouldBe(this TypedColumnBase<Text> column, string value, string message)
        {
            ShouldBe<Text>(column, value, message);
        }
        public static void ShouldBe(this TypedColumnBase<Text> column, Text value)
        {
            ShouldBe(column, value, null);
        }

        public static void ShouldBe(this TypedColumnBase<Text> column, Text value, string message)
        {
            ShouldBe<Text>(column, value, message);
        }

        public static void ShouldBe(this Text value, string expectedValue)
        {
            ShouldBe<Text>(value, expectedValue);
        }
        public static void ShouldBe(this TypedColumnBase<Number> column, long value)
        {
            ShouldBe<Number>(column, value);
        }


        public static void ShouldBe(this Number value, Number expectedValue)
        {
            ShouldBe<Number>(value, (Number)expectedValue);
        }
        public static void ShouldBe(this Number value, int expectedValue)
        {
            ShouldBe<Number>(value, (Number)expectedValue);
        }
        public static void ShouldBe(this int value, Number expectedValue)
        {
            ShouldBe<Number>(value, (Number)expectedValue);
        }
        public static void ShouldBe(this Number value, int expectedValue, string message)
        {
            ShouldBe<Number>(value, (Number)expectedValue, message);
        }
        public static void ShouldBe(this Number value, double expectedValue)
        {
            ShouldBe<Number>(value, (Number)expectedValue);
        }
        public static void ShouldBe(this Number value, decimal expectedValue)
        {
            ShouldBe<Number>(value, (Number)expectedValue);
        }
        public static void ShouldBe(this Number value, long expectedValue)
        {
            ShouldBe<Number>(value, (Number)expectedValue);
        }
        public static void ShouldBe(this Bool value, bool expectedValue)
        {
            ShouldBe<Bool>(value, expectedValue);
        }
        public static void ShouldBe(this Bool value, bool expectedValue, string message)
        {
            ShouldBe<Bool>(value, expectedValue, message);
        }



        internal static void BeLessThan(int value, int expected)
        {
            DoAssert(value < expected, "{0} is greater of equal than {1}", value, expected);
        }
    }
    public class TempVal : IDisposable
    {

        public static IDisposable Create<T>(Expression<Func<T>> exp, T value,object instance = null)
        {
            var body = (MemberExpression)exp.Body;
            {
                var prop = body.Member as System.Reflection.PropertyInfo;
                if (prop != null)
                {
                    var origValue = prop.GetValue(instance, new object[0]);
                    prop.SetValue(instance, value, new object[0]);
                    return new TempVal(() => prop.SetValue(instance, origValue, new object[0]));
                }
            }

            {
                var prop = (System.Reflection.FieldInfo)body.Member;
                var origValue = prop.GetValue(null);
                prop.SetValue(null, value);
                return new TempVal(() => prop.SetValue(null, origValue));
            }
        }

        Action _onDispose;
        TempVal(Action onDispose)
        {
            _onDispose = onDispose;

        }

        public void Dispose()
        {
            _onDispose();
        }
    }
    public class BulkTester : IDisposable
    {
        int i = 0, errorCount = 0;
        string errors = string.Empty;

        public BulkTester()
        {
        }
        public BulkTester(Action<string, string> test)
        {
            _test = test;
        }
        public void Test(string input, string expectedResult)
        {
            Run(input, () => _test(input, expectedResult));
        }

        Action<string, string> _test = delegate { throw new Exception("TestWasNotDefined"); };

        public void Run(string description, Action test)
        {

            try
            {
                i++;
                test();
            }
            catch (Exception e)
            {
                string additionalInfo = "";
                using (var sr = new System.IO.StringReader(Environment.StackTrace))
                {
                    string line, lastLine = "";
                    while ((line = sr.ReadLine()) != null)
                    {
                        if (line.Contains("System.RuntimeMethodHandle.InvokeMethod"))
                            break;
                        lastLine = line;
                    }
                    int pos = lastLine.IndexOf(":line ");
                    if (pos >= 0)
                        additionalInfo = lastLine.Substring(pos + 1) + ": ";
                }





                errors += string.Format("{3}test {0}{2} - {1}\n\n", i, e.Message, description != string.Empty ? " - " + description : string.Empty, additionalInfo);



                errorCount++;
            }
        }
        public void Run(Action test)
        {
            Run(string.Empty, test);
        }


        public void Dispose()
        {
            if (errors != string.Empty)
                throw new Exception(errorCount + " Tests Failed:\n" + errors);
        }

    }

}
