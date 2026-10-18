
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WorkFolder.SUH._Scripts.Player;

namespace _01.Script.TitleUI
{
    public class ElectricUIController : MonoBehaviour
    {
        private enum Target
        {
            None,
            SwitchInput,
            Upper,
            Lower
        }

        private class Wire
        {
            public WireOrigin Origin;
            public Target Target;
            public RectTransform Source;
            public Image Image;
            public bool Dragging;
        }

        [SerializeField] private RectTransform wireLayer;
        [SerializeField] private Image wirePrefab;
        [SerializeField] private Sprite redWire;
        [SerializeField] private Sprite blueWire;
        [SerializeField, Min(1f)] private float wireWidth = 10f;

        [SerializeField] private RectTransform positivePort;
        [SerializeField] private RectTransform negativePort;
        [SerializeField] private RectTransform switchOutputPort;

        [SerializeField] private RectTransform switchInputPort;
        [SerializeField] private RectTransform upperPort;
        [SerializeField] private RectTransform lowerPort;

        [SerializeField] private LaserEnergy laserEnergy;
        [SerializeField] private Image chargeFill;
        [SerializeField, Min(0f)] private float chargePerSecond = 20f;
        [SerializeField] private UnityEvent onCharged;

        private Wire _positive;
        private Wire _negative;
        private Wire _output;

        private bool _pressed;
        private float _chargeRemainder;

        private void Awake()
        {
            _positive = CreateWire(WireOrigin.Positive, positivePort);
            _negative = CreateWire(WireOrigin.Negative, negativePort);
            _output = CreateWire(WireOrigin.SwitchOutput, switchOutputPort);
        }

        private void OnEnable()
        {
            if (laserEnergy == null) return;

            laserEnergy.EnergyChanged += UpdateChargeFill;
            UpdateChargeFill(
                laserEnergy.CurrentEnergy,
                laserEnergy.MaxEnergy);
        }

        private void OnDisable()
        {
            if (laserEnergy != null)
                laserEnergy.EnergyChanged -= UpdateChargeFill;

            ResetConnections();
        }

        private Wire CreateWire(WireOrigin origin, RectTransform source)
        {
            Image image = Instantiate(wirePrefab, wireLayer);

            image.name = $"Wire_{origin}";
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.raycastTarget = true;
            image.preserveAspect = false;

            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localScale = Vector3.one;

            ElectricWireDrag drag =
                image.GetComponent<ElectricWireDrag>();

            drag.Initialize(this, origin);

            image.gameObject.SetActive(false);

            return new Wire
            {
                Origin = origin,
                Source = source,
                Image = image,
                Target = Target.None
            };
        }

        private Wire GetWire(WireOrigin origin)
        {
            return origin switch
            {
                WireOrigin.Positive => _positive,
                WireOrigin.Negative => _negative,
                WireOrigin.SwitchOutput => _output,
                _ => null
            };
        }

        private Wire InputWire
        {
            get
            {
                if (_positive.Target == Target.SwitchInput)
                    return _positive;

                if (_negative.Target == Target.SwitchInput)
                    return _negative;

                return null;
            }
        }

        private Sprite GetSprite(WireOrigin origin)
        {
            if (origin == WireOrigin.Positive)
                return redWire;

            if (origin == WireOrigin.Negative)
                return blueWire;

            return InputWire?.Origin == WireOrigin.Positive
                ? redWire
                : blueWire;
        }

        public bool BeginDrag(
            WireOrigin origin,
            PointerEventData eventData)
        {
            Wire wire = GetWire(origin);

            if (wire == null || wire.Dragging)
                return false;

            if (origin == WireOrigin.SwitchOutput &&
                InputWire == null)
                return false;

            if (wire.Target == Target.SwitchInput)
                Disconnect(_output);

            wire.Target = Target.None;
            wire.Dragging = true;

            wire.Image.sprite = GetSprite(origin);
            wire.Image.gameObject.SetActive(true);
            wire.Image.rectTransform.SetAsLastSibling();

            Drag(origin, eventData);
            return true;
        }

