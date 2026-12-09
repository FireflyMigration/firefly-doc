using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Engine;
using Firefly.Box.Testing;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;
using WizardOfOz.Witch.UI.Designer;
using Cursor = WizardOfOz.Witch.DataAccess.Cursor;
using EventHandler = WizardOfOz.Witch.Engine.EventHandler;

namespace Firefly.Box.UI
{
    [System.ComponentModel.ToolboxItem(true)]
    [ToolboxBitmap(typeof(System.Windows.Forms.TreeView))]

    public class TreeView : InputControlBase
    {
        public TreeNodeCollection Nodes
        {
            get { return _treeView.Nodes; }
        }

        internal override ControlLayer _GetLayer()
        {
            return NormalControlLayer.Instance;
        }
        public TreeNode SelectedNode
        {
            get { return _treeView.SelectedNode; }
            set { _treeView.SelectedNode = value; }
        }

        TreeViewData _data = TreeViewData.Null, _nodeID = TreeViewData.Null, _parentNodeID = TreeViewData.Null;
        WFTreeView _treeView;

        SuspendedCommandClass _makeSelectedNodeVisible;

        public TreeView()
        {
            _treeView = new WFTreeView(this);
            _treeView.BorderStyle = BorderStyle.None;
            AddInnerControl(_treeView);
            Controls.Add(_treeView);
            _treeView.BeforeSelect += (sender, args) => RefreshActiveNodeImages();
            _treeView.HideSelection = false;

            _nodeLevelBinding = new Binding(this);
            _nodeLoadingBinding = new Binding(this);
            _formatBinding = new Binding(this);

            _treeView.NodeMouseClick +=
                (sender, e) =>
                {
                    if (e.Button == MouseButtons.Right)
                    {
                        _treeView.SelectedNode = e.Node;
                    }
                };

            _treeView.ItemDrag +=
                (sender, args) =>
                {
                    var tn = args.Item as TreeNode;
                    _treeView.SelectedNode = tn;
                    _DoDragDrop(x => { });
                };

            AddKeyListener(Keys.Left);
            AddKeyListener(Keys.Right);

            _rootNodeIdExpression =
                delegate
                {
                    object result = null;
                    _parentNodeID.DoOnColumn(
                        delegate (ColumnBase columnBase)
                        {
                            result = columnBase.GetDefaultValue();
                        }, delegate { });
                    return result;
                };

            _dataMonitor = new ExpressionRecomputeMonitor<string>(
                delegate (string text)
                {
                    _InvokeUIPlatformCommand(
                        () =>
                        {
                            if (_treeView.SelectedNode != null)
                                _treeView.SelectedNode.Text = text;
                        });
                });

            _currentNodeForBindings = GetSelectedTreeNode;

            _makeSelectedNodeVisible = new SuspendedCommandClass(() => _suspendManager,
                () =>
                {
                    if (IsDisposed || _treeView.IsDisposed || !_treeView.IsHandleCreated || MouseButtons == MouseButtons.Left) return;

                    if (_treeView.SelectedNode != null)
                        _treeView.SelectedNode.EnsureVisible();
                });

            _treeView.RightToLeftLayout = _rightToLeftLayout.Value;
        }

        internal void InvokeMouseDownOnInnerTreeView()
        {
            _treeView.InvokeMouseDown();
        }

        internal override void _RightToLeftChanged()
        {
            base._RightToLeftChanged();
            _treeView.RightToLeftLayout = _rightToLeftLayout.Value;
        }

        MyTreeNode GetSelectedTreeNode()
        {
            return _InvokeUIPlatformFunc(() => _treeView.SelectedNode as MyTreeNode);
        }

        [Browsable(false)]
        public int MultiSelectRowsCount
        {
            get { return _actionsForControls.GetSelectedRows().GetCount(); }
        }

        [Browsable(false)]
        public int MultiSelectIterationIndex
        {
            get { return _actionsForControls.GetSelectedRowsData().GetCurrentIndex(); }
        }

        public void AbortMultiSelectIteration()
        {
            _actionsForControls.GetSelectedRows().StopIteration();
        }

        public void ClearMultiSelect()
        {
            _actionsForControls.GetSelectedRows().Clear();
        }

        bool _allowMultiSelect;
        [BehaviorCategory]
        public bool AllowMultiSelect { get { return _allowMultiSelect; } set { _allowMultiSelect = value; } }

        public string Format { get; set; }
        class MyTreeNode : TreeNode
        {
            public myRowsNavigator.RowNode RowNode { get; set; }

            bool _isSelected;
            public int CollapsedImageIndex;
            public int SelectedCollapsedImageIndex;
            public int ExpandedImageIndex;
            public int SelectedExpandedImageIndex;

            public new bool IsSelected
            {
                set
                {
                    if (TreeView != null && TreeView.IsHandleCreated)
                    {
                        if (value != base.IsSelected)
                        {
                            var tvItem = new TV_ITEM();
                            tvItem.mask = 0x18;
                            tvItem.hItem = this.Handle;
                            tvItem.stateMask = 0x2;
                            tvItem.state = value ? 0x2 : 0;
                            SendMessage(new HandleRef(TreeView, TreeView.Handle), TVM_SETITEM, 0, ref tvItem);
                        }
                    }
                    _isSelected = value;
                }
            }

            public bool IsSelectedForTesting
            {
                get { return _isSelected; }
            }

