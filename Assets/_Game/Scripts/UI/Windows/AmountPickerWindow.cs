using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Game.Scripts.UI.Windows
{
    public sealed class AmountPickerWindow : UIWindowBase
    {
        [SerializeField]
        private TMP_Text _amountText;
        [SerializeField]
        private Slider _amountSlider;
        [SerializeField]
        private Button _confirmButton;
        [SerializeField]
        private Button _incrementButton;
        [SerializeField]
        private Button _decrementButton;
        [SerializeField]
        private Button _halfAmountButton;
        [SerializeField]
        private Button _maxAmountButton;

        private int _minAmount;
        private int _maxAmount;

        private int Amount
        {
            get => (int)_amountSlider.value;
            set
            {
                if (value < _minAmount || value > _maxAmount) return;

                _amountSlider.value = value;
            }
        }

        public event Action<int> AmountSelected;

        public override void OnShow()
        {
            base.OnShow();

            _amountSlider.onValueChanged.AddListener(OnAmountSliderValueChanged);
            _confirmButton.onClick.AddListener(OnConfirmButtonClicked);
            _incrementButton.onClick.AddListener(OnIncrementButtonClicked);
            _decrementButton.onClick.AddListener(OnDecrementButtonClicked);
            _halfAmountButton.onClick.AddListener(OnHalfAmountButtonClicked);
            _maxAmountButton.onClick.AddListener(OnMaxAmountButtonClicked);
        }

        public override void OnHide()
        {
            base.OnHide();

            _amountSlider.onValueChanged.RemoveListener(OnAmountSliderValueChanged);
            _confirmButton.onClick.RemoveListener(OnConfirmButtonClicked);
            _incrementButton.onClick.RemoveListener(OnIncrementButtonClicked);
            _decrementButton.onClick.RemoveListener(OnDecrementButtonClicked);
            _halfAmountButton.onClick.RemoveListener(OnHalfAmountButtonClicked);
            _maxAmountButton.onClick.RemoveListener(OnMaxAmountButtonClicked);
        }

        public void Render(int minAmount, int maxAmount)
        {
            _minAmount = minAmount;
            _maxAmount = maxAmount;

            _amountSlider.minValue = _minAmount;
            _amountSlider.maxValue = _maxAmount;
            _amountSlider.wholeNumbers = true;
            Amount = _minAmount;

            OnAmountSliderValueChanged(Amount);
        }

        private void OnAmountSliderValueChanged(float value)
        {
            _amountText.text = $"{(int)value} / {_maxAmount}";
        }

        private void OnConfirmButtonClicked()
        {
            AmountSelected?.Invoke(Amount);
        }

        private void OnIncrementButtonClicked()
        {
            Amount++;
        }

        private void OnDecrementButtonClicked()
        {
            Amount--;
        }

        private void OnHalfAmountButtonClicked()
        {
            Amount = Mathf.FloorToInt((_maxAmount - _minAmount) / 2f) + _minAmount;
        }

        private void OnMaxAmountButtonClicked()
        {
            Amount = _maxAmount;
        }
    }
}
