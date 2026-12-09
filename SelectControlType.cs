using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

namespace Firefly.Box.UI
{
    public partial class SelectControlType : System.Windows.Forms.Form
    {
        Func<Type, bool> _filterTypes,_isSameType;
        ImageList _imageList;
        string _parkOnType;
        public SelectControlType(Func<Type, bool> filterTypes,string parkOnType,Func<Type,bool> isSameType)
        {
            _filterTypes = filterTypes;
            _isSameType = isSameType;
            _parkOnType = parkOnType;
            InitializeComponent();
            _imageList = new ImageList();

            _imageList.Images.Add(ImageFromBase64(@"Qk02AwAAAAAAADYAAAAoAAAAEAAAABAAAAABABgAAAAAAAADAAASCwAAEgsAAAAAAAAAAAAA////////////////////////////////////////////////////////////8Pv/////////////////////////////////////////////////////////////8Pv/////////////6urqhoaGMzMz////////////MzMzhoaG6urq////////////8Pv/////////////hoaGDAwM6urq////////////6urqDAwMhoaG////////////8Pv/////////////TU1NDAwM////////////////////DAwMTU1N////////////8Pv/////////////TU1NDAwM////////////////////DAwMTU1N////////////8Pv/////////////DAwMwMDA////////////////////wMDADAwM////////////8Pv/////////DAwMZmZm////////////////////////////ZmZmDAwM////////8Pv/////////////MzMzwMDA////////////////////wMDAMzMz////////////8Pv/////////////TU1NMzMz////////////////////MzMzTU1N////////////8Pv/////////////TU1NMzMz////////////////////MzMzTU1N////////////8Pv/////////////hoaGMzMz3d3d////////////3d3dMzMzhoaG////////////8Pv/////////////6urqhoaGMzMz////////////MzMzhoaG6urq////////////8Pv/////////////////////////////////////////////////////////////8Pv/////////////////////////////////////////////////////////////8Pv/////////////////////////////////////////////////////////////8Pv/"));

            _imageList.Images.Add(ImageFromBase64(@"Qk02AwAAAAAAADYAAAAoAAAAEAAAABAAAAABABgAAAAAAAADAAASCwAAEgsAAAAAAAAAAAAA////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////ZmYzZmYzZjMzZjMzZjMzZjMzZjMzZjMzZjMz////////////////////////mWZm6urqzJmZpKCgpKCglpaWmZlmmZlmmZlmmWZmZjMzwMDApKCgmZlm////////mWZm8fHx6urq4+Pj3d3d19fXzMzMzMzMwMDAmZlmZjMzzMzMsrKypKCgsrKylpaWmZlm8fHx8fHx6urq4+Pj3d3d19fXzMzMzMzMmZlmZjMz6urqzMzMwMDA////////mZlm////8fHx8fHx6urq4+Pj3d3d19fXzMzMmZlmZjMz////////////////////lpaW////////8fHx8fHx6urq4+Pj3d3d19fXmZlmZjMz////////////////////pKCg////////////8fHx8fHx6urq4+Pj3d3d19fXZjMz////////////////////////pKCgpKCglpaWmZlmmZlmmWZmmWZmmWZmZmYz////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////"));

            treeView.ImageList = _imageList;
            treeView.HideSelection = false;
            textBox1.TabIndex = 0;
            treeView.TabIndex = 1;
            treeView.AfterSelect += TreeView_AfterSelect;
            showAllTypes.CheckedChanged += ShowAllTypes_CheckedChanged;

            DataChooserManager.AddKeyUpAndKeyDownToSearchTextBox(treeView, textBox1);
        }

        private void ShowAllTypes_CheckedChanged(object sender, EventArgs e)
        {
            var x = treeView.SelectedNode;
            SearchFor(textBox1.Text);
            treeView.SelectedNode = x;
        }

        private void TreeView_AfterSelect(object sender, TreeViewEventArgs e)
        {


            btnOk.Enabled = false;
            var x = treeView.SelectedNode;
            if (x != null)
            {
                var y = x.Tag as myNode;
                if (y != null)
                {
                    if (y.CanSelect())
                    {
                        btnOk.Enabled = true;
                    }
                }
            }
        }

        Image ImageFromBase64(string base64)
        {
            using (var s = new System.IO.MemoryStream(Convert.FromBase64String(base64)))
            {
                return Image.FromStream(s);
            }
        }
        