            public void SetYourImageIndex()
            {
                if (IsExpanded)
                {
                    ImageIndex = ExpandedImageIndex;
                    SelectedImageIndex = SelectedExpandedImageIndex;
                }
                else
                {
                    ImageIndex = CollapsedImageIndex;
                    SelectedImageIndex = SelectedCollapsedImageIndex;
                }
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern IntPtr SendMessage(HandleRef hWnd, int msg, int wParam, ref TV_ITEM lParam);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        struct TV_ITEM
        {
            public int mask;
            public IntPtr hItem;
            public int state;
            public int stateMask;
            public IntPtr pszText;
            public int cchTextMax;
            public int iImage;
            public int iSelectedImage;
            public int cChildren;
            public IntPtr lParam;
        }

        static TreeView()
        {
            TVM_SETITEM = Marshal.SystemDefaultCharSize == 1 ? 0x110d : 0x113f;
        }

        static readonly int TVM_SETITEM;
        [Obfuscation(Exclude = true)]
        class WFTreeView : System.Windows.Forms.TreeView
        {
            TreeView _parent;

            public WFTreeView(TreeView parent)
            {
                _parent = parent;
                base.SetStyle(ControlStyles.SupportsTransparentBackColor, true);

                Action<TreeViewCancelEventArgs, Command> raiseExpandOrCollapseNode =
                    (e, command) =>
                        GotoNodeAndDo(e,
           (level, id) => _parent._actionsForControls.HandleCommand(command, new object[] { level, id }, _parent,
               handling => handling.OnThisTask(invoking => invoking.RaiseNavigationCommand())), false);

                BeforeExpand += (sender, e) => raiseExpandOrCollapseNode(e, Command.ExpandTreeNode);
                BeforeSelect +=
                    delegate (object sender, TreeViewCancelEventArgs e)
                    {
                        GotoNodeAndDo(e, delegate { }, true);
                    };
                BeforeCollapse += (sender, e) => raiseExpandOrCollapseNode(e, Command.CollapseTreeNode);
                AfterExpand +=
                    (sender, e) =>
                    {
                        var x = e.Node as MyTreeNode;
                        if (x != null)
                            x.RowNode.SetImageIndex();
                    };
                AfterCollapse +=
                    (sender, e) =>
                    {
                        var x = e.Node as MyTreeNode;
                        if (x != null)
                            x.RowNode.SetImageIndex();
                    };
                AfterLabelEdit +=
                    (sender, args) =>
                    {
                        if (args.Label == null)
                            args.CancelEdit = true;
                        if (!args.CancelEdit)
                            _parent._NotifyUIObserver(() => _parent._data.DoOnColumn(columnBase => columnBase.SetYourValue(args.Label), () => { }));
                    };
                LabelEdit = true;
                AllowDrop = true;
                ShowNodeToolTips = true;
            }

            delegate void GotoNodeAndDoAction(int nodeLevel, object nodeId);
            void GotoNodeAndDo(TreeViewCancelEventArgs e, GotoNodeAndDoAction action, bool gotoRowEventIfItIsTheCurrentRow)
            {
                var x = e.Node as MyTreeNode;
                if (x == null) return;
                if (!_parent._togglingProgrammatically)
                {
                    e.Cancel = true;
                    if (gotoRowEventIfItIsTheCurrentRow || _parent._rowNavigator.GetCurrentRow() != x.RowNode.GetRow())
                    {
                        var mk = _getModifierKeys();
                        _parent._NotifyUIObserver(() => _parent._rowNavigator.GotoRow(x.RowNode.GetRow(), mk != Keys.Control && mk != Keys.Shift, mk == Keys.Control, mk == Keys.Shift,
                            () => action(x.Level, x.RowNode.GetValue()), control => control(_parent, () => { })));
                    }
                    else
                        _parent._RequestFocus(() => action(x.Level, x.RowNode.GetValue()));
                }
            }
            protected override void OnDragDrop(DragEventArgs drgevent)
            {
                _parent._Drop(drgevent,
                    () =>
                    {
                        _parent._InvokeUIPlatformCommand(() =>
                        {
                            var node = GetNodeAt(PointToClient(new Point(drgevent.X, drgevent.Y)));
                            if (node != null)
                                GotoNodeAndDo(new TreeViewCancelEventArgs(node, false, TreeViewAction.ByMouse), delegate { }, true);
                        });
                    });
            }

            protected override void OnDragEnter(DragEventArgs drgevent)
            {
                base.OnDragEnter(drgevent);
                _parent._OnDragEnter(drgevent);
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x20)
                {
                    DefWndProc(ref m);
                    return;
                }
                if (m.Msg == 0x14 /* WM_ERASEBKGND */)
                    return;
                base.WndProc(ref m);
            }

            public override ContextMenuStrip ContextMenuStrip
            {
                get
                {
                    if (DesignMode)
                        return base.ContextMenuStrip;
                    return _parent.ContextMenuStrip ?? base.ContextMenuStrip;
                }
                set
                {
                    base.ContextMenuStrip = value;
                }
            }

            public void OnBeforeExpandForTesting(TreeViewCancelEventArgs e)
            {
                OnBeforeExpand(e);
            }

            public void OnBeforeCollapseForTesting(TreeViewCancelEventArgs e)
            {
                OnBeforeCollapse(e);
            }

            public void OnBeforeSelectForTesting(TreeViewCancelEventArgs e)
            {
                OnBeforeSelect(e);
            }

            internal void InvokeMouseDown()
            {
                OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, 1, 1, 0));
            }
        }

        internal override void RepositionChildControls()
        {
            _treeView.Bounds = _GetAreaInsideBorder();
        }

        [System.ComponentModel.DefaultValue(false), BehaviorCategory]
        public bool FullRowSelect
        {
            get { return _treeView.FullRowSelect; }
            set { _treeView.FullRowSelect = value; }
        }

        [System.ComponentModel.DefaultValue(false), BehaviorCategory]
        public bool HotTracking
        {
            get { return _treeView.HotTracking; }
            set { _treeView.HotTracking = value; }
        }

        [System.ComponentModel.DefaultValue(true), BehaviorCategory]
        public bool ShowLines
        {
            get { return _treeView.ShowLines; }
            set { _treeView.ShowLines = value; }
        }

        [System.ComponentModel.DefaultValue(true), BehaviorCategory]
        public bool ShowPlusMinus
        {
            get { return _treeView.ShowPlusMinus; }
            set { _treeView.ShowPlusMinus = value; }
        }

        [System.ComponentModel.DefaultValue(true), BehaviorCategory]
        public bool ShowRootLines
        {
            get { return _treeView.ShowRootLines; }
            set { _treeView.ShowRootLines = value; }
        }

        void SetParentChildRelation()
        {
            _nodeID.DoOnColumn(
                nodeIdColumn => _parentNodeID.DoOnColumn(parentIdColumn => _getParentChildCondition =
                                                                           delegate (DataProviderRow parentRow)
                                                                           {
                                                                               var filterCollection = new FilterCollection();
                                                                               if (parentRow != null)
                                                                               {
                                                                                   parentRow.AddEqualToColumn(
                                                                                       parentIdColumn, nodeIdColumn, filterCollection);

                                                                               }

                                                                               else
                                                                                   filterCollection.Add(parentIdColumn.GetEqualToFilter(_rootNodeIdExpression()));
                                                                               return filterCollection;
                                                                           }, delegate { }), delegate { });

        }
        GetParentChildCondition _getParentChildCondition = delegate { return null; };
        delegate FilterCondition GetParentChildCondition(DataProviderRow parentRow);

        ExpressionRecomputeMonitor<string> _dataMonitor;

        [Browsable(false)]
        public new TreeViewData Data
        {
            get { return _data; }
            set
            {
                _data = value ?? TreeViewData.Null;
                base.SetData(_data);
                _dataMonitor.SetValue(GetTextFromData);
            }
        }

        string GetTextFromData()
        {
            _formatBinding.Apply();
            return _data.ToString(Format);
        }

        [Browsable(false)]
        public TreeViewData NodeID
        {
            get { return _nodeID; }
            set
            {
                _nodeID = value ?? TreeViewData.Null;
                SetParentChildRelation();

            }
        }

        [Browsable(false)]
        public TreeViewData ParentNodeID
        {
            get { return _parentNodeID ?? TreeViewData.Null; }
            set
            {
                _parentNodeID = value;
                SetParentChildRelation();
            }
        }

        [BehaviorCategory]
        public bool AutoExpand
        {
            get { return _autoExpand; }
            set { _autoExpand = value; }
        }

        [BehaviorCategory]
        public bool ShowRootNode { get { return _showRootNode; } set { _showRootNode = value; } }

        [BehaviorCategory]
        public bool PreloadNodes { get { return _preloadNodes; } set { _preloadNodes = value; } }


