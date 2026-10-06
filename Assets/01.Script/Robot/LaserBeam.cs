using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
[DefaultExecutionOrder(200)]
public class LaserBeam : MonoBehaviour
{
    [SerializeField] private Transform firePoint;
    [SerializeField] private Vector3 localFireAxis = Vector3.up;
    [SerializeField, Min(0.1f)] private float maxDistance = 100f;
    [SerializeField] private LayerMask hitMask = ~0;
    [SerializeField, Min(0.001f)] private float beamWidth = 0.06f;

    private LineRenderer line;
    private readonly RaycastHit[] hits = new RaycastHit[16];

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.startWidth = beamWidth;
        line.endWidth = beamWidth;
    }

    private void LateUpdate()
    {
        Transform originTransform = firePoint != null ? firePoint : transform;
        Vector3 origin = originTransform.position;
        Vector3 direction = originTransform.TransformDirection(localFireAxis).normalized;
        Vector3 end = origin + direction * maxDistance;

        int hitCount = Physics.RaycastNonAlloc(origin, direction, hits, maxDistance,
            hitMask, QueryTriggerInteraction.Ignore);
        float nearestDistance = maxDistance;
        Transform ownerRoot = originTransform.root;
        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.collider == null || hit.collider.transform.root == ownerRoot)
                continue;

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                end = hit.point;
            }
        }

        line.SetPosition(0, origin);
        line.SetPosition(1, end);
    }
}
