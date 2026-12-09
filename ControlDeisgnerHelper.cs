using EnvDTE;
using Firefly.Box.UI.Advanced;
using System;
using System.CodeDom;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using WizardOfOz.Witch.UI;
using WizardOfOz.Witch.UI.Designer;

namespace Firefly.Box.UI.Designer
{
    interface ControlDesignerHelperClient<ControlType> : IServiceProvider
        where ControlType : IComponent
    {
        ControlType Instance { get; }

        void RaiseComponentChanged(PropertyDescriptor member, string oldValue, string newValue);
    }
    class ControlDeisgnerHelper<ControlType> : IDesignerBuilder
        where ControlType : IComponent
    {
        ControlDesignerHelperClient<ControlType> _client;
        ControlDeisgnerHelperHelper<ControlType> _helper;

        class myActionList : DesignerActionList, ICustomTypeDescriptor
        {
            public myActionList(IComponent component)
                : base(component)
            {
            }

            public AttributeCollection GetAttributes()
            {
                return TypeDescriptor.GetAttributes(this, true);
            }

            public string GetClassName()
            {
                return TypeDescriptor.GetClassName(this, true);
            }

            public string GetComponentName()
            {
                return TypeDescriptor.GetComponentName(this, true);
            }

            public TypeConverter GetConverter()
            {
                return TypeDescriptor.GetConverter(this, true);
            }

            public EventDescriptor GetDefaultEvent()
            {
                return TypeDescriptor.GetDefaultEvent(this, true);
            }

            public PropertyDescriptor GetDefaultProperty()
            {
                return TypeDescriptor.GetDefaultProperty(this, true);
            }

            public object GetEditor(Type editorBaseType)
            {
                return TypeDescriptor.GetEditor(this, editorBaseType, true);
            }

            public EventDescriptorCollection GetEvents()
            {
                return TypeDescriptor.GetEvents(this, true);
            }

            public EventDescriptorCollection GetEvents(Attribute[] attributes)
            {
                return TypeDescriptor.GetEvents(this, attributes, true);
            }

            public PropertyDescriptorCollection GetProperties()
            {
                return GetP();
            }
            PropertyDescriptorCollection GetP()
            {
                List<PropertyDescriptor> result = new List<PropertyDescriptor>();
                PropertyDescriptorCollection source = TypeDescriptor.GetProperties(Component);
                foreach (string s in _propertyNames)
                {
                    result.Add(new myPropertyDescriptor(source[s], Component));
                }

                return new PropertyDescriptorCollection(result.ToArray());
            }
            class myPropertyDescriptor : myPropertyDescriptorBase
            {
                object _referencedComponent;

                public myPropertyDescriptor(PropertyDescriptor baseDescriptor, object referencedComponent)
                    : base(baseDescriptor)
                {
                    _referencedComponent = referencedComponent;

                }
                public override object GetValue(object component)
                {
                    return base.GetValue(_referencedComponent);
                }
                public override void SetValue(object component, object value)
                {
                    base.SetValue(_referencedComponent, value);
                }

            }

            public PropertyDescriptorCollection GetProperties(Attribute[] attributes)
            {
                //return TypeDescriptor.GetProperties(this, attributes, true);
                return GetP();
            }

            public object GetPropertyOwner(PropertyDescriptor pd)
            {
                return this;
            }

            DesignerActionItemCollection _items = new DesignerActionItemCollection();
            public override DesignerActionItemCollection GetSortedActionItems()
            {
                return _items;
            }

            public void Add(DesignerActionItem item)
            {
                _items.Add(item);
            }

            List<string> _propertyNames = new List<string>();
            public void Add(string propertyName, string propertyDescription)
            {
                _items.Add(new DesignerActionPropertyItem(propertyName, propertyDescription));
                _propertyNames.Add(propertyName);
            }
        }


        public ControlDeisgnerHelper(ControlDesignerHelperClient<ControlType> client)
        {
            _client = client;
            _helper = new ControlDeisgnerHelperHelper<ControlType>(client, this);
        }
        public System.ComponentModel.Design.DesignerActionListCollection ActionLists
        {
            get
            {
                DesignerActionListCollection actions = new DesignerActionListCollection();
                myActionList l = new myActionList(_client.Instance);
                foreach (Action<myActionList> action in _actionList)
                {
                    action(l);
                }
                actions.Add(l);
                foreach (Action<DesignerActionListCollection> action in _actions)
                {
                    action(actions);
                }

                return actions;
            }
        }


        public System.ComponentModel.Design.DesignerVerbCollection Verbs
        {
            get
            {
                DesignerVerbCollection result = new DesignerVerbCollection();
                foreach (Action<DesignerVerbCollection> action in _verbs)
                {
                    action(result);
                }
                return result;
            }
        }

        public ControlType Instance
        {
            get { return _client.Instance; }
        }

        List<System.Action<DesignerVerbCollection>> _verbs = new List<Action<DesignerVerbCollection>>();
        List<System.Action<myActionList>> _actionList = new List<Action<myActionList>>();
        List<System.Action<DesignerActionListCollection>> _actions = new List<Action<DesignerActionListCollection>>();
        public void AddAction(string name, Action action)
        {
            _verbs.Add(delegate (DesignerVerbCollection obj)
                           {
                               obj.Add(new DesignerVerb(name,
                                                        delegate (object sender, EventArgs e)
                                                        {
                                                            action();
                                                        }));
                           });
            _actions.Add(delegate (DesignerActionListCollection obj)
                             {
                                 obj.Add(
                                    new ZZMethodDesignerAction(Instance, name, action));
                             });
        }
        public void AddProperty(string propertyMemberName, string name)
        {
            if (propertyMemberName == "Name")
            {
                _actions.Add(delegate (DesignerActionListCollection obj)
                {
                    obj.Add(new myNameProperty(Instance, name));
                });
                return;
            }
            _actionList.Add(delegate (myActionList obj)
                                {
                                    obj.Add(propertyMemberName, name);
                                });
        }

        class myNameProperty : DesignerActionList
        {
            string _newPropertyName;
            public myNameProperty(IComponent component, string newPropertyName)
                : base(component)
            {
                _newPropertyName = newPropertyName;
            }
            public override DesignerActionItemCollection GetSortedActionItems()
            {
                DesignerActionItemCollection result = new DesignerActionItemCollection();
                result.Add(new DesignerActionPropertyItem("Name", _newPropertyName));
                return result;
            }
            [System.Reflection.Obfuscation(Exclude = true)]
            public string Name
            {
                get { return (string)TypeDescriptor.GetProperties(Component)["Name"].GetValue(Component); }
                set { TypeDescriptor.GetProperties(Component)["Name"].SetValue(Component, value); }

            }
        }

        public void AddProperty(string propertyMemberName)
        {
            AddProperty(propertyMemberName, propertyMemberName);
        }

        class ZZMethodDesignerAction : DesignerActionList
        {
            Action _whatToRun;
            string _name;

            public ZZMethodDesignerAction(IComponent component, string name, Action whatToRun)
                : base(component)
            {
                _name = name;
                _whatToRun = whatToRun;
            }
            public override DesignerActionItemCollection GetSortedActionItems()
            {
                DesignerActionItemCollection result = new DesignerActionItemCollection();
                result.Add(new DesignerActionMethodItem(this, "Run", _name));
                return result;
            }
            [System.Reflection.Obfuscation(Exclude = true)]
            public void Run()
            {
                _whatToRun();
            }
        }



        public void AddDataProperty()
        {
            _helper.AddDataProperty();
        }
        public void AddChangeControlType()
        {
            _helper.AddChangeControlType();
        }

        internal void SetDefaultValue(IComponent component, string propertyName, string value)
        {
            PropertyDescriptor descriptor = TypeDescriptor.GetProperties(component)[propertyName];
            if (((descriptor != null) && (descriptor.PropertyType == typeof(string))) && (!descriptor.IsReadOnly && descriptor.IsBrowsable))
            {
                descriptor.SetValue(component, value);
            }
        }
    }
    public interface IDesignerBuilder
    {
        void AddAction(string name, Action action);
        void AddProperty(string propertyMemberName, string name);
        void AddProperty(string propertyMemberName);
        void AddDataProperty();
    }

