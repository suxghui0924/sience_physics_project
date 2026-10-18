using UnityEngine;
using UnityEngine.EventSystems;

namespace _01.Script.TitleUI
{
    public enum WireOrigin
    {
        Positive,
        Negative,
        SwitchOutput
    }

    public class ElectricWireDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private ElectricUIController controller;
        [SerializeField] private WireOrigin origin;

        private bool _dragging;

        public void Initialize(ElectricUIController owner, WireOrigin type)
        {
            controller = owner;
            origin = type;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            _dragging = controller != null &&
                        controller.BeginDrag(origin, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_dragging)
                controller.Drag(origin, eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragging) return;

            controller.EndDrag(origin, eventData);
            _dragging = false;
        }

        private void OnDisable()
        {
            _dragging = false;
        }
    }
}