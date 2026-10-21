using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.UI;
using ProjectOverlook.Combat.Weapons;
using WorkFolder.SUH._Scripts.Enemies;
using WorkFolder.SUH._Scripts.Enemies.FSM;
using WorkFolder.SUH._Scripts.Enemies.FSM.SlimeState;
using WorkFolder.SUH._Scripts.HealthSystem;
using WorkFolder.SUH._Scripts.Player;
using WorkFolder.SUH._Scripts.UserInterface;
using WorkFolder.SUH._Scripts.UserInterface.Died;

namespace WorkFolder.SUH.Editor
{
    public static class CombatValidation
    {
        private const string Output = "Assets/WorkFolder/SUH/.Validation~";
        [MenuItem("SUH/Validate MainScene Combat")]
        public static void Validate()
        {
            Directory.CreateDirectory(Output);
            var scene = EditorSceneManager.OpenPreviewScene("Assets/09.Scenes/MainScene.unity");
            try
            {
                var objects = scene.GetRootGameObjects();
                var player = objects.SelectMany(o => o.GetComponentsInChildren<PlayerHealth>(true)).Single();
                var slime = objects.SelectMany(o => o.GetComponentsInChildren<SlimeEnemy>(true)).Single();
                var core = objects.SelectMany(o => o.GetComponentsInChildren<CoreHealth>(true)).Single();
                var weapon = player.GetComponentInChildren<PlayerWeaponDamage>(true);
                var energy = player.GetComponentInChildren<LaserEnergy>(true);
                var hud = objects.SelectMany(o => o.GetComponentsInChildren<CombatHUD>(true)).Single();
                Require(weapon != null && energy != null, "Weapon damage and separate laser energy");
                Require(new SerializedObject(weapon).FindProperty("firePoint").objectReferenceValue != null, "Muzzle reference");
                var slimeFields = new SerializedObject(slime);
                Require(slimeFields.FindProperty("player").objectReferenceValue == player, "Slime player reference");
                Require(slimeFields.FindProperty("core").objectReferenceValue == core, "Slime core reference");
                Invoke(player, "Awake"); Invoke(core, "Awake"); Invoke(slime, "Awake"); Invoke(energy, "Awake");
                var enemyHealth = slime.GetComponent<EnemyHealth>();
                Invoke(enemyHealth, "Awake");
                Require(slime._stateMachine.StateDictionary.Count == 4, "Four FSM states");
                slime._stateMachine.ChangeState(0);
                Require(slime._stateMachine.CurrentState is SlimeMoveToCoreState, "Core movement entry");
                player.transform.position = core.transform.position + Vector3.right * 10000;
                Physics.SyncTransforms();
                Require(!slime.SelectPlayer(), "Unprovoked player outside detection range");
                enemyHealth.TakeDamage(1, player.gameObject);
                Require(slime.IsProvoked && slime._stateMachine.CurrentState is SlimeChasePlayerState, "Player damage interrupts core movement");
                Require(slime.SelectPlayer(true) && slime.Target == player, "Provoked chase ignores distance");
                slime._stateMachine.ChangeState(2);
                var attackState = slime._stateMachine.CurrentState;
                enemyHealth.TakeDamage(1, player.gameObject);
                Require(slime._stateMachine.CurrentState == attackState, "Repeated hits do not restart attack windup");
                var terminal = new TerminalProbe(slime, slime._stateMachine);
                slime._stateMachine.AddState(100, terminal);
                slime._stateMachine.ChangeState(100);
                slime._stateMachine.ChangeState(0, true);
                Require(slime._stateMachine.CurrentState == terminal, "Terminal state cannot be forced alive");

                // Drive the successful-shot callback; blocked shots must be rejected by the emitter gate.
                for (int i = 0; i < 50; i++) Invoke(energy, "OnFired", (object)null);
                Require(energy.CurrentEnergy == 0 && !energy.CanShoot && !energy.GetComponent<WeaponFireEmitter>().CanFire, "Empty gauge blocks firing");
                Require(!energy.TryRecharge(), "Charging from far away rejected");
                player.transform.position = core.transform.position + Vector3.right * 3;
                Physics.SyncTransforms();
                Require(energy.TryRecharge() && energy.CurrentEnergy == energy.MaxEnergy && energy.GetComponent<WeaponFireEmitter>().CanFire, "E charging at live core restores shooting");
                int coreBefore = core.CurrentHp;
                Invoke(energy, "OnFired", (object)null);
                Require(core.CurrentHp == coreBefore, "Laser gauge is independent of core HP");
                var hudFields = new SerializedObject(hud);
                var coreFill = (Image)hudFields.FindProperty("coreFill").objectReferenceValue;
                var laserFill = (Image)hudFields.FindProperty("laserFill").objectReferenceValue;
                Require(coreFill != laserFill && coreFill.fillMethod == Image.FillMethod.Horizontal && laserFill.fillMethod == Image.FillMethod.Vertical, "Separate HUD fill directions");
                Invoke(hud, "OnEnable"); Invoke(hud, "Start");
                core.TakeDamage(30);
                Require(Mathf.Approximately(coreFill.fillAmount, (float)core.CurrentHp / core.MaxHp), "Main core gauge follows HP");
                Invoke(energy, "OnFired", (object)null);
                Require(Mathf.Approximately(laserFill.fillAmount, (float)energy.CurrentEnergy / energy.MaxEnergy), "Laser gauge follows energy");
                Invoke(hud, "OnDisable");

                var renderer = slime.GetComponentInChildren<SpriteRenderer>(true);
                Require(renderer.GetComponent<Animator>().runtimeAnimatorController != null, "Slime Animator controller");
                foreach (string name in new[] { "Walk", "Attack", "Hit" })
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/WorkFolder/SUH/_Animations/SlimeMonster/Slime" + name + ".anim");
                    Require(clip != null, name + " animation exists");
                    var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                    var frames = AnimationUtility.GetObjectReferenceCurve(clip, bindings.Single());
                    Require(frames.Select(f => f.value).Distinct().Count() == 6, name + " has all six sheet frames");
                    clip.SampleAnimation(renderer.gameObject, 0);
                    Require(renderer.sprite == frames[0].value, name + " first frame samples correctly");
                }
                var buttons = objects.SelectMany(o => o.GetComponentsInChildren<Button>(true)).ToArray();
                CheckButton(buttons.Single(b => b.name == "Return Button"), "Restart");
                CheckButton(buttons.Single(b => b.name == "Lobby Button"), "ReturnToLobby");
                Require(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/WorkFolder/SUH/_Scenes/Lobby.unity") != null, "Lobby scene exists");
                int coreDeaths = 0;
                core.Died += () => coreDeaths++;
                core.HealthChanged += (hp, max) => core.TakeDamage(int.MaxValue);
                core.TakeDamage(1);
                Require(coreDeaths == 1 && core.CurrentHp == 0 && !energy.TryRecharge(), "Core dies once; destroyed core cannot recharge");
                int deaths = 0;
                player.Died += () => deaths++;
                player.TakeDamage(-10); Require(player.CurrentHp == 100, "Negative damage ignored");
                player.TakeDamage(25); Require(player.CurrentHp == 75, "Damage subtracts HP");
                player.Heal(int.MaxValue); Require(player.CurrentHp == 100, "Healing clamps without overflow");
                player.TakeDamage(int.MaxValue); player.TakeDamage(10); player.Heal(100);
                Require(player.CurrentHp == 0 && deaths == 1, "Single death and no resurrection by healing");
                Require(!slime.SelectPlayer(true) && !slime.IsProvoked, "Dead player clears provocation");
                Require(!player.GetComponent<RobotMovement>().enabled, "Dead player movement disabled");
                var collapse = player.GetComponent<PlayerDeathIK>();
                typeof(PlayerDeathIK).GetField("elapsed", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(collapse, 2f);
                Invoke(collapse, "Update"); Invoke(collapse, "LateUpdate");
                Require(player.GetComponentsInChildren<TwoBoneIKConstraint>(true).All(l => l.weight == 0), "Death releases leg IK");
                File.WriteAllText(Output + "/result.txt", "PASS: persistent damage aggro, attack continuity, terminal FSM, energy exhaustion/fire gate, near/far/dead-core recharge, independent HUD gauges, six-frame walk/attack/hit animations, both navigation callbacks, health/death/IK regressions.\nPreview-scene validation; manual visual Play Mode review remains separate.\n");
                Debug.Log("SUH combat validation passed.");
            }
            catch (Exception exception)
            { File.WriteAllText(Output + "/result.txt", "FAIL: " + exception); Debug.LogException(exception); }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        private static void CheckButton(Button button, string method)
        {
            Require(Enumerable.Range(0, button.onClick.GetPersistentEventCount()).Any(i => button.onClick.GetPersistentMethodName(i) == method && button.onClick.GetPersistentTarget(i) is Died), method + " button callback");
        }
        private static void Require(bool value, string message)
        { if (!value) throw new InvalidOperationException(message); }
        private static void Invoke(object instance, string method, params object[] args)
        { instance.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(instance, args); }
        private sealed class TerminalProbe : EnemyState
        {
            public TerminalProbe(AbstractEnemy owner, EnemyStateMachine machine) : base(owner, machine, 0) { }
            public override bool IsTerminal => true;
        }
    }
}