    class ControlDeisgnerHelperHelper<ControlType> where ControlType : IComponent
    {
        private ControlDesignerHelperClient<ControlType> _client;
        private IDesignerBuilder _builder;

        public ControlDeisgnerHelperHelper(ControlDesignerHelperClient<ControlType> client, IDesignerBuilder builder)
        {
            _client = client;
            _builder = builder;
        }
        public void AddAction(string name, Action action)
        {
            _builder.AddAction(name, action);
        }
        public void AddProperty(string propertyMemberName, string name)
        {
            _builder.AddProperty(propertyMemberName, name);
        }

        ControlType Instance => _client.Instance;
        public FormForDesignerSerialization FindForm(Control c)
        {
            if (c == null)
                return null;
            if (c is FormForDesignerSerialization)
                return (FormForDesignerSerialization)c;
            return FindForm(c.Parent);

        }

        internal void AddDataProperty()
        {
            AddProperty("Data", "Data");
            AddAction("Copy Data Path", () =>
            {
                var icb = Instance as InputControlBase;
                if (icb == null)
                    return;
                var c = icb.GetData() as DesignerControlData;
                var f = FindForm(icb);
                var x = new copyDataPathFinder(_client, false);
                if (f != null && c != null)
                {
                    var p = c.GetFullPath();
                    if (p != null)
                        f.Helper.FillTree(x, p.Split('.'), name =>
                        {
                            return ((System.ComponentModel.Design.ITypeResolutionService)_client.GetService(
                                    typeof(System.ComponentModel.Design.ITypeResolutionService))).GetType(name);
                        }, ControlDataUITypeEditorBase.DefaultSelect);
                }

            });
            if (false)
                AddAction("Goto Data", () =>
                {
                    var icb = Instance as InputControlBase;
                    if (icb == null)
                        return;
                    var c = icb.GetData() as DesignerControlData;
                    var f = FindForm(icb);
                    var x = new copyDataPathFinder(_client, true);
                    if (f != null && c != null)
                    {
                        var p = c.GetFullPath();
                        if (p != null)
                            f.Helper.FillTree(x, p.Split('.'), name =>
                            {
                                return ((System.ComponentModel.Design.ITypeResolutionService)_client.GetService(
                                        typeof(System.ComponentModel.Design.ITypeResolutionService))).GetType(name);
                            }, ControlDataUITypeEditorBase.DefaultSelect);
                    }
                });
        }

