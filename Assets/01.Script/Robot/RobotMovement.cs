using UnityEngine;
using UnityEngine.InputSystem;
using WorkFolder.SUH._Scripts.Player;
using WorkFolder.SUH._Scripts.UserInterface.Selection;

[RequireComponent(typeof(Rigidbody))]
public class RobotMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0f)] private float moveSpeed = 3f;
    [SerializeField, Min(1f)] private float sprintMultiplier = 1.65f;
    [SerializeField, Min(0f)] private float acceleration = 12f;
    [SerializeField, Min(0f)] private float airAcceleration = 5f;
    [SerializeField, Min(0f)] private float turnSpeed = 360f;
    [SerializeField] private Transform cameraTransform;

    [Header("Jump")]
    [SerializeField, Min(0f)] private float jumpForce = 6f;
    [SerializeField, Min(0f)] private float groundCheckDistance = 0.15f;
    [SerializeField] private LayerMask groundLayers = ~0;
    [SerializeField, Min(0f)] private float coyoteTime = 0.12f;

    [Header("Dash")]
    [SerializeField, Min(0f)] private float dashSpeed = 12f;
    [SerializeField, Min(0f)] private float dashDuration = 0.18f;
    [SerializeField, Min(0f)] private float dashCooldown = 0.65f;

    private Rigidbody body;
    private PlayerUpgrades upgrades;
    private float Bonus(UpgradeType type) => upgrades != null ? upgrades.Multiplier(type) : 1;
    private Collider bodyCollider;
    private Vector2 moveInput;
    private Vector3 dashDirection;
    private bool sprintHeld;
    private bool jumpQueued;
    private bool dashQueued;
    private float lastGroundedTime = float.NegativeInfinity;
    private float dashEndTime;
    private float nextDashTime;
    private readonly RaycastHit[] groundHits = new RaycastHit[8];

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        upgrades = GetComponent<PlayerUpgrades>();
        bodyCollider = GetComponent<Collider>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    private void Update()
    {
        if (GameplayPause.IsPaused) { moveInput = Vector2.zero; jumpQueued = dashQueued = false; return; }
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) { moveInput = Vector2.zero; return; }
        moveInput = Vector2.ClampMagnitude(new Vector2(
            (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
            (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f)), 1f);
        sprintHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
        jumpQueued |= keyboard.spaceKey.wasPressedThisFrame;
        dashQueued |= keyboard.leftCtrlKey.wasPressedThisFrame ||
                      keyboard.rightCtrlKey.wasPressedThisFrame;
    }

    private void FixedUpdate()
    {
        bool grounded = IsGrounded();
        if (grounded)
            lastGroundedTime = Time.time;

        Vector3 forward = cameraTransform != null
            ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized
            : Vector3.forward;
        Vector3 right = cameraTransform != null
            ? Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized
            : Vector3.right;
        Vector3 moveDirection = right * moveInput.x + forward * moveInput.y;

        if (dashQueued && Time.time >= nextDashTime)
        {
            dashDirection = moveDirection.sqrMagnitude > 0.001f
                ? moveDirection.normalized
                : transform.forward;
            dashEndTime = Time.time + dashDuration;
            nextDashTime = Time.time + dashCooldown / Bonus(UpgradeType.DashCooldown);
        }
        dashQueued = false;

        if (Time.time < dashEndTime)
        {
            body.linearVelocity = new Vector3(
                dashDirection.x * dashSpeed * Bonus(UpgradeType.DashSpeed),
                body.linearVelocity.y,
                dashDirection.z * dashSpeed * Bonus(UpgradeType.DashSpeed));
            RotateTowards(dashDirection);
            jumpQueued = false;
            return;
        }

        float speed = moveSpeed * Bonus(UpgradeType.MoveSpeed) * (sprintHeld ? sprintMultiplier : 1f);
        Vector3 desired = moveDirection * speed;
        Vector3 current = new Vector3(body.linearVelocity.x, 0f, body.linearVelocity.z);
        body.AddForce(Vector3.MoveTowards(current, desired,
            (grounded ? acceleration : airAcceleration) * Time.fixedDeltaTime) - current,
            ForceMode.VelocityChange);

        if (jumpQueued && Time.time - lastGroundedTime <= coyoteTime)
        {
            Vector3 velocity = body.linearVelocity;
            velocity.y = jumpForce * Bonus(UpgradeType.Jump);
            body.linearVelocity = velocity;
            lastGroundedTime = float.NegativeInfinity;
        }
        jumpQueued = false;

        if (desired.sqrMagnitude > 0.001f)
            RotateTowards(desired);
    }

    private bool IsGrounded()
    {
        if (bodyCollider == null)
            return Physics.Raycast(transform.position, Vector3.down,
                groundCheckDistance, groundLayers, QueryTriggerInteraction.Ignore);

        Bounds bounds = bodyCollider.bounds;
        float radius = Mathf.Max(0.05f, Mathf.Min(bounds.extents.x, bounds.extents.z) * 0.8f);
        Vector3 origin = new Vector3(bounds.center.x, bounds.min.y + radius, bounds.center.z);
        int hitCount = Physics.SphereCastNonAlloc(origin, radius, Vector3.down, groundHits,
            groundCheckDistance, groundLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = groundHits[i].collider;
            if (hitCollider != null && hitCollider.transform.root != transform.root)
                return true;
        }
        return false;
    }

    private void RotateTowards(Vector3 direction)
    {
        body.MoveRotation(Quaternion.RotateTowards(body.rotation,
            Quaternion.LookRotation(direction), turnSpeed * Time.fixedDeltaTime));
    }
}
