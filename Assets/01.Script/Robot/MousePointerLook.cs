using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

[DefaultExecutionOrder(-100)]
public class MousePointerLook : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform rotateTarget;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private Transform cameraOrbitTarget;
    [SerializeField] private CinemachineOrbitalFollow orbitalFollow;

    [Header("Rotation")]
    [SerializeField, Min(0f)] private float smoothTime = 0.12f;
    [SerializeField, Min(0f)] private float maxTurnSpeed = 720f;
    [SerializeField, Min(0f)] private float mouseSensitivity = 0.15f;
    [SerializeField, Min(0f)] private float verticalSensitivity = 0.15f;
    [SerializeField] private float minPitch = -30f;
    [SerializeField] private float maxPitch = 30f;
    [SerializeField] private bool invertVertical;
    [SerializeField] private bool lockCursor = true;
    [SerializeField] private float yawOffset;

    private Quaternion baseLocalRotation;
    private float currentWorldYaw;
    private float targetPitch;
    private float currentPitch;
    private float yawVelocity;
    private float pitchVelocity;
    private float baseCameraVerticalAxis;

    public float WorldYaw { get; private set; }
    public float Pitch => currentPitch;

    private void Awake()
    {
        if (worldCamera == null) worldCamera = Camera.main;
        if (rotateTarget == null) rotateTarget = transform;
        if (orbitalFollow == null)
            orbitalFollow = FindFirstObjectByType<CinemachineOrbitalFollow>();

        baseLocalRotation = rotateTarget.localRotation;
        WorldYaw = rotateTarget.parent != null ? rotateTarget.parent.eulerAngles.y : 0f;
        currentWorldYaw = WorldYaw;
        targetPitch = 0f;
        currentPitch = targetPitch;
        if (orbitalFollow != null)
            baseCameraVerticalAxis = orbitalFollow.VerticalAxis.Value;

        if (lockCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void LateUpdate()
    {
        if (WorkFolder.SUH._Scripts.Player.GameplayPause.IsPaused) return;
        if (worldCamera == null || rotateTarget == null || Mouse.current == null)
            return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        WorldYaw = Mathf.Repeat(
            WorldYaw + mouseDelta.x * mouseSensitivity, 360f);
        float verticalDirection = invertVertical ? 1f : -1f;
        targetPitch = Mathf.Clamp(
            targetPitch + mouseDelta.y * verticalSensitivity * verticalDirection,
            minPitch, maxPitch);

        // Smooth in world space. Smoothing the local yaw made parent/body rotation
        // drag the turret away from the mouse aim while moving.
        currentWorldYaw = Mathf.SmoothDampAngle(currentWorldYaw, WorldYaw, ref yawVelocity,
            smoothTime, maxTurnSpeed, Time.deltaTime);
        currentPitch = Mathf.SmoothDampAngle(currentPitch, targetPitch, ref pitchVelocity,
            smoothTime, maxTurnSpeed, Time.deltaTime);

        float aimedWorldYaw = currentWorldYaw + yawOffset;
        float localYaw = aimedWorldYaw;
        if (rotateTarget.parent != null)
            localYaw -= rotateTarget.parent.eulerAngles.y;
        rotateTarget.localRotation =
            Quaternion.Euler(currentPitch, localYaw, 0f) * baseLocalRotation;

        if (cameraOrbitTarget != null)
            cameraOrbitTarget.rotation =
                Quaternion.Euler(currentPitch, currentWorldYaw + yawOffset, 0f);

        if (orbitalFollow != null)
        {
            float cameraVertical = baseCameraVerticalAxis + currentPitch;
            orbitalFollow.VerticalAxis.Value = Mathf.Clamp(
                cameraVertical,
                orbitalFollow.VerticalAxis.Range.x,
                orbitalFollow.VerticalAxis.Range.y);
        }
    }

    private void OnValidate()
    {
        if (minPitch > maxPitch)
            (minPitch, maxPitch) = (maxPitch, minPitch);
    }

    private void OnDisable()
    {
        if (!lockCursor) return;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