        internal void AddChangeControlType()
        {
            AddAction("Change Control Type",
                () =>
                {
                    Func<Type, bool> filterControls = z => true;

                    var designerHost = _client.GetService(typeof(System.ComponentModel.Design.IDesignerHost)) as System.ComponentModel.Design.IDesignerHost;

                    var f = designerHost.RootComponent as FormForDesignerSerialization;
                    if (f != null)
                    {
                        filterControls = f._FilterTypesForChangeControlTypes;
                    }

                    var baseFireflyType = Instance.GetType();
                    while (baseFireflyType.BaseType != null)
                    {
                        if (baseFireflyType.Namespace.StartsWith("Firefly"))
                            break;
                        baseFireflyType = baseFireflyType.BaseType;
                    }

                    var x = new SelectControlType(filterControls, Instance.GetType().FullName, t => baseFireflyType.IsAssignableFrom(t));

                    var typeResolutionService = _client.GetService(typeof(ITypeDiscoveryService)) as ITypeResolutionService;

                    var asm = typeResolutionService.GetType(designerHost.RootComponentClassName).Assembly;
                    x.AddAssembly(asm);
                    foreach (var an in asm.GetReferencedAssemblies())
                        x.AddAssembly(System.Reflection.Assembly.Load(an));

                    x.OnOk(newControlType =>
                    {

                        if (f != null)
                        {
                            var c = Instance as Control;
                            if (c == null) return;
                            try
                            {
                                f.Helper.AddControlTypeChange(c.Name, designerHost.GetType(newControlType));
                            }
                            catch
                            {
                                f.Helper.AddControlTypeChange(c.Name, typeResolutionService.GetType(newControlType));
                            }
                            _client.RaiseComponentChanged(TypeDescriptor.GetProperties(c).Find("Name", true), c.Name, c.Name);
                            var designSurface = _client.GetService(typeof(System.ComponentModel.Design.DesignSurface)) as System.ComponentModel.Design.DesignSurface;
                            if (designSurface != null)
                            {
                                designSurface.Flush();
                                var designerLoaderService = _client.GetService(typeof(System.ComponentModel.Design.Serialization.IDesignerLoaderService)) as System.ComponentModel.Design.Serialization.IDesignerLoaderService;
                                if (designerLoaderService != null)
                                    Application.Idle += OnIdleReloadDesigner;
                            }
                        }
                    });

                    x.ShowDialog();

                });
        }
        private void OnIdleReloadDesigner(object sender, EventArgs e)
        {
            Application.Idle -= OnIdleReloadDesigner;
            var designerLoaderService = _client.GetService(typeof(System.ComponentModel.Design.Serialization.IDesignerLoaderService)) as System.ComponentModel.Design.Serialization.IDesignerLoaderService;
            if (designerLoaderService != null)
                designerLoaderService.Reload();
        }

