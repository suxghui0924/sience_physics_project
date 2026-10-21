using _01.Script;
using DG.Tweening;
using ProjectOverlook.Combat.Weapons;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Script.Robot
{
    public class LaserShot : MonoBehaviour
    {
        public bool IsCanFire { get; set; } = true;

        [SerializeField] private CinemachineCamera cinemachineCamera;
        [SerializeField] private float maxOffset;
        [SerializeField] private float minOffset;
        [SerializeField] private WeaponFireEmitter fireEmitter;

        private Tween fovTween;

        private void Update()
        {
            if (WorkFolder.SUH._Scripts.Player.GameplayPause.IsPaused) return;
            if (Mouse.current == null) return;

            bool pressed = Mouse.current.leftButton.wasPressedThisFrame;
            if (pressed)
                ChangeFov(minOffset, 0.5f);

            bool wantsToFire = fireEmitter != null &&
                               (fireEmitter.Profile?.Automatic == true
                                   ? Mouse.current.leftButton.isPressed
                                   : pressed);
            if (wantsToFire && IsCanFire)
                fireEmitter.TryFire();

            if (Mouse.current.leftButton.wasReleasedThisFrame)
            {
                ChangeFov(maxOffset, 0.5f);
                SoundManager.Instance.StopLaser();
            }
        }

        private void ChangeFov(float targetFov, float duration)
        {
            if (cinemachineCamera == null) return;

            fovTween?.Kill();
            fovTween = DOVirtual.Float(
                    cinemachineCamera.Lens.FieldOfView,
                    targetFov,
                    duration,
                    value => cinemachineCamera.Lens.FieldOfView = value)
                .SetTarget(this);
        }

        private void OnDisable()
        {
            fovTween?.Kill();
        }
    }
}
