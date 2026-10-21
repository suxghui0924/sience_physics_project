using System.Collections.Generic;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Player
{
    public static class GameplayPause
    {
        private static readonly HashSet<Object> owners = new HashSet<Object>();
        private static float previousScale = 1;
        private static CursorLockMode previousLock;
        private static bool previousVisible;
        public static bool IsPaused => owners.Count > 0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize() { owners.Clear(); previousScale = 1; }
        public static void Acquire(Object owner)
        {
            if (owners.Contains(owner)) return;
            if (owners.Count == 0)
            {
                previousScale = Time.timeScale;
                previousLock = Cursor.lockState;
                previousVisible = Cursor.visible;
            }
            owners.Add(owner);
            Time.timeScale = 0;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        public static void Release(Object owner)
        {
            if (!owners.Remove(owner) || owners.Count > 0) return;
            Time.timeScale = previousScale;
            Cursor.lockState = previousLock;
            Cursor.visible = previousVisible;
        }
        public static void ResetForSceneLoad()
        {
            owners.Clear();
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
