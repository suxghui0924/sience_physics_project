using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WorkFolder.SUH._Scripts.Enemies;
using WorkFolder.SUH._Scripts.HealthSystem;

namespace WorkFolder.SUH.Editor
{
    [InitializeOnLoad]
    public static class SlimeNavigationValidation
    {
        private const string Folder = "Assets/WorkFolder/SUH/.Validation~/";
        static SlimeNavigationValidation() { EditorApplication.update += Tick; }
        private static void Tick()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                !File.Exists(Folder + "navigation-test.request")) return;
            File.Delete(Folder + "navigation-test.request");
            Validate();
        }
        [MenuItem("SUH/Validate Slime Ground Navigation")]
        public static void Validate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Directory.CreateDirectory(Folder);
            try
            {
                CheckRoute(true);
                CheckRoute(false);
                CheckRampCrest();
                CheckCoreAttack();
                File.WriteAllText(Folder + "navigation-test-result.txt",
                    "PASS: real collider NavMesh routes around a central hole, supported hop segments reach the target, " +
                    "embedded target collider projects onto the floor, double speed is preserved on clear ground, " +
                    "disconnected target stops at the reachable bank, residual edge momentum is blocked, and absent ground refuses a hop. " +
                    "Ramp crests remain traversable. Core attacks hit its exposed surface once per windup, ignore fellow enemies, and respect walls.\n");
            }
            catch (Exception e)
            {
                File.WriteAllText(Folder + "navigation-test-result.txt", "FAIL: " + e);
                Debug.LogException(e);
            }
        }
        private static void CheckRoute(bool bridge)
        {
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                Floor(new Vector3(-23, -1, 0), new Vector3(34, 2, 80));
                Floor(new Vector3(23, -1, 0), new Vector3(34, 2, 80));
                if (bridge)
                {
                    Floor(new Vector3(0, -1, 23), new Vector3(12, 2, 34));
                    Floor(new Vector3(0, -1, -23), new Vector3(12, 2, 34));
                }
                var actor = new GameObject("Navigation probe", typeof(Rigidbody), typeof(CapsuleCollider));
                actor.transform.position = new Vector3(-20, 1, 0);
                var capsule = actor.GetComponent<CapsuleCollider>(); capsule.radius = 0.5f; capsule.height = 2;
                var body = actor.GetComponent<Rigidbody>(); body.useGravity = false;
                var target = new GameObject("Target").transform; target.position = new Vector3(20, 0, 0);
                Physics.SyncTransforms();
                var navigation = actor.AddComponent<SlimeGroundNavigation>();
                navigation.Initialize();
                var jump = new Vector2(24, 3);
                Check(navigation.TryGetHop(target, jump, out var first), "Path exists to target or reachable bank");
                if (bridge) Check(Mathf.Abs(first.z) > 0.1f, "Route turns around hole instead of chasing straight through it");
                float flight = 2f * jump.y / -Physics.gravity.y + 0.2f;
                for (int i = 0; i < 100; i++)
                {
                    if (!navigation.TryGetHop(target, jump, out var velocity)) break;
                    actor.transform.position += new Vector3(velocity.x, 0, velocity.z) * flight;
                    Physics.SyncTransforms();
                    Vector3 position = actor.transform.position;
                    Check(!(Mathf.Abs(position.x) < 6 && (!bridge || Mathf.Abs(position.z) < 6)), "Hop never enters unsupported hole");
                }
                if (bridge) Check(Vector3.Distance(actor.transform.position, target.position + Vector3.up) < 0.5f, $"Detour reaches target (stopped at {actor.transform.position}, target {target.position})");
                else Check(actor.transform.position.x < -6 && !navigation.TryGetHop(target, jump, out _), "Disconnected floor stops at safe bank");
                actor.transform.position = new Vector3(-7, 1, 0);
                body.linearVelocity = Vector3.right * 10;
                Physics.SyncTransforms();
                navigation.ConstrainMotion();
                Check(Mathf.Abs(body.linearVelocity.x) < 0.001f, "Edge guard removes unsafe residual velocity");
                actor.transform.position = new Vector3(0, 1, 0);
                Physics.SyncTransforms();
                Check(!navigation.TryGetHop(target, jump, out _), "Missing ground cannot start a hop");
                if (bridge)
                {
                    // MainScene's core collider extends below the raised arena floor.
                    // Project from its top instead of casting farther from underground.
                    actor.transform.position = new Vector3(-20, 1, 20);
                    var embedded = new GameObject("Embedded core", typeof(CapsuleCollider));
                    embedded.transform.position = new Vector3(20, -0.78f, 20);
                    embedded.transform.localScale = Vector3.one * 2;
                    var coreCollider = embedded.GetComponent<CapsuleCollider>();
                    coreCollider.radius = 3.6f; coreCollider.height = 1; coreCollider.isTrigger = true;
                    Physics.SyncTransforms();
                    Check(navigation.TryGetHop(embedded.transform, new Vector2(12, 3), out var original), "Embedded target has reachable ground");
                    Check(navigation.TryGetHop(embedded.transform, jump, out var faster), "Double-speed hop is supported");
                    float originalSpeed = Vector3.ProjectOnPlane(original, Vector3.up).magnitude;
                    float fasterSpeed = Vector3.ProjectOnPlane(faster, Vector3.up).magnitude;
                    Check(Mathf.Abs(fasterSpeed - originalSpeed * 2) < 0.01f && faster.y == original.y, "Horizontal speed doubles while jump height stays unchanged");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }
        private static void Floor(Vector3 position, Vector3 size)
        {
            var floor = new GameObject("Static floor", typeof(BoxCollider));
            floor.transform.position = position;
            floor.GetComponent<BoxCollider>().size = size;
        }
        private static void CheckRampCrest()
        {
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var surface = new Mesh();
            try
            {
                surface.vertices = new[] {
                    new Vector3(-20, 0, -10), new Vector3(-20, 0, 10),
                    new Vector3(0, 0, -10), new Vector3(0, 0, 10),
                    new Vector3(10, 4, -10), new Vector3(10, 4, 10),
                    new Vector3(30, 4, -10), new Vector3(30, 4, 10) };
                surface.triangles = new[] { 0, 1, 2, 1, 3, 2, 2, 3, 4, 3, 5, 4, 4, 5, 6, 5, 7, 6 };
                surface.RecalculateNormals(); surface.RecalculateBounds();
                new GameObject("Ramp into platform", typeof(MeshCollider)).GetComponent<MeshCollider>().sharedMesh = surface;
                var actor = new GameObject("Crest probe", typeof(Rigidbody), typeof(CapsuleCollider));
                actor.transform.position = new Vector3(6, 3.9f, 0);
                var capsule = actor.GetComponent<CapsuleCollider>(); capsule.radius = 1.5f; capsule.height = 3;
                var target = new GameObject("Platform target").transform;
                target.position = new Vector3(22, 4, 0);
                Physics.SyncTransforms();
                var navigation = actor.AddComponent<SlimeGroundNavigation>();
                Check(navigation.TryGetHop(target, new Vector2(24, 3), out var hop) && hop.x > 0,
                    "A hop across the ramp crest uses the actual floor height");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                UnityEngine.Object.DestroyImmediate(surface);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }
        private static void CheckCoreAttack()
        {
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                Floor(new Vector3(0, -1, 0), new Vector3(100, 2, 100));
                var coreObject = new GameObject("Embedded core", typeof(CapsuleCollider), typeof(CoreHealth));
                coreObject.transform.position = new Vector3(0, -0.78f, 0);
                coreObject.transform.localScale = Vector3.one * 2;
                var coreCollider = coreObject.GetComponent<CapsuleCollider>();
                coreCollider.radius = 3.6f; coreCollider.height = 1; coreCollider.isTrigger = true;
                var core = coreObject.GetComponent<CoreHealth>();
                var healthFields = new SerializedObject(core);
                healthFields.FindProperty("currentHp").intValue = core.MaxHp;
                healthFields.ApplyModifiedPropertiesWithoutUndo();
                var actor = new GameObject("Attacker", typeof(Rigidbody), typeof(CapsuleCollider));
                actor.transform.position = new Vector3(-12, 4.44f, 0);
                var capsule = actor.GetComponent<CapsuleCollider>();
                capsule.radius = 4.44f; capsule.height = 7.56f;
                Physics.SyncTransforms();
                var slime = actor.AddComponent<SlimeEnemy>();
                typeof(SlimeEnemy).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(slime, null);
                var fields = new SerializedObject(slime);
                fields.FindProperty("core").objectReferenceValue = core;
                fields.ApplyModifiedPropertiesWithoutUndo();
                slime.SelectCore();
                Check(slime.InAttackRange(), "Exposed core surface is reachable despite its underground centre");
                var wall = new GameObject("Blocking wall", typeof(BoxCollider));
                wall.transform.position = new Vector3(-9, 3, 0);
                wall.GetComponent<BoxCollider>().size = new Vector3(0.2f, 8, 6);
                Physics.SyncTransforms();
                int before = core.CurrentHp;
                Check(!slime.InAttackRange(), "Wall blocks attack entry so pursuit can continue");
                slime.DealAttackDamage();
                Check(core.CurrentHp == before, "Wall prevents damage");
                UnityEngine.Object.DestroyImmediate(wall);
                var crowd = new GameObject("Fellow slime", typeof(CapsuleCollider), typeof(EnemyHealth));
                crowd.transform.position = new Vector3(-9, 3, 0);
                crowd.GetComponent<CapsuleCollider>().radius = 0.8f;
                Physics.SyncTransforms();
                Check(slime.InAttackRange(), "Fellow enemies do not obstruct melee attacks");
                slime._stateMachine.ChangeState(2);
                var attack = slime._stateMachine.CurrentState;
                attack.GetType().GetField("enteredAt", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .SetValue(attack, Time.time - slime.AttackWindup - 0.01f);
                attack.Update(); attack.Update();
                Check(core.CurrentHp == before - slime.Damage, "Attack windup damages the core exactly once");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }
        private static void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
