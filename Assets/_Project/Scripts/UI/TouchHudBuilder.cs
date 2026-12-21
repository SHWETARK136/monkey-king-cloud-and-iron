using MonkeyKing.Core;
using MonkeyKing.Player;
using MonkeyKing.Progression;
using MonkeyKing.Services;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MonkeyKing.UI
{
    /// <summary>
    /// Builds a crisp, zero-reference landscape touch HUD at runtime:
    /// - Health, Focus pips (3), Spirit gauge, Gourd charges
    /// - Left-thumb virtual joystick & Right-thumb action arc
    /// - Non-intrusive top-right drawer for Settings, Accessibility, Sign-In,
    ///   Ethical Shop (with confirmation gate), Restore Purchases, and Pilgrim's Codex
    /// </summary>
    public class TouchHudBuilder : MonoBehaviour
    {
        private WukongController _player;
        private TouchInputRouter _input;
        private IAuthService _auth;
        private IBillingService _billing;
        private ICloudSaveService _cloud;
        private SaveManager _save;

        private Font _font;
        private RectTransform _safeRoot;
        private Image _hpFill;
        private Image _spiritFill;
        private Image[] _focusPips;
        private Text _gourdText;
        private Text _bannerText;
        private float _bannerTimer;

        private GameObject _menuPanel;
        private GameObject _confirmPanel;
        private Text _confirmLabel;
        private Text _authStatusText;
        private Text _shopStatusText;
        private string _pendingConfirmProductId;
        private bool _leftHanded;

        private RectTransform _joystickRoot;
        private RectTransform _actionArcRoot;

        public void Initialize(
            WukongController player,
            TouchInputRouter input,
            IAuthService auth,
            IBillingService billing,
            ICloudSaveService cloud,
            SaveManager save)
        {
            _player = player;
            _input = input;
            _auth = auth;
            _billing = billing;
            _cloud = cloud;
            _save = save;
            _leftHanded = _save != null && _save.Data.accessibility.leftHandedLayout;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 22);

            EnsureEventSystem();
            BuildCanvas();
            ApplyHandedness();
            RefreshHud();

            if (_player != null)
            {
                _player.OnHudChanged += RefreshHud;
                _player.OnFeedbackBanner += ShowBanner;
            }
            if (_auth != null) _auth.OnAuthStateChanged += _ => RefreshMenuStatus();
            if (_billing != null)
            {
                _billing.OnOrderStatus += HandleOrderStatus;
                _billing.OnCatalogUpdated += RefreshMenuStatus;
            }
        }

        private void OnDestroy()
        {
            if (_player != null)
            {
                _player.OnHudChanged -= RefreshHud;
                _player.OnFeedbackBanner -= ShowBanner;
            }
            if (_billing != null)
            {
                _billing.OnOrderStatus -= HandleOrderStatus;
                _billing.OnCatalogUpdated -= RefreshMenuStatus;
            }
        }

        private void Update()
        {
            if (_bannerTimer > 0f && _bannerText != null)
            {
                _bannerTimer -= Time.deltaTime;
                if (_bannerTimer <= 0f) _bannerText.text = string.Empty;
            }
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("LandscapeTouchHUD");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            _safeRoot = safeGo.GetComponent<RectTransform>();
            safeGo.AddComponent<SafeAreaFitter>();

            BuildTopLeftStatus();
            BuildTopRightButtons();
            BuildCenterBanner();
            BuildLeftJoystick();
            BuildRightActionArc();
            BuildMenuDrawer();
            BuildConfirmModal();
        }

        private void BuildTopLeftStatus()
        {
            var panel = CreateRect("StatusPanel", _safeRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -28f), new Vector2(460f, 130f));
            panel.pivot = new Vector2(0f, 1f);

            var hpBg = CreateImage("HpBg", panel, new Color(0.08f, 0.08f, 0.1f, 0.78f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -12f), new Vector2(400f, 30f));
            hpBg.rectTransform.pivot = new Vector2(0f, 1f);
            _hpFill = CreateImage("HpFill", hpBg.rectTransform, new Color(0.82f, 0.24f, 0.2f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _hpFill.type = Image.Type.Filled;
            _hpFill.fillMethod = Image.FillMethod.Horizontal;

            var spBg = CreateImage("SpiritBg", panel, new Color(0.08f, 0.08f, 0.1f, 0.78f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -50f), new Vector2(320f, 20f));
            spBg.rectTransform.pivot = new Vector2(0f, 1f);
            _spiritFill = CreateImage("SpiritFill", spBg.rectTransform, new Color(0.24f, 0.78f, 0.68f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _spiritFill.type = Image.Type.Filled;
            _spiritFill.fillMethod = Image.FillMethod.Horizontal;

            _focusPips = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var pip = CreateImage($"FocusPip_{i}", panel, new Color(1f, 0.8f, 0.2f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(i * 44f, -84f), new Vector2(34f, 24f));
                pip.rectTransform.pivot = new Vector2(0f, 1f);
                _focusPips[i] = pip;
            }

            _gourdText = CreateText("GourdText", panel, "Gourd: 3/3", 24, TextAnchor.MiddleLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -82f), new Vector2(220f, 30f));
            _gourdText.rectTransform.pivot = new Vector2(0f, 1f);
        }

        private void BuildTopRightButtons()
        {
            var menuBtn = CreateActionButton("MenuBtn", _safeRoot, "Menu / Store", new Vector2(1f, 1f), new Vector2(-36f, -28f), new Vector2(220f, 66f), new Color(0.15f, 0.16f, 0.22f, 0.86f));
            menuBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            menuBtn.onClick.AddListener(ToggleMenuDrawer);
        }

        private void BuildCenterBanner()
        {
            _bannerText = CreateText("FeedbackBanner", _safeRoot, string.Empty, 34, TextAnchor.MiddleCenter,
                new Color(1f, 0.9f, 0.45f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(960f, 64f));
            _bannerText.rectTransform.pivot = new Vector2(0.5f, 1f);
        }

        private void BuildLeftJoystick()
        {
            _joystickRoot = CreateRect("JoystickRoot", _safeRoot, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(180f, 175f), new Vector2(260f, 260f));
            var bg = CreateImage("JoystickBg", _joystickRoot, new Color(1f, 1f, 1f, 0.16f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 220f));
            var handle = CreateImage("JoystickHandle", bg.rectTransform, new Color(0.95f, 0.78f, 0.28f, 0.72f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92f, 92f));

            var joy = _joystickRoot.gameObject.AddComponent<VirtualJoystick>();
            joy.inputRouter = _input;
            joy.background = bg.rectTransform;
            joy.handle = handle.rectTransform;
        }

        private void BuildRightActionArc()
        {
            _actionArcRoot = CreateRect("ActionArcRoot", _safeRoot, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-230f, 210f), new Vector2(420f, 360f));

            // Light attack (supports hold-to-prepare deflect)
            var lightBtn = CreateActionButton("LightBtn", _actionArcRoot, "STRIKE", new Vector2(0.5f, 0.5f), new Vector2(70f, -20f), new Vector2(165f, 165f), new Color(0.84f, 0.54f, 0.14f, 0.9f));
            var hold = lightBtn.gameObject.AddComponent<HoldConfirmButton>();
            hold.onDown = () => _input?.TriggerLightDown();
            hold.onUp = () => _input?.TriggerLightUp();

            // Heavy / Size-Shift Ruyi Jingu Bang
            var heavyBtn = CreateActionButton("HeavyBtn", _actionArcRoot, "EXTEND", new Vector2(0.5f, 0.5f), new Vector2(10f, 125f), new Vector2(128f, 108f), new Color(0.75f, 0.22f, 0.16f, 0.9f));
            heavyBtn.onClick.AddListener(() => _input?.TriggerHeavy());

            // Cloud Dodge
            var dodgeBtn = CreateActionButton("DodgeBtn", _actionArcRoot, "CLOUD", new Vector2(0.5f, 0.5f), new Vector2(-88f, -105f), new Vector2(128f, 102f), new Color(0.18f, 0.52f, 0.78f, 0.9f));
            dodgeBtn.onClick.AddListener(() => _input?.TriggerDodge());

            // 72 Bian Transformation
            var formBtn = CreateActionButton("FormBtn", _actionArcRoot, "FORM", new Vector2(0.5f, 0.5f), new Vector2(-105f, 16f), new Vector2(122f, 92f), new Color(0.18f, 0.65f, 0.55f, 0.9f));
            formBtn.onClick.AddListener(() => _input?.TriggerTransform());

            // Huoyan Jinjing Golden Eye
            var eyeBtn = CreateActionButton("EyeBtn", _actionArcRoot, "EYE", new Vector2(0.5f, 0.5f), new Vector2(-120f, 122f), new Vector2(104f, 78f), new Color(0.68f, 0.34f, 0.78f, 0.9f));
            eyeBtn.onClick.AddListener(() => _input?.TriggerGoldenEye());

            // Gourd Heal
            var healBtn = CreateActionButton("HealBtn", _actionArcRoot, "GOURD", new Vector2(0.5f, 0.5f), new Vector2(88f, -138f), new Vector2(124f, 70f), new Color(0.28f, 0.62f, 0.28f, 0.9f));
            healBtn.onClick.AddListener(() => _input?.TriggerHeal());

            // Companion Assist
            var assistBtn = CreateActionButton("AssistBtn", _actionArcRoot, "BAJIE", new Vector2(0.5f, 0.5f), new Vector2(130f, 125f), new Vector2(100f, 72f), new Color(0.48f, 0.36f, 0.24f, 0.9f));
            assistBtn.onClick.AddListener(() => _input?.TriggerCompanion());
        }

        private void BuildMenuDrawer()
        {
            _menuPanel = CreateImage("MenuDrawer", _safeRoot, new Color(0.08f, 0.09f, 0.13f, 0.94f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1220f, 780f)).gameObject;

            CreateText("MenuTitle", _menuPanel.GetComponent<RectTransform>(),
                "Sun Wukong — Pause, Accessibility, Play Games & Ethical Store", 32, TextAnchor.MiddleCenter,
                new Color(1f, 0.85f, 0.3f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(1100f, 54f));

            _authStatusText = CreateText("AuthStatus", _menuPanel.GetComponent<RectTransform>(),
                "Account: Guest (Offline)", 24, TextAnchor.MiddleLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -118f), new Vector2(640f, 40f));
            _authStatusText.rectTransform.pivot = new Vector2(0f, 0.5f);

            var signInBtn = CreateActionButton("SignInBtn", _menuPanel.GetComponent<RectTransform>(),
                "Sign in with Google", new Vector2(1f, 1f), new Vector2(-210f, -118f), new Vector2(300f, 58f), new Color(0.18f, 0.45f, 0.82f, 1f));
            signInBtn.onClick.AddListener(() => _auth?.SignInManually());

            var syncBtn = CreateActionButton("SyncCloudBtn", _menuPanel.GetComponent<RectTransform>(),
                "Sync Cloud Save", new Vector2(0f, 1f), new Vector2(210f, -186f), new Vector2(280f, 56f), new Color(0.24f, 0.56f, 0.52f, 1f));
            syncBtn.onClick.AddListener(() =>
            {
                if (_cloud == null || _save == null) return;
                _cloud.SaveCloudSave(GameConfig.CloudSaveFilename, _save.ExportJson(), "Pilgrimage Auto-Sync", ok =>
                {
                    ShowBanner(ok ? "Cloud save synced!" : "Offline / sign in to sync");
                });
            });

            var handBtn = CreateActionButton("FlipHandBtn", _menuPanel.GetComponent<RectTransform>(),
                "Flip Left/Right Controls", new Vector2(0f, 1f), new Vector2(530f, -186f), new Vector2(310f, 56f), new Color(0.32f, 0.34f, 0.44f, 1f));
            handBtn.onClick.AddListener(() =>
            {
                _leftHanded = !_leftHanded;
                if (_save != null)
                {
                    _save.Data.accessibility.leftHandedLayout = _leftHanded;
                    _save.SaveLocal();
                }
                ApplyHandedness();
                ShowBanner(_leftHanded ? "Left-handed layout active" : "Default layout active");
            });

            var storyBtn = CreateActionButton("StoryDiffBtn", _menuPanel.GetComponent<RectTransform>(),
                "Toggle Difficulty", new Vector2(0f, 1f), new Vector2(870f, -186f), new Vector2(280f, 56f), new Color(0.38f, 0.28f, 0.42f, 1f));
            storyBtn.onClick.AddListener(() =>
            {
                if (_player == null) return;
                int next = ((int)_player.difficultyMode + 1) % 3;
                _player.difficultyMode = (DifficultyMode)next;
                ShowBanner($"Difficulty: {_player.difficultyMode}");
            });

            // Optional Ethical Store section (NO P2W, NO loot boxes, confirmation gate required)
            CreateText("ShopHeader", _menuPanel.GetComponent<RectTransform>(),
                "Merchant Stall — Optional Non-P2W Unlocks & Cosmetics (Prices from Google Play)",
                24, TextAnchor.MiddleLeft, new Color(0.95f, 0.85f, 0.55f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -268f), new Vector2(1060f, 40f))
                .rectTransform.pivot = new Vector2(0f, 0.5f);

            var fullStoryBtn = CreateActionButton("BuyFullStory", _menuPanel.GetComponent<RectTransform>(),
                "Unlock Full Story (Ch. 2-5)", new Vector2(0.5f, 0.5f), new Vector2(-340f, 35f), new Vector2(330f, 92f), new Color(0.68f, 0.42f, 0.14f, 1f));
            fullStoryBtn.onClick.AddListener(() => PromptPurchaseConfirm(GameConfig.ProductUnlockFullStory, "Full Pilgrimage (Ch. 2-5)"));

            var cosBtn1 = CreateActionButton("BuyAutumnInk", _menuPanel.GetComponent<RectTransform>(),
                "Autumn Ink Mantle (Cosmetic)", new Vector2(0.5f, 0.5f), new Vector2(20f, 35f), new Vector2(330f, 92f), new Color(0.45f, 0.3f, 0.26f, 1f));
            cosBtn1.onClick.AddListener(() => PromptPurchaseConfirm(GameConfig.ProductCosmeticAutumnInk, "Autumn Ink Mantle (Cosmetic)"));

            var cosBtn2 = CreateActionButton("BuyGoldenLotus", _menuPanel.GetComponent<RectTransform>(),
                "Golden Lotus Trail (Cosmetic)", new Vector2(0.5f, 0.5f), new Vector2(380f, 35f), new Vector2(330f, 92f), new Color(0.52f, 0.46f, 0.18f, 1f));
            cosBtn2.onClick.AddListener(() => PromptPurchaseConfirm(GameConfig.ProductCosmeticGoldenLotus, "Golden Lotus Trail (Cosmetic)"));

            var restoreBtn = CreateActionButton("RestoreBtn", _menuPanel.GetComponent<RectTransform>(),
                "Restore Purchases", new Vector2(0.5f, 0.5f), new Vector2(-240f, -86f), new Vector2(310f, 58f), new Color(0.24f, 0.46f, 0.32f, 1f));
            restoreBtn.onClick.AddListener(() => _billing?.RestorePurchases());

            var respawnBtn = CreateActionButton("RespawnBtn", _menuPanel.GetComponent<RectTransform>(),
                "Respawn at Shrine", new Vector2(0.5f, 0.5f), new Vector2(180f, -86f), new Vector2(310f, 58f), new Color(0.48f, 0.22f, 0.22f, 1f));
            respawnBtn.onClick.AddListener(() =>
            {
                _player?.RespawnAtShrine();
                ToggleMenuDrawer();
            });

            _shopStatusText = CreateText("ShopStatus", _menuPanel.GetComponent<RectTransform>(),
                string.Empty, 22, TextAnchor.MiddleCenter, new Color(0.85f, 0.92f, 0.96f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -152f), new Vector2(1060f, 44f));

            // Canon vs Original note right inside the codex footer
            CreateText("CodexFooter", _menuPanel.GetComponent<RectTransform>(),
                "[Canon] Stone origin, Subhuti, Ruyi Jingu Bang, Havoc in Heaven, 500-yr mountain, pilgrimage.  |  " +
                "[Original] Trial arenas, curated playable 72 Bian subset, Gourd tuning, ink-echo challenges.",
                20, TextAnchor.MiddleCenter, new Color(0.75f, 0.78f, 0.84f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(1100f, 64f));

            var closeBtn = CreateActionButton("CloseMenuBtn", _menuPanel.GetComponent<RectTransform>(),
                "Resume Game", new Vector2(0.5f, 0f), new Vector2(0f, 54f), new Vector2(280f, 62f), new Color(0.22f, 0.26f, 0.34f, 1f));
            closeBtn.onClick.AddListener(ToggleMenuDrawer);

            _menuPanel.SetActive(false);
        }

        private void BuildConfirmModal()
        {
            _confirmPanel = CreateImage("ConfirmPurchaseModal", _safeRoot, new Color(0.05f, 0.06f, 0.09f, 0.97f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 340f)).gameObject;

            _confirmLabel = CreateText("ConfirmLabel", _confirmPanel.GetComponent<RectTransform>(),
                string.Empty, 28, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), Vector2.zero, new Vector2(680f, 130f));

            var okBtn = CreateActionButton("ConfirmOk", _confirmPanel.GetComponent<RectTransform>(),
                "Proceed to Google Play", new Vector2(0.5f, 0.2f), new Vector2(-155f, 0f), new Vector2(280f, 64f), new Color(0.18f, 0.58f, 0.32f, 1f));
            okBtn.onClick.AddListener(() =>
            {
                string id = _pendingConfirmProductId;
                _confirmPanel.SetActive(false);
                if (!string.IsNullOrEmpty(id)) _billing?.PurchaseProduct(id);
            });

            var cancelBtn = CreateActionButton("ConfirmCancel", _confirmPanel.GetComponent<RectTransform>(),
                "Cancel", new Vector2(0.5f, 0.2f), new Vector2(175f, 0f), new Vector2(210f, 64f), new Color(0.44f, 0.22f, 0.22f, 1f));
            cancelBtn.onClick.AddListener(() =>
            {
                _pendingConfirmProductId = null;
                _confirmPanel.SetActive(false);
            });

            _confirmPanel.SetActive(false);
        }

        private void PromptPurchaseConfirm(string productId, string label)
        {
            _pendingConfirmProductId = productId;
            if (_billing != null && _billing.IsEntitled(productId))
            {
                _shopStatusText.text = $"{label} is already unlocked.";
                return;
            }
            _confirmLabel.text = $"Open Google Play to purchase:\n{label}\n\n(No combat stats — optional unlock/cosmetic)";
            _confirmPanel.SetActive(true);
        }

        private void HandleOrderStatus(StoreOrderStatus status, string productId, string message)
        {
            if (_shopStatusText != null) _shopStatusText.text = message;
            if (!string.IsNullOrEmpty(message)) ShowBanner(message);
        }

        private void ToggleMenuDrawer()
        {
            bool open = !_menuPanel.activeSelf;
            _menuPanel.SetActive(open);
            Time.timeScale = open ? 0f : 1f;
            if (open) RefreshMenuStatus();
        }

        private void ApplyHandedness()
        {
            if (_joystickRoot == null || _actionArcRoot == null) return;
            if (_leftHanded)
            {
                _joystickRoot.anchorMin = _joystickRoot.anchorMax = new Vector2(1f, 0f);
                _joystickRoot.anchoredPosition = new Vector2(-180f, 175f);
                _actionArcRoot.anchorMin = _actionArcRoot.anchorMax = new Vector2(0f, 0f);
                _actionArcRoot.anchoredPosition = new Vector2(230f, 210f);
            }
            else
            {
                _joystickRoot.anchorMin = _joystickRoot.anchorMax = new Vector2(0f, 0f);
                _joystickRoot.anchoredPosition = new Vector2(180f, 175f);
                _actionArcRoot.anchorMin = _actionArcRoot.anchorMax = new Vector2(1f, 0f);
                _actionArcRoot.anchoredPosition = new Vector2(-230f, 210f);
            }
        }

        private void RefreshHud()
        {
            if (_player == null) return;
            if (_hpFill != null) _hpFill.fillAmount = Mathf.Clamp01(_player.currentHealth / Mathf.Max(1f, _player.maxHealth));
            if (_spiritFill != null) _spiritFill.fillAmount = Mathf.Clamp01(_player.currentSpirit / Mathf.Max(1f, _player.maxSpirit));
            if (_focusPips != null)
            {
                for (int i = 0; i < _focusPips.Length; i++)
                {
                    _focusPips[i].color = i < _player.focusPips
                        ? new Color(1f, 0.82f, 0.16f, 1f)
                        : new Color(0.25f, 0.25f, 0.28f, 0.65f);
                }
            }
            if (_gourdText != null) _gourdText.text = $"Gourd: {_player.gourdCharges}/{_player.maxGourdCharges}";
        }

        private void RefreshMenuStatus()
        {
            if (_authStatusText != null && _auth != null)
            {
                _authStatusText.text = $"Account: {_auth.DisplayStatus}";
            }
        }

        public void ShowBanner(string message)
        {
            if (_bannerText == null) return;
            _bannerText.text = message;
            _bannerTimer = 2.4f;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Image CreateImage(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var rt = CreateRect(name, parent, anchorMin, anchorMax, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private Text CreateText(string name, Transform parent, string text, int fontSize, TextAnchor align, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var rt = CreateRect(name, parent, anchorMin, anchorMax, pos, size);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = _font;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = color;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private Button CreateActionButton(string name, Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor)
        {
            var img = CreateImage(name, parent, bgColor, anchor, anchor, pos, size);
            var btn = img.gameObject.AddComponent<Button>();
            CreateText("Label", img.rectTransform, label, 22, TextAnchor.MiddleCenter, Color.white,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return btn;
        }
    }
}
