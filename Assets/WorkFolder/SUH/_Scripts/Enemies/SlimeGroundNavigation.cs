using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using WorkFolder.SUH._Scripts.HealthSystem;

namespace WorkFolder.SUH._Scripts.Enemies
{
    // NavMesh supplies a route; the existing Rigidbody still performs the slime's hops.
    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public sealed class SlimeGroundNavigation : MonoBehaviour
    {
        private Rigidbody body;
        private CapsuleCollider capsule;
        private GroundMesh mesh;
        private NavMeshPath path;
        private readonly RaycastHit[] hits = new RaycastHit[32];
        private Vector3[] corners = System.Array.Empty<Vector3>();
        private Transform lastTarget;
        private float repathAt;
        private float radius;
        private int corner;

        private void Awake() { Initialize(); }
        public void Initialize()
        {
            // NavMeshPath creates a native object: Unity forbids doing this in a
            // MonoBehaviour field initializer, even when added at runtime.
            if (path == null) path = new NavMeshPath();
            if (body != null && capsule != null && mesh != null) return;
            body = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();
            radius = Mathf.Max(capsule.bounds.extents.x, capsule.bounds.extents.z);
            mesh = GroundMesh.For(gameObject.scene, radius, capsule.bounds.size.y);
        }

        public bool TryGetHop(Transform target, Vector2 jumpForce, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            Initialize();
            if (target == null || !TryFeet(out var feet) || !mesh.Sample(feet, 0.8f, out var start)) return false;
            if (lastTarget != target || Time.time >= repathAt || corners.Length == 0)
            {
                lastTarget = target;
                repathAt = Time.time + 0.5f;
                corners = System.Array.Empty<Vector3>();
                corner = 1;
                var targetCollider = target.GetComponent<Collider>();
                Vector3 targetFeet = targetCollider != null
                    ? new Vector3(targetCollider.bounds.center.x, targetCollider.bounds.min.y, targetCollider.bounds.center.z)
                    : target.position;
                if (!GroundAt(targetFeet, 8f, out var ground) || !mesh.Sample(ground, Mathf.Max(1f, radius), out var goal)) return false;
                if (!NavMesh.CalculatePath(start, goal, mesh.Filter, path) || path.status == NavMeshPathStatus.PathInvalid)
                    return TryBuildHop(start, goal, jumpForce, out velocity);
                // A partial path ends at the nearest reachable bank, never across the gap.
                corners = path.corners;
            }
            while (corner < corners.Length && Flat(corners[corner] - start).magnitude < 0.15f) corner++;
            if (corner >= corners.Length) return false;
            Vector3 delta = Flat(corners[corner] - start);
            return TryBuildHop(start, start + delta, jumpForce, out velocity);
        }

        private bool TryBuildHop(Vector3 start, Vector3 landingTarget, Vector2 jumpForce, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            Vector3 delta = Flat(landingTarget - start);
            if (delta.sqrMagnitude < 0.0225f) return false;

            float gravity = Mathf.Max(0.1f, -Physics.gravity.y);
            float upSpeed = Mathf.Max(0f, jumpForce.y);
            float flightTime = 2f * upSpeed / gravity + 0.2f;
            float speed = Mathf.Min(Mathf.Max(0f, jumpForce.x), delta.magnitude / flightTime);
            Vector3 landing = start + delta.normalized * speed * flightTime;
            if (speed < 0.01f || !SafeSegment(start, landing)) return false;

            velocity = delta.normalized * speed + Vector3.up * upSpeed;
            return true;
        }

        // Also guard residual momentum and collision deflections between hops.
        public void ConstrainMotion()
        {
            if (body == null || body.isKinematic) return;
            Vector3 horizontal = Flat(body.linearVelocity);
            if (horizontal.sqrMagnitude < 0.0001f) return;
            if (!TryFeet(out var feet) || !mesh.Sample(feet, 0.8f, out var start) ||
                !SafeSegment(start, start + horizontal * (Time.fixedDeltaTime + 0.1f)))
            {
                body.linearVelocity = Vector3.up * body.linearVelocity.y;
                corners = System.Array.Empty<Vector3>();
            }
        }

        private bool TryFeet(out Vector3 feet)
        {
            Bounds bounds = capsule.bounds;
            return GroundAt(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z), 2f, out feet);
        }
        private bool SafeSegment(Vector3 start, Vector3 end)
        {
            if (!mesh.Sample(end, 0.5f, out var onMesh) || Flat(onMesh - end).sqrMagnitude > 0.01f ||
                NavMesh.Raycast(start, onMesh, out _, mesh.Filter)) return false;
            // Validate real collision support as well as the baked polygon. This catches
            // small holes rasterized by the bake, and removed/disabled floor colliders.
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(start, onMesh) / 0.4f));
            for (int i = 0; i <= steps; i++)
            {
                Vector3 point = Vector3.Lerp(start, onMesh, (float)i / steps);
                if (!Supported(point) || !Supported(point + Vector3.right * radius * 0.8f) ||
                    !Supported(point - Vector3.right * radius * 0.8f) ||
                    !Supported(point + Vector3.forward * radius * 0.8f) ||
                    !Supported(point - Vector3.forward * radius * 0.8f)) return false;
            }
            return true;
        }
        private bool Supported(Vector3 point) => GroundAt(point, 0.8f, out _);
        private bool GroundAt(Vector3 point, float maxDrop, out Vector3 ground)
        {
            ground = default;
            int count = Physics.RaycastNonAlloc(point + Vector3.up * 0.5f, Vector3.down, hits,
                maxDrop + 0.5f, ~0, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return false;
            float nearest = float.PositiveInfinity;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (!GroundMesh.IsGroundSource(hit.collider, gameObject.scene) || hit.normal.y < 0.7071f || hit.distance >= nearest) continue;
                nearest = hit.distance;
                ground = hit.point;
                found = true;
            }
            return found;
        }
        private static Vector3 Flat(Vector3 value) => Vector3.ProjectOnPlane(value, Vector3.up);

        // One collider-derived mesh per scene/body size, shared by all waves.
        private sealed class GroundMesh
        {
            private static readonly Dictionary<(int, int, int), GroundMesh> meshes = new Dictionary<(int, int, int), GroundMesh>();
            private NavMeshData data;
            private NavMeshDataInstance instance;
            public NavMeshQueryFilter Filter { get; private set; }

            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
            private static void Reset()
            {
                foreach (var mesh in meshes.Values) mesh.Dispose();
                meshes.Clear();
                SceneManager.sceneUnloaded -= Unloaded;
                SceneManager.sceneUnloaded += Unloaded;
            }
            private static void Unloaded(Scene scene)
            {
                var remove = new List<(int, int, int)>();
                foreach (var pair in meshes)
                    if (pair.Key.Item1 == scene.handle) { pair.Value.Dispose(); remove.Add(pair.Key); }
                foreach (var key in remove) meshes.Remove(key);
            }
            public static GroundMesh For(Scene scene, float radius, float height)
            {
                var key = (scene.handle, Mathf.CeilToInt(radius * 10), Mathf.CeilToInt(height * 10));
                if (!meshes.TryGetValue(key, out var mesh))
                {
                    mesh = new GroundMesh(scene, key.Item2 / 10f, key.Item3 / 10f);
                    meshes.Add(key, mesh);
                    SceneManager.sceneUnloaded -= Unloaded;
                    SceneManager.sceneUnloaded += Unloaded;
                }
                return mesh;
            }
            public static bool IsGroundSource(Collider collider, Scene scene) => collider != null &&
                collider.enabled && collider.gameObject.activeInHierarchy && collider.gameObject.scene == scene &&
                !collider.isTrigger && collider.attachedRigidbody == null && collider.GetComponentInParent<Health>() == null;

            private GroundMesh(Scene scene, float radius, float height)
            {
                var settings = NavMesh.CreateSettings();
                settings.agentRadius = radius + 0.25f;
                settings.agentHeight = Mathf.Max(0.5f, height);
                settings.agentClimb = 0.4f;
                settings.agentSlope = 45f;
                settings.overrideVoxelSize = true;
                settings.voxelSize = Mathf.Clamp(radius / 3f, 0.05f, 0.25f);
                settings.minRegionArea = 0;
                Filter = new NavMeshQueryFilter { agentTypeID = settings.agentTypeID, areaMask = NavMesh.AllAreas };
                var sources = new List<NavMeshBuildSource>();
                var collected = new List<NavMeshBuildSource>();
                var markups = new List<NavMeshBuildMarkup>();
                Bounds bounds = default;
                bool hasBounds = false;
                foreach (var root in scene.GetRootGameObjects())
                {
                    NavMeshBuilder.CollectSources(root.transform, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, markups, collected);
                    foreach (var source in collected)
                    {
                        var collider = source.component as Collider;
                        if (collider == null && source.component != null) collider = source.component.GetComponent<Collider>();
                        if (!IsGroundSource(collider, scene)) continue;
                        sources.Add(source);
                        if (!hasBounds) { bounds = collider.bounds; hasBounds = true; }
                        else bounds.Encapsulate(collider.bounds);
                    }
                }
                if (!hasBounds) { Debug.LogWarning("Slime navigation: no static ground colliders in " + scene.name); return; }
                bounds.Expand(2f);
                data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
                if (data != null) instance = NavMesh.AddNavMeshData(data);
                else Debug.LogError("Slime navigation: collider navigation bake failed in " + scene.name);
            }
            public bool Sample(Vector3 point, float distance, out Vector3 position)
            {
                position = default;
                if (data == null || !NavMesh.SamplePosition(point, out var hit, distance, Filter)) return false;
                position = hit.position;
                return true;
            }
            private void Dispose()
            {
                if (instance.valid) instance.Remove();
                if (data != null)
                {
                    if (Application.isPlaying) Object.Destroy(data);
                    else Object.DestroyImmediate(data);
                }
                NavMesh.RemoveSettings(Filter.agentTypeID);
            }
        }
    }
}