        internal void AssertNodes(string nodesString)
        {
            GetNodeString getNodeString = delegate (MyTreeNode node) { return ""; };

            getNodeString =
                delegate (MyTreeNode node)
                {
                    StringBuilder sb = new StringBuilder();
                    if (node.Nodes.Count > 0)
                    {
                        if (node.IsExpanded)
                            sb.Append("-");
                        else
                            sb.Append("+");
                    }
                    sb.AppendFormat((!AllowMultiSelect && _treeView.SelectedNode == node || node.IsSelectedForTesting) ? "[{0}]" : "{0}", node.Text);
                    if (node.IsExpanded && node.Nodes.Count > 0 && !(node.Nodes.Count == 1 && node.Nodes[0].Tag != null && node.Nodes[0].Tag.ToString() == "stub"))
                    {
                        sb.Append("{");
                        foreach (MyTreeNode treeNode in node.Nodes)
                        {
                            sb.Append(getNodeString(treeNode));
                        }
                        sb.Append("}");
                    }
                    sb.Append(";");
                    return sb.ToString();
                };

            StringBuilder sb1 = new StringBuilder();
            foreach (MyTreeNode treeNode in _treeView.Nodes)
            {
                sb1.Append(getNodeString(treeNode));
            }
            Should.Equal(nodesString, sb1.ToString());
        }