        private class copyDataPathFinder : DataDesignerTreeNode
        {
            private readonly IServiceProvider _serviceProvider;
            bool _goto;
            public copyDataPathFinder(IServiceProvider serviceProvider, bool @goto)
            {
                _serviceProvider = serviceProvider;
                _goto = @goto;
            }

            private string _text;
            private string _path;

            public DataDesignerTreeNode AddChildNode()
            {
                return new copyDataPathFinder(_serviceProvider, _goto);
            }

            public void MakeSelectable(bool isMethod, bool isSelectable, object codeExpression, string memberName)
            {
            }

            public void Select()
            {
                if (_goto)
                    gotoCode();
                else
                    Clipboard.SetText(_path);
            }

            private void gotoCode()
            {
                var dte = _serviceProvider.GetService(typeof(DTE)) as EnvDTE80.DTE2;
                var typeName = getTypeName(_path);
                foreach (Project p in (Projects)dte.Solution.Projects)
                {
                    var ct = p?.CodeModel?.CodeTypeFromFullName(typeName);
                    if (ct != null && ct.InfoLocation == vsCMInfoLocation.vsCMInfoLocationProject)
                    {
                        var wnd = ct.ProjectItem.Open(/*Constants.vsViewKindCode*/ "{7651A701-06E5-11D1-8EBD-00A0C90F26EA}");
                        wnd.Activate();

                        foreach (CodeElement m in ct.Members)
                        {

                            if (m.FullName == _path)
                            {
                                var s = wnd?.Document?.Selection as TextSelection;
                                s?.MoveTo(m.StartPoint.Line, m.StartPoint.DisplayColumn);
                                wnd.Activate();
                                WindowsMessageLoop.ClickOnWindow(new IntPtr(wnd.HWnd));
                            }
                        }
                    }
                }
            }


            private string getTypeName(string path)
            {
                if (path.Contains("."))
                {
                    return path.Substring(0, path.LastIndexOf("."));
                }

                return path;
            }

            public void SetText(string text, string type, string codePath)
            {
                _text = text;

                _path = codePath;
            }
        }

    }
}
