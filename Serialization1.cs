using System;
using System.CodeDom;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Reflection;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using WizardOfOz.Witch.UI.Designer;
using InputControlBase = Firefly.Box.UI.Advanced.InputControlBase;

namespace Firefly.Box.UI.Designer
{
    public class ControlWithDataSerializer : CodeDomSerializer
    {
        ControlWithDataSerializerImpl _impl;
        public ControlWithDataSerializer()
        {
            _impl = new ControlWithDataSerializerImpl(new ControlWithDataSerializerImplClient(this));
        }
        public override object Deserialize(IDesignerSerializationManager manager, object codeObject)
        {
            return _impl.Deserialize(manager, codeObject);
        }

        public override object Serialize(IDesignerSerializationManager manager, object value)
        {
            return _impl.Serialize(manager, value);
        }

        CodeDomSerializer GetDefaultSerializer(
            IDesignerSerializationManager manager)
        {
            return (CodeDomSerializer)manager.GetSerializer(typeof(InputControlBase).BaseType, typeof(CodeDomSerializer));
        }

        class ControlWithDataSerializerImplClient : ControlWithDataSerializerImpl.Client
        {
            ControlWithDataSerializer _parent;
            public ControlWithDataSerializerImplClient(ControlWithDataSerializer parent)
            {
                _parent = parent;
            }

            public object BaseSerialize(IDesignerSerializationManager manager, object value)
            {
                return _parent.GetDefaultSerializer(manager).Serialize(manager, value);
            }

            public void DeserializeStatement(IDesignerSerializationManager manager, CodeStatement statement)
            {
                _parent.DeserializeStatementToInstance(manager, statement);
            }

            public object DeserializeStatementToInstance(IDesignerSerializationManager manager, CodeStatement statement)
            {
                return _parent.DeserializeStatementToInstance(manager, statement);
            }

            public CodeExpression GetExpression(IDesignerSerializationManager manager, object value)
            {
                return _parent.GetExpression(manager, value);
            }
        }
    }
    internal class ControlWithDataSerializerImpl
    {
        Client _client;
        public ControlWithDataSerializerImpl(Client client)
        {
            _client = client;
        }
        internal interface Client
        {
            object DeserializeStatementToInstance(IDesignerSerializationManager manager, CodeStatement statement);
            void DeserializeStatement(IDesignerSerializationManager manager, CodeStatement statement);
            CodeExpression GetExpression(IDesignerSerializationManager manager, object value);
            object BaseSerialize(IDesignerSerializationManager manager, object value);
        }
        public object Deserialize(IDesignerSerializationManager manager, object codeObject)
        {
            ArrayList list = null;
            try
            {
                if ((manager == null) || (codeObject == null))
                {
                    throw new ArgumentNullException((manager == null) ? "manager" : "codeObject");
                }
                IContainer service = (IContainer)manager.GetService(typeof(IContainer));

                if (service != null)
                {
                    list = new ArrayList(service.Components.Count);
                    foreach (IComponent component in service.Components)
                    {
                        Control c = component as Control;
                        if (c != null)
                        {
                            c.SuspendLayout();
                            list.Add(c);
                        }
                    }
                }
                CodeStatementCollection statements = codeObject as CodeStatementCollection;
                object control = null;
                PropertyFinder<PropertyInfo> props = null;
                foreach (System.CodeDom.CodeStatement statement in statements)
                {
                    if (control == null)
                    {
                        control = _client.DeserializeStatementToInstance(manager, statement);
                        if (control != null)
                            props = PropertyFinder<PropertyInfo>.Create(control.GetType());
                    }
                    else
                    {
                        CodeAssignStatement assignment = statement as CodeAssignStatement;
                        if (assignment != null)
                        {
                            CodePropertyReferenceExpression propertyReference =
                                assignment.Left as CodePropertyReferenceExpression;


                            if (propertyReference != null)
                            {

                                PropertyInfo prop = props.GetProperty(propertyReference.PropertyName);
                                if (prop != null)
                                {
                                    bool done = false;
                                    DoOnProperty(prop,
                                        delegate (ControlDataTypeAttribute obj)
                                        {
                                            CodeExpression e = assignment.Right;
                                            CodeMethodInvokeExpression ex = e as CodeMethodInvokeExpression;
                                            if (ex != null && ex.Method.TargetObject is CodeTypeOfExpression)

                                                e = new CodeMethodInvokeExpression(
                                                    new CodeMethodReferenceExpression(
                                                        new CodeTypeReferenceExpression(
                                                            ((CodeTypeOfExpression)ex.Method.TargetObject).Type),
                                                        ex.Method.MethodName), (CodeExpression[])
                                                    new ArrayList(ex.Parameters).ToArray(typeof(CodeExpression)));
                                            prop.SetValue(control, obj.Create(e), new object[] { });
                                            done = true;
                                        });
                                    if (done) continue;
                                }
                            }
                        }
                        _client.DeserializeStatement(manager, statement);
                    }
                }
                return control;
            }
            finally
            {
                if (list != null)
                {
                    foreach (Control control2 in list)
                    {
                        control2.ResumeLayout(true);
                    }
                }
            }
        }

