using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Xml;

namespace Firefly.Box.Doc
{
    class DocumentationAttribute : Attribute, DocumentationProvider
    {
        System.Action<DocumentItem> _whatToWrite;

        public DocumentationAttribute()
        {
            _whatToWrite = delegate { };
        }
        public DocumentationAttribute(string whatToWrite, params object[] args)
        {
            _whatToWrite =
                delegate(DocumentItem obj) { obj.SetSummary(whatToWrite, args); };
        }
        public void DocumentMember(DocumentItem item)
        {
            DoDocumentMember(item);
            if (!string.IsNullOrEmpty(CodeSample))
                item.AddExample(CodeSample);
        }

        public virtual void DoDocumentMember(DocumentItem item)
        {
            _whatToWrite(item);
            item.DoOnMethod(delegate(MethodBase method, SpecialMethodTools tools)
                                {
                                    DocumentMethod(item, method, tools);
                                });
        }
        public string CodeSample { get; set; }
        protected virtual void DocumentMethod(DocumentItem item, MethodBase method, SpecialMethodTools tools)
        {
        }
        public static string ExtractReadableStringFromMethodName(string methodName)
        {
            if (methodName.Length < 4)
                return methodName;
            StringBuilder result = new StringBuilder();
            foreach (char c in methodName)
            {
                if (c.ToString().ToUpper(CultureInfo.InvariantCulture) == c.ToString())
                {
                    if (result.Length > 0 && result[result.Length - 1] != ' ')
                        result.Append(' ');
                }
                result.Append(c.ToString().ToLower());
            }
            return result.ToString();
        }
    }
    class OtherMemberDocumentation : DocumentationAttribute
    {
        System.Type _type;
        string _memberName;

        public OtherMemberDocumentation(Type type, string memberName)
        {
            _type = type;
            _memberName = memberName;
        }
        public override void DoDocumentMember(DocumentItem item)
        {
            item.SendDocumentationOf(_type, _memberName, delegate(string obj) { item.SetXml(obj); });

        }
    }
    class TypeMembersDocumentation : DocumentationAttribute
    {
        public TypeMembersDocumentation()
        {
        }

        public TypeMembersDocumentation(string whatToWrite, params object[] args)
            : base(whatToWrite, args)
        {
        }
    }
    interface DocumentationProvider
    {
        void DocumentMember(DocumentItem item);
    }
    interface DocumentItem
    {
        void SetSummary(string text, params object[] args);
        void SetXml(string innerXml);
        void Report(string whatToReport, params object[] args);
        void DoOnMethod(DoOnMethodBaseDelegate whatToDo);
        void DoOnMethodInfo(DoOnMethodInfoDelegate whatToDo);
        void DoOnMember<T>(System.Action<T> whatToDo) where T : MemberInfo;
        MemberInfo Member { get; }
        bool WasCreated();
        void AddExample(string exampleTitle, string codeFileName);
        void AddExample(string codeFileName);
        object CreateSee(MemberInfo m);
        object CreateSee(Enum e);
        object CreateSee(string memberInTheCurrentClass);
        object CreateSee(Type t, string memberName);
        object TryCreateSee(Type type, string name);
        void SendDocumentationOf(Type type, string memberName, Action<string> to);
        void AddRemark(string text, params object[] args);
        void SeeAlso(Type type, string memberName);
        void SeeAlso(string memberName);
        void SeeAlso(Type member);
        void SetOverloadText(string text,params object[] args);

        string CreateList(Action<ListItems> items);
        void UseSummaryForOverload();
    }
    interface ListItems
    {
        void Item(string value, params object[] args);
    }

    internal delegate void FormatDelegate(string s, params object[] args);
    interface DataForDocumentation
    {
        void SendYourDataTo(DocumentItem item, FormatDelegate to);
    }
    class See : DataForDocumentation
    {
        SendTheData _sendTheData;

        public See(SendTheData sendTheData)
        {
            _sendTheData = sendTheData;
        }



        public static object[] Create(MemberInfo m)
        {
            return new object[] { new See(delegate(DocumentItem i, FormatDelegate to) { to("{0}", i.CreateSee(m)); }) };
        }
        public static object[] Create(Type m,string memberName)
        {
            return new object[] { new See(delegate(DocumentItem i, FormatDelegate to) { to("{0}", i.CreateSee(m, memberName)); }) };
        }

        internal delegate void SendTheData(DocumentItem i, FormatDelegate to);
        public void SendYourDataTo(DocumentItem item, FormatDelegate to)
        {
            _sendTheData(item, to);
        }
    }

    delegate void DoOnMethodBaseDelegate(MethodBase method, SpecialMethodTools tools);

    delegate void DoOnMethodInfoDelegate(MethodInfo method, SpecialMethodTools tools);

    interface SpecialMethodTools
    {
        MethodBase Method { get;}
        void DefaultConstructorSummary();
        void Param(string paramName, string explanation, params object[] args);
        void Param(int paramIndex, string explanation, params object[] args);
        void SetSummary(string text, params object[] args);
        void Returns(string text, params object[] args);
    }
    class Named : DocumentationProvider
    {
        List<string> _names;
        Action<DocumentItem> _whatToDo;

        public Named(string name, string text, params object[] args)
            : this(
            delegate(DocumentItem obj)
            {
                obj.SetSummary(text, args);
            }, name)
        {
        }

        public Named(Action<DocumentItem> whatToDo, params string[] names)
        {
            _names = new List<string>(names);
            _whatToDo = whatToDo;
        }
        public Named(Action<SpecialMethodTools> whatToDo, params string[] names)
        {
            _names = new List<string>(names);
            _whatToDo = delegate(DocumentItem obj)
                            {
                                obj.DoOnMethod(delegate(MethodBase method, SpecialMethodTools tools)
                                                   {
                                                       whatToDo(tools);
                                                   });
                            };
        }

        public void DocumentMember(DocumentItem item)
        {
            item.DoOnMember<MemberInfo>(
                delegate(MemberInfo obj)
                {
                    if (_names.Contains(obj.Name))
                        _whatToDo(item);
                });
        }
    }

    delegate System.Xml.XmlNode GetMemberElementDelegate();
}