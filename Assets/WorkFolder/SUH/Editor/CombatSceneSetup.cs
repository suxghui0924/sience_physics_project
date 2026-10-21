using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WorkFolder.SUH._Scripts.Enemies;
using WorkFolder.SUH._Scripts.HealthSystem;
using WorkFolder.SUH._Scripts.Player;
using WorkFolder.SUH._Scripts.UserInterface;
using WorkFolder.SUH._Scripts.UserInterface.Died;

namespace WorkFolder.SUH.Editor
{
    [InitializeOnLoad]
    public static class CombatSceneSetup
    {
        private const string Root = "Assets/WorkFolder/SUH";
        private const string Request = Root + "/.Validation~/setup.request";
        private const string Main = "Assets/09.Scenes/MainScene.unity";
        static CombatSceneSetup() { EditorApplication.update += RunRequested; }
        private static void RunRequested()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Request)) return;
            File.Delete(Request);
            try
            {
                Apply();
                File.WriteAllText(Root + "/.Validation~/setup-result.txt", "PASS: animation assets and MainScene setup saved.");
                CombatValidation.Validate();
            }
            catch (Exception e) { File.WriteAllText(Root + "/.Validation~/setup-result.txt", e.ToString()); Debug.LogException(e); }
        }

        [MenuItem("SUH/Apply Combat Scene Setup")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode before applying scene setup.");
            var controller = CreateAnimations();
            var scene = SceneManager.GetSceneByPath(Main);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Main, OpenSceneMode.Additive);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
                var player = all.Select(t => t.GetComponent<PlayerHealth>()).First(p => p != null);
                var slime = all.Select(t => t.GetComponent<SlimeEnemy>()).First(p => p != null);
                var core = all.Select(t => t.GetComponent<CoreHealth>()).FirstOrDefault(p => p != null);
                if (core == null)
                {
                    var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    obj.name = "Core";
                    SceneManager.MoveGameObjectToScene(obj, scene);
                    obj.transform.position = new Vector3(1.8f, 1.5f, 2);
                    obj.transform.localScale = Vector3.one * 2;
                    core = obj.AddComponent<CoreHealth>();
                    Set(core, "maxHp", 300);
                    Set(core, "currentHp", 300);
                }
                var sprite = slime.GetComponentInChildren<SpriteRenderer>(true);
                if (sprite == null) throw new InvalidOperationException("SlimeEnemy needs the walk_sheet_0 SpriteRenderer.");
                var animator = GetOrAdd<Animator>(sprite.gameObject);
                animator.runtimeAnimatorController = controller;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                GetOrAdd<SlimeSpriteAnimation>(sprite.gameObject);
                Set(slime, "core", core);
                Set(slime, "player", player);
                var weapon = player.GetComponentInChildren<PlayerWeaponDamage>(true);
                var energy = GetOrAdd<LaserEnergy>(weapon.gameObject);
                Set(energy, "player", player);
                Set(energy, "core", core);
                var hudObject = Find(all, "Hud Canvas");
                var hud = GetOrAdd<CombatHUD>(hudObject);
                var mainGauge = Find(all, "Main Core Slider").GetComponentInChildren<Image>(true);
                var energyGroup = Find(all, "Core Slider");
                var energyFill = energyGroup.GetComponentsInChildren<Image>(true).Single(i => i.name == "Slider");
                var energyFrame = energyGroup.GetComponentsInChildren<Image>(true).Single(i => i.name == "Frame");
                energyFrame.type = Image.Type.Simple;
                energyFrame.raycastTarget = false;
                mainGauge.type = Image.Type.Filled;
                mainGauge.fillMethod = Image.FillMethod.Horizontal;
                mainGauge.fillOrigin = 0;
                mainGauge.fillAmount = 1;
                mainGauge.raycastTarget = false;
                energyFill.type = Image.Type.Filled;
                energyFill.fillMethod = Image.FillMethod.Vertical;
                energyFill.fillOrigin = 0;
                energyFill.fillAmount = 1;
                energyFill.raycastTarget = false;
                Set(hud, "core", core); Set(hud, "player", player); Set(hud, "energy", energy);
                Set(hud, "coreFill", mainGauge); Set(hud, "laserFill", energyFill);
                var prompt = hudObject.transform.Find("Recharge Prompt");
                TMP_Text promptText;
                if (prompt == null)
                {
                    var obj = new GameObject("Recharge Prompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                    obj.transform.SetParent(hudObject.transform, false);
                    var rect = (RectTransform)obj.transform;
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0);
                    rect.anchoredPosition = new Vector2(0, 175);
                    rect.sizeDelta = new Vector2(650, 60);
                    promptText = obj.GetComponent<TMP_Text>();
                    promptText.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "/_Art/_Font/HSEE-Hangul-Pixel.asset");
                    promptText.fontSize = 28;
                    promptText.alignment = TextAlignmentOptions.Center;
                    promptText.raycastTarget = false;
                    promptText.text = "[E] 광선 게이지 충전";
                }
                else promptText = prompt.GetComponent<TMP_Text>();
                Set(hud, "rechargePrompt", promptText);
                promptText.gameObject.SetActive(false);
                var deathObject = Find(all, "Died Canvas");
                var death = GetOrAdd<Died>(deathObject);
                Set(player, "deathCanvas", deathObject);
                var restart = Find(all, "Return Button").GetComponent<Button>();
                var lobby = Find(all, "Lobby Button").GetComponent<Button>();
                Bind(restart, death.Restart, "Restart");
                Bind(lobby, death.ReturnToLobby, "ReturnToLobby");
                deathObject.SetActive(false);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("MainScene save failed.");
                AssetDatabase.SaveAssetIfDirty(controller);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        private static AnimatorController CreateAnimations()
        {
            string dir = Root + "/_Animations/SlimeMonster";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Root + "/_Animations", "SlimeMonster");
            string path = dir + "/SlimeMonster.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            if (controller.layers.Length == 0) controller.AddLayer("Base Layer");
            if (!controller.parameters.Any(p => p.name == "State"))
                controller.AddParameter("State", AnimatorControllerParameterType.Int);
            var machine = controller.layers[0].stateMachine;
            foreach (string stateName in new[] { "Walk", "Attack", "Hit", "Dead" })
            {
                string sheet = stateName == "Dead" ? "hit" : stateName.ToLowerInvariant();
                var sprites = AssetDatabase.LoadAllAssetsAtPath(Root + "/_Art/_Texture/SlimeMonster/" + sheet + "_sheet.png")
                    .OfType<Sprite>().OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();
                if (sprites.Length != 6) throw new InvalidOperationException(sheet + " must have six sliced sprites.");
                string clipPath = dir + "/Slime" + stateName + ".anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, clipPath); }
                float duration = stateName == "Walk" ? 0.75f : stateName == "Attack" ? 0.7f : stateName == "Dead" ? 0.65f : 0.35f;
                clip.frameRate = 6 / duration;
                var frames = sprites;
                var keys = frames.Select((sprite, i) => new ObjectReferenceKeyframe { time = i * duration / frames.Length, value = sprite }).ToList();
                keys.Add(new ObjectReferenceKeyframe { time = duration, value = frames[frames.Length - 1] });
                AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = stateName == "Walk";
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                // The FSM drives playback; a frame-zero PlayAttack event restarts the clip forever.
                AnimationUtility.SetAnimationEvents(clip, Array.Empty<AnimationEvent>());
                var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == stateName) ?? machine.AddState(stateName);
                state.motion = clip;
                int mode = stateName == "Attack" ? 1 : stateName == "Hit" ? 2 : stateName == "Dead" ? 3 : 0;
                if (!machine.anyStateTransitions.Any(t => t.destinationState == state && t.conditions.Any(c => c.parameter == "State")))
                {
                    var transition = machine.AddAnyStateTransition(state);
                    transition.hasExitTime = false;
                    transition.duration = 0;
                    transition.canTransitionToSelf = false;
                    transition.AddCondition(AnimatorConditionMode.Equals, mode, "State");
                    EditorUtility.SetDirty(transition);
                }
                if (stateName == "Walk") machine.defaultState = state;
                EditorUtility.SetDirty(state);
                EditorUtility.SetDirty(clip);
                AssetDatabase.SaveAssetIfDirty(clip);
            }
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(machine);
            AssetDatabase.SaveAssetIfDirty(controller);
            return controller;
        }
        private static T GetOrAdd<T>(GameObject obj) where T : Component
        {
            var component = obj.GetComponent<T>();
            return component != null ? component : Undo.AddComponent<T>(obj);
        }
        private static GameObject Find(Transform[] all, string name) { return all.First(t => t.name == name).gameObject; }
        private static void Set(UnityEngine.Object target, string name, UnityEngine.Object value)
        { var obj = new SerializedObject(target); obj.FindProperty(name).objectReferenceValue = value; obj.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Set(UnityEngine.Object target, string name, int value)
        { var obj = new SerializedObject(target); obj.FindProperty(name).intValue = value; obj.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Bind(Button button, UnityEngine.Events.UnityAction action, string method)
        {
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                if (button.onClick.GetPersistentMethodName(i) == method && button.onClick.GetPersistentTarget(i) == (action.Target as UnityEngine.Object)) return;
            UnityEventTools.AddPersistentListener(button.onClick, action);
        }
    }
}
