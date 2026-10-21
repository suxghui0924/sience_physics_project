using System;
using System.IO;
using System.Linq;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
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
using WorkFolder.SUH._Scripts.UserInterface.Selection;
using WorkFolder.SUH._Scripts.UserInterface.Story;

namespace WorkFolder.SUH.Editor
{
    [InitializeOnLoad]
    public static class GameplaySceneSetup
    {
        private const string Root = "Assets/WorkFolder/SUH";
        private const string Data = Root + "/_GameModule/SO";
        private const string Output = Root + "/.Validation~/";
        static GameplaySceneSetup() { EditorApplication.update += Tick; }
        private static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlaying || Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Output + "gameplay-setup.request")) return;
            File.Delete(Output + "gameplay-setup.request");
            try { Apply(); File.WriteAllText(Output + "gameplay-setup-result.txt", "PASS: story, Cinemachine, 21 upgrade assets, XP/HP HUD, safe Door portal and navigation wired."); }
            catch (Exception e) { File.WriteAllText(Output + "gameplay-setup-result.txt", "FAIL: " + e); Debug.LogException(e); }
        }
        [MenuItem("SUH/Apply Gameplay Progression Setup")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            Folder(Data + "/Upgrades"); Folder(Data + "/Story");
            var catalog = CreateCatalog();
            var storyData = CreateStory();
            var scene = SceneManager.GetSceneByPath("Assets/09.Scenes/MainScene.unity");
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene("Assets/09.Scenes/MainScene.unity", OpenSceneMode.Additive);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var player = all.Select(t => t.GetComponent<PlayerHealth>()).First(p => p != null);
                var core = all.Select(t => t.GetComponent<CoreHealth>()).First(p => p != null);
                var manager = all.Select(t => t.GetComponent<WaveManager>()).First(p => p != null);
                var weapon = player.GetComponentInChildren<PlayerWeaponDamage>(true);
                var stats = Add<PlayerUpgrades>(player.gameObject);
                var progression = Add<PlayerProgression>(player.gameObject);
                var flow = all.FirstOrDefault(t => t.name == "Game Flow")?.gameObject;
                if (flow == null) { flow = new GameObject("Game Flow"); SceneManager.MoveGameObjectToScene(flow, scene); }
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "/_Art/_Font/HSEE-Hangul-Pixel.asset");

                var selectionObject = all.First(t => t.name == "Selection Canvas").gameObject;
                var selection = Add<SelectionCanvas>(flow);
                var cardRoots = selectionObject.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Skill Context")).OrderBy(t => t.GetSiblingIndex()).ToArray();
                var cardViews = cardRoots.Select(t => SetupCard(t, font)).ToArray();
                var layout = cardRoots[0].parent.GetComponent<HorizontalLayoutGroup>();
                layout.spacing = 30;
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = layout.childForceExpandHeight = false;
                Text(selectionObject.transform, "Upgrade Heading", font, "레벨 업! 업그레이드를 선택하세요", new Vector2(0, 370), new Vector2(1400, 80), 44);
                Text(selectionObject.transform, "Upgrade Help", font, "클릭 또는 숫자 1~4로 선택 · 같은 스킬은 기본 효과의 50% 추가", new Vector2(0, 310), new Vector2(1400, 50), 25);
                Set(selection, "_canvas", selectionObject); Set(selection, "catalog", catalog);
                Set(selection, "progression", progression); Set(selection, "upgrades", stats); SetArray(selection, "cards", cardViews);
                selectionObject.SetActive(false);

                var hudObject = all.First(t => t.name == "Hud Canvas").gameObject;
                var hud = Add<PlayerCombatHUD>(hudObject);
                Set(hud, "player", player); Set(hud, "weapon", weapon); Set(hud, "progression", progression);
                Set(hud, "healthFill", Fill(all, "HealthBar Slider", 1));
                Set(hud, "targetFill", Fill(all, "Target HealthBar Slider", 0));
                Set(hud, "experienceFill", Fill(all, "Level Slider", 0));
                Set(hud, "levelText", Text(hudObject.transform, "Level Text", font, "Lv. 1   0 / 60", new Vector2(0, -388), new Vector2(500, 38), 24));

                var storyObject = all.First(t => t.name == "Story Canvas").gameObject;
                var story = Add<StoryCanvas>(storyObject);
                var cinematic = Add<StoryCinematic>(flow);
                var cinematicObject = all.FirstOrDefault(t => t.name == "Intro Cinemachine Camera")?.gameObject;
                if (cinematicObject == null) { cinematicObject = new GameObject("Intro Cinemachine Camera"); SceneManager.MoveGameObjectToScene(cinematicObject, scene); }
                var camera = Add<CinemachineCamera>(cinematicObject);
                camera.Priority = 100;
                camera.Lens.FieldOfView = 50;
                cinematicObject.SetActive(false);
                var brain = all.Select(t => t.GetComponent<CinemachineBrain>()).First(b => b != null);
                Set(cinematic, "cinematicCamera", camera); Set(cinematic, "brain", brain);
                Set(cinematic, "turret", player.transform); Set(cinematic, "core", core.transform);
                var portalFocus = SetupPortal(manager, all, scene);
                Set(cinematic, "portalFocus", portalFocus);
                var storyTransforms = storyObject.GetComponentsInChildren<Transform>(true);
                var dialog = storyTransforms.First(t => t.name == "Dialog Text").GetComponent<TMP_Text>();
                var owner = storyTransforms.First(t => t.name == "Owner Text").GetComponent<TMP_Text>();
                var arrow = (RectTransform)storyTransforms.First(t => t.name == "Arrow");
                LayoutText(dialog, font, Vector2.zero, new Vector2(1030, 170), 36, TextAlignmentOptions.TopLeft);
                LayoutText(owner, font, new Vector2(-7, 0), new Vector2(260, 60), 34, TextAlignmentOptions.Center);
                dialog.text = storyData.lines[0].text; owner.text = storyData.lines[0].speaker;
                var prompt = Text(dialog.transform.parent, "Story Prompt", font, "[Space / Enter] 다음 대사", new Vector2(0, -112), new Vector2(850, 40), 23);
                Set(story, "story", storyData); Set(story, "dialogText", dialog); Set(story, "ownerText", owner);
                Set(story, "arrow", arrow); Set(story, "cinematic", cinematic); Set(story, "promptText", prompt);
                var next = Add<Button>(dialog.transform.parent.gameObject);
                next.targetGraphic = dialog.transform.parent.GetComponent<Graphic>();
                Bind(next, story.Advance);
                var skipObject = storyTransforms.First(t => t.name == "Skip Button").gameObject;
                var skip = Add<Button>(skipObject); skip.targetGraphic = skipObject.GetComponent<Graphic>(); Bind(skip, story.Skip);
                var intro = Add<GameIntroduction>(flow); Set(intro, "story", story); Set(intro, "waves", manager);
                SetBool(manager, "waitForIntro", true);
                storyObject.SetActive(false);

                var diedObject = all.First(t => t.name == "Died Canvas").gameObject;
                var died = Add<Died>(diedObject);
                SetString(died, "restartScene", "Assets/09.Scenes/MainScene.unity");
                SetString(died, "lobbyScene", "Assets/09.Scenes/TitleScene.unity");
                Bind(diedObject.GetComponentsInChildren<Button>(true).First(b => b.name == "Return Button"), died.Restart);
                Bind(diedObject.GetComponentsInChildren<Button>(true).First(b => b.name == "Lobby Button"), died.ReturnToLobby);
                diedObject.SetActive(false);
                foreach (var canvas in new[] { selectionObject, storyObject, diedObject }) SetupLanes(canvas);
                SetupStoryLayout(storyObject);
                ConfigureEnemyLayer();
                EnsureBuildScenes();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        private static Transform SetupPortal(WaveManager manager, Transform[] all, Scene scene)
        {
            var door = all.First(t => t.name == "Door");
            var data = new SerializedObject(manager);
            var point = (Transform)data.FindProperty("portalPoints").GetArrayElementAtIndex(0).objectReferenceValue;
            Vector3 centre = new Vector3(door.position.x, 4.8f, 170f);
            // The floor mesh can be below the scene origin. Sample its highest upward-facing surface.
            var hits = Physics.RaycastAll(new Vector3(centre.x, 100, centre.z), Vector3.down, 200, ~0, QueryTriggerInteraction.Ignore);
            var ground = hits.Where(h => h.normal.y > 0.7f && h.collider.GetComponentInParent<Health>() == null)
                .OrderByDescending(h => h.point.y).FirstOrDefault();
            if (ground.collider != null) centre.y = ground.point.y + 4.8f;
            var portal = (GameObject)data.FindProperty("portalPrefab").objectReferenceValue;
            var offset = data.FindProperty("enemySpawnOffset").vector3Value;
            // Portal surface normal points into the arena, toward negative world Z.
            point.rotation = Quaternion.Euler(0, -90, 0);
            point.position = centre - point.rotation * Vector3.Scale(offset, portal.transform.localScale);
            var focus = all.FirstOrDefault(t => t.name == "Portal Centre");
            if (focus == null) { focus = new GameObject("Portal Centre").transform; SceneManager.MoveGameObjectToScene(focus.gameObject, scene); }
            focus.SetParent(manager.transform, true); focus.position = centre;
            return focus;
        }

        private static void SetupLanes(GameObject canvas)
        {
            foreach (var image in canvas.GetComponentsInChildren<Image>(true).Where(i => i.name == "RawImage" && i.transform.parent.name == "Context").ToArray())
            {
                var parent = image.transform.parent.gameObject;
                var visual = (RectTransform)parent.transform.parent;
                bool upper = visual.name == "Upper Visual";
                // Rotating the entire upper mask 180 degrees gives RectMask2D an inverted
                // clipping rectangle. Anchor both bands directly to the canvas instead.
                visual.SetParent(canvas.transform, false);
                visual.localRotation = Quaternion.identity;
                visual.localScale = Vector3.one;
                visual.anchorMin = new Vector2(0, upper ? 1 : 0);
                visual.anchorMax = new Vector2(1, upper ? 1 : 0);
                visual.pivot = new Vector2(0.5f, upper ? 1 : 0);
                visual.anchoredPosition = Vector2.zero;
                visual.sizeDelta = new Vector2(0, 110);
                var maskRect = (RectTransform)parent.transform;
                maskRect.localRotation = Quaternion.identity;
                maskRect.anchorMin = Vector2.zero; maskRect.anchorMax = Vector2.one;
                maskRect.offsetMin = maskRect.offsetMax = Vector2.zero;
                var stripe = image.rectTransform;
                stripe.localRotation = Quaternion.identity;
                stripe.anchorMin = stripe.anchorMax = stripe.pivot = new Vector2(0.5f, 0.5f);
                stripe.anchoredPosition = Vector2.zero;
                stripe.sizeDelta = new Vector2(1920, 64);
                var outline = visual.Find("Outline") as RectTransform;
                if (outline != null)
                {
                    outline.anchorMin = new Vector2(0, upper ? 0 : 1);
                    outline.anchorMax = new Vector2(1, upper ? 0 : 1);
                    outline.pivot = new Vector2(0.5f, upper ? 0 : 1);
                    outline.anchoredPosition = Vector2.zero; outline.sizeDelta = new Vector2(0, 8);
                    outline.SetAsLastSibling();
                }
                Add<RectMask2D>(parent);
                var scroll = Add<LaneScroll>(parent);
                Set(scroll, "stripe", image.rectTransform);
                image.raycastTarget = false;
            }
        }
        private static void SetupStoryLayout(GameObject canvas)
        {
            var dialog = (RectTransform)canvas.transform.Find("Dialog");
            var panel = (RectTransform)dialog.Find("Context");
            // Draw the story and its controls after the decorative bands.
            dialog.SetAsLastSibling();
            canvas.transform.Find("Skip Button").SetAsLastSibling();
            dialog.anchorMin = Vector2.zero;
            dialog.anchorMax = Vector2.one;
            dialog.pivot = new Vector2(0.5f, 0.5f);
            dialog.offsetMin = dialog.offsetMax = Vector2.zero;
            // Keep the complete panel above the 110-unit band, with a 16-unit gap.
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0);
            panel.pivot = new Vector2(0.5f, 0);
            panel.anchoredPosition = new Vector2(0, 126);
            foreach (var band in new[] { "Upper Visual", "Down Visual" })
                foreach (var graphic in canvas.transform.Find(band).GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = false;
        }
        private static SetUpUpgradeCanvas SetupCard(Transform card, TMP_FontAsset font)
        {
            var element = Add<LayoutElement>(card.gameObject); element.preferredWidth = 350; element.preferredHeight = 578.8848f;
            var background = card.GetComponent<Graphic>(); background.raycastTarget = true;
            var button = Add<Button>(card.gameObject); button.targetGraphic = background;
            var colors = button.colors; colors.highlightedColor = new Color(1, 0.88f, 0.55f); colors.selectedColor = colors.highlightedColor; colors.pressedColor = new Color(0.9f, 0.72f, 0.4f); button.colors = colors;
            var title = ExistingCardText(card, "Title Text");
            var desc = ExistingCardText(card, "Desc Text");
            var status = card.Find("Status Text")?.GetComponent<TMP_Text>();
            if (status != null) status.gameObject.SetActive(false);
            var placeholder = card.Find("RawImage"); if (placeholder != null) placeholder.gameObject.SetActive(false);
            var view = Add<SetUpUpgradeCanvas>(card.gameObject);
            Set(view, "button", button); Set(view, "title", title); Set(view, "description", desc); Set(view, "status", status);
            return view;
        }
        private static TMP_Text ExistingCardText(Transform card, string name)
        {
            var existing = card.Find(name)?.GetComponent<TMP_Text>();
            if (existing != null) { existing.raycastTarget = false; return existing; }
            var template = card.parent.GetComponentsInChildren<TMP_Text>(true).First(t => t.name == name);
            var copy = UnityEngine.Object.Instantiate(template, card); copy.name = name; copy.raycastTarget = false;
            return copy;
        }
        private static Image Fill(Transform[] all, string name, float value)
        {
            var image = all.First(t => t.name == name).GetComponentInChildren<Image>(true);
            image.type = Image.Type.Filled; image.fillMethod = Image.FillMethod.Horizontal; image.fillOrigin = 0; image.fillAmount = value; image.raycastTarget = false;
            return image;
        }
        private static TMP_Text Text(Transform parent, string name, TMP_FontAsset font, string content, Vector2 position, Vector2 size, float fontSize)
        {
            var existing = parent.Find(name);
            var text = existing != null ? existing.GetComponent<TMP_Text>() : null;
            if (text == null) { var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)); obj.transform.SetParent(parent, false); text = obj.GetComponent<TMP_Text>(); }
            text.text = content;
            LayoutText(text, font, position, size, fontSize, TextAlignmentOptions.Center);
            return text;
        }
        private static void LayoutText(TMP_Text text, TMP_FontAsset font, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
        {
            var rect = text.rectTransform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position; rect.sizeDelta = size; rect.localScale = Vector3.one;
            text.font = font; text.fontSize = fontSize; text.enableAutoSizing = false; text.alignment = alignment;
            text.color = new Color(0.28f, 0.22f, 0.17f); text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal; text.overflowMode = TextOverflowModes.Overflow;
            text.margin = Vector4.zero;
            if (text.name == "Upgrade Heading" || text.name == "Upgrade Help" || text.name == "Level Text") text.color = Color.white;
        }
        private static void ConfigureEnemyLayer()
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tags.FindProperty("layers"); int layer = LayerMask.NameToLayer("Enemy");
            if (layer < 0)
            {
                for (int i = 8; i < layers.arraySize; i++) if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue)) { layer = i; break; }
                if (layer < 0) throw new InvalidOperationException("No free layer for enemies.");
                layers.GetArrayElementAtIndex(layer).stringValue = "Enemy"; tags.ApplyModifiedPropertiesWithoutUndo();
            }
            var prefab = PrefabUtility.LoadPrefabContents(WaveSceneSetup.EnemyPath);
            try { foreach (var t in prefab.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer; PrefabUtility.SaveAsPrefabAsset(prefab, WaveSceneSetup.EnemyPath); }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }
        private static void EnsureBuildScenes()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            foreach (string path in new[] { "Assets/09.Scenes/TitleScene.unity", "Assets/09.Scenes/MainScene.unity" })
            {
                var existing = scenes.FirstOrDefault(s => s.path == path);
                if (existing == null) scenes.Add(new EditorBuildSettingsScene(path, true)); else existing.enabled = true;
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
        private static UpgradeCatalog CreateCatalog()
        {
            var names = new[] { "고속 구동기", "집속 렌즈", "약점 분석기", "과충전 렌즈", "강화 차체", "긴급 수리", "고속 스위칭", "장거리 광학계", "대용량 축전기", "저손실 회로", "무선 충전 안테나", "복합 장갑", "자가 수복 회로", "에너지 흡수", "전투 정비", "학습 프로세서", "도약 피스톤", "순간 가속기", "대시 냉각기", "코어 복구 키트", "급속 충전 회로" };
            var labels = new[] { "이동 속도", "레이저 피해", "치명타 확률", "치명타 피해 배율", "최대 체력", "즉시 체력 회복", "발사 속도", "레이저 사거리", "최대 전기량", "에너지 효율", "충전 거리", "받는 피해 감소", "초당 체력 회복", "피해량 흡혈", "처치 시 체력 회복", "획득 경험치", "점프 힘", "대시 속도", "대시 회복 속도", "코어 체력 회복", "충전 쿨타임" };
            var desc = new[] { "더 빠르게 이동해 포탈과 코어 사이를 오갑니다.", "레이저를 한 점에 모아 더 큰 피해를 줍니다.", "일정 확률로 강력한 치명타가 발생합니다.", "치명타의 피해 배율을 높입니다.", "최대 체력을 늘리고 증가한 만큼 회복합니다.", "손상된 차체를 즉시 수리합니다.", "레이저의 발사 간격을 줄입니다.", "더 멀리 있는 적에게 레이저가 닿습니다.", "저장 가능한 전기량을 늘리고 추가분을 충전합니다.", "같은 전기량으로 더 많이 발사합니다.", "코어에서 더 멀리 떨어져도 E로 충전합니다.", "받는 피해를 줄입니다. 최대 75%까지 적용됩니다.", "전투 중 체력을 조금씩 회복합니다.", "실제로 준 피해의 일부를 체력으로 돌려받습니다.", "적을 직접 처치할 때 체력을 회복합니다.", "적을 처치해 얻는 경험치가 증가합니다.", "더 높은 장애물을 뛰어넘습니다.", "대시할 때 더 빠르게 이동합니다.", "대시를 더 자주 사용할 수 있습니다.", "살아 있는 코어의 체력을 즉시 회복합니다.", "재충전 대기시간을 줄입니다. 최소 1초까지 감소합니다." };
            float[] values = { 15, 20, 10, 50, 30, 40, 15, 25, 30, 20, 2, 10, 2, 8, 6, 20, 15, 20, 20, 60, 1 };
            var catalog = Asset<UpgradeCatalog>(Data + "/UpgradeCatalog.asset");
            var skills = new UpgradeSO[names.Length];
            for (int i = 0; i < skills.Length; i++)
            {
                string path = Data + "/Upgrades/" + ((UpgradeType)i) + ".asset";
                bool exists = AssetDatabase.LoadAssetAtPath<UpgradeSO>(path) != null;
                skills[i] = Asset<UpgradeSO>(path);
                if (exists) continue;
                skills[i].UpgradeType = (UpgradeType)i; skills[i].Title = names[i]; skills[i].Decs = desc[i]; skills[i].EffectLabel = labels[i]; skills[i].Mutiply = values[i];
                skills[i].Unit = new[] { 4, 5, 8, 12, 14, 19 }.Contains(i) ? "" : i == 20 ? "초" : i == 10 ? "m" : i == 2 ? "%p" : "%";
                EditorUtility.SetDirty(skills[i]);
            }
            catalog.upgrades = skills; EditorUtility.SetDirty(catalog); return catalog;
        }
        private static DialogStory CreateStory()
        {
            string path = Data + "/Story/MainIntroduction.asset";
            var existing = AssetDatabase.LoadAssetAtPath<DialogStory>(path); if (existing != null) return existing;
            var story = Asset<DialogStory>(path);
            story.lines = new[]
            {
                Line("관제실", "콜로세움의 전력망이 끊겼습니다. 남은 코어와 축전 포탑이 우리의 마지막 방어선입니다.", StoryFocus.Turret),
                Line("정비사", "축전기는 전하를 저장했다가 필요할 때 방출하는 장치입니다. 이 포탑은 저장한 전기 에너지로 레이저를 발사합니다.", StoryFocus.Turret),
                Line("정비사", "WASD로 이동하고 마우스로 조준하세요. 왼쪽 버튼으로 발사, Shift로 달리기, Space로 점프, Ctrl로 대시합니다.", StoryFocus.Turret),
                Line("정비사", "오른쪽 전기량이 바닥나면 발사할 수 없습니다. 코어 가까이 돌아와 E를 눌러 축전기를 다시 충전하세요.", StoryFocus.Core),
                Line("관제실", "코어 체력과 포탑의 전기량은 별개입니다. 코어가 파괴되거나 당신의 체력이 0이 되면 방어는 실패합니다.", StoryFocus.Core),
                Line("관제실", "문 앞 포탈에서 슬라임이 들어옵니다. 소환 대기 중인 적까지 모두 처치해야 다음 웨이브가 시작됩니다.", StoryFocus.Portal),
                Line("정비사", "적을 처치하면 경험치를 얻습니다. 레벨이 오르면 전투가 멈추고 업그레이드를 고를 수 있습니다. 같은 스킬을 다시 고르면 기본 효과의 절반이 추가됩니다.", StoryFocus.Turret),
                Line("관제실", "위쪽 막대에서 당신과 마지막으로 공격한 적의 체력을 확인하세요. 충전과 전투를 번갈아 하며 코어를 지켜 주세요. 방어를 시작합니다!", StoryFocus.Turret)
            };
            EditorUtility.SetDirty(story); return story;
        }
        private static StoryLine Line(string speaker, string text, StoryFocus focus) => new StoryLine { speaker = speaker, text = text, focus = focus };
        private static T Asset<T>(string path) where T : ScriptableObject { var asset = AssetDatabase.LoadAssetAtPath<T>(path); if (asset == null) { asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); } return asset; }
        private static void Folder(string path) { if (AssetDatabase.IsValidFolder(path)) return; var parent = Path.GetDirectoryName(path).Replace('\\', '/'); Folder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path)); }
        private static T Add<T>(GameObject obj) where T : Component => obj.GetComponent<T>() ?? Undo.AddComponent<T>(obj);
        private static void Set(UnityEngine.Object obj, string field, UnityEngine.Object value) { var s = new SerializedObject(obj); s.FindProperty(field).objectReferenceValue = value; s.ApplyModifiedPropertiesWithoutUndo(); }
        private static void SetString(UnityEngine.Object obj, string field, string value) { var s = new SerializedObject(obj); s.FindProperty(field).stringValue = value; s.ApplyModifiedPropertiesWithoutUndo(); }
        private static void SetBool(UnityEngine.Object obj, string field, bool value) { var s = new SerializedObject(obj); s.FindProperty(field).boolValue = value; s.ApplyModifiedPropertiesWithoutUndo(); }
        private static void SetArray(UnityEngine.Object obj, string field, UnityEngine.Object[] values) { var s = new SerializedObject(obj); var array = s.FindProperty(field); array.arraySize = values.Length; for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i]; s.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(button.onClick, i);
            UnityEventTools.AddPersistentListener(button.onClick, action);
        }
    }
}
