using System;
using System.CodeDom;
using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using System.Reflection;
using Firefly.Box.Advanced;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using System.Collections;
using System.Collections.Generic;
using System.Xml.Linq;
using System.Drawing;
using EnvDTE;

namespace WizardOfOz.Witch.UI.Designer
{
    interface FormForDesignerSerialization
    {
        ContainerSerializationHelper Helper { get; set; }
        bool _FilterTypesForChangeControlTypes(Type controlType);
    }

    interface ContainerSerializationHelper
    {
        void FillTree(DataDesignerTreeNode treeView, string[] currentValue, GetTypeByTypeName getTypeByName, Action<SelectTypeHelper> selectType);
        void DoOnField(string memberName, GetTypeByTypeName getTypeByName, Action<Type> doOnField);

        void AddControlTypeChange(string controlName, Type targetType);
        void PerformControlTypeChange(CodeTypeDeclaration declaration, IDesignerSerializationManager manager);
        
    }

    class FormSerializer : TypeCodeDomSerializer, FormSerializerImpl.Client
    {
        FormSerializerImpl _impl;
        public FormSerializer()
        {
            _impl = new FormSerializerImpl(this);
        }
        public override object Deserialize(IDesignerSerializationManager manager, CodeTypeDeclaration declaration)
        {
            return _impl.Deserialize(manager, declaration);
        }

        public override CodeTypeDeclaration Serialize(IDesignerSerializationManager manager, object root, ICollection members)
        {
            return _impl.Serialize(manager, root, members);
        }

        object FormSerializerImpl.Client.BaseDeserialize(IDesignerSerializationManager manager, CodeTypeDeclaration declaration)
        {
            return GetDefaultSerializer(manager).Deserialize(manager, declaration);
        }

        CodeTypeDeclaration FormSerializerImpl.Client.BaseSerialize(IDesignerSerializationManager manager, object root, ICollection members)
        {
            return GetDefaultSerializer(manager).Serialize(manager, root, members);
        }

        TypeCodeDomSerializer GetDefaultSerializer(IDesignerSerializationManager manager)
        {
            return (TypeCodeDomSerializer)manager.GetSerializer(
                typeof(Form).BaseType, typeof(TypeCodeDomSerializer));
        }

    }
    class FormSerializerImpl 
    {
        Client _client;
        public FormSerializerImpl(Client client)
        {
            _client = client;
        }
        internal interface Client
        {
            object BaseDeserialize(IDesignerSerializationManager manager, CodeTypeDeclaration declaration);
            CodeTypeDeclaration BaseSerialize(IDesignerSerializationManager manager, object root, ICollection members);
        }
        public object Deserialize(System.ComponentModel.Design.Serialization.IDesignerSerializationManager manager,
            CodeTypeDeclaration declaration)
        {
            FormForDesignerSerialization form =
                (FormForDesignerSerialization)_client.BaseDeserialize(manager, declaration);
            form.Helper = new ContainerSerializationHelperClass(declaration);
            return form;
        }
        public CodeTypeDeclaration Serialize(IDesignerSerializationManager manager, object root, System.Collections.ICollection members)
        {
            var x = _client.BaseSerialize(manager, root, members);
            var f = (FormForDesignerSerialization)root;
            f.Helper.PerformControlTypeChange(x, manager);
            return x;
        }

        class ContainerSerializationHelperClass : ContainerSerializationHelper
        {
            CodeTypeDeclaration _declaration;
            public ContainerSerializationHelperClass(CodeTypeDeclaration declaration)
            {
                _declaration = declaration;
            }
            public void FillTree(DataDesignerTreeNode treeView, string[] currentValue,
                GetTypeByTypeName getTypeByName, Action<SelectTypeHelper> selectType)
            {
                TreeFiller filler = new TreeFiller(treeView, currentValue, selectType);
                foreach (object member in new ArrayList( _declaration.Members))
                {
                    CodeMemberField field = member as CodeMemberField;
                    if (field != null)
                    {
                        System.Type type = getTypeByName(field.Type.BaseType);
                        if (type != null)
                            new TypeTreeRootMember(field.Name, type).AddTo(filler,type.Assembly);
                    }
                
                    CodeMemberMethod method = member as CodeMemberMethod;
                    if (method != null)
                    {
                        System.Type type = getTypeByName(method.ReturnType.BaseType);
                        if (type != null)
                            new MethodRootMember(method.Name, type, method.Parameters.Count != 0,null).AddTo(filler, type.Assembly);
                    }
                }
            }

