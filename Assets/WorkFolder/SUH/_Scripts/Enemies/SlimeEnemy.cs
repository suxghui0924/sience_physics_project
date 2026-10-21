using _01.Script;
using UnityEngine;
using WorkFolder.SUH._Scripts.Enemies.FSM;
using WorkFolder.SUH._Scripts.Enemies.FSM.SlimeState;
using WorkFolder.SUH._Scripts.HealthSystem;
using WorkFolder.SUH._Scripts.Player;

namespace WorkFolder.SUH._Scripts.Enemies
{
    public enum SlimeEnemyState { MoveToCore, ChasePlayer, AttackPlayer, Dead }

    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class SlimeEnemy : AbstractEnemy
    {
        public EnemyStateMachine _stateMachine { get; private set; }
        [field: SerializeField] public Vector2 JumpForce { get; private set; } = new Vector2(3f, 3f);
        [SerializeField] private PlayerHealth player;
        [SerializeField] private CoreHealth core;
        [SerializeField, Min(0.1f)] private float detectionRange = 14f;
        [SerializeField, Min(0.1f)] private float loseRange = 20f;
        [SerializeField, Min(0.1f)] private float moveSpeedMultiplier = 6f;
        [SerializeField, Min(0.1f)] private float attackRange = 2f;
        [SerializeField, Min(0)] private float attackWindup = 0.3f;
        [SerializeField, Min(0.1f)] private float attackDuration = 0.7f;
        [SerializeField, Min(0.1f)] private float jumpInterval = 0.7f;
        [SerializeField, Min(0)] private float corpseLifetime = 4f;
        private Rigidbody body;
        private CapsuleCollider bodyCollider;
        private SlimeGroundNavigation navigation;
        private float nextJump;
        private bool provoked;
        private SlimeSpriteAnimation spriteAnimation;
        public bool IsProvoked => provoked;
        private readonly RaycastHit[] groundHits = new RaycastHit[16];
        public Health Target { get; private set; }
        public float AttackWindup => attackWindup;
        public float AttackDuration => Mathf.Max(attackDuration, attackWindup + 0.05f);
        public bool CanAttack => Time.time >= LastAttackTime + Cooldown;
        public bool HasTarget => Target != null && !Target.IsDead && Target.isActiveAndEnabled;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            bodyCollider = GetComponent<CapsuleCollider>();
            navigation = GetComponent<SlimeGroundNavigation>() ?? gameObject.AddComponent<SlimeGroundNavigation>();
            body.maxDepenetrationVelocity = 2f;
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0 && gameObject.layer == enemyLayer) Physics.IgnoreLayerCollision(enemyLayer, enemyLayer, true);
            body.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            Animator = GetComponentInChildren<Animator>(true);
            spriteAnimation = GetComponentInChildren<SlimeSpriteAnimation>(true);
            _stateMachine = new EnemyStateMachine();
            _stateMachine.Initialize(this);
            _stateMachine.AddState(0, new SlimeMoveToCoreState(this, _stateMachine, UnityEngine.Animator.StringToHash("MOVE")));
            _stateMachine.AddState(1, new SlimeChasePlayerState(this, _stateMachine, UnityEngine.Animator.StringToHash("CHASE")));
            _stateMachine.AddState(2, new SlimeAttackPlayerState(this, _stateMachine, UnityEngine.Animator.StringToHash("ATTACK")));
            _stateMachine.AddState(3, new SlimeDeadState(this, _stateMachine, UnityEngine.Animator.StringToHash("DEAD")));
        }
        private void Start()
        {
            if (player == null) player = FindFirstObjectByType<PlayerHealth>();
            if (core == null) core = FindFirstObjectByType<CoreHealth>();
            if (!IsDead) _stateMachine.ChangeState(0);
        }
        private void Update() { _stateMachine.UpdateCurrentState(); }
        private void FixedUpdate()
        {
            _stateMachine.FixedUpdateCurrentState();
            if (!IsDead) navigation.ConstrainMotion();
        }
        private void SetTarget(Health health)
        {
            Target = health;
            targetTrm = health != null ? health.transform : null;
            whatIsTarget = health != null ? health.GetComponentInChildren<Collider>() : null;
        }
        public bool SelectPlayer(bool keepChasing = false)
        {
            if (player == null || player.IsDead || !player.isActiveAndEnabled)
            { provoked = false; return false; }
            if (!provoked && Vector3.Distance(transform.position, player.transform.position) >
                (keepChasing ? Mathf.Max(loseRange, detectionRange) : detectionRange)) return false;
            SetTarget(player);
            return true;
        }
        public void OnAttacked(GameObject attacker)
        {
            if (IsDead) return;
            if (SoundManager.Instance != null) SoundManager.Instance.PlayHit();
            if (attacker != null)
            {
                var aggressor = attacker.GetComponentInParent<PlayerHealth>();
                if (aggressor != null && !aggressor.IsDead)
                {
                    player = aggressor;
                    provoked = true;
                    bool alreadyAttackingPlayer = Target == player && _stateMachine.CurrentState is SlimeAttackPlayerState;
                    SetTarget(player);
                    if (!alreadyAttackingPlayer) _stateMachine.ChangeState((int)SlimeEnemyState.ChasePlayer);
                }
            }
            if (spriteAnimation != null) spriteAnimation.PlayHit();
        }
        public void PlayMovement() { if (spriteAnimation != null) spriteAnimation.PlayWalk(); }
        public void PlayAttack() { if (spriteAnimation != null) spriteAnimation.PlayAttack(); }
        public void SelectCore() { SetTarget(core != null && !core.IsDead ? core : null); }
        public bool InAttackRange() => TryGetAttackPoint(out _);

        private bool TryGetAttackPoint(out Vector3 point)
        {
            point = default;
            if (!HasTarget) return false;
            Vector3 targetCenter = whatIsTarget != null ? whatIsTarget.bounds.center : Target.transform.position;
            Vector3 origin = bodyCollider.ClosestPoint(targetCenter);
            Vector3 closest = whatIsTarget != null ? whatIsTarget.ClosestPoint(origin) : targetCenter;
            if (Vector3.Distance(origin, closest) > attackRange) return false;

            // The core's centre is partly below the arena floor. Aim at its
            // exposed collider surface, and use the same obstruction check for
            // stopping and damage so an unreachable attack never halts pursuit.
            Vector3 start = bodyCollider.bounds.center;
            point = whatIsTarget != null ? whatIsTarget.ClosestPoint(start) : targetCenter;
            foreach (var hit in Physics.RaycastAll(start, point - start, Vector3.Distance(start, point), ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform)) continue;
                var health = hit.collider.GetComponentInParent<Health>();
                if (health == Target || health is EnemyHealth) continue;
                return false;
            }
            return true;
        }
        public void HopTowardsTarget()
        {
            if (!HasTarget || InAttackRange() || Time.time < nextJump || !IsGrounded()) return;
            Vector2 movementForce = new Vector2(
                Mathf.Max(0f, JumpForce.x) * moveSpeedMultiplier,
                Mathf.Max(0f, JumpForce.y));
            if (!navigation.TryGetHop(Target.transform, movementForce, out var velocity))
            {
                StopMoving();
                return;
            }
            Vector3 direction = Vector3.ProjectOnPlane(velocity, Vector3.up).normalized;
            if (direction.sqrMagnitude < 0.001f) return;
            body.MoveRotation(Quaternion.LookRotation(direction));
            body.linearVelocity = velocity;
            nextJump = Time.time + jumpInterval;
        }
        private bool IsGrounded()
        {
            Bounds bounds = bodyCollider.bounds;
            // Match the capsule's footprint so ramp-edge contacts count as ground.
            // A much smaller probe misses them and leaves a stationary slime airborne.
            float radius = Mathf.Max(0.05f, Mathf.Min(bounds.extents.x, bounds.extents.z) * 0.98f);
            Vector3 origin = new Vector3(bounds.center.x, bounds.min.y + radius + 0.05f, bounds.center.z);
            int count = Physics.SphereCastNonAlloc(origin, radius, Vector3.down, groundHits, 0.3f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (groundHits[i].collider != null && groundHits[i].normal.y >= 0.7071f &&
                    !groundHits[i].collider.transform.IsChildOf(transform) &&
                    groundHits[i].collider.attachedRigidbody == null &&
                    groundHits[i].collider.GetComponentInParent<Health>() == null)
                    return true;
            return false;
        }
        public void StopMoving()
        {
            if (!body.isKinematic) body.linearVelocity = new Vector3(0, body.linearVelocity.y, 0);
        }
        public void DealAttackDamage()
        {
            if (IsDead || !TryGetAttackPoint(out var end)) return;
            Vector3 start = bodyCollider.bounds.center;
            var victim = Target;
            victim.TakeDamage(Damage);
            var victimBody = victim.GetComponent<Rigidbody>();
            if (victimBody != null && !victimBody.isKinematic)
                victimBody.AddForce((end - start).normalized * KnockbackPower, ForceMode.Impulse);
        }
        public override void Die()
        {
            if (IsDead) return;
            IsDead = true;
            _stateMachine.ChangeState((int)SlimeEnemyState.Dead, true);
            CanStateChanged = false;
        }
        public void EnterDeath()
        {
            SetTarget(null);
            if (spriteAnimation != null) spriteAnimation.PlayDead();
            StopMoving();
            body.constraints = RigidbodyConstraints.None;
            foreach (var collider in GetComponentsInChildren<Collider>()) collider.enabled = false;
            body.useGravity = false;
            body.isKinematic = true;
            Destroy(gameObject, corpseLifetime);
        }
        public override void AnimationEndTrigger() { _stateMachine?.AnimationEndTrigger(); }
    }
}
