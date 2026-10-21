using UnityEngine;

namespace WorkFolder.SUH._Scripts.Enemies
{
    [DisallowMultipleComponent, RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public sealed class SlimeSpriteAnimation : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float hitDuration = 0.35f;
        [SerializeField] private bool faceCamera = true;
        [SerializeField] private int sortingOrder = 100;
        private Animator animator;
        private SpriteRenderer spriteRenderer;
        private string desired = "Walk";
        private float hitUntil;
        private bool showingHit;
        private bool dead;
        private Camera viewCamera;
        private void Awake()
        {
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
                // Portal VFX uses transparent meshes/particles with orders up to
                // 22. Keep the enemy readable while it is still behind the portal.
                spriteRenderer.sortingOrder = sortingOrder;
            viewCamera = Camera.main;
        }
        public void PlayWalk() { SetDesired("Walk"); }
        public void PlayAttack()
        {
            if (dead) return;
            // Attacks remain visible even under continuous laser fire.
            showingHit = false;
            SetDesired("Attack");
        }
        private void SetDesired(string state)
        {
            if (dead) return;
            desired = state;
            if (!showingHit) Play(state);
        }
        public void PlayHit()
        {
            if (dead || desired == "Attack" || showingHit) return;
            showingHit = true;
            hitUntil = Time.time + hitDuration;
            Play("Hit");
        }
        public void PlayDead()
        {
            dead = true;
            showingHit = false;
            Play("Dead");
        }
        private void Update()
        {
            if (!showingHit || Time.time < hitUntil) return;
            showingHit = false;
            Play(desired);
        }
        private void LateUpdate()
        {
            if (faceCamera)
            {
                if (viewCamera == null) viewCamera = Camera.main;
                if (viewCamera != null) transform.rotation = viewCamera.transform.rotation;
            }
        }
        private void Play(string state, float normalized = 0)
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null && Application.isPlaying)
            {
                int mode = state == "Attack" ? 1 : state == "Hit" ? 2 : state == "Dead" ? 3 : 0;
                animator.SetInteger("State", mode);
                animator.Play(state, 0, normalized);
            }
        }
    }
}
