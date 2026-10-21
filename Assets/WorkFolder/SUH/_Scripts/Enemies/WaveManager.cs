using System;
using System.Collections.Generic;
using UnityEngine;
using WorkFolder.SUH._Scripts.HealthSystem;
using WorkFolder.SUH._Scripts.Player;

namespace WorkFolder.SUH._Scripts.Enemies
{
    [DisallowMultipleComponent]
    public sealed class WaveManager : MonoBehaviour
    {
        [Header("Prefabs and portal locations")]
        [SerializeField] private SlimeEnemy enemyPrefab;
        [SerializeField] private GameObject portalPrefab;
        [Tooltip("Transforms where the portal prefab's origin should appear.")]
        [SerializeField] private Transform[] portalPoints = Array.Empty<Transform>();
        [Tooltip("Enemy position in PortalVFX local space, including its visual pivot offset.")]
        [SerializeField] private Vector3 enemySpawnOffset = new Vector3(0, 4.5f, 0);
        [Header("Defeat every enemy to advance")]
        [SerializeField, Min(1)] private int firstWaveEnemies = 5;
        [SerializeField, Min(0)] private int additionalEnemiesPerWave = 2;
        [SerializeField, Min(0)] private float portalWarmup = 1f;
        [SerializeField, Min(0.05f)] private float spawnInterval = 1f;
        [SerializeField, Min(0)] private float nextWaveDelay = 3f;
        [SerializeField] private PlayerHealth player;
        [SerializeField] private CoreHealth core;
        [SerializeField] private bool waitForIntro;
        [SerializeField, Min(0.01f)] private float spawnClearance = 0.15f;
        private readonly Collider[] spawnOverlaps = new Collider[64];

        private readonly Dictionary<EnemyHealth, Action> living = new Dictionary<EnemyHealth, Action>();
        private readonly List<Transform> portals = new List<Transform>();
        private int pendingSpawns;
        private int nextPortal;
        private float nextActionTime;
        private bool waitingForNextWave;
        private bool stopped;
        public int CurrentWave { get; private set; }
        public int RemainingEnemies => pendingSpawns + living.Count;
        public int PendingSpawns => pendingSpawns;
        public event Action<int, int> ProgressChanged;
        public event Action<int> WaveCleared;
        public void StopWaves()
        {
            stopped = true;
            foreach (var portal in portals) if (portal != null) portal.gameObject.SetActive(false);
        }

        private void Start()
        {
            if (!waitForIntro) StartWaves();
        }
        public void StartWaves()
        {
            if (CurrentWave > 0) return;
            if (enemyPrefab == null || portalPrefab == null || portalPoints == null || portalPoints.Length == 0 ||
                Array.Exists(portalPoints, point => point == null))
            {
                Debug.LogError("WaveManager needs an enemy prefab, a portal prefab and valid portal points.", this);
                enabled = false;
                return;
            }
            if (player == null) player = FindFirstObjectByType<PlayerHealth>();
            if (core == null) core = FindFirstObjectByType<CoreHealth>();
            foreach (var point in portalPoints)
            {
                var portal = Instantiate(portalPrefab, point.position, point.rotation, transform);
                // The effect must not trap emerging enemies inside its decorative mesh.
                foreach (var collider in portal.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                portal.SetActive(true);
                portals.Add(portal.transform);
            }
            // Additional enemies placed by the level designer also have to die in wave one.
            foreach (var enemy in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
                if (enemy.gameObject.scene == gameObject.scene && !enemy.IsDead) Track(enemy);
            BeginWave();
        }

        private void BeginWave()
        {
            CurrentWave++;
            pendingSpawns = (int)Math.Min(int.MaxValue - living.Count,
                Math.Max(1L, (long)firstWaveEnemies + (long)(CurrentWave - 1) * additionalEnemiesPerWave));
            waitingForNextWave = false;
            nextActionTime = Time.time + Mathf.Max(0, portalWarmup);
            NotifyProgress();
        }

        private void Update()
        {
            if (stopped || CurrentWave == 0 || GameplayPause.IsPaused) return;
            if ((player != null && player.IsDead) || (core != null && core.IsDead))
            {
                stopped = true;
                foreach (var portal in portals) if (portal != null) portal.gameObject.SetActive(false);
                return;
            }
            if (waitingForNextWave)
            {
                if (Time.time >= nextActionTime) BeginWave();
                return;
            }
            if (pendingSpawns > 0 && Time.time >= nextActionTime)
            {
                var portal = portals[nextPortal];
                nextPortal = (nextPortal + 1) % portals.Count;
                Vector3 position = portal.TransformPoint(enemySpawnOffset);
                if (!IsSpawnClear(position, portal.rotation))
                {
                    nextActionTime = Time.time + 0.2f;
                    return;
                }
                var enemy = Instantiate(enemyPrefab, position, portal.rotation);
                enemy.gameObject.SetActive(true);
                Track(enemy.GetComponent<EnemyHealth>());
                pendingSpawns--;
                nextActionTime = Time.time + Mathf.Max(0.05f, spawnInterval);
                NotifyProgress();
            }
            // A gap between spawns, elapsed time, or despawn never counts as a kill.
            if (pendingSpawns == 0 && living.Count == 0)
            {
                waitingForNextWave = true;
                nextActionTime = Time.time + Mathf.Max(0, nextWaveDelay);
                WaveCleared?.Invoke(CurrentWave);
            }
        }

        private void Track(EnemyHealth enemy)
        {
            if (living.ContainsKey(enemy)) return;
            Action died = () => OnEnemyDied(enemy);
            living.Add(enemy, died);
            enemy.Died += died;
        }
        public bool IsSpawnClear(Vector3 position, Quaternion rotation)
        {
            var capsule = enemyPrefab.GetComponent<CapsuleCollider>();
            Vector3 scale = enemyPrefab.transform.lossyScale;
            float radius = capsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float halfSegment = Mathf.Max(0, capsule.height * Mathf.Abs(scale.y) * 0.5f - radius);
            Vector3 centre = position + rotation * Vector3.Scale(capsule.center, scale);
            int count = Physics.OverlapCapsuleNonAlloc(centre + Vector3.up * halfSegment,
                centre - Vector3.up * halfSegment, radius + spawnClearance, spawnOverlaps, ~0, QueryTriggerInteraction.Ignore);
            if (count == spawnOverlaps.Length) return false;
            for (int i = 0; i < count; i++)
                if (spawnOverlaps[i].GetComponentInParent<Health>() != null) return false;
            return true;
        }

        private void OnEnemyDied(EnemyHealth enemy)
        {
            if (!living.TryGetValue(enemy, out var died)) return;
            enemy.Died -= died;
            living.Remove(enemy);
            NotifyProgress();
        }

        private void NotifyProgress() { ProgressChanged?.Invoke(CurrentWave, RemainingEnemies); }

        private void OnDestroy()
        {
            foreach (var pair in living)
                if (pair.Key != null) pair.Key.Died -= pair.Value;
            living.Clear();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            if (portalPoints == null) return;
            foreach (var point in portalPoints)
            {
                if (point == null) continue;
                Vector3 offset = portalPrefab != null
                    ? Vector3.Scale(enemySpawnOffset, portalPrefab.transform.localScale) : enemySpawnOffset;
                Gizmos.DrawWireSphere(point.position + point.rotation * offset, 1f);
            }
        }
    }
}