        public void Drag(
            WireOrigin origin,
            PointerEventData eventData)
        {
            Wire wire = GetWire(origin);

            if (wire == null || !wire.Dragging)
                return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                wireLayer,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 point))
            {
                DrawWire(wire, point);
            }
        }

        public void EndDrag(
            WireOrigin origin,
            PointerEventData eventData)
        {
            Wire wire = GetWire(origin);

            if (wire == null || !wire.Dragging)
                return;

            wire.Dragging = false;

            Target target = FindTarget(origin, eventData);

            if (!CanConnect(origin, target))
            {
                Disconnect(wire);
                return;
            }

            wire.Target = target;
            UpdateWire(wire);
        }

        private Target FindTarget(
            WireOrigin origin,
            PointerEventData eventData)
        {
            Vector2 pos = eventData.position;
            Camera cam = eventData.pressEventCamera;

            if (origin == WireOrigin.SwitchOutput)
            {
                return Contains(upperPort, pos, cam)
                    ? Target.Upper
                    : Target.None;
            }

            if (Contains(switchInputPort, pos, cam))
                return Target.SwitchInput;

            if (Contains(lowerPort, pos, cam))
                return Target.Lower;

            return Target.None;
        }

        private static bool Contains(
            RectTransform rect,
            Vector2 pos,
            Camera cam)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(
                rect, pos, cam);
        }

        private bool CanConnect(WireOrigin origin, Target target)
        {
            if (origin == WireOrigin.SwitchOutput)
                return target == Target.Upper && InputWire != null;

            if (target == Target.SwitchInput)
                return InputWire == null;

            if (target == Target.Lower)
            {
                return _positive.Target != Target.Lower &&
                       _negative.Target != Target.Lower;
            }

            return false;
        }

        private void Disconnect(Wire wire)
        {
            if (wire == null) return;

            wire.Target = Target.None;
            wire.Dragging = false;
            wire.Image.gameObject.SetActive(false);
        }

        private void ResetConnections()
        {
            Disconnect(_positive);
            Disconnect(_negative);
            Disconnect(_output);

            _pressed = false;
            _chargeRemainder = 0f;
        }

        private RectTransform GetPort(Target target)
        {
            return target switch
            {
                Target.SwitchInput => switchInputPort,
                Target.Upper => upperPort,
                Target.Lower => lowerPort,
                _ => null
            };
        }

        private void UpdateWire(Wire wire)
        {
            if (wire == null ||
                wire.Dragging ||
                wire.Target == Target.None)
                return;

            RectTransform port = GetPort(wire.Target);

            if (port == null) return;

            Vector3 world = port.TransformPoint(port.rect.center);
            Vector2 local = wireLayer.InverseTransformPoint(world);

            DrawWire(wire, local);
        }

        private void DrawWire(Wire wire, Vector2 end)
        {
            Vector3 world = wire.Source.TransformPoint(
                wire.Source.rect.center);

            Vector2 start = wireLayer.InverseTransformPoint(world);
            Vector2 direction = end - start;

            RectTransform rect = wire.Image.rectTransform;

            rect.anchoredPosition = (start + end) * 0.5f;

            rect.sizeDelta = new Vector2(
                wireWidth, direction.magnitude);

            float angle = Mathf.Atan2(
                direction.y, direction.x) * Mathf.Rad2Deg;

            rect.localRotation = Quaternion.Euler(
                0f, 0f, angle - 90f);
        }

        private void LateUpdate()
        {
            UpdateWire(_positive);
            UpdateWire(_negative);
            UpdateWire(_output);
        }

        private bool IsComplete()
        {
            if (_positive == null ||
                _negative == null ||
                _output == null)
                return false;

            bool positiveInput =
                _positive.Target == Target.SwitchInput;

            bool negativeInput =
                _negative.Target == Target.SwitchInput;

            bool positiveLower =
                _positive.Target == Target.Lower;

            bool negativeLower =
                _negative.Target == Target.Lower;

            return _output.Target == Target.Upper &&
                   ((positiveInput && negativeLower) ||
                    (negativeInput && positiveLower));
        }

        public void SetSwitchPressed(bool pressed)
        {
            _pressed = pressed;
        }

        private void Update()
        {
            if (!_pressed || !IsComplete() || laserEnergy == null)
                return;

            if (laserEnergy.CurrentEnergy >= laserEnergy.MaxEnergy)
                return;

            _chargeRemainder += chargePerSecond * Time.deltaTime;

            int amount = Mathf.FloorToInt(_chargeRemainder);

            if (amount <= 0) return;

            _chargeRemainder -= amount;

            int previous = laserEnergy.CurrentEnergy;

            laserEnergy.AddEnergy(amount);

            if (previous < laserEnergy.MaxEnergy &&
                laserEnergy.CurrentEnergy >= laserEnergy.MaxEnergy)
            {
                _chargeRemainder = 0f;
                onCharged?.Invoke();
            }
        }
        private void UpdateChargeFill(int current, int max)
        {
            if (chargeFill == null) return;
            chargeFill.fillAmount = max > 0 ? (float)current / max : 0f;
        }
    }
}
