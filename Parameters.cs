using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Firefly.Box;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Testing;
using Firefly.Box.Data;

namespace WizardOfOz.Witch.Types
{
    interface Parameter
    {
        void UpdateWithReturnValue(object basedOn);
        bool DisableFormat();
        object GetValue();
    }
    class ParametersClass
    {
        Dictionary<ColumnBase, myParameter> _columns = new Dictionary<ColumnBase, myParameter>();
        List<ColumnBase> _orderedColumns = new List<ColumnBase>();
        bool _run;
        public void SetParamatersWithReturnValue()
        {
            foreach (KeyValuePair<ColumnBase, myParameter> pair in _columns)
            {
                pair.Value.UpdateWithReturnValue(pair.Key);
            }
        }
        internal void BindUntypedParameters(object[] args)
        {
            ifRunnedClear();
            if (args != null)
                foreach (object o in args)
                {
                    foreach (ColumnBase columnBase in _orderedColumns)
                    {
                        if (_columns[columnBase] == UnBound)
                        {
                            var p = o == null ? null : (Marshal.IsComObject(o) ? null : o as Parameter);

                            _columns[columnBase] = p != null ? (myParameter)new parameterBridgeToMyparameter(p, this)
                                                                 : new objectBridgeToParameter(o);
                            break;
                        }
                    }
                }
        }

        internal void RegisterColumn(ColumnBase column)
        {
            if (column.IsEntityBasedColumn()) return;
            _columns.Add(column, UnBound);
            _orderedColumns.Add(column);
        }
        void ifRunnedClear()
        {
            if (!_run) return;
            foreach (ColumnBase key in _orderedColumns)
            {
                _columns[key] = UnBound;
            }
            _run = false;
        }
        public void BindHandlerParametersAndEvaluateValue()
        {
            _run = true;
            foreach (KeyValuePair<ColumnBase, myParameter> pair in _columns)
            {
                var column = pair.Key;
                var x = column.OnChangeMarkRowAsChanged;
                try
                {
                    column.OnChangeMarkRowAsChanged = false;
                    pair.Value.SetValueTo(pair.Key);
                }
                catch
                {
                    column.ResetToDefaultValue();
                }
                finally
                {
                    column.OnChangeMarkRowAsChanged = x;
                }

            }
        }
        interface myParameter
        {
            void UpdateWithReturnValue(ColumnBase basedOn);
            void SetValueTo(ColumnBase column);
        }
        static UnBoundParameter UnBound = new UnBoundParameter();
        class UnBoundParameter : myParameter
        {
            public void UpdateWithReturnValue(ColumnBase basedOn)
            {
            }

            public void SetValueTo(ColumnBase column)
            {
            }
        }
        class objectBridgeToParameter : myParameter
        {
            object _base;
            public objectBridgeToParameter(object @base)
            {
                _base = @base;
            }
            public void UpdateWithReturnValue(ColumnBase basedOn)
            {
            }
            public void SetValueTo(ColumnBase column)
            {
                column.SetYourValue(_base);
            }
        }
        class parameterBridgeToMyparameter : myParameter
        {
            Parameter _parameter;
            bool _changed = false;
            ParametersClass _parent;

            public parameterBridgeToMyparameter(Parameter parameter, ParametersClass parent)
            {
                _parent = parent;
                _parameter = parameter;

            }

            public void UpdateWithReturnValue(ColumnBase basedOn)
            {
                if (_changed)
                {
                    object value = basedOn.Value;
                    Firefly.Box.Advanced.ICanBeTranslatedToByteArray x;
                    if (_parameter is ByteArrayColumn && (x = basedOn as Firefly.Box.Advanced.ICanBeTranslatedToByteArray) != null)
                        value = x.ToByteArray();
                    else if (basedOn is ByteArrayColumn && (x = value as Firefly.Box.Advanced.ICanBeTranslatedToByteArray) != null)
                        value = x.FromByteArray((byte[])basedOn.Value);
                    _parameter.UpdateWithReturnValue(value);
                }
                _remove();

            }

            Action _remove = delegate { };

            public void SetValueTo(ColumnBase column)
            {
                if (_parameter.DisableFormat())
                {
                    var x = column.Format;
                    column.Format = null;
                    try
                    {
                        column.SetYourValue(_parameter.GetValue());
                    }
                    finally
                    {
                        column.Format = x;
                    }

                }
                else
                {
                    Firefly.Box.Advanced.ICanBeTranslatedToByteArray x;
                    if (column is Firefly.Box.Data.ByteArrayColumn && (x = _parameter as Firefly.Box.Advanced.ICanBeTranslatedToByteArray) != null)
                        column.SetYourValue(x.ToByteArray());
                    else if (_parameter is ByteArrayColumn && (x = column as Firefly.Box.Advanced.ICanBeTranslatedToByteArray) != null)
                        column.SetYourValue(x.FromByteArray((byte[])_parameter.GetValue()));
                    else
                        column.SetYourValue(_parameter.GetValue());
                }
                column.ValueChanged += new Action(column_Change);
                _remove = delegate
                              {
                                  column.ValueChanged -= new Action(column_Change);
                                  _remove = delegate { };
                              };
            }

            void column_Change()
            {
                if (!_parent._suspendChange)
                    _changed = true;
            }
        }

        public void SetParametersToDefaultValues()
        {

            foreach (var column in _columns)
            {
                column.Key.ResetToDefaultValue();
            }
        }
        bool _suspendChange = false;
        public void SuspendChangeListener()
        {
            _suspendChange = true;
        }

        public void ResumeChangeListener()
        {
            _suspendChange = false;
        }
    }
}
 namespace Firefly.Box.Advanced { 
    public interface ICanBeTranslatedToByteArray
    {
        byte[] ToByteArray();
        object FromByteArray(byte[] ba);
    }
}