        delegate string GetNodeString(MyTreeNode node);

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _treeView.Dispose();
            }
        }

        Func<MyTreeNode> _currentNodeForBindings;
        void DoWhileCurrentNodeForBindingIs(MyTreeNode node, Action doThis)
        {
            _currentNodeForBindings = () => node;
            try
            {
                doThis();
            }
            finally
            {
                _currentNodeForBindings = GetSelectedTreeNode;
            }
        }
        bool _suspendImageChanges = false;
        void SetImageIndex(MyTreeNode node, bool applyNodeLevelBinding)
        {
            if (node == null || _suspendImageChanges || IsDisposed) return;

            if (applyNodeLevelBinding)
            {
                _suspendImageChanges = true;
                try
                {
                    DoWhileCurrentNodeForBindingIs(node, () => _NotifyUIObserver(_nodeLevelBinding.Apply));
                }
                finally
                {
                    _suspendImageChanges = false;
                }
            }

            node.ExpandedImageIndex = ExpandedImageIndex;
            node.SelectedExpandedImageIndex = SelectedExpandedImageIndex != 0 ?
                    SelectedExpandedImageIndex : ExpandedImageIndex;
            node.CollapsedImageIndex = CollapsedImageIndex;
            node.SelectedCollapsedImageIndex = SelectedCollapsedImageIndex != 0 ?
                    SelectedCollapsedImageIndex : CollapsedImageIndex;

            node.SetYourImageIndex();
        }

        void RefreshActiveNodeImages()
        {
            if (!_suspendImageChanges)
                _suspendManager.AddCommandForResume(() => SetImageIndex(_treeView.SelectedNode as MyTreeNode, false));
        }

        protected override void OnResize(System.EventArgs e)
        {
            base.OnResize(e);
            _treeView.Bounds = _GetAreaInsideBorder();
        }
        myRowsNavigator _myRowsNavigator;

        class myRowsNavigator : RowsNavigator
        {
            TreeView _parent;
            SubQueryResultProvider _resultProvider;
            Action<Action<RowInitializer>> _provideRowInitializer;

            public myRowsNavigator(TreeView parent, SubQueryResultProvider resultProvider, Action<Action<RowInitializer>> provideRowInitializer)
            {
                _parent = parent;
                _resultProvider = resultProvider;
                _provideRowInitializer = provideRowInitializer;
                _insertRowAfterCurrentPosition = () => (_currentNode ?? _rootNode).InsertNodeAfter();

                _rootNode = new RowNode(_parent, null, _parent._treeView.Nodes, null, null, null);
            }

            public void Init(bool preloadData, List<DataProviderRow> expandTheseRows, DataProviderRow andGoToThisRowIfNotNull)
            {
                if (_rootNode.ChildrenFetched) return;
                _parent.UpdateTreeView(
                    () =>
                    {
                        _parent.ToggleProgrammatically(_parent._treeView.Nodes.Clear);
                        if (_parent.ShowRootNode)
                        {
                            _parent._nodeID.DoOnColumn(
                                delegate (ColumnBase columnBase)
                                {
                                    FilterCollection filter = new FilterCollection();
                                    filter.Add(columnBase.GetEqualToFilter(_parent._rootNodeIdExpression()));
                                    using (QueryResult qr = _resultProvider.SubFilter(filter))
                                    {
                                        if (qr.MoveNext())
                                        {
                                            _provideRowInitializer(
                                                delegate (RowInitializer initializer)
                                                {
                                                    RowNode visibleRoot = CreateFromRow(qr.Current, initializer, _rootNode);
                                                    _rootNode.SetChildren(new RowNode[] { visibleRoot });
                                                    visibleRoot.DoAfterAddedToTree();
                                                });
                                        }
                                    }
                                }, delegate { });
                        }
                        _rootNode.FetchChildren(false, false);

                        if (preloadData)
                            _rootNode.LoadAll(false);
                        _rootNode.ExpandTheseRows(expandTheseRows);
                        RowNode nodeToSelect = null;
                        if (andGoToThisRowIfNotNull != null)
                            nodeToSelect = _rootNode.FindNode(node => DataProviderRowComparer.AreRowsSame(node.GetRow(), andGoToThisRowIfNotNull));
                        SetAsCurrentNode(nodeToSelect ?? _rootNode);
                    });
            }

            internal class RowNode
            {
                TreeView _parent;

                MyTreeNode _uiNode;
                TreeNodeCollection _uiChildNodes;
                DataProviderRow _row;
                List<RowNode> _childNodes = new List<RowNode>();
                RowNode _parentNode;
                bool _childrenFetched;

                public RowNode(TreeView parent, MyTreeNode uiNode, TreeNodeCollection uiChildNodes, DataProviderRow row, DataType nodeId, RowNode parentNode)
                {
                    _parent = parent;
                    _uiNode = uiNode;
                    _uiChildNodes = uiChildNodes;
                    _row = row;
                    _nodeId = nodeId;
                    _parentNode = parentNode;
                    if (uiNode != null)
                    {
                        uiNode.RowNode = this;
                    }
                }

                public void SetImageIndex()
                {
                    _uiNode.SetYourImageIndex();
                }

                public DataProviderRow GetRow() { return _row; }

                public bool ForEachVisibleNode(Func<RowNode, bool> doThisAndReturnTrueToStop)
                {
                    if (_uiNode != null)
                        if (doThisAndReturnTrueToStop(this)) return true;
                    if (_childrenFetched && IsExpanded())
                        foreach (var childNode in _childNodes)
                            if (childNode.ForEachVisibleNode(doThisAndReturnTrueToStop)) return true;
                    return false;
                }


                public RowNode GetNextVisibleNode()
                {
                    if (_childrenFetched && IsExpanded() && _childNodes.Count > 0)
                        return _childNodes[0];
                    return _parentNode == null ? null : _parentNode.GetNextVisibleNode(this);
                }

                RowNode GetNextVisibleNode(RowNode afterMe)
                {
                    int index = _childNodes.IndexOf(afterMe) + 1;
                    if (_childNodes.Count > index)
                        return _childNodes[index];
                    return _parentNode == null ? null : _parentNode.GetNextVisibleNode(this);
                }

                public RowNode GetPreviousVisibleNode()
                {
                    return _parentNode == null ? null : _parentNode.GetPreviousVisibleNode(this);
                }

                RowNode GetPreviousVisibleNode(RowNode beforeMe)
                {
                    int index = _childNodes.IndexOf(beforeMe);
                    if (index == 0)
                        return this;
                    return _childNodes[index - 1].GetLastChildNode();
                }

                public RowNode FindNode(Predicate<RowNode> predicate)
                {
                    if (predicate(this)) return this;
                    foreach (RowNode childNode in _childNodes)
                    {
                        RowNode result;
                        if ((result = childNode.FindNode(predicate)) != null)
                            return result;
                    }
                    return null;
                }

                public void FetchChildren(bool andExpandNode, bool recursive)
                {
                    if (!_childrenFetched)
                    {
                        using (QueryResult result = _parent._myRowsNavigator._resultProvider.SubFilter(_parent._getParentChildCondition(_row)))
                        {
                            _parent.UpdateTreeView(
                                delegate
                                {
                                    _parent.ToggleProgrammatically(_uiChildNodes.Clear);
                                    _parent._myRowsNavigator._provideRowInitializer(
                                        delegate (RowInitializer obj)
                                        {
                                            while (result.MoveNext())
                                            {
                                                bool abort = false;
                                                obj.InitRow(result.Current, () => abort = true);
                                                if (abort)
                                                    continue;
                                                var r = _parent._myRowsNavigator.CreateFromRow(result.Current, new dummyRowInitializer(), this);
                                                r.InsertInto(_childNodes, _uiChildNodes, _uiChildNodes.Count);
                                                r.DoAfterAddedToTree();
                                            }
                                            if (!recursive && _row != null)
                                                obj.InitRow(_row, () => { });
                                        });
                                });
                            _childrenFetched = true;
                        }
                    }
                    if (andExpandNode)
                        ExpandUINode();
                }

                public void DoAfterAddedToTree()
                {
                    _parent.DoWhileCurrentNodeForBindingIs(_uiNode, _parent._nodeLoadingBinding.Apply);
                    if (_parent._autoExpand)
                        FetchChildren(true, true);
                    else if (_parent._preloadNodes)
                        FetchChildren(false, true);
                }

                void ExpandUINode()
                {
                    _parent.ToggleProgrammatically(() =>
                    {
                        if (_uiNode != null && !_uiNode.IsExpanded)
                            _uiNode.Expand();
                    });
                }

                DataType _nodeId;

                public bool ChildrenFetched { get { return _childrenFetched; } }

                public void SetAsCurrent()
                {
                    _parent.ToggleProgrammatically(
                        () =>
                        {
                            if (_parentNode != null)
                                _parentNode.MakeVisibleAndExpand();
                            if (_parent._treeView.SelectedNode != _uiNode)
                            {
                                _parent._treeView.SelectedNode = _uiNode;
                                _parent._makeSelectedNodeVisible.SetToRunOnResume();
                            }
                        });
                }

                bool IsExpanded()
                {
                    return (_uiNode == null || _parent._InvokeUIPlatformFunc(() => _uiNode.IsExpanded));
                }


                public RowNode GetLastChildNode()
                {
                    if (_childNodes.Count > 0 && IsExpanded())
                        return _childNodes[_childNodes.Count - 1].GetLastChildNode();
                    return this;
                }

                public void InsertNodeAfter()
                {
                    if (_parentNode == null)
                        InsertNewNodeAt(0);
                    else
                        _parentNode.InsertNodeAfter(this);
                }

                void InsertNewNodeAt(int index)
                {
                    DataProviderRow newRow = _parent._myRowsNavigator._resultProvider.CreateTemporaryNewRow();
                    var node = _parent._myRowsNavigator.CreateFromRow(newRow, new dummyRowInitializer(), this);
                    node.InsertInto(_childNodes, _uiChildNodes, index);
                    _parent._myRowsNavigator.SetAsCurrentNode(node);
                }

                class dummyRowInitializer : RowInitializer
                {
                    public void InitRow(DataProviderRow row, Action rowShouldBeRemoved)
                    {
                    }
                }

                void InsertNodeAfter(RowNode me)
                {
                    InsertNewNodeAt(_childNodes.IndexOf(me) + 1);
                }

                public bool CheckText(string text)
                {
                    return _uiNode != null && _uiNode.Text.Trim() == text;
                }

                public bool CheckId(object id)
                {
                    return _nodeId != null && _nodeId.CompareTo(id) == 0;
                }

                void MakeVisibleAndExpand()
                {
                    if (_parentNode != null)
                        _parentNode.MakeVisibleAndExpand();
                    ExpandUINode();
                }

                void InsertInto(List<RowNode> rowNodes, TreeNodeCollection nodes, int index)
                {
                    _parent.ToggleProgrammatically(
                        () =>
                        {
                            nodes.Insert(index, _uiNode);
                            rowNodes.Insert(index, this);
                            _parent.SetImageIndex(_uiNode, true);
                        });
                }

                public void SetChildren(RowNode[] nodes)
                {
                    _childrenFetched = true;
                    _parent.UpdateTreeView(
                        delegate
                        {
                            _uiChildNodes.Clear();
                            _parent.ToggleProgrammatically(
                                () =>
                                {
                                    foreach (var node in nodes)
                                    {
                                        node.InsertInto(_childNodes, _uiChildNodes, _uiChildNodes.Count);
                                    }
                                });
                        });
                }

                public void LoadAll(bool recursiveCall)
                {
                    FetchChildren(false, recursiveCall);
                    foreach (var childNode in _childNodes)
                    {
                        childNode.LoadAll(true);
                    }
                }

                public void Remove(bool andMoveBackOneRow)
                {
                    if (_parentNode == null)
                    {
                        _parent._myRowsNavigator._rootNode = null;
                        _parent._myRowsNavigator.SetAsCurrentNode(null);
                    }
                    else
                    {
                        var myIndex = _parentNode._childNodes.IndexOf(this);
                        _parentNode._childNodes.Remove(this);
                        _parent.ToggleProgrammatically(() => _parentNode._uiChildNodes.Remove(_uiNode));
                        var i = andMoveBackOneRow ? myIndex - 1 : myIndex;
                        if (i >= 0 && i < _parentNode._childNodes.Count)
                            _parent._myRowsNavigator.SetAsCurrentNode(_parentNode._childNodes[i]);
                        else
                            _parent._myRowsNavigator.SetAsCurrentNode(_parentNode);
                    }
                }

                public void InsertChildNode()
                {
                    FetchChildren(true, false);
                    InsertNewNodeAt(0);
                }

                public void SelectForTesting()
                {
                    _parent._treeView.OnBeforeSelectForTesting(new TreeViewCancelEventArgs(_uiNode, false, TreeViewAction.ByMouse));
                }

                public void ExpandForTesting()
                {
                    _parent._treeView.OnBeforeExpandForTesting(new TreeViewCancelEventArgs(_uiNode, false, TreeViewAction.ByMouse));
                }

                public bool CheckNode(TreeNode node)
                {
                    return _uiNode == node;
                }

                public object GetValue()
                {
                    return _nodeId;
                }

                public void SetSelected()
                {
                    _parent.ToggleProgrammatically(
                        () => _uiNode.IsSelected = _parent._rowNavigator.IsRowSelected(_row));
                }

                public void CollectExpandedRows(List<DataProviderRow> rows)
                {
                    if (_uiNode != null && _uiNode.IsExpanded) rows.Add(_row);
                    foreach (var node in _childNodes)
                    {
                        node.CollectExpandedRows(rows);
                    }
                }

                public void ExpandTheseRows(List<DataProviderRow> rows)
                {
                    if (_row == null || rows.Exists(row => DataProviderRowComparer.AreRowsSame(row, _row)))
                    {
                        FetchChildren(_uiNode != null, false);
                        foreach (var node in _childNodes)
                        {
                            node.ExpandTheseRows(rows);
                        }
                    }
                }

                public void GoToFirstChild()
                {
                    FetchChildren(true, false);
                    if (_childNodes.Count > 0)
                        _parent._myRowsNavigator.SetAsCurrentNode(_childNodes[0]);
                }

                public void RefreshState()
                {
                    _parent._nodeID.DoOnColumn(
                        delegate (ColumnBase columnBase) { _nodeId = columnBase.GetValueAsDataType(); }, delegate { });
                }
            }

            RowNode CreateFromRow(DataProviderRow row, RowInitializer rowInitializer, RowNode parentNode)
            {
                var newNode = new MyTreeNode();
                var stubNode = new MyTreeNode();
                stubNode.Tag = "stub";
                newNode.Nodes.Add(stubNode);
                rowInitializer.InitRow(row, delegate { });
                DataType nodeId = null;
                _parent._nodeID.DoOnColumn(
                    delegate (ColumnBase columnBase) { nodeId = columnBase.GetValueAsDataType(); }, delegate { });
                newNode.Text = _parent.GetTextFromData();
                newNode.ToolTipText = _parent.GetCurrentToolTip();

                return new RowNode(_parent, newNode, newNode.Nodes, row, nodeId, parentNode);
            }

            RowNode _rootNode;
            RowNode _currentNode;

            void SetAsCurrentNode(RowNode node)
            {
                if (node != null)
                    node.SetAsCurrent();
                _currentNode = node;
            }

            public void SelectedNodesChanged()
            {
                var n = _rootNode;
                while ((n = n.GetNextVisibleNode()) != null)
                    n.SetSelected();
            }

            public DataProviderRow CurrentRow
            {
                get { return _currentNode.GetRow(); }
            }

            public void GoToBeforeStartOfRows()
            {
                SetAsCurrentNode(_rootNode);
            }

            public void GoToAfterEndOfRows()
            {
                SetAsCurrentNode(null);
            }

            public void SetPositionTo(DataProviderRow row, bool clearCache, CurrentRowRefetchStrategy currentRowRefetchStrategy)
            {
                SetAsCurrentNode(_rootNode.FindNode(
                            node => DataProviderRowComparer.AreRowsSame(node.GetRow(), row)));
            }

            public Cursor Cursor
            {
                get { return new myCursor(this); }
            }

            class myCursor : Cursor
            {
                myRowsNavigator _parent;

                public myCursor(myRowsNavigator parent)
                {
                    _parent = parent;
                }

                public bool MoveNext()
                {
                    if (_parent._currentNode == null) return false;
                    _parent.SetAsCurrentNode(_parent._currentNode.GetNextVisibleNode());
                    return _parent._currentNode != null;
                }

                public bool MovePrevious()
                {
                    if (_parent._currentNode == _parent._rootNode) return false;
                    if (_parent._currentNode == null)
                    {
                        _parent.SetAsCurrentNode(_parent._rootNode.GetLastChildNode());
                        return _parent._currentNode != _parent._rootNode;
                    }
                    _parent.SetAsCurrentNode(_parent._currentNode.GetPreviousVisibleNode());
                    return _parent._currentNode != _parent._rootNode;
                }

                public void Dispose()
                {
                }
            }

            Action _insertRowAfterCurrentPosition;
            public void InsertRowAfterCurrentPosition()
            {
                _insertRowAfterCurrentPosition();
                _parent._Raise(Command.BeginEditingTreeNodeCaption);
            }

            public void RemoveCurrentRow(bool andMoveBackOneRow)
            {
                _currentNode.Remove(andMoveBackOneRow);
            }

            public bool PositionOutsideKnownList()
            {
                return _currentNode == null || _currentNode.GetRow() == null;
            }

            public QueryResult FetchRowsThatMatchFilterOrAreAfterIt(FilterCondition filter, bool reverseParkOnRowOrder)
            {
                return new QueryResultWrapperForExistingNodesOnly(this,
                    _resultProvider.FetchRowsThatMatchFilterOrAreAfterIt(filter, reverseParkOnRowOrder));
            }

            class QueryResultWrapperForExistingNodesOnly : QueryResult
            {
                QueryResult _result;
                myRowsNavigator _parent;

                public QueryResultWrapperForExistingNodesOnly(myRowsNavigator parent, QueryResult result)
                {
                    _parent = parent;
                    _result = result;
                }

                public DataProviderRow Current
                {
                    get { return _result.Current; }
                }

                public bool MoveNext()
                {
                    while (_result.MoveNext())
                    {
                        if (_parent._rootNode.FindNode(
                            node => DataProviderRowComparer.AreRowsSame(node.GetRow(), _result.Current)) != null)
                            return true;
                    }
                    return false;
                }

                public void Dispose()
                {
                    _result.Dispose();
                }
            }

            public SavedState SavePositionState()
            {
                RowNode current = _currentNode;
                return new SavedStateCommand(delegate { SetAsCurrentNode(current); });
            }

            public bool ShouldCreateANewRowIfAtEnd()
            {
                return false;
            }

            public int IndexOf(DataProviderRow row)
            {
                var r = -1;
                if (_rootNode.ForEachVisibleNode(node =>
                {
                    r++;
                    return DataProviderRowComparer.AreRowsSame(node.GetRow(), row);
                })) return r;
                return -1;
            }

            public DataProviderRow GetRowAt(int index)
            {
                DataProviderRow r = null;
                var i = -1;
                _rootNode.ForEachVisibleNode(
                    node =>
                    {
                        if (++i == index)
                        {
                            r = node.GetRow();
                            return true;
                        }
                        return false;
                    });
                return r;
            }

            public void ProvideStateForScrollBar(StateForScrollBar toMe)
            {
            }

            public void PrepareForCollectStateForGrid(Action cacheCleared, Action reloadRowsWhileCollectingState)
            {

            }

            public void RefreshDisplayedData(Action reloadDisplayedRows)
            {
                SetAsCurrentNode(_rootNode);
            }

            public void YouAreReplacing(RowsNavigator rowsNavigator)
            {

            }

            public void AddRowToReloadTheNextTimeItBecomesCurrent(DataProviderRow row)
            {
            }

            public bool ShouldReloadCurrentRow()
            {
                return false;
            }

            public void ReloadDataInInsertActivity(Action switchToUpdateActivity)
            {
                switchToUpdateActivity();
            }

            public void ActivateRowNavigationCommands(Action<RowNavigationCommandsActivator> listener)
            {
            }

            public bool ShouldReloadEachRowDataWhenRefreshingDisplayedData()
            {
                return false;
            }

            public void DisablePagingCommands(ActionForDisablePagingCommands action)
            {
            }

            public void ClearCache()
            {

            }

            public void Dispose()
            {
            }

            public void GotoNodeForTesting(string nodeText)
            {
                var result = _rootNode.FindNode(node => node.CheckText(nodeText));
                result.SelectForTesting();
            }

            public bool SelectNodeById(object id)
            {
                RowNode result = _rootNode.FindNode(node => node.CheckId(id));
                if (result != null)
                {
                    _parent._Raise(new myGotoRowCommand(() => _parent._rowNavigator.GotoRow(result.GetRow(), true, false, false, () => { }, delegate { })));
                    return true;
                }
                return false;
            }

            class myGotoRowCommand : Command
            {
                Action _action;

                public myGotoRowCommand(Action action)
                {
                    _action = action;
                }

                internal override void DefaultAction(EventHandler handler, CommandInvokationStuff stuff, Action defaultAction)
                {
                    _action();
                }
            }

            public void InsertChildNode()
            {
                Action oldInsertRowAction = _insertRowAfterCurrentPosition;
                _insertRowAfterCurrentPosition = () => _currentNode.InsertChildNode();
                try
                {
                    _parent._rowNavigator.CreateRow();
                }
                finally
                {
                    _insertRowAfterCurrentPosition = oldInsertRowAction;
                }
            }

            public void ExpandCurrentNode()
            {
                _currentNode.FetchChildren(true, false);
                _parent._rowNavigator.GotoRow(_currentNode.GetRow(), false, false, false, delegate { }, delegate { });
            }

            public void ExpandNodeForTesting(string nodeText)
            {
                _rootNode.FindNode(node => node.CheckText(nodeText)).ExpandForTesting();
            }

            public object GetNodeId(TreeNode node)
            {
                RowNode result = _rootNode.FindNode(n => n.CheckNode(node));

                if (result == null)
                    return null;
                return result.GetValue();

            }

            public void CollectExpandedRows(List<DataProviderRow> rows)
            {
                _parent._InvokeUIPlatformCommand(() => _rootNode.CollectExpandedRows(rows));
            }

            public void GoToFirstChildOfCurrentNode()
            {
                _currentNode.GoToFirstChild();
            }

            public bool CurrentRowIsLast()
            {
                return false;
            }

            public void ProvideStateForRerun(Action<object> toMe)
            {
                toMe(_rootNode);
            }

            public void RestoreState(object state)
            {
                var r = state as RowNode;
                if (r != null)
                    _rootNode = r;
            }

            internal void RefreshCurrentNodeState()
            {
                if (_currentNode != null)
                    _currentNode.RefreshState();
            }
        }

        string GetCurrentToolTip()
        {
            var x = new StringBindingEventArgs(ToolTip);
            if (_bindToolTip != null)
                _bindToolTip(this, x);
            return Translate((x.Value ?? string.Empty).TrimEnd(' '));
        }

        [BehaviorCategory]
        public new string ToolTip { get; set; }

        event BindingEventHandler<StringBindingEventArgs> _bindToolTip;
        public event BindingEventHandler<StringBindingEventArgs> BindToolTip
        {
            add { _bindToolTip += value; }
            remove { _bindToolTip -= value; }
        }

        internal void ToggleCurrentNodeForTesting()
        {
            var e = new TreeViewCancelEventArgs(_treeView.SelectedNode, false, TreeViewAction.Unknown);
            if (_treeView.SelectedNode.IsExpanded)
                _treeView.OnBeforeCollapseForTesting(e);
            else
                _treeView.OnBeforeExpandForTesting(e);
            e.Cancel.ShouldBe(true);
        }

        internal void GotoNodeForTesting(string nodeText)
        {
            _myRowsNavigator.GotoNodeForTesting(nodeText);
        }

        RowNavigatorForControl _rowNavigator = new dummyRowNavigatorForControl();
        bool _autoExpand;

        internal override void _BindProperties(WizardOfOz.Witch.UI.PropertyBinder binder)
        {
            base._BindProperties(binder);
            _nodeLevelBinding.Bind(binder);
            binder.BindProperties(_dataMonitor);
        }

        internal override void _AddDataViewElements(DataViewElementsCollector toMe)
        {
            base._AddDataViewElements(toMe);
            toMe.AddMultipleRowsControl(new myMultipleRowsControl(this));
        }

        class myMultipleRowsControl : GridForTask
        {
            TreeView _parent;

            public myMultipleRowsControl(TreeView parent)
            {
                _parent = parent;
            }

            public void InsertCurrentStateAtTop()
            {
            }

            public void AddCurrentState()
            {
                _parent._myRowsNavigator.RefreshCurrentNodeState();
            }

            public void Repaint()
            {
            }

            public void ReplaceWithCurrentStateIfParkedOnRow()
            {
            }

            public void AddCurrentStateIfNotParkedOnRow()
            {
            }

            public void SetRowNavigator(RowNavigatorForControl rowNavigatorForControl)
            {
                _parent._rowNavigator = rowNavigatorForControl;
            }

            public void SelectedRowsChanged()
            {
                _parent._myRowsNavigator.SelectedNodesChanged();
            }

            public void Remove(DataProviderRow row, Action rowRemovedFromGrid)
            {
            }

            public bool AllowMultiSelection
            {
                get { return _parent._allowMultiSelect; }
            }

            public bool ActiveRowConsideredSelected
            {
                get { return true; }
            }

            public bool EnableInsertRowWhileInsertInUpdate
            {
                get
                {
                    return true;
                }
            }

            public void ScrollScreen(Scroller scroller, Action<Action<Navigator, Step>> leaveRowAndDo)
            {
            }

            public void Clear()
            {
            }

            public void InsertCurrentState(DataProviderRow afterThisOne)
            {
                _parent._myRowsNavigator.RefreshCurrentNodeState();
            }

            public GridParkedRow GetGridParkedRow()
            {
                return new DummyGridParkedRow();
            }

            bool _deactivated;
            public void Deactivate()
            {
                _deactivated = true;
            }

            public void Initialize(SubQueryResultProvider queryResultProvider, Action<Action<RowInitializer>> provideRowInitializer, bool preloadData, Action<RowsNavigator> toMe, Action<RowsOnScreen> useRowsOnScreen)
            {
                var expandedRows = new List<DataProviderRow>();
                DataProviderRow oldCurrentRow = null;
                if (_parent._myRowsNavigator != null)
                {
                    if (!_deactivated || _parent._keepExpandedNodesStateAfterExit)
                        _parent._myRowsNavigator.CollectExpandedRows(expandedRows);
                    oldCurrentRow = _parent._myRowsNavigator.CurrentRow;
                }
                _deactivated = false;

                if (queryResultProvider.ProvidesInfiniteQueryResults())
                    throw new FromNotSetInTreeViewTaskException();
                _parent._myRowsNavigator = new myRowsNavigator(_parent, queryResultProvider, provideRowInitializer);

                toMe(_parent._myRowsNavigator);

                _parent._myRowsNavigator.Init(preloadData, expandedRows, oldCurrentRow);
            }

            public int GetParkedRowIndex()
            {
                return 0;
            }

            public void CollectState(Action<CollectStateHelper> collect)
            {
            }

            public void ForcePaintForEveryRowInBusinessProcess(Action forcePaint)
            {
            }

            public void ShowDummyRow()
            {
            }

            public void OrderByChanged()
            {

            }

            public bool PagingWouldDoNothing(DataProviderRow becauseThisRowIsAlreadyVisible)
            {
                return false;
            }

            public void ScrollToEdgeRow(Scroller scroller, Action<Action<Navigator, Step>> leaveRowAndDo)
            {
            }

            public void CheckKeyContext(KeyContextResult result)
            {
                result.HasRowNavigationControl();
            }

            public bool AllowInsertActivity()
            {
                return false;
            }

            Action _gotoNextOrPreviousRow;
            public void GotoNextOrPreviousRow(Action go)
            {
                _gotoNextOrPreviousRow = go;
            }

            public void Idle()
            {
                if (_gotoNextOrPreviousRow == null) return;
                var x = _gotoNextOrPreviousRow;
                _gotoNextOrPreviousRow = null;
                x();
            }

            public bool ScrollRowsOnMouseWheel(bool mouseWheelScrollsRowsOnlyIfFormContainsGrid)
            {
                return !mouseWheelScrollsRowsOnlyIfFormContainsGrid;
            }
        }

        internal override void RefreshData()
        {

        }

        internal override void _Focus()
        {
            _treeView.Select();
            _makeSelectedNodeVisible.SetToRunOnResume();
        }

        internal override void VisitTreeView(Action<TreeView> action)
        {
            action(this);
        }

        public bool SelectNodeById(object nodeId)
        {
            if (_myRowsNavigator != null)
                return _myRowsNavigator.SelectNodeById(nodeId);
            return false;
        }

        Func<object> _rootNodeIdExpression;
        bool _showRootNode;
        bool _preloadNodes;

        bool _togglingProgrammatically;

        public void SetRootNodeId<T>(Func<T> rootNodeIdExpression)
        {
            _rootNodeIdExpression = () => rootNodeIdExpression();
        }

        bool _treeViewControlIsBeingUpdated;
        void UpdateTreeView(Action update)
        {
            if (_treeViewControlIsBeingUpdated)
            {
                update();
                return;
            }
            Context.Current.UICommands.Flush(false);
            _InvokeUIPlatformCommand(_treeView.BeginUpdate);
            _treeViewControlIsBeingUpdated = true;
            _suspendManager.AddCommandForResume(
                () =>
                {
                    if (!_treeView.IsDisposed)
                    {
                        _treeView.EndUpdate();
                        _treeView.Invalidate();
                        _treeViewControlIsBeingUpdated = false;
                    }
                });
            update();
        }
        public event BindingEventHandler<BooleanBindingEventArgs> BindKeepExpandedNodesStateAfterExit
        {
            add { _nodeLoadingBinding.Add("KeepExpandedNodesStateAfterExit", () => AutoExpand, x => AutoExpand = x, value); }
            remove { _nodeLoadingBinding.Remove("KeepExpandedNodesStateAfterExit", value); }
        }
        public event BindingEventHandler<BooleanBindingEventArgs> BindAutoExpand
        {
            add { _nodeLoadingBinding.Add("AutoExpand", () => AutoExpand, x => AutoExpand = x, value); }
            remove { _nodeLoadingBinding.Remove("AutoExpand", value); }
        }
        public event BindingEventHandler<BooleanBindingEventArgs> BindPreloadNodes
        {
            add { _nodeLoadingBinding.Add("PreloadNodes", () => PreloadNodes, x => PreloadNodes = x, value); }
            remove { _nodeLoadingBinding.Remove("PreloadNodes", value); }
        }
        public event BindingEventHandler<IntBindingEventArgs> BindCollapsedImageIndex
        {
            add { _nodeLevelBinding.Add("CollapsedImageIndex", () => CollapsedImageIndex, x => CollapsedImageIndex = x, value); }
            remove { _nodeLevelBinding.Remove("CollapsedImageIndex", value); }
        }
        public event BindingEventHandler<IntBindingEventArgs> BindSelectedExpandedImageIndex
        {
            add { _nodeLevelBinding.Add("SelectedExpandedImageIndex", () => SelectedExpandedImageIndex, x => SelectedExpandedImageIndex = x, value); }
            remove { _nodeLevelBinding.Remove("SelectedExpandedImageIndex", value); }
        }
        public event BindingEventHandler<IntBindingEventArgs> BindSelectedCollapsedImageIndex
        {
            add { _nodeLevelBinding.Add("SelectedCollapsedImageIndex", () => SelectedCollapsedImageIndex, x => SelectedCollapsedImageIndex = x, value); }
            remove { _nodeLevelBinding.Remove("SelectedCollapsedImageIndex", value); }
        }

        public event BindingEventHandler<IntBindingEventArgs> BindExpandedImageIndex
        {
            add { _nodeLevelBinding.Add("ExpandedImageIndex", () => ExpandedImageIndex, x => ExpandedImageIndex = x, value); }
            remove { _nodeLevelBinding.Remove("ExpandedImageIndex", value); }
        }
        public event BindingEventHandler<StringBindingEventArgs> BindImageListLocation
        {
            add { _binding.Add("ImageListLocation", () => ImageListLocation, x => ImageListLocation = x, value, false); }
            remove { _binding.Remove("ImageListLocation", value); }
        }
        public event BindingEventHandler<StringBindingEventArgs> BindFormat
        {
            add
            {
                _formatBinding.Add("Format", () => Format, y => Format = y, value, false);
            }
            remove { _formatBinding.Remove("Format", value); }
        }

        Binding _nodeLevelBinding;
        Binding _nodeLoadingBinding;
        Binding _formatBinding;

        internal delegate void AddAction(Command command, Action<TreeView> action);
        internal static void AddActions(AddAction add)
        {
            add(Command.ExpandTreeNode,
                view =>
                {
                    view._myRowsNavigator.ExpandCurrentNode();
                });
            add(Command.CollapseTreeNode, view => view.ToggleProgrammatically(() => view._treeView.SelectedNode.Collapse()));
            add(Command.GoToFirstChildNode, view => view._myRowsNavigator.GoToFirstChildOfCurrentNode());
            add(Command.BeginEditingTreeNodeCaption,
                view =>
                {
                    view._InvokeUIPlatformCommand(
                        () =>
                        {
                            if (view._treeView.SelectedNode == null) return;
                            if (view._treeView.SelectedNode.IsEditing)
                                view._treeView.SelectedNode.EndEdit(false);
                            else
                                view._treeView.SelectedNode.BeginEdit();
                        });
                });
            add(Command.CollapseAllTreeNodes, view => view.ToggleProgrammatically(() => view._treeView.CollapseAll()));
        }

        internal override void _ReadOnlyChanged()
        {
            base._ReadOnlyChanged();
            _InvokeUIPlatformCommand(() => _treeView.LabelEdit = !_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode());
        }

        internal override void _EnableControlCommands()
        {
            _EnableCommand(Command.ExpandTreeNode, true);
            _EnableCommand(Command.CollapseTreeNode, true);
            _EnableCommand(Command.GoToFirstChildNode, true);
            _EnableCommand(Command.BeginEditingTreeNodeCaption, !_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode());
            _EnableCommand(Command.CollapseAllTreeNodes, true);
        }

        void ToggleProgrammatically(Action toggle)
        {
            if (_togglingProgrammatically)
            {
                toggle();
                return;
            }
            _togglingProgrammatically = true;
            try
            {
                _InvokeUIPlatformCommand(toggle);
            }
            finally
            {
                _togglingProgrammatically = false;
            }
        }

        internal void InsertChildNode()
        {
            _myRowsNavigator.InsertChildNode();
        }
        string _imageListFileName;
        [AppearanceCategory]
        public string ImageListLocation
        {
            get { return _imageListFileName; }
            set
            {
                try
                {
                    _imageListFileName = value;
                    if (!string.IsNullOrEmpty(_imageListFileName))
                        try
                        {
                            ImageList = GetImageList(value);
                            RefreshActiveNodeImages();
                        }
                        catch
                        {
                        }


                }
                catch
                {
                }
            }
        }


        public ImageList ImageList
        {
            get { return _treeView.ImageList; }
            set { _treeView.ImageList = value; }
        }
        protected virtual ImageList GetImageList(string imageLocation)
        {
            var imageList = new ImageList();
            var image = Image.FromFile(_imageListFileName);
            var width = image.Width / imageList.ImageSize.Width * imageList.ImageSize.Width;
            var bmp = new Bitmap(width, imageList.ImageSize.Height);
            using (var g = Graphics.FromImage(bmp))
            {
                g.DrawImageUnscaledAndClipped(image, new Rectangle(Point.Empty, bmp.Size));
            }
            imageList.Images.AddStrip(bmp);
            return imageList;
        }


        int _expandedImageIndex;

        [AppearanceCategory]
        public int ExpandedImageIndex
        {
            get { return _expandedImageIndex; }
            set { _expandedImageIndex = value; RefreshActiveNodeImages(); }
        }

        int _collapsedImageIndex;

        [AppearanceCategory]
        public int CollapsedImageIndex
        {
            get { return _collapsedImageIndex; }
            set { _collapsedImageIndex = value; RefreshActiveNodeImages(); }
        }

        int _selectedExpandedImageIndex;

        [AppearanceCategory]
        public int SelectedExpandedImageIndex
        {
            get { return _selectedExpandedImageIndex; }
            set
            {
                _selectedExpandedImageIndex = value;
                RefreshActiveNodeImages();
            }
        }

        int _selectedCollapsedImageIndex;

        [AppearanceCategory]
        public int SelectedCollapsedImageIndex
        {
            get { return _selectedCollapsedImageIndex; }
            set { _selectedCollapsedImageIndex = value; RefreshActiveNodeImages(); }
        }

        public bool KeepExpandedNodesStateAfterExit
        {
            get { return _keepExpandedNodesStateAfterExit; }
            set { _keepExpandedNodesStateAfterExit = value; }
        }

        internal void ExpandNodeForTesting(string nodeText)
        {
            _myRowsNavigator.ExpandNodeForTesting(nodeText);
        }

        public object GetValueOf(TreeNode node)
        {
            return _myRowsNavigator.GetNodeId(node);
        }

        static Func<Keys> _getModifierKeys = () => System.Windows.Forms.Control.ModifierKeys;
        bool _keepExpandedNodesStateAfterExit = true;

        internal void SetModifierKeysForTesting(Keys mk)
        {
            _getModifierKeys = () => mk;
        }

        internal void AssertImageIndices(params int[] imageIndices)
        {
            Action<MyTreeNode> addNodeImageIndex = delegate (MyTreeNode node) { };

            var result = new List<int>();

            addNodeImageIndex =
                delegate (MyTreeNode node)
                {
                    result.Add(node.ImageIndex);
                    if (node.IsExpanded && node.Nodes.Count > 0 && !(node.Nodes.Count == 1 && node.Nodes[0].Tag != null && node.Nodes[0].Tag.ToString() == "stub"))
                    {
                        foreach (MyTreeNode treeNode in node.Nodes)
                        {
                            addNodeImageIndex(treeNode);
                        }
                    }
                };

            foreach (MyTreeNode treeNode in _treeView.Nodes)
            {
                addNodeImageIndex(treeNode);
            }
            Should.Equal(imageIndices, result.ToArray());
        }

        internal void AssertSelectedImageIndices(params int[] imageIndices)
        {
            Action<MyTreeNode> addNodeImageIndex = delegate (MyTreeNode node) { };

            var result = new List<int>();

            addNodeImageIndex =
                delegate (MyTreeNode node)
                {
                    result.Add(node.SelectedImageIndex);
                    if (node.IsExpanded && node.Nodes.Count > 0 && !(node.Nodes.Count == 1 && node.Nodes[0].Tag != null && node.Nodes[0].Tag.ToString() == "stub"))
                    {
                        foreach (MyTreeNode treeNode in node.Nodes)
                        {
                            addNodeImageIndex(treeNode);
                        }
                    }
                };

            foreach (MyTreeNode treeNode in _treeView.Nodes)
            {
                addNodeImageIndex(treeNode);
            }
            Should.Equal(imageIndices, result.ToArray());
        }

        public TreeNode GetCurrentNode()
        {
            return _currentNodeForBindings();
        }

        internal override ControlStyle _GetDefaultControlStyle()
        {
            return ControlStyle.Standard;
        }

        internal override void _EndEditing(bool delayValueChange)
        {
            base._EndEditing(delayValueChange);
            _InvokeUIPlatformCommand(
                () =>
                {
                    if (_treeView.SelectedNode != null && _treeView.SelectedNode.IsEditing)
                        _treeView.SelectedNode.EndEdit(false);
                });
        }

        internal override void _UndoEditing()
        {
            base._UndoEditing();
            _InvokeUIPlatformCommand(
                () =>
                {
                    if (_treeView.SelectedNode != null && _treeView.SelectedNode.IsEditing)
                        _treeView.SelectedNode.EndEdit(true);
                });
        }

        public void RaiseForEachSelectedRow(Command command, object[] args)
        {
            _actionsForControls.HandleCommand(command, args, null, h => h.OnThisTask(d => d.RaiseAndRepeatInMultiSelect()));
        }

        public void RaiseForEachSelectedRow(Keys key)
        {
            RaiseForEachSelectedRow(new KeyCombination(key, true), new object[] { });
        }
    }
}

namespace Firefly.Box.UI.Advanced
{
    public class TreeViewData : ControlData
    {
        internal static new TreeViewData Null = new TreeViewData();
        TreeViewData()
        {
        }

        public TreeViewData(ColumnBase column)
            : base(column)
        {
        }
        public static implicit operator TreeViewData(ColumnBase c)
        {
            return new TreeViewData(c);
        }
    }
}
