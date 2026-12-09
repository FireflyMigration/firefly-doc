using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using EnvDTE;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch.UI.Designer;

namespace Firefly.Box.UI
{
    interface TypeHelperClient
    {
        Type GetTypeByTypeName(string name);
        void ReportError(Exception exception, string errorInfo);
    }

    class TypeHelper
    {
        Dictionary<Type, object> _typeCache = new Dictionary<Type, object>();
        ContainerSerializationHelper _helper;
        TypeHelperClient _client;
        public TypeHelper(ContainerSerializationHelper helper, GetTypeByTypeName getTypeByName, IServiceProvider provider)
            : this(helper, new TypeHelperImpl(getTypeByName, provider))
        {

        }
        public TypeHelper(ContainerSerializationHelper helper, TypeHelperClient client)
        {
            _helper = helper;
            _client = client;
        }


        class TypeHelperImpl : TypeHelperClient
        {
            GetTypeByTypeName _getTypeByName;
            IServiceProvider _provider;

            public TypeHelperImpl(GetTypeByTypeName getTypeByName, IServiceProvider provider)
            {
                _getTypeByName = getTypeByName;
                _provider = provider;
            }

            public Type GetTypeByTypeName(string name)
            {
                return _getTypeByName(name);
            }

            public void ReportError(Exception exception, string errorInfo)
            {
                EnvDTE.DTE dte = (EnvDTE.DTE)_provider.GetService(typeof(EnvDTE.DTE));
                var w = dte.Windows.Item(/*EnvDTE.Constants.vsWindowKindOutput*/ "{34E76E81-EE4A-11D0-AE2E-00A0C90FFFC3}");
                var outp = w.Object as OutputWindow;
                OutputWindowPane pane = null;

                try
                {
                    pane = outp.OutputWindowPanes.Item(_columnWizardOutputPaneName);
                }
                catch
                {
                    pane = outp.OutputWindowPanes.Add(_columnWizardOutputPaneName);
                }


                pane.Activate();
                pane.OutputString(errorInfo);
            }
        }

        object TryCreate(Type theType)
        {
            ConstructorInfo c = null;
            foreach (var x in theType.GetConstructors())
            {
                if (x.GetParameters().Length == 0)
                {
                    return x.Invoke(new object[0]);
                }
                if (x.GetParameters().Length == 1)
                {
                    c = x;
                }
            }
            if (c != null)
            {
                return c.Invoke(new object[] { TryCreate(c.GetParameters()[0].ParameterType) });
            }
            return null;
        }
        const string _columnWizardOutputPaneName = "Column Wizard";
        string _theProblem = null;
        public void ProvideInfoFor(string s, Action<ColumnBase> columnInfo, Action<string> general)
        {
            var sa = s.Split('.');
            {
                object x = null;
                int count = 0;

                foreach (var member in sa)
                {
                    if (count == 0)
                    {
                        try
                        {
                            _helper.DoOnField(member, _client.GetTypeByTypeName,
                                y =>
                                {
                                    if (!_typeCache.TryGetValue(y, out x))
                                    {

                                        x = TryCreate(y);

                                        _typeCache.Add(y, x);
                                    }
                                });
                            count++;
                        }
                        catch (Exception e)
                        {




                            using (var sw = new StringWriter())
                            {
                                sw.WriteLine("Failed to analyze project while extracting caption for member " + s.ToString());

                                while (e is TargetInvocationException && e.InnerException != null)
                                    e = e.InnerException;
                                sw.WriteLine("Error: " + e.Message);
                                sw.WriteLine("Stack Trace:");
                                sw.WriteLine(e.StackTrace);
                                sw.WriteLine();
                                _theProblem = sw.ToString();
                            }

                        }
                    }
                    else
                    {

                        if (x != null)
                            foreach (var m in x.GetType().GetMembers(
                                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly |
                                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                            {
                                if (m.Name == member)
                                {
                                    var method = m as MethodInfo;
                                    if (method != null)
                                    {
                                        if (method.GetParameters().Length == 0)
                                        {
                                            if (count == sa.Length)
                                            {
                                                general(method.Name);
                                                return;
                                            }
                                        }
                                    }
                                    var field = m as FieldInfo;
                                    if (field != null)
                                    {
                                        x = field.GetValue(x);
                                        count++;
                                        break;
                                    }
                                    var prop = m as PropertyInfo;
                                    if (prop != null)
                                    {
                                        x = prop.GetValue(x, new object[0]);
                                        count++;
                                        break;
                                    }
                                }
                            }
                    }
                }

                if (count == sa.Length)
                {
                    var cb = x as ColumnBase;
                    if (cb != null)
                    {
                        columnInfo(cb);
                        return;
                    }
                }

            }
            general(sa[sa.Length - 1]);
        }

        public void ShowErrorsIfYouGotThem()
        {
            if (_theProblem!=null)
                MessageBox.Show("Encountered a problem while calculating sizes and captions.\r\n" + _theProblem, "Column Wizard Warning");

        }
    }
}