        class myNode
        {
            TreeNode _node;
            public myNode(TreeNode node)
            {
                _node = node;
                _node.Tag = this;
            }
            List<myNode> _nodes = new List<myNode>();
            internal myNode AddNode(string text, string fullName=null, bool sameType=true)
            {
                var node = _node.Nodes.Add(text);
                if (!sameType)
                    _node.Nodes.Remove(node);
                var r = new myNode(node);
                _nodes.Add(r);
                if (fullName != null)
                {
                    r._fullName = fullName;
                    r._sameType = sameType;
                }
                return r;
            }
            string _fullName;
            bool _sameType;
           

            internal void Select()
            {
                _node.TreeView.SelectedNode = _node;
            }
            internal bool SearchFor(string searchString, Action<myNode> matches,bool showAllTypes)
            {
                bool result = false;

                if (_node.Text.ToUpper().Contains(searchString.ToUpper()) && _fullName != null&&(showAllTypes||_sameType))
                {
                    matches(this);
                    result = true;
                }
                bool iMatch = result;
                _node.Nodes.Clear();
                foreach (var item in _nodes)
                {
                    if (item.SearchFor(searchString, matches,showAllTypes) || iMatch && _fullName != null)
                    {
                        result = true;
                        _node.Nodes.Add(item._node);
                    }
                }
                return result;
            }

            internal bool OnOk(Action<string> onOk)
            {
                if (_fullName != null)
                {
                    onOk(_fullName);
                    return true;
                }
                return false;
            }

            internal void SetImage(int v)
            {
                _node.ImageIndex = v;
                _node.SelectedImageIndex = v;

            }

            internal bool CanSelect()
            {
                return _fullName != null;
            }

            internal void HideEmptyChildren()
            {
                foreach (var item in _nodes)
                {
                    if (item._node.Nodes.Count == 0)
                    {
                        if (_node.Nodes.Contains(item._node))
                            _node.Nodes.Remove(item._node);
                    }
                }
            }
        }
        Action<string> _onOk;
        internal void OnOk(Action<string> onOk)
        {
            _onOk = onOk;
        }
        protected override void OnLoad(EventArgs e)
        {
            if (treeView.SelectedNode == null && treeView.Nodes.Count > 0)
                treeView.SelectedNode = treeView.Nodes[0];

        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            SearchFor(textBox1.Text);
        }
        internal void SearchFor(string searchString)
        {
            searchString = searchString.ToUpper().Trim();
            myNode selected = null;
            foreach (TreeNode item in treeView.Nodes)
            {
                var y = item.Tag as myNode;
                if (y != null)
                {
                    y.SearchFor(searchString, n =>
                    {
                        if (selected != null)
                            return;
                        selected = n;
                    },showAllTypes.Checked);
                }
            }
            if (selected != null)
                selected.Select();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void btnOk_Click(object sender, EventArgs e)
        {
            if (treeView.SelectedNode != null)
            {
                var mn = treeView.SelectedNode.Tag as myNode;
                if (mn != null)
                {
                    if (mn.OnOk(_onOk))
                    {
                        Close();
                    }
                }
            }
        }
        public void AddAssembly(Assembly assembly)
        {
            myNode assemblyNode = null;
            try
            {
                var nameSpaces = new Dictionary<string, myNode>();
                foreach (var item in assembly.GetTypes())
                {
                    if (typeof(Advanced.ControlBase).IsAssignableFrom(item) && _filterTypes(item))
                    {

                        if (assemblyNode == null)
                        {
                            assemblyNode = new myNode(this.treeView.Nodes.Add(assembly.GetName().Name));
                            assemblyNode.SetImage(1);
                        }
                        myNode ns;
                        if (!nameSpaces.TryGetValue(item.Namespace, out ns))
                        {
                            nameSpaces.Add(item.Namespace, ns = assemblyNode.AddNode(item.Namespace));
                        }



                        var t = ns.AddNode(item.Name, item.FullName, _isSameType(item));
                        foreach (var attr in item.GetCustomAttributes(true))
                        {
                            var imgAttr = attr as ToolboxBitmapAttribute;
                            if (imgAttr != null)
                            {
                                var image = imgAttr.GetImage(components);
                                _imageList.Images.Add(image);
                                t.SetImage(_imageList.Images.Count - 1);
                            }
                        }
                        if (item.FullName == _parkOnType)
                            t.Select();
                    }

                }
                if (assemblyNode != null)
                {
                    assemblyNode.HideEmptyChildren();
                }
            }
            catch (Exception ex)
            {
                if (assemblyNode == null)
                    this.treeView.Nodes.Add(new System.Windows.Forms.TreeNode { Text = $"Failed to load {assembly.GetName().Name}", ToolTipText = ex.Message, ImageIndex = 1, SelectedImageIndex = 1 });
            }
        }

    }
}
