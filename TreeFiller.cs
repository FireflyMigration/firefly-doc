using System;
using System.CodeDom;
using System.Reflection;
using EnvDTE;
using System.Xml.Linq;
using Firefly.Box.Data.Advanced;
using Firefly.Box.UI.Advanced;
using System.Security.Policy;

namespace Firefly.Box.UI.Designer
{
    class TreeFiller
    {
        DataDesignerTreeNode _tree;
        string _currentValue;
        Action<SelectTypeHelper> _notifyTypeSelectable;
        public TreeFiller(DataDesignerTreeNode tree, string[] currentValue, Action<SelectTypeHelper> notifyTypeSelectable)
        {
            _tree = tree;
            _currentValue = string.Join(".", currentValue);
            _notifyTypeSelectable = notifyTypeSelectable;
        }

        public void AddTypeIfRelevant(string name, System.Type type,Assembly assembly)
        {
            new TypeDataMembersFinder(new ClientClass(
                this, _tree, name, new CodeThisReferenceExpression(), string.Empty,type)).FindIn(type,assembly);
        }
        class ClientClass : DataMembersResultCollector
        {
            TreeFiller _parent;
            DataDesignerTreeNode _treeNode;
            string _name;
            CodeExpression _codeExpression;
            string _parentName;
            Type _type;

            public ClientClass(TreeFiller parent, DataDesignerTreeNode treeNode, string name, CodeExpression codeExpression, string parentName,Type type)
            {
                _type = type;
                _parent = parent;
                _treeNode = treeNode;
                _name = name;
                _codeExpression = codeExpression;
                _parentName = parentName;
            }

            public DataMembersResultCollector AddSelectableNode(Type type, Type parentType)
            {
                return _parent.AddSelectableNode(_treeNode, _name, _codeExpression, 
                    joinWithPoint(_parentName, _name), false, type,parentType);
            }

            public DataMembersResultCollector AddChildNode(Type parentType)
            {
                DataDesignerTreeNode childNode;
                childNode = _treeNode.AddChildNode();
                var codePath = _name;
                if (parentType != null)
                {
                    codePath = parentType.FullName.Replace("+", ".") + "." + _name;
                }
                else
                    codePath = _type.FullName.Replace("+", ".");
                childNode.SetText(_name, _type.Name,codePath);

                return new ClientClass(_parent, childNode, "", new CodeFieldReferenceExpression(_codeExpression, _name),
                                       joinWithPoint(_parentName, _name),_type);
            }

            public void SetName(string name,Type type)
            {
                _name = name;
                _type = type;
            }

            public void AddMethodNode(string methodName, Type returnType, bool hasParameters,Type parentType)
            {
                _parent.AddMethodNode(_treeNode, methodName, returnType,
                                      _codeExpression, hasParameters, _parentName,parentType);
            }
        }
        public void AddRootMethod(string name, Type type, bool hasParameters,Type parentType)
        {
            AddMethodNode(_tree, name, type, new CodeThisReferenceExpression(), hasParameters, string.Empty,parentType);
        }
        void AddMethodNode(DataDesignerTreeNode parent, string name, System.Type returnType, CodeExpression parentExpression,
            bool hasParameters, string parentName,Type parentType)
        {
            if (hasParameters || name.StartsWith("get_") || name.StartsWith("set_")||returnType ==typeof(void)||name=="ToString"||name=="GetHashCode") 
                return;
            AddSelectableNode(parent, name, parentExpression, joinWithPoint(parentName, name), true, returnType,parentType);

        }
        

        static string joinWithPoint(string a, string b)
        {
            if (a == string.Empty) return b;
            if (b == string.Empty) return a;
            return string.Format("{0}.{1}", a, b);
        }
        DataMembersResultCollector AddSelectableNode(DataDesignerTreeNode parent, string memberName, CodeExpression memberPathWithoutName, string valuePath, bool isMethod, System.Type returnType,Type parentType)
        {
            DataDesignerTreeNode childNode;
            childNode = parent.AddChildNode();
            string adition = "";
            var t = returnType;
            while(t!=null&& t.BaseType!=typeof(object))
            {
                if (t.BaseType==typeof(ColumnBase))
                {
                    var x = t.GetGenericArguments();
                    if (x.Length>0)
                    {
                        adition = " (" + x[0].Name + ")";
                    }
                    break;
                }
                t = t.BaseType;
            }
            var path = memberName;
            if (parentType != null)
                path = parentType.FullName.Replace("+", ".") + "." + path;
            childNode.SetText(memberName, returnType.Name+adition,path);
            var selectable = false;
            var m = memberPathWithoutName;
            _notifyTypeSelectable(new CodeDomSelectedTypeHelper(returnType, isMethod, memberPathWithoutName, memberName,
                delegate (CodeExpression obj)
                {
                    m = obj;
                    selectable = true;
                }));

            childNode.MakeSelectable(isMethod, selectable, m, memberName);
            if (valuePath == _currentValue)
                childNode.Select();
            return new ClientClass(this, childNode, memberName, new CodeFieldReferenceExpression(memberPathWithoutName, memberName),
                                       valuePath,  returnType);
            
        }

        class CodeDomSelectedTypeHelper : SelectTypeHelper
        {
            Type _type;
            bool _isMethod;
            CodeExpression _memberPathWithoutName;
            string _memberName;
            Action<CodeExpression> _to;

            public CodeDomSelectedTypeHelper(Type type, bool isMethod, CodeExpression memberPathWithoutName, string memberName, Action<CodeExpression> to)
            {
                _type = type;
                _isMethod = isMethod;
                _memberPathWithoutName = memberPathWithoutName;
                _memberName = memberName;
                _to = to;
            }

            public void SaveColumnIfTypeMatches(params Type[] ifTypeMatches)
            {
                if (!_isMethod && TypeMatches(ifTypeMatches))
                    _to(new CodeFieldReferenceExpression(_memberPathWithoutName, _memberName));
            }
            bool TypeMatches(params Type[] types)
            {
                foreach (Type t in types)
                {
                    if (t.IsAssignableFrom(_type))
                        return true;
                }
                return false;
            }

            public void SaveMethodAsNewInstanceOf(Type type, params Type[] ifTypeMatches)
            {
                if (_isMethod && TypeMatches(ifTypeMatches))
                    _to(new CodeObjectCreateExpression(type, new CodeMethodReferenceExpression(
                                                                 _memberPathWithoutName, _memberName)));
            }

            public void MethodAsStaticFactoryBasedOnTypeOf(Type typeThatContainsTheStaticFactory, params Type[] ifTypeMatches)
            {
                if (_isMethod && TypeMatches(ifTypeMatches))
                {
                    var methodNameForData = "From";
                    if (_type == typeof(byte[]))
                        methodNameForData += "ByteArray";
                    else
                        methodNameForData += _type.Name;
                    _to(new System.CodeDom.CodeMethodInvokeExpression(
                            new CodeTypeReferenceExpression(typeThatContainsTheStaticFactory), methodNameForData,
                            new CodeMethodReferenceExpression(
                                _memberPathWithoutName, _memberName)));
                }
            }
        }

    }

}
