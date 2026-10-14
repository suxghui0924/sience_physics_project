using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace WorkFolder.SUH._Scripts.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerDeathIK : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float collapseDuration = 0.7f;
        [SerializeField] private float tipImpulse = 1.5f;
        private TwoBoneIKConstraint[] legs;
        private Quaternion[] rootPose;
        private Quaternion[] midPose;
        private float[] weights;
        private float elapsed;
        private bool collapsing;
        private bool rigReleased;

        public void Collapse()
        {
            if (collapsing) return;
            collapsing = true;
            foreach (var controller in GetComponentsInChildren<ProceduralLegController>()) controller.enabled = false;
            legs = GetComponentsInChildren<TwoBoneIKConstraint>();
            weights = new float[legs.Length];
            rootPose = new Quaternion[legs.Length];
            midPose = new Quaternion[legs.Length];
            for (int i = 0; i < legs.Length; i++)
            {
                weights[i] = legs[i].weight;
                var data = legs[i].data;
                if (data.root != null) rootPose[i] = data.root.localRotation;
                if (data.mid != null) midPose[i] = data.mid.localRotation;
            }
            // Release the upright lock so gravity can topple the robot body.
            if (TryGetComponent<Rigidbody>(out var body))
            {
                body.isKinematic = false;
                body.useGravity = true;
                body.constraints = RigidbodyConstraints.None;
                body.AddTorque(transform.forward * tipImpulse, ForceMode.Impulse);
                body.WakeUp();
            }
        }

        private void Update()
        {
            if (!collapsing) return;
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / collapseDuration));
            for (int i = 0; i < legs.Length; i++)
                if (legs[i] != null) legs[i].weight = weights[i] * (1 - t);
            if (t < 1 || rigReleased) return;
            rigReleased = true;
            foreach (var rig in GetComponentsInChildren<RigBuilder>()) rig.enabled = false;
            foreach (var animator in GetComponentsInChildren<Animator>()) animator.enabled = false;
        }

        private void LateUpdate()
        {
            if (!collapsing) return;
            float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / collapseDuration));
            // Fold the leg joints as IK loses influence; do not snap back to the standing bind pose.
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] == null) continue;
                var data = legs[i].data;
                if (data.root != null)
                    data.root.localRotation = rootPose[i] * Quaternion.Euler(0, 0, 25f * t);
                if (data.mid != null)
                    data.mid.localRotation = midPose[i] * Quaternion.Euler(0, 0, -65f * t);
            }
        }
    }
}
