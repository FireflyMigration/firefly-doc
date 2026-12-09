using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.Drawing.Design;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Data.Advanced;
using Firefly.Box.IO;
using Firefly.Box.Printing;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;
using Binding = Firefly.Box.UI.Binding;
using PrinterWriter = Firefly.Box.Printing.PrinterWriter;


namespace Firefly.Box.Printing
{
    /// <summary>
    /// A report section used for printing reports to the <see cref="PrinterWriter"/>
    /// </summary>
    /// <remarks>
    /// Any firefly control can be added to a <this/> and be used within a report.
    /// </remarks>
#if NET6_0_OR_GREATER
    [System.ComponentModel.Designer(nameof(ReportSection.ReportSectionDesigner))]
#else
    [System.ComponentModel.Designer(typeof(ReportSection.ReportSectionDesigner))]
#endif
    [System.ComponentModel.DefaultEvent("Print")]
    [TypeDescriptionProvider(typeof(ValueInheritanceTypeDescriptionProvider))]
    public class ReportSection : System.Windows.Forms.UserControl, PrintableForm,
                                 TransparencySupportingControl, PropertyDecorator, ParentOfTransparentControls
    {
        public class ReportSectionDesigner : Firefly.Box.UI.Designer.ParentControlDesigner<ReportSection>, ReportSectionDesignerImpl.Client
        {
            ReportSectionDesignerImpl _impl;
            void DoOnFormDesigner(Action<Firefly.Box.Printing.ReportLayout.ReportFormDesigner> action)
            {
                Firefly.Box.Printing.ReportLayout parentLayout =
                    Instance.Parent as Firefly.Box.Printing.ReportLayout;
                System.ComponentModel.Design.IDesignerHost designerHost =
                    GetService(typeof(System.ComponentModel.Design.IDesignerHost)) as
                    System.ComponentModel.Design.IDesignerHost;
                if (designerHost != null)
                {
                    Firefly.Box.Printing.ReportLayout.ReportFormDesigner rfDesinger =
                        designerHost.GetDesigner(parentLayout) as
                        Firefly.Box.Printing.ReportLayout.ReportFormDesigner;

                    if (rfDesinger != null)
                        action(rfDesinger);
                }
            }

            public ReportSection Instance { get { return base.Instance; } }
            Control FormControlWizard.Client.Instance { get { return base.Instance; } }
            public bool RightToLeftLayout { get { return false; } }
            public Type DefaultLabelType { get { return base.Instance.DefaultLabelType; } }
            public Type DefaultTextBoxType { get { return base.Instance.DefaultTextBoxType; } }
            public object GetService(Type type)
            {
                return base.GetService(type);
            }

            IComponent[] FormControlWizard.Client.CreateTool(Type controlType)
            {
                return base.CreateToolCore(new ToolboxItem(controlType), 0, 0, 0, 0, false, false);
            }
            public override void BuildDesigner(Firefly.Box.UI.Designer.IDesignerBuilder builder)
            {
                _impl = new ReportSectionDesignerImpl(this);
                _impl.BuildDesigner(builder);
            }
            public override System.Windows.Forms.Design.SelectionRules SelectionRules
            {
                get
                {
                    return System.Windows.Forms.Design.SelectionRules.BottomSizeable;
                }
            }
            protected override IComponent[] CreateToolCore(System.Drawing.Design.ToolboxItem tool, int x, int y, int width, int height, bool hasLocation, bool hasSize)
            {
                var allowed = false;
                DoOnFormDesigner(designer => allowed = designer.IsToolSupported(tool));
                if (!allowed)
                    throw new NotSupportedException(string.Format("Control of type '{0}' is not allowed on a report section", tool.TypeName));
                return base.CreateToolCore(tool, x, y, width, height, hasLocation, hasSize);
            }
            public override void InitializeNewComponent(System.Collections.IDictionary defaultValues)
            {
                _impl.InitializeNewComponent(Component);
                base.InitializeNewComponent(defaultValues);
            }

            public Type GetControlTypeForWizard(ColumnBase col)
            {
                return base.Instance.GetControlTypeForWizard(col);
            }

            public void AfterWizardAddedControl(Firefly.Box.UI.Label l, InputControlBase tb, ColumnBase col)
            {
                base.Instance.AfterWizardAddedControl(l, tb, col);
            }

            void FormControlWizard.Client.ShowScreenWizard(DataChooserManager.Client client, DataChooserManager.TreeFiller treeFiller, Action<object, string> setValue, Action doAfter)
            {
                var screenWizard = new ScreenWizard(client, treeFiller);
                screenWizard.ShowDialog(setValue);
                doAfter();
            }

            void ReportSectionDesignerImpl.Client.AddSection()
            {
                DoOnFormDesigner(designer => designer.AddSectionAfter(base.Instance));
            }

            void ReportSectionDesignerImpl.Client.ShowFindControlOnForm()
            {
                new FindControlOnForm(Instance.Parent).ShowDialog(this.GetService);
            }
        }

        internal class ReportSectionDesignerImpl
        {
            internal interface Client : FormControlWizard.Client
            {
                void AddSection();
                void ShowFindControlOnForm();
            }

            Client _client;

            public ReportSectionDesignerImpl(Client client)
            {
                _client = client;
            }

            internal void BuildDesigner(IDesignerBuilder builder)
            {
                builder.AddProperty("Name", "Section Name");
                builder.AddAction("Add Section",
                                  () => _client.AddSection());
                builder.AddAction("Move Up",
                                  () => ((ReportSection)_client.Instance).MoveSection(-1));
                builder.AddAction("Move Down",
                                  () => ((ReportSection)_client.Instance).MoveSection(1));
                builder.AddAction("Find Control...", () => _client.ShowFindControlOnForm());
                builder.AddAction("Column Wizard", () => new FormControlWizard(_client).ColumnWizard());
            }

            internal void InitializeNewComponent(IComponent component)
            {
                TypeDescriptor.GetProperties(component)["Modifiers"].SetValue(component, System.CodeDom.MemberAttributes.Assembly);
            }
        }
        public virtual Type GetControlTypeForWizard(ColumnBase column)
        {
            return DefaultTextBoxType;
        }

        public virtual void AfterWizardAddedControl(Firefly.Box.UI.Label label, InputControlBase control, ColumnBase column)
        {

        }

        Type _defaultLabelType = typeof(Firefly.Box.UI.Label), _defaultTextBoxType = typeof(Firefly.Box.UI.TextBox);
        protected Type DefaultLabelType
        {
            get { return _defaultLabelType; }
            set { _defaultLabelType = value; }
        }
        internal Type _DefaultLabelType { get { return DefaultLabelType; } }
        protected Type DefaultTextBoxType
        {
            get { return _defaultTextBoxType; }
            set { _defaultTextBoxType = value; }
        }
        internal Type _DefaultTextBoxType { get { return DefaultTextBoxType; } }
        void MoveSection(int ofset)
        {
            int newIndex = Parent.Controls.IndexOf(this) + ofset;
            if (newIndex >= 0 && newIndex < Parent.Controls.Count)
            {
                Parent.Controls.SetChildIndex(this, newIndex);
                this.Focus();
            }
        }

        public ReportSection()
        {
            _binding = new Binding(this);
            _transparentPainter = new TransparentPainter(this);
            InitColorAndFont();
        }
        [System.ComponentModel.Browsable(false)]
        public override System.Windows.Forms.DockStyle Dock
        {
            get
            {
                return base.Dock;
            }
            set
            {
                //base.Dock = value;
            }
        }

        Property<bool> _splitForPageBreak = new Property<bool>(false),
                       _allowExpandableControls = new Property<bool>(false);

        /// <summary>
        /// When set to true, <see cref="Firefly.Box.UI.TextBox"/> that contains variable length text, will increase in height to accommodate it's content
        /// </summary>
        public bool AllowExpandableControls { get { return _allowExpandableControls.Value; } set { _allowExpandableControls.Value = value; } }
        /// <summary>
        /// When set to true, and the <see cref="AllowExpandableControls"/> is also set to true, <see cref="Firefly.Box.UI.TextBox"/> that require more height do to it's content, will split among pages as needed
        /// </summary>
        public bool SplitForPageBreak { get { return _splitForPageBreak.Value; } set { _splitForPageBreak.Value = value; } }
        public bool AutoZOrder { get; set; }

        Grid _grid = null;


        #region Font and Color Definitions
        void InitColorAndFont()
        {

            base.BackColor = Color.White;
            _foreColor = new Property<System.Drawing.Color>(delegate (System.Drawing.Color value)
                                                                {
                                                                    base.ForeColor = value;
                                                                }, base.ForeColor, true, true);
            _font = new Property<System.Drawing.Font>(delegate (System.Drawing.Font value)
                                                          {
                                                              base.Font = value;
                                                          }, base.Font, true, true);
            _fontScheme = UI.FontScheme.Create(_font, null);
            _colorScheme = UI.ColorScheme.Create(_foreColor, new BackColorMSchemaMonitor(this), "ForeColor", "BackColor");

        }
        protected override void OnPaint(System.Windows.Forms.PaintEventArgs e)
        {
            PaintUsingEventArgs(e);
        }
        protected override void OnPaintBackground(System.Windows.Forms.PaintEventArgs e)
        {
        }

        void PaintUsingEventArgs(System.Windows.Forms.PaintEventArgs e)
        {
            var bc = BackColor;
            if (DesignMode && (bc == Color.Transparent || bc == Color.Empty))
                bc = Color.White;
            using (System.Drawing.Brush brush = new System.Drawing.SolidBrush(bc))
            {
                e.Graphics.FillRectangle(brush, e.ClipRectangle);
                if (this.DesignMode)
                    e.Graphics.DrawRectangle(SystemPens.ControlDark, new Rectangle(0, 0, Width - 1, Height - 1));
            }
        }
        //[System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new int TabIndex { get; set; }
        public bool ShouldSerializeTabIndex()
        {
            return false;
        }



        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new System.Drawing.Point Location { get { return base.Location; } set { base.Location = value; } }

        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        [System.ComponentModel.Browsable(true)]
        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new System.Drawing.Size Size { get { return base.Size; } set { base.Size = value; } }
        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public virtual new int Height
        {
            get { return base.Height; }
            set { base.Height = value; }
        }

        protected virtual double GetExactHeight()
        {
            return Height;
        }

        SchemeHelper<FontScheme> _fontScheme;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public virtual FontScheme FontScheme { get { return _fontScheme.Value; } set { _fontScheme.Value = value; } }

        SchemeHelper<ColorScheme> _colorScheme;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public ColorScheme ColorScheme { get { return _colorScheme.Value; } set { _colorScheme.Value = value; } }

        internal Binding _binding;

        public event BindingEventHandler<ColorSchemeBindingEventArgs> BindColorScheme
        {
            add { _binding.Add("ColorScheme", () => ColorScheme, x => ColorScheme = x, value); }
            remove { _binding.Remove("ColorScheme", value); }
        }

        protected override Size DefaultSize
        {
            get
            {
                return new Size(500, 50);
            }
        }

        Property<System.Drawing.Font> _font;
        public new System.Drawing.Font Font
        {
            get
            {
                return _font.Value;
            }
            set
            {
                _font.Value = value;
            }
        }
        public new System.Drawing.Color ForeColor
        {
            get
            {
                return _foreColor.Value;
            }
            set
            {
                _foreColor.Value = value;
            }
        }

        private Property<System.Drawing.Color> _foreColor;


        #endregion

        List<ControlBase> _items = new List<ControlBase>();

        PrinterWriterPrintCommandClass CreatePrintCommand()
        {
            return new PrinterWriterPrintCommandClass(BackColor, Width);
        }

        /// <summary>
        /// Occurs whenever this <This/> is written to a <see cref="PrinterWriter"/>. 
        /// </summary>
        public event Action Print;
        internal void WriteTo(FormPrinter p)
        {

            ((PrintableForm)this).WriteTo(p);
        }
        public virtual void WriteTo(PrinterWriter writer)
        {

            WriteTo((FormPrinter)writer);
        }
        class mySuspendManager : Suspended
        {
            public bool isSuspended
            {
                get { return false; ; }
            }

            public void AddCommandForResume(Action command)
            {
                command();
            }

            public void AddCommandForResume(Action command, SuspendedCommandStillValid commandStillValid, bool ignoreInForcePaint)
            {
                command();
            }

            public void AddSuspendedCommandWithId(IComparable id, Action action)
            {
                action();
            }

            public void AddSuspendedCommandWithId(IComparable id, Action action, SuspendedCommandStillValid commandStillValid)
            {
                action();
            }

            public void WithdrawSuspendedCommand(IComparable commandId)
            {

            }

            static myLayoutManager _layout = new myLayoutManager();
            public LayoutManager Layout
            {

                get { return _layout; }
            }

            public void AddCommandForAfterResume(Action command)
            {
                command();
            }

            public void AddSuspendedCommandWithId(IComparable commandId, Action action, SuspendedCommandStillValid commandStillValid, bool ignoreInForcePaint)
            {
                action();
            }

            public void AddCommandForAfterResume(Action command, bool ignoreInForcePaint)
            {
                command();
            }

            class myLayoutManager : LayoutManager
            {
                public void SetVisible(System.Windows.Forms.Control control, bool visible)
                {

                }

                public void SetBounds(System.Windows.Forms.Control control, int x, int y, int width, int height, Action doDefault)
                {
                    doDefault();
                }

                public void SetBounds(System.Windows.Forms.Control control, int x, int y, int width, int height, BoundsSpecified specified, Action doDefault)
                {
                    doDefault();
                }

                public void DoUpdate(ControlBase controlBase)
                {

                }
            }
        }
        static mySuspendManager _suspendManager = new mySuspendManager();
        bool _wasEverPrinter = false;
        protected virtual void BeforePrint()
        {
        }
        protected void PrepareControlsForPrintingAndRefreshBoundData(bool onlyExpandables)
        {
            PrepareControlsForPrinting(onlyExpandables, true);
        }

        void PrepareControlsForPrinting(bool onlyExpandables, bool refreshData)
        {
            if (!_wasEverPrinter)
            {
                RunOnAllControls(this,
                                 delegate (PrintableControl obj)
                                 {
                                     obj.YouAreBeingPrinted();
                                 });
                _wasEverPrinter = true;
            }

            RunOnAllControls(this,
                             delegate (PrintableControl obj)
                             {
                                 if (onlyExpandables)
                                 {
                                     if (obj.CanBeExpandedDuringPrinting)
                                         obj.ForceRecalculationAndUpdateYourState(_suspendManager, refreshData);
                                 }
                                 else
                                 {
                                     obj.ForceRecalculationAndUpdateYourState(_suspendManager, refreshData);
                                     if (DoExtraDataEvaluation)
                                         obj.ForceRecalculationAndUpdateYourState(_suspendManager, refreshData);
                                 }
                             });
        }

        protected void PrepareControlsForPrinting()
        {
            PrepareControlsForPrinting(false, false);
        }
        protected virtual void PrintingWithGrid(Grid g) { }
        internal protected bool DoExtraDataEvaluation { get; set; }
        void PrintableForm.WriteTo(FormPrinter p)
        {
            if (Print != null)
                Print();




            _binding.Apply();
            Action<Action<PrintableControl>, bool> printControls =
                delegate (Action<PrintableControl> obj, bool onlyExpandables)
                {
                    PrepareControlsForPrintingAndRefreshBoundData(onlyExpandables);

                    if (_itemsChanged)
                    {
                        var richTextBoxesToMoveBack = new Dictionary<UI.RichTextBox, ControlBase>();
                        for (var i = _items.Count - 1; i > 0; i--)
                        {
                            var rtb = _items[i] as UI.RichTextBox;
                            if (rtb == null) continue;
                            ControlBase c = null;
                            for (int j = i - 1; j >= 0; j--)
                            {
                                if (_items[j].Top > rtb.Bottom)
                                    c = _items[j];
                            }
                            if (c != null)
                                richTextBoxesToMoveBack.Add(rtb, c);
                        }
                        foreach (var r in richTextBoxesToMoveBack)
                            _items.Insert(_items.IndexOf(r.Value), r.Key);
                        _itemsChanged = false;
                    }
                    foreach (PrintableControl item in _items)
                        item.ResizeToFitInContainerWhilePrinting(Width, () =>
                        {
                            if (!onlyExpandables || item.CanBeExpandedDuringPrinting)
                                obj(item);
                        });
                };
            Action newPageStartedDueToLackOfSpace =
                delegate
                {
                    p.NewPage();
                };

            if (_grid != null)
            {
                PrintingWithGrid(_grid);
                PrepareControlsForPrintingAndRefreshBoundData(false);
                _grid.Scrollbar = false;
                _grid.PrintRow(p,
                    CreatePrintCommand,
                     x => printControls(x, false),
                    SplitForPageBreak,
                    AllowExpandableControls || SplitForPageBreak, newPageStartedDueToLackOfSpace, Height, AutoZOrder);
            }
            else
            {
                bool printAnotherPage = false;
                var sectionHeight = GetExactHeight();
                Action<AdvancedPrinter, bool> printTheControls =
                    delegate (AdvancedPrinter obj, bool onlyExpandables) { printControls(delegate (PrintableControl c) { c.AddItemTo(obj); }, onlyExpandables); };
                do
                {

                    double height = sectionHeight;


                    if (AllowExpandableControls && !SplitForPageBreak)
                    {
                        var dummyPrintCommands = CreatePrintCommand();
                        AdvancedPrinterClass heightCheckPrinter =
                        new AdvancedPrinterClass(p.GetStringMeasurer(), p.HeightUntilEndOfPage,
                            SplitForPageBreak || AllowExpandableControls, SplitForPageBreak, dummyPrintCommands.Add);
                        printTheControls(heightCheckPrinter, true);
                        if (!SplitForPageBreak)
                            height += +heightCheckPrinter.HeightOfSet;
                    }
                    p.AboutToPrint(height, newPageStartedDueToLackOfSpace);


                    PrinterWriterPrintCommandClass myPrintCommand = CreatePrintCommand();
                    AdvancedPrinterClass printer =
                        new AdvancedPrinterClass(p.GetStringMeasurer(), p.HeightUntilEndOfPage,
                            SplitForPageBreak || AllowExpandableControls, SplitForPageBreak, myPrintCommand.Add);
                    printTheControls(printer, false);
                    var resultHeight = sectionHeight + printer.HeightOfSet;
                    int hightUntilEndOfPage = (int)p.HeightUntilEndOfPage;
                    printAnotherPage = hightUntilEndOfPage < resultHeight && SplitForPageBreak;

                    myPrintCommand.SetFormHeight(printAnotherPage ? hightUntilEndOfPage : resultHeight);
                    p.Print(myPrintCommand);
                    if (myPrintCommand.Height <= 0)
                        printAnotherPage = false;
                    if (printAnotherPage)
                    {
                        printTheControls =
                            delegate (AdvancedPrinter obj, bool onlyExpandables)
                            {
                                foreach (PrintableControl control in printer.NextPageControls)
                                {
                                    control.AddItemTo(obj);
                                }
                            };
                        sectionHeight = resultHeight - hightUntilEndOfPage;
                    }
                } while (printAnotherPage);

            }
        }

        static void InsertionSort<T>(IList<T> list, Comparison<T> comparison)
        {
            int count = list.Count;
            for (int j = 1; j < count; j++)
            {
                T key = list[j];

                int i = j - 1;
                for (; i >= 0 && comparison(list[i], key) > 0; i--)
                {
                    list[i + 1] = list[i];
                }
                list[i + 1] = key;
            }
        }

        static void RunOnAllControls(System.Windows.Forms.Control startingWith, Action<PrintableControl> action)
        {
            for (int i = startingWith.Controls.Count - 1; i >= 0; i--)
            {
                var control = startingWith.Controls[i];
                PrintableControl printable = control as PrintableControl;
                if (printable != null)
                    action(printable);
                RunOnAllControls(control, action);
            }
        }

        void TransparencySupportingControl.Paint(System.Windows.Forms.PaintEventArgs e)
        {
            PaintUsingEventArgs(e);
        }

        void ParentOfTransparentControls.PaintAsBackground(System.Windows.Forms.PaintEventArgs e)
        {
            PaintUsingEventArgs(e);
        }

        void ParentOfTransparentControls.AddTransparentChildControl(System.Windows.Forms.Control childControl)
        {
            _transparentPainter.AddTransparentChildControl(childControl);
        }
        internal protected virtual bool IsControlTypeSupported(Type controlType)
        {
            return ReportLayout.IsPrintingControl(controlType);
        }
        TransparentPainter _transparentPainter;
        protected override void OnControlAdded(System.Windows.Forms.ControlEventArgs e)
        {
            base.OnControlAdded(e);

            if (!_suspendControlCheck && !IsControlTypeSupported(e.Control.GetType()))
                throw new NotSupportedException("Control type not supported for " + this.GetType().Name);

            var printable = e.Control as ControlBase;
            if (printable != null)
            {
                AddPrintableControlForTesting(printable);
            }
        }
        public void Clear()
        {
            Controls.Clear();
            _items.Clear();
        }
        bool _suspendControlCheck = false;
        internal void SuspendControlCheck()
        {
            _suspendControlCheck = true;
        }

        PropertyDescriptor PropertyDecorator.DecorateProperty(PropertyDescriptor prop)
        {
            return _fontScheme.DecorateProperty(_colorScheme.DecorateProperty(prop));
        }
        internal void AddPrintableControlForTesting(ControlBase printable)
        {
            Grid grid = printable as Grid;
            if (grid != null)
            {
                _grid = (Grid)printable;
                _grid.SwitchToPrintingMode();
            }
            if (!DesignMode)
            {
                _items.Insert(0, printable);
                _itemsChanged = true;
            }
        }

        bool _itemsChanged = false;
        public event Action BindProperties
        {
            add { _binding.Add("Properties", () => (int)0, i => { }, (sender, args) => value()); }
            remove { throw new NotImplementedException(); }
        }
        protected void AddBindingEvent(string name, Func<int> getValue, Action<int> setValue, BindingEventHandler<IntBindingEventArgs> handler)
        {
            _binding.Add(name, getValue, setValue, handler);
        }
        protected void RemoveBindingEvent(string name, BindingEventHandler<IntBindingEventArgs> handler)
        {
            _binding.Remove(name, handler);
        }
    }
}
