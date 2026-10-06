using UnityEngine;

[DefaultExecutionOrder(-100)]
public class ProceduralLegController : MonoBehaviour
{
    [SerializeField] private Transform[] legTargets;
    [SerializeField, Min(0.01f)] private float stepDistance = 0.5f;
    [SerializeField, Min(0f)] private float stepHeight = 0.2f;
    [SerializeField, Min(0.01f)] private float stepDuration = 0.15f;
    [SerializeField, Min(0f)] private float raycastHeight = 1f;
    [SerializeField, Min(0.01f)] private float raycastDistance = 3f;
    [SerializeField] private LayerMask groundMask = ~0;

    private Vector3[] homeLocalPositions;
    private Vector3[] plantedPositions;
    private Quaternion[] plantedRotations;
    private Vector3[] stepStartPositions;
    private Vector3[] stepDestinations;
    private float[] stepElapsed;
    private bool[] stepping;
    private int activeDiagonal;

    private void Awake()
    {
        homeLocalPositions = new Vector3[legTargets.Length];
        plantedPositions = new Vector3[legTargets.Length];
        plantedRotations = new Quaternion[legTargets.Length];
        stepStartPositions = new Vector3[legTargets.Length];
        stepDestinations = new Vector3[legTargets.Length];
        stepElapsed = new float[legTargets.Length];
        stepping = new bool[legTargets.Length];
        for (int i = 0; i < legTargets.Length; i++)
            if (legTargets[i] != null)
            {
                homeLocalPositions[i] = transform.InverseTransformPoint(legTargets[i].position);
                plantedPositions[i] = legTargets[i].position;
                plantedRotations[i] = legTargets[i].rotation;
            }
    }

    private void Update()
    {
        UpdateSteps();
        ApplyTargets();

        if (AnyLegStepping())
            return;

        int first = activeDiagonal * 2;
        bool started = TryStartStep(first) | TryStartStep(first + 1);
        if (!started)
        {
            activeDiagonal = 1 - activeDiagonal;
            first = activeDiagonal * 2;
            started = TryStartStep(first) | TryStartStep(first + 1);
        }
        if (started) activeDiagonal = 1 - activeDiagonal;
    }

    private bool TryStartStep(int index)
    {
        if (index < 0 || index >= legTargets.Length || legTargets[index] == null || stepping[index])
            return false;

        Vector3 desired = GetGroundedPosition(transform.TransformPoint(homeLocalPositions[index]));
        Vector3 delta = desired - plantedPositions[index];
        delta.y = 0f;
        if (delta.sqrMagnitude <= stepDistance * stepDistance) return false;

        stepping[index] = true;
        stepElapsed[index] = 0f;
        stepStartPositions[index] = plantedPositions[index];
        stepDestinations[index] = desired;
        return true;
    }

    private Vector3 GetGroundedPosition(Vector3 home)
    {
        Vector3 origin = home + Vector3.up * raycastHeight;
        return Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
            raycastHeight + raycastDistance, groundMask, QueryTriggerInteraction.Ignore)
            ? hit.point : home;
    }

    private void UpdateSteps()
    {
        for (int i = 0; i < stepping.Length; i++)
        {
            if (!stepping[i])
                continue;

            stepElapsed[i] += Time.deltaTime;
            float t = Mathf.Clamp01(stepElapsed[i] / stepDuration);
            float eased = t * t * (3f - 2f * t);
            Vector3 position = Vector3.Lerp(stepStartPositions[i], stepDestinations[i], eased);
            position.y += Mathf.Sin(t * Mathf.PI) * stepHeight;
            plantedPositions[i] = position;

            if (t >= 1f)
            {
                plantedPositions[i] = stepDestinations[i];
                stepping[i] = false;
            }
        }
    }

    private void ApplyTargets()
    {
        // Animation Rigging evaluates after Update. Supplying the targets here
        // avoids the one-frame lag caused by changing them in LateUpdate.
        for (int i = 0; i < legTargets.Length; i++)
            if (legTargets[i] != null)
            {
                legTargets[i].position = plantedPositions[i];
                legTargets[i].rotation = plantedRotations[i];
            }
    }

    private bool AnyLegStepping()
    {
        for (int i = 0; i < stepping.Length; i++)
            if (stepping[i]) return true;
        return false;
    }
}
