using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WorkFolder.SUH._Scripts.Enemies;
using WorkFolder.SUH._Scripts.HealthSystem;
using WorkFolder.SUH._Scripts.Player;
using WorkFolder.SUH._Scripts.UserInterface;

namespace WorkFolder.SUH.Editor
{
    [InitializeOnLoad]
    public static class WaveSceneSetup
    {
        private const string Folder = "Assets/WorkFolder/SUH/.Validation~/";
        public const string EnemyPath = "Assets/02.Prefabs/SlimeEnemy.prefab";
        static WaveSceneSetup() { EditorApplication.update += RunRequested; }
        private static void RunRequested()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(Folder + "waves-setup.request")) return;
            File.Delete(Folder + "waves-setup.request");
            try
            {
                Apply();
                File.WriteAllText(Folder + "waves-setup-result.txt", "PASS: MainScene portal, enemy prefab and existing wave UI connected.");
            }
            catch (Exception e)
            {
                File.WriteAllText(Folder + "waves-setup-result.txt", "FAIL: " + e);
                Debug.LogException(e);
            }
        }
        [MenuItem("SUH/Apply Wave Scene Setup")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode before setup.");
            var scene = SceneManager.GetSceneByPath("Assets/09.Scenes/MainScene.unity");
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene("Assets/09.Scenes/MainScene.unity", OpenSceneMode.Additive);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var slime = all.Select(t => t.GetComponent<SlimeEnemy>()).First(s => s != null);
                var player = all.Select(t => t.GetComponent<PlayerHealth>()).First(s => s != null);
                var core = all.Select(t => t.GetComponent<CoreHealth>()).First(s => s != null);
                var enemyFrame = all.First(t => t.name == "Enemy Frame");
                var waveFrame = all.First(t => t.name == "Wave Frame");
                var waveText = waveFrame.GetComponentInChildren<TMP_Text>(true);
                var remainingText = enemyFrame.GetComponentInChildren<TMP_Text>(true);
                if (waveText == null || remainingText == null) throw new InvalidOperationException("Existing wave/enemy TMP text is missing.");
                var portalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/02.Prefabs/PortalVFX.prefab");
                if (portalPrefab == null) throw new InvalidOperationException("PortalVFX prefab is missing.");
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPath);
                if (prefab == null)
                {
                    var clone = UnityEngine.Object.Instantiate(slime.gameObject);
                    try
                    {
                        clone.name = "SlimeEnemy";
                        clone.SetActive(true);
                        clone.transform.position = Vector3.zero;
                        var fields = new SerializedObject(clone.GetComponent<SlimeEnemy>());
                        fields.FindProperty("player").objectReferenceValue = null;
                        fields.FindProperty("core").objectReferenceValue = null;
                        fields.ApplyModifiedPropertiesWithoutUndo();
                        prefab = PrefabUtility.SaveAsPrefabAsset(clone, EnemyPath);
                    }
                    finally { UnityEngine.Object.DestroyImmediate(clone); }
                }
                var manager = all.Select(t => t.GetComponent<WaveManager>()).FirstOrDefault(w => w != null);
                bool newManager = manager == null;
                if (newManager)
                {
                    var obj = new GameObject("Wave Manager");
                    SceneManager.MoveGameObjectToScene(obj, scene);
                    manager = Undo.AddComponent<WaveManager>(obj);
                }
                var data = new SerializedObject(manager);
                data.FindProperty("enemyPrefab").objectReferenceValue = prefab.GetComponent<SlimeEnemy>();
                data.FindProperty("portalPrefab").objectReferenceValue = portalPrefab;
                data.FindProperty("player").objectReferenceValue = player;
                data.FindProperty("core").objectReferenceValue = core;
                if (newManager)
                {
                    // PortalVFX's visible centre is offset from its root; preserve the source asset.
                    var surface = portalPrefab.GetComponentsInChildren<Transform>(true).First(t => t.name == "Quad");
                    Vector3 offset = portalPrefab.transform.InverseTransformPoint(surface.position);
                    data.FindProperty("enemySpawnOffset").vector3Value = offset;
                    var point = new GameObject("Portal Point 1").transform;
                    point.SetParent(manager.transform, false);
                    var spawn = slime.transform.position;
                    spawn.y = Mathf.Max(spawn.y, 4.5f);
                    point.position = spawn - Vector3.Scale(offset, portalPrefab.transform.localScale);
                    var points = data.FindProperty("portalPoints");
                    points.arraySize = 1;
                    points.GetArrayElementAtIndex(0).objectReferenceValue = point;
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                // Keep the original scene slime as an inactive authoring reference.
                Undo.RecordObject(slime.gameObject, "Use portal-spawned enemies");
                slime.gameObject.SetActive(false);
                var hudObject = enemyFrame.parent.gameObject;
                var hud = hudObject.GetComponent<WaveHUD>() ?? Undo.AddComponent<WaveHUD>(hudObject);
                var ui = new SerializedObject(hud);
                ui.FindProperty("waves").objectReferenceValue = manager;
                ui.FindProperty("waveText").objectReferenceValue = waveText;
                ui.FindProperty("remainingEnemiesText").objectReferenceValue = remainingText;
                ui.ApplyModifiedPropertiesWithoutUndo();
                waveText.text = "1 웨이브";
                remainingText.text = $"남은 적 {data.FindProperty("firstWaveEnemies").intValue} 명";
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("MainScene save failed.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
