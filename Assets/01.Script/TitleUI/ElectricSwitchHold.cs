
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace _01.Script.TitleUI
{
    [RequireComponent(typeof(Image))]
    public class ElectricSwitchHold : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private ElectricUIController controller;
        [SerializeField] private RectTransform switchLever;

        [SerializeField] private float defaultAngle = -75f;
        [SerializeField] private float pressedAngle = -90f;
        [SerializeField] private float rotationSpeed = 180f;

        private bool _isPressed;

        private void Awake()
        {
            if (controller == null)
                controller = GetComponentInParent<ElectricUIController>();

            if (controller == null)
                Debug.LogError("컨트롤러 없음 멍충아", this);

            if (switchLever != null)
                switchLever.localRotation =
                    Quaternion.Euler(0f, 0f, defaultAngle);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            _isPressed = true;
            controller?.SetSwitchPressed(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        private void Update()
        {
            if (switchLever == null) return;

            float target = _isPressed ? pressedAngle : defaultAngle;
            float current = switchLever.localEulerAngles.z;

            float angle = Mathf.MoveTowardsAngle(
                current, target, rotationSpeed * Time.deltaTime);

            switchLever.localRotation =
                Quaternion.Euler(0f, 0f, angle);
        }

        private void Release()
        {
            _isPressed = false;
            controller?.SetSwitchPressed(false);
        }

        private void OnDisable()
        {
            Release();
        }
    }
}
