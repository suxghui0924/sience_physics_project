using UnityEngine;

namespace WorkFolder.SUH._Scripts.Enemies
{
    [DisallowMultipleComponent, RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public sealed class SlimeSpriteAnimation : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float hitDuration = 0.35f;
        [SerializeField] private bool faceCamera = true;
        private Animator animator;
        private string desired = "Walk";
        private float desiredStarted;
        private float hitUntil;
        private bool showingHit;
        private bool dead;
        private Camera viewCamera;
        private void Awake()
        {
            animator = GetComponent<Animator>();
            viewCamera = Camera.main;
        }
        public void PlayWalk() { SetDesired("Walk"); }
        public void PlayAttack() { SetDesired("Attack"); }
        private void SetDesired(string state)
        {
            if (dead) return;
            desired = state;
            desiredStarted = Time.time;
            if (!showingHit) Play(state);
        }
        public void PlayHit()
        {
            if (dead) return;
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
            // Preserve elapsed attack time after a hit reaction rather than restarting the attack.
            float normalized = desired == "Attack" ? Mathf.Clamp01((Time.time - desiredStarted) / 0.7f) : 0;
            Play(desired, normalized);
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
