using UnityEngine;
using UnityEngine.UI;

namespace Assets._Game.Scripts.UI.Common
{
    [ExecuteInEditMode]
    [RequireComponent(typeof(LayoutElement))]
    public class LayoutElementMaxHeight : MonoBehaviour
    {
        [SerializeField]
        private RectTransform _content;
        [SerializeField]
        private float _minHeight = 100f;
        [SerializeField]
        private float _maxHeight = 400f;

        private LayoutElement _layoutElement;

        private void Awake()
        {
            _layoutElement = GetComponent<LayoutElement>();
        }

        private void Update()
        {
            if (_content == null || _layoutElement == null)
            {
                return;
            }

            var desiredHeight = _content.sizeDelta.y;
            _layoutElement.preferredHeight = Mathf.Clamp(desiredHeight, _minHeight, _maxHeight);
        }
    }

}
