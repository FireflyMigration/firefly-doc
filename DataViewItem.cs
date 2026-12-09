using System;
using System.Collections.Generic;
using System.Text;

namespace WizardOfOz.Witch.Engine
{
    class DataView
    {
        List<RecomputeItem> _myDataViewList = new List<RecomputeItem>();
        RecomputeItem[] _myDataView;
        public void Add(RecomputeItem item)
        {
            _myDataViewList.Add(item);
            _myDataView = _myDataViewList.ToArray();
        }
        public void DoCompute(bool newRow, bool updateOriginalValues, ContextUser contextUser, bool isRecompute)
        {
            if (_myDataView == null) return;
            foreach (RecomputeItem s in _myDataView)
            {
                s.DoCompute(newRow, updateOriginalValues, contextUser);
                if (updateOriginalValues)

                    s.SetOriginalValue(false, !isRecompute);

            }
        }
        public void ExtractRecomputePathButDoNotRecompute(ContextUser contextUser, bool inNoRowsState)
        {
            if (_myDataView == null) return;
            foreach (RecomputeItem s in _myDataView)
            {
                s.ExtractRecumputePathButDoNotDoCompute(inNoRowsState, contextUser);
                

            }
        }
        public void NotifyChangeOnAllItemsInDataViewTo(RecomputeManager recomputeManager)
        {
            if (_myDataView == null) return;
            foreach (RecomputeItem s in _myDataView)
            {
                recomputeManager.ValueWasSetFor(s, DummyValueChange.Instance, DummyValueChange.Instance, true, false /*not sure - could be true and behaves like recompute*/);
            }
        }

    }
}
