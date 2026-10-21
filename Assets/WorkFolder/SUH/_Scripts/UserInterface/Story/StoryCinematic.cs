using Unity.Cinemachine;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.UserInterface.Story
{
    public sealed class StoryCinematic : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera cinematicCamera;
        [SerializeField] private CinemachineBrain brain;
        [SerializeField] private Transform turret;
        [SerializeField] private Transform core;
        [SerializeField] private Transform portalFocus;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private Vector3 destination;
        private Quaternion destinationRotation;
        private float elapsed;
        private bool running;
        private bool originalIgnoreTimeScale;
        public void Begin()
        {
            if (cinematicCamera == null) return;
            originalIgnoreTimeScale = brain.IgnoreTimeScale;
            brain.IgnoreTimeScale = true;
            var camera = Camera.main;
            if (camera != null) cinematicCamera.transform.SetPositionAndRotation(camera.transform.position, camera.transform.rotation);
            cinematicCamera.gameObject.SetActive(true);
            running = true;
        }
        public void Focus(StoryFocus focus)
        {
            if (!running) return;
            Transform subject = focus == StoryFocus.Core ? core : focus == StoryFocus.Portal ? portalFocus : turret;
            if (subject == null) return;
            startPosition = cinematicCamera.transform.position;
            startRotation = cinematicCamera.transform.rotation;
            Vector3 look = subject.position + Vector3.up * (focus == StoryFocus.Turret ? 2 : 0);
            Vector3 offset = focus == StoryFocus.Portal ? new Vector3(13, 9, -25) : new Vector3(9, 6, -12);
            destination = look + offset;
            destinationRotation = Quaternion.LookRotation(look - destination);
            elapsed = 0;
        }
        private void Update()
        {
            if (!running) return;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / 1.5f));
            cinematicCamera.transform.SetPositionAndRotation(Vector3.Lerp(startPosition, destination, t), Quaternion.Slerp(startRotation, destinationRotation, t));
        }
        public void End()
        {
            if (!running) return;
            running = false;
            if (cinematicCamera != null) cinematicCamera.gameObject.SetActive(false);
            if (brain != null) brain.IgnoreTimeScale = originalIgnoreTimeScale;
        }
        private void OnDisable() { End(); }
    }
}
