using Assets._Game.Scripts.UI.Views;
using System;

namespace Assets._Game.Scripts.UI.DataAggregators
{
    public class DataAggregatorController<TView, TData> : IDisposable
        where TView : UIViewBase<TData>
        where TData : IDataAggregator
    {
        public readonly TView View;
        public readonly TData Data;

        public DataAggregatorController(TView view, TData data)
        {
            View = view;
            Data = data;

            Data.Changed -= OnDataChanged;
            Data.Changed += OnDataChanged;
            Data.Invalidated -= OnDataInvalidated;
            Data.Invalidated += OnDataInvalidated;
            OnDataChanged();
        }

        public void Dispose()
        {
            if (Data != null)
            {
                Data.Changed -= OnDataChanged;
                Data.Invalidated -= OnDataInvalidated;
                Data.Dispose();
            }
        }

        private void OnDataInvalidated()
        {
            View.gameObject.SetActive(false);
        }

        private void OnDataChanged()
        {
            View.RequestRender(Data);
        }
    }
}
