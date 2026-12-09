using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.UnderConstruction
{
    public class WebUIController
    {
        RecomputeManager _recomputeManager;
        DataAndUserFlow _dataAndUserFlow;
        public WebUIController()
        {

            _recomputeManager = new RecomputeManager();
            _dataAndUserFlow = new DataAndUserFlow(_recomputeManager, new DummyMonitorClient(), delegate { }, source => source, delegate { }, null);
        }
        public ColumnCollection Columns { get { return _dataAndUserFlow.Columns; } }
        public Entity From
        {
            set
            {
                _dataAndUserFlow.SetFrom(value);
                Entities.Add(value);
            }
        }
        public RelationCollection Relations { get { return _dataAndUserFlow.Relations; } }
        public FilterCollection Where { get { return _dataAndUserFlow.Filter; } }
        public event Action EnterRow, LeaveRow;

        class myTaskFlowRunner : TaskFlowRunner
        {
            public void RunInContext(Action command)
            {
                command();
            }

            public ContextInstance CreateContextInstance()
            {
                throw new NotImplementedException();
            }

            public void UserChangedValueReevaluateExpand()
            {

            }

            public bool IsNewRow()
            {
                return false;
            }

            public void GroupLeave(Group group)
            {
                throw new NotImplementedException();
            }

            public void GroupEnter(Group group)
            {
                throw new NotImplementedException();
            }

            public void InvokeComEvent(Command command, bool immediate, object[] args)
            {
            }

            public void ForEachObjectColumnEvent(ColumnBase comColumn, Action<string> doThis)
            {
            }

            public void AddDeltaOf(ColumnBase column, Action<Number> addValue, Func<Number> expression)
            {
                throw new NotImplementedException();
            }

            public void RefreshControl(Action refresh)
            {
                refresh();
            }
        }

        public void Activate(TheUI ui)
        {
            _dataAndUserFlow.BeginTaskForColumns(new myTaskFlowRunner(), y => { });
            _dataAndUserFlow.BeginTaskForEntities(y => { }, () => false);
            _dataAndUserFlow.AddMandatoryColumns(dummyTaskFlowRunner.Instance, delegate { }, delegate { },x=>x());


            _dataAndUserFlow.ProviderQueryConsumerHandler(true, delegate (Action<QueryConsumer> obj)
            {
                obj(new myConsumer(this));
            }, () => { },false);
            _queryResult.MoveNext();
            _recomputeManager.Init(_queryResult.Current, true, y => y.FinilizeCompute());

            _html.Activate(ui);

        }
        public void NextRow(TheUI ui)
        {
            _queryResult.MoveNext();
            _recomputeManager.Init(_queryResult.Current, true, y => y.FinilizeCompute());
            _html.Refresh(ui);
        }
        public EntityCollection Entities
        {
            get { return _dataAndUserFlow.Entities; }
        }
        QueryResult _queryResult;
        class myConsumer : QueryConsumer
        {
            WebUIController _parent;

            public myConsumer(WebUIController parent)
            {
                _parent = parent;
            }

            public void UserResultProvider(QueryResultProvider provider)
            {
                _parent._queryResult = provider.FromStart();
            }

            public void UseQueryResult(ResetableQueryResult result, SubQueryResultProvider subQueryResultProvider)
            {

            }
        }

        class ColumnBoundToID
        {
            ColumnBase _column;
            DataPresenter _dataPresenter;
            string _id;

            public ColumnBoundToID(ColumnBase column, string id)
            {
                _column = column;
                _id = id;
                _dataPresenter = new DataPresenter(() => null);
                _dataPresenter.Data = column;
            }

            string _lastString;
            class myDataDisplater : DataDisplayer
            {
                ColumnBoundToID _id;
                TheUI _ui;

                public myDataDisplater(ColumnBoundToID id, TheUI ui)
                {
                    _id = id;
                    _ui = ui;
                }

                public void SetRight2Left(bool value)
                {

                }

                public void SetDataText(string data, bool autoSkip)
                {
                    var x = data.TrimEnd(' ');
                    if (x != _id._lastString)
                    {
                        _id._lastString = x;
                        _ui.SetText(_id._id, x);
                    }
                }

                public void SetNumberText(string data, bool autoSkip, bool emptyValue)
                {
                    SetDataText(data.Trim(), false);
                }

                public void SetMaskProvider(MaskProvider provider)
                {

                }

                public void SetImeMode(ImeMode imeMode)
                {

                }
            }
            public void AddTo(TheUI ui)
            {
                _dataPresenter.ForceRecalculationAndUpdate();
                _dataPresenter.DisplayOn(new myDataDisplater(this, ui));
            }
        }

        HtmlUI _html = new HtmlUI();
        public HtmlUI Html { get { return _html; } }
        public class HtmlUI
        {
            List<ColumnBoundToID> _cols = new List<ColumnBoundToID>();
            public void BindInput(ColumnBase data, string inputID)
            {
                _cols.Add(new ColumnBoundToID(data, inputID));
            }
            List<Action<TheUI>> _onActivate = new List<Action<TheUI>>();
            public void BindNextRowAction(string id)
            {
                _onActivate.Add(ui => ui.BindClickToFormMethod(id, "NextRow"));
            }

            internal void Activate(TheUI ui)
            {
                Refresh(ui);
                foreach (var action in _onActivate)
                {
                    action(ui);
                }
            }

            internal void Refresh(TheUI ui)
            {
                foreach (var c in _cols)
                {
                    c.AddTo(ui);
                }
            }
        }


        public interface TheUI
        {
            void SetText(string id, string value);
            void BindClickToFormMethod(string id, string method);
        }



    }
}