            public void DoOnField(string memberName,GetTypeByTypeName getTypeByName, Action<Type> doOnField)
            {
                foreach (var member in new ArrayList( _declaration.Members))
                {
                    CodeMemberField field = member as CodeMemberField;
                    if (field != null&&field.Name==memberName)
                    {
                        System.Type type = getTypeByName(field.Type.BaseType);
                        if (type != null)
                            doOnField(type);
                    }
                }
            }

            Queue<Action<CodeTypeDeclaration>> _controlTypeChangesQueue = new Queue<Action<CodeTypeDeclaration>>();
            public void AddControlTypeChange(string controlName, Type targetType)
            {
                _controlTypeChangesQueue.Enqueue(
                    declaration =>
                    {
                        foreach (var member in declaration.Members)
                        {
                            var f = member as CodeMemberField;
                            if (f != null && f.Name == controlName)
                                f.Type = new CodeTypeReference(targetType);
                            var m = member as CodeMemberMethod;
                            if (m != null)
                            {
                                foreach (var s in m.Statements)
                                {
                                    var a = s as CodeAssignStatement;
                                    if (a != null)
                                    {
                                        var l = a.Left as CodeFieldReferenceExpression;
                                        if (l != null && l.FieldName == controlName)
                                        {
                                            var r = a.Right as CodeObjectCreateExpression;
                                            if (r != null)
                                            {
                                                r.CreateType = new CodeTypeReference(targetType);
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    });
            }

            public void PerformControlTypeChange(CodeTypeDeclaration declaration, IDesignerSerializationManager manager)
            {
                var reload = _controlTypeChangesQueue.Count > 0;
                while (_controlTypeChangesQueue.Count > 0)
                    _controlTypeChangesQueue.Dequeue()(declaration);
//                if (reload)
  //                  ((IDesignerLoaderHost2)manager.GetService(typeof(IDesignerLoaderHost2))).Reload();
            }

            interface TreeRootMember
            {
                void AddTo(TreeFiller filler, Assembly assembly);
            }
            class TypeTreeRootMember : TreeRootMember
            {
                string _name;
                System.Type _type;

                public TypeTreeRootMember(string name, Type type)
                {
                    _name = name;
                    _type = type;
                }

                public void AddTo(TreeFiller filler, Assembly assembly)
                {
                    filler.AddTypeIfRelevant(_name, _type,assembly);
                }
            }
            class MethodRootMember : TreeRootMember
            {
                string _name;
                System.Type _returnType;
                bool _hasParameters;
                Type _parentType;

                public MethodRootMember(string name, Type returnType, bool hasParameters,Type parentType)
                {
                    _parentType = parentType;
                    _name = name;
                    _returnType = returnType;
                    _hasParameters = hasParameters;
                }

                public void AddTo(TreeFiller filler, Assembly assembly)
                {
                    filler.AddRootMethod(_name, _returnType, _hasParameters,_parentType);
                }
            }
        }
    }
    internal class ControlDataUITypeEditor<designerType> : ControlDataUITypeEditorBase
        where designerType : DesignerControlData
    {
        ControlDataUITypeEditorImpl _impl;
        public ControlDataUITypeEditor()
        {
            _impl = new ControlDataUITypeEditorImpl(_GetControlDataUITypeEditorImplClient());
        }
        public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
        {
            return _impl.EditValue(context, provider, value);
        }

        public override System.Drawing.Design.UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
        {
            return System.Drawing.Design.UITypeEditorEditStyle.Modal;
        }

        internal override ControlDataUITypeEditorImplClient _GetControlDataUITypeEditorImplClient()
        {
            return new ControlDataUITypeEditorImplClient(SelectAndSendTo, typeof(designerType));
        }
    }
    class DesignerValueHelper : DesignerControlData
    {
        System.CodeDom.CodeExpression _expression;

        public DesignerValueHelper(CodeExpression expression)
        {
            _expression = expression ?? new System.CodeDom.CodePrimitiveExpression(null); ;
        }
        public override string ToString()
        {
            if (_expression == null)
                return string.Empty;
            CodeFieldReferenceExpression field = _expression as CodeFieldReferenceExpression;
            if (field != null)
                return field.FieldName;
            CodePropertyReferenceExpression property = _expression as CodePropertyReferenceExpression;
            if (property != null)
                return property.PropertyName;
            {
                CodeObjectCreateExpression obj = _expression as CodeObjectCreateExpression;
                if (obj != null)
                    foreach (object o in obj.Parameters)
                    {
                        CodeMethodReferenceExpression method = o as CodeMethodReferenceExpression;
                        if (method != null)
                        {
                            return method.MethodName+"()";
                        }
                        break;
                    }
            }
            {
                CodeMethodInvokeExpression obj = _expression as CodeMethodInvokeExpression;
                if (obj != null)
                    foreach (object o in obj.Parameters)
                    {
                        CodeMethodReferenceExpression method = o as CodeMethodReferenceExpression;
                        if (method != null)
                        {
                            return method.MethodName+"()";
                        }
                        break;
                    }
            }
            CodePrimitiveExpression primitve = _expression as CodePrimitiveExpression;
            if (primitve != null)

                if (primitve.Value == null)
                    return string.Empty;
                else
                    return primitve.Value.ToString();
            return _expression.ToString();
        }
        static string joinWithPoint(string a, string b)
        {
            if (a == string.Empty) return b;
            if (b == string.Empty) return a;
            return string.Format("{0}.{1}", a, b);
        }

        internal static string ExpressionToString(System.CodeDom.CodeExpression exp)
        {
            CodeFieldReferenceExpression fieldExpression = exp as CodeFieldReferenceExpression;
            if (fieldExpression != null)
                return
                    joinWithPoint(ExpressionToString(fieldExpression.TargetObject), fieldExpression.FieldName);

            CodePropertyReferenceExpression propertyExpression = exp as CodePropertyReferenceExpression;
            if (propertyExpression != null)
                return
                    joinWithPoint(ExpressionToString(propertyExpression.TargetObject), propertyExpression.PropertyName);

            CodeObjectCreateExpression objectCreation = exp as CodeObjectCreateExpression;
            if (objectCreation != null)
                return ExpressionToString(objectCreation.Parameters[0]);

            CodeMethodReferenceExpression methodReference = exp as CodeMethodReferenceExpression;
            if (methodReference != null)
                return joinWithPoint(ExpressionToString(methodReference.TargetObject), methodReference.MethodName);
            CodeMethodInvokeExpression methodInvoke = exp as CodeMethodInvokeExpression;
            if (methodInvoke != null)
                return ExpressionToString(methodInvoke.Parameters[0]);
            
            
                
            return string.Empty;
        }

        public bool IsNull()
        {
            CodePrimitiveExpression primitive;
            return (primitive = _expression as CodePrimitiveExpression) != null && primitive.Value == null;
        }
        public void SaveExpressionTo(Action<CodeExpression> saveExpression)
        {
            CodePrimitiveExpression primitive = _expression as CodePrimitiveExpression;
            if (primitive != null && primitive.Value == null)
                return;
            saveExpression(_expression);
        }

        public string GetFullPath()
        {
            return ExpressionToString(_expression);
        }
    }
    class ControlDataTypeAttribute : Attribute
    {
        System.Type _type;

        public ControlDataTypeAttribute(Type type)
        {
            _type = type;
        }
        public DesignerControlData Create(System.CodeDom.CodeExpression exp)
        {
            return (DesignerControlData)Activator.CreateInstance(_type, new object[] { exp });
        }
    }

    class ControlDataUITypeEditorImplClient : ControlDataUITypeEditorImpl.Client
    {
        Action<SelectTypeHelper> _selectType;
        Type _designerType;

        public ControlDataUITypeEditorImplClient()
            : this(ControlDataUITypeEditorBase.DefaultSelect, typeof(object)) { }

        public ControlDataUITypeEditorImplClient(Action<SelectTypeHelper> selectType, Type designerType)
        {
            _selectType = selectType;
            _designerType = designerType;
        }

        public void AddTreeImages(Action<Image> addImage)
        {
            addImage(Firefly.Box.Properties.Resources._class);
            addImage(Firefly.Box.Properties.Resources.method);
            addImage(Firefly.Box.Properties.Resources.field);
        }

        public WizardOfOz.Witch.UI.Designer.FormForDesignerSerialization FindFormForDesigner(System.Windows.Forms.Control c)
        {
            WizardOfOz.Witch.UI.Designer.FormForDesignerSerialization form = null;
            while (c != null && ((form = c as WizardOfOz.Witch.UI.Designer.FormForDesignerSerialization)) == null)
            {
                c = c.Parent;
            }
            return form;
        }

        public DataChooserManager.TreeFiller GetTreeFiller(System.Windows.Forms.Control control, string[] initialValues, GetTypeByTypeName getTypeByTypeName)
        {
            return new myTreeFiller(this, control, initialValues, getTypeByTypeName);
        }

        public DataChooserManager.TreeFiller GetTreeFiller(object typeDescriptorContextInstance, IServiceProvider provider, object value, string lastSelectedValue)
        {
            var currentControlData = value as DesignerControlData;
            string startWithValue = string.Empty;

            if (currentControlData == null || (currentControlData.IsNull()))
            {
                if (!string.IsNullOrEmpty(lastSelectedValue))
                    startWithValue = lastSelectedValue;
            }
            else
                startWithValue = currentControlData.GetFullPath();
            System.Windows.Forms.Control c = typeDescriptorContextInstance as System.Windows.Forms.Control;
            if (c == null)
            {
                DesignerActionList al = typeDescriptorContextInstance as DesignerActionList;
                if (al != null)
                    c = (System.Windows.Forms.Control)al.Component;
            }
            return GetTreeFiller(c, startWithValue.Split('.'),
                delegate (string name)
                {
                    return ((System.ComponentModel.Design.ITypeResolutionService)provider.GetService(
                            typeof(System.ComponentModel.Design.ITypeResolutionService))).GetType(name);
                });
        }

        public void SelectedCodeExpressionToEditValueResult(IServiceProvider provider, object selectedValue, Action<object, string> to)
        {
            var currentControlData = Activator.CreateInstance(
                _designerType, new object[] { selectedValue }) as DesignerControlData;
            to(currentControlData, currentControlData.GetFullPath());
        }

        class myTreeFiller : DataChooserManager.TreeFiller
        {
            ControlDataUITypeEditorImplClient _parent;
            System.Windows.Forms.Control _control;
            string[] _currentValue;
            GetTypeByTypeName _getTypeByTypeName;

            public myTreeFiller(ControlDataUITypeEditorImplClient parent, System.Windows.Forms.Control control, string[] currentValue, GetTypeByTypeName getTypeByTypeName)
            {
                _parent = parent;
                _control = control;
                _currentValue = currentValue;
                _getTypeByTypeName = getTypeByTypeName;
            }

            public void FillTree(DataDesignerTreeNode treeView)
            {
                var form = _parent.FindFormForDesigner(_control);
                if (form != null)
                    form.Helper.FillTree(treeView, _currentValue, _getTypeByTypeName, _parent._selectType);
            }
        }
    }
}
