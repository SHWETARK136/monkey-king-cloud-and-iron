using MonkeyKing.AI;
using MonkeyKing.CameraSystem;
using MonkeyKing.Player;
using MonkeyKing.Progression;
using MonkeyKing.Services;
using MonkeyKing.UI;
using UnityEngine;

namespace MonkeyKing.Core
{
    /// <summary>
    /// Automatic zero-wiring entry point.
    /// Forces Landscape mode, initializes Save / Play Games v2 / Billing services,
    /// spawns the Chapter 1 graybox arena with Sun Wukong, Ruyi Jingu Bang, and 3 demo enemies
    /// (including 1 illusion revealed by Golden Eye), and builds the safe-area touch HUD.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        public bool autoBuildPlayableArena = true;

        private SaveManager _save;
        private IAuthService _auth;
        private ICloudSaveService _cloud;
        private IBillingService _billing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureBootstrapExists()
        {
            if (FindFirstObjectByType<GameBootstrap>() != null) return;
            var go = new GameObject("GameBootstrap");
            go.AddComponent<GameBootstrap>();
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            GameConfig.EnforceLandscapeOrientation();
            InitializeServices();

            if (autoBuildPlayableArena && FindFirstObjectByType<WukongController>() == null)
            {
                BuildGrayboxChapter1();
            }
        }

        private void InitializeServices()
        {
            ServiceRegistry.Clear();
            _save = new SaveManager();
            _auth = new PgsAuthService();
            _cloud = new PgsCloudSaveService(_auth);
            _billing = new PlayBillingService(_save);

            ServiceRegistry.Register(_save);
            ServiceRegistry.Register(_auth);
            ServiceRegistry.Register(_cloud);
            ServiceRegistry.Register(_billing);

            _billing.Initialize();
            _auth.CheckAutomaticSignIn();
        }

        private void BuildGrayboxChapter1()
        {
            // Ground arena (Flower-Fruit Mountain courtyard placeholder)
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "ArenaFloor";
            floor.transform.localScale = new Vector3(4.5f, 1f, 3.2f);
            SetColor(floor, new Color(0.24f, 0.36f, 0.25f));

            // Decorative vermilion shrine pillars for landscape depth perception
            SpawnPillar(new Vector3(-11f, 2.5f, 9f));
            SpawnPillar(new Vector3(11f, 2.5f, 9f));
            SpawnPillar(new Vector3(-11f, 2.5f, -7f));
            SpawnPillar(new Vector3(11f, 2.5f, -7f));

            // Key sunlight
            if (FindFirstObjectByType<Light>() == null)
            {
                var lightGo = new GameObject("SunLight");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.2f;
                light.color = new Color(1f, 0.95f, 0.84f);
                lightGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            }

            // Input router
            var inputGo = new GameObject("TouchInputRouter");
            inputGo.transform.SetParent(transform, false);
            var inputRouter = inputGo.AddComponent<TouchInputRouter>();

            // Sun Wukong player
            var wukongGo = new GameObject("SunWukong");
            wukongGo.transform.position = new Vector3(0f, 0.05f, 0f);
            var cc = wukongGo.AddComponent<CharacterController>();
            cc.height = 1.85f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 0.95f, 0f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "WukongBody";
            body.transform.SetParent(wukongGo.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            Destroy(body.GetComponent<Collider>());
            var bodyRend = body.GetComponent<Renderer>();
            bodyRend.material.color = new Color(0.88f, 0.62f, 0.18f);

            // Ruyi Jingu Bang staff pivot & mesh
            var pivot = new GameObject("StaffPivot");
            pivot.transform.SetParent(wukongGo.transform, false);
            pivot.transform.localPosition = new Vector3(0.45f, 1.05f, 0.35f);

            var staff = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            staff.name = "RuyiJinguBang";
            staff.transform.SetParent(pivot.transform, false);
            staff.transform.localPosition = new Vector3(0f, 0f, 0.4f);
            staff.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            staff.transform.localScale = new Vector3(0.14f, 1.35f, 0.14f);
            Destroy(staff.GetComponent<Collider>());
            SetColor(staff, new Color(0.95f, 0.22f, 0.16f));

            // Dynamic Landscape Camera
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("MainCamera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.56f, 0.72f, 0.80f);
            var actionCam = cam.GetComponent<DynamicActionCamera>() ?? cam.gameObject.AddComponent<DynamicActionCamera>();
            actionCam.target = wukongGo.transform;

            var player = wukongGo.AddComponent<WukongController>();
            player.inputRouter = inputRouter;
            player.cameraTransform = cam.transform;
            player.staffPivot = pivot.transform;
            player.staffMesh = staff.transform;
            player.bodyRenderer = bodyRend;
            player.difficultyMode = (DifficultyMode)_save.Data.accessibility.difficultyMode;

            // Spawn 3 demo enemies (1 illusion to test Huoyan Jinjing Golden Eye)
            SpawnEnemy("Mountain Imp", new Vector3(-4.5f, 0f, 6.2f), player.transform, false, new Color(0.62f, 0.24f, 0.24f));
            SpawnEnemy("Chaos Bandit", new Vector3(4.5f, 0f, 6.5f), player.transform, false, new Color(0.52f, 0.20f, 0.28f));
            SpawnEnemy("Illusion Spirit", new Vector3(0f, 0f, 8.2f), player.transform, true, new Color(0.45f, 0.36f, 0.42f));

            // Build Landscape Touch HUD
            var hudGo = new GameObject("HudBuilder");
            hudGo.transform.SetParent(transform, false);
            var hud = hudGo.AddComponent<TouchHudBuilder>();
            hud.Initialize(player, inputRouter, _auth, _billing, _cloud, _save);
            hud.ShowBanner("Monkey King: Cloud & Iron — Landscape Ready");
        }

        private static void SpawnPillar(Vector3 pos)
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "ShrinePillar";
            pillar.transform.position = pos;
            pillar.transform.localScale = new Vector3(0.85f, 2.5f, 0.85f);
            SetColor(pillar, new Color(0.68f, 0.16f, 0.14f));
        }

        private static void SpawnEnemy(string label, Vector3 pos, Transform target, bool illusion, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = label;
            go.transform.position = pos + Vector3.up * 0.95f;
            var rend = go.GetComponent<Renderer>();
            rend.material.color = color;

            var ai = go.AddComponent<EnemyController>();
            ai.enemyName = label;
            ai.bodyRenderer = rend;
            ai.playerTarget = target;
            ai.isIllusion = illusion;
        }

        private static void SetColor(GameObject go, Color c)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.material.color = c;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                _save?.SaveLocal();
            }
        }
    }
}