        static void DoOnProperty(PropertyInfo prop, System.Action<ControlDataTypeAttribute> helper)
        {
            ((FireflyType)prop.PropertyType).DoOnAttribute<ControlDataTypeAttribute>(helper);

        }

        public object Serialize(IDesignerSerializationManager manager, object value)
        {
            CodeStatementCollection statements =
                _client.BaseSerialize(manager, value) as CodeStatementCollection;
            CodeExpression owner = _client.GetExpression(manager, value);
            PropertyFinder<PropertyInfo> finder = PropertyFinder<PropertyInfo>.Create(value.GetType());
            finder.DoOnProperties(
                delegate (PropertyInfo p)
                {
                    DoOnProperty(finder.GetProperty(p.Name),
                        delegate (ControlDataTypeAttribute attr)
                        {
                            var val = (Advanced.ControlData)p.GetValue(value, new object[] { });

                            DesignerControlData o = val as DesignerControlData;
                            if (o != null)
                                o.SaveExpressionTo(
                                    delegate (CodeExpression obj)
                                    {
                                        CodeAssignStatement assigment =
                                            new CodeAssignStatement(
                                                new CodePropertyReferenceExpression(owner, p.Name), obj);
                                        statements.Add(assigment);
                                    });
                        });
                });

            return statements;
        }
    }
    class PropertyFinder<propertyType>
    {
        System.Type _type;
        propertyType[] _properties;
        GetNameDelegate _getName;
        GetDeclairingTypeDelegate _getDeclairingType;

        public static PropertyFinder<PropertyInfo> Create(System.Type type)
        {
            return new PropertyFinder<PropertyInfo>(type, type.GetProperties(),
                                                    delegate (PropertyInfo prop) { return prop.Name; },
                                                    delegate (PropertyInfo prop) { return prop.DeclaringType; });
        }

        public delegate string GetNameDelegate(propertyType prop);

        public delegate System.Type GetDeclairingTypeDelegate(propertyType prop);

        public PropertyFinder(Type type, propertyType[] properties, GetNameDelegate getName, GetDeclairingTypeDelegate getDeclairingType)
        {
            _type = type;
            _properties = properties;
            _getName = getName;
            _getDeclairingType = getDeclairingType;
        }

        public propertyType GetProperty(string name)
        {
            propertyType result = default(propertyType);
            int priority = int.MaxValue;
            foreach (propertyType prop in _properties)
            {
                if (_getName(prop) == name)
                {
                    int myPriority = FindTypeInheretenceDepth(_type, _getDeclairingType(prop));
                    if (myPriority < priority)
                    {
                        result = prop;
                        priority = myPriority;
                    }
                }
            }
            return result;
        }

        static int FindTypeInheretenceDepth(System.Type myType, System.Type typeToFind)
        {
            int myPriority = 0;
            System.Type t = myType;
            while (typeToFind != t && t != null)
            {
                myPriority++;
                t = t.BaseType;
            }
            return myPriority;
        }




        public void DoOnProperties(System.Action<propertyType> doOnColumn)
        {
            List<string> doneProperties = new List<string>();
            foreach (propertyType info in _properties)
            {
                if (!doneProperties.Contains(_getName(info)))
                {
                    doneProperties.Add(_getName(info));
                    doOnColumn(GetProperty(_getName(info)));
                }
            }
        }
    }
}
