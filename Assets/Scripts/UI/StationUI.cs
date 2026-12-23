using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using MisrPetroleum.Core;
using MisrPetroleum.Player;
using MisrPetroleum.Gameplay;

namespace MisrPetroleum.UI
{
    /// <summary>
    /// واجهة موبايل احترافية لمحطة مصر للبترول مبنية بـ uGUI بالكامل بدون إضافات مدفوعة:
    /// شاشة بداية، شريط علوي، عصا تحكم، زر جري، زر «فوّل» بضغطة واحدة، وتابلت إداري 4 تابات.
    /// </summary>
    public class StationUI : MonoBehaviour
    {
        private static readonly Color Navy = new Color(0.06f, 0.16f, 0.36f, 0.96f);
        private static readonly Color Yellow = new Color(0.96f, 0.77f, 0.14f, 1f);
        private static readonly Color Red = new Color(0.84f, 0.16f, 0.16f, 1f);
        private static readonly Color Green = new Color(0.11f, 0.62f, 0.34f, 1f);
        private static readonly Color DarkPanel = new Color(0.07f, 0.10f, 0.16f, 0.95f);

        private Font _font;
        private GameObject _startScreen;
        private GameObject _tabletPanel;
        private Transform _tabletContent;
        private Text _hudCash, _hudEnergy, _hudRating, _hudTime;
        private Text _toastText;
        private float _toastTimer;
        private Button _fuelBtn;
        private Text _fuelBtnText;
        private VirtualJoystick _joystick;
        private PlayerController _playerCtrl;
        private int _activeTab = 0;

        private void Start()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                 ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            EnsureEventSystem();
            BuildCanvas();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnAnnouncement += ShowToast;
                GameManager.Instance.OnStateChanged += RefreshHUD;
            }
            RefreshHUD();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnAnnouncement -= ShowToast;
                GameManager.Instance.OnStateChanged -= RefreshHUD;
            }
        }

        private void Update()
        {
            if (_playerCtrl == null)
            {
                var p = GameObject.Find("StationAttendant");
                if (p != null) _playerCtrl = p.GetComponent<PlayerController>();
            }
            if (_playerCtrl != null && _joystick != null)
            {
                _playerCtrl.JoystickInput = _joystick.InputVector;
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && _toastText != null) _toastText.transform.parent.gameObject.SetActive(false);
            }

            // تحديث زر «فوّل» السياقي
            if (_fuelBtn != null && FuelingSystem.Instance != null)
            {
                var near = FuelingSystem.Instance.GetNearestCustomerToPlayer();
                if (near != null)
                {
                    _fuelBtn.gameObject.SetActive(true);
                    _fuelBtnText.text = $"فوّل {near.Def.ArabicName}\n{near.Liters:0} لتر • {near.TotalBill:0.##} ج.م";
                }
                else
                {
                    _fuelBtn.gameObject.SetActive(false);
                }
            }

            if (GameManager.Instance != null && _hudTime != null)
            {
                int mins = Mathf.FloorToInt(GameManager.Instance.Data.GameMinutes);
                _hudTime.text = $"يوم {GameManager.Instance.Data.Day}  {mins / 60:00}:{mins % 60:00}";
            }
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("MisrPetroleumCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            Transform root = canvasGo.transform;

            // --- الشريط العلوي ---
            var topBar = CreatePanel("TopHUD", root, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -68f), new Vector2(0f, 0f), Navy);
            _hudCash   = CreateText("Cash",   topBar, "500 ج.م",     new Vector2(0.02f, 0.1f), new Vector2(0.24f, 0.9f), 26, Yellow, TextAnchor.MiddleLeft);
            _hudEnergy = CreateText("Energy", topBar, "طاقة 50/50",  new Vector2(0.25f, 0.1f), new Vector2(0.47f, 0.9f), 22, Color.white, TextAnchor.MiddleCenter);
            _hudRating = CreateText("Rating", topBar, "★ 3.1",       new Vector2(0.48f, 0.1f), new Vector2(0.64f, 0.9f), 22, Yellow, TextAnchor.MiddleCenter);
            _hudTime   = CreateText("Time",   topBar, "يوم 1 08:00", new Vector2(0.65f, 0.1f), new Vector2(0.86f, 0.9f), 22, Color.white, TextAnchor.MiddleCenter);

            var muteBtn = CreateButton("MuteBtn", topBar, "صوت", new Vector2(0.88f, 0.15f), new Vector2(0.98f, 0.85f), new Color(0.2f, 0.28f, 0.45f), Color.white, 20, () =>
            {
                GameManager.Instance?.ToggleMute();
                StationAudio.Instance?.PlayClick();
            });

            // --- إشعارات اللعب ---
            var toast = CreatePanel("Toast", root, new Vector2(0.25f, 1f), new Vector2(0.75f, 1f), new Vector2(0f, -128f), new Vector2(0f, -78f), DarkPanel);
            _toastText = CreateText("ToastTxt", toast, "", Vector2.zero, Vector2.one, 21, Yellow, TextAnchor.MiddleCenter);
            toast.gameObject.SetActive(false);

            // --- عصا التحكم (شمال تحت) ---
            var joyBg = CreatePanel("JoystickBG", root, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(200f, 200f), new Color(1f, 1f, 1f, 0.18f));
            var joyKnob = CreatePanel("JoystickHandle", joyBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-34f, -34f), new Vector2(34f, 34f), Yellow);
            _joystick = joyBg.gameObject.AddComponent<VirtualJoystick>();
            _joystick.Background = joyBg.GetComponent<RectTransform>();
            _joystick.Handle = joyKnob.GetComponent<RectTransform>();
            _joystick.HandleRange = 54f;

            // --- زر الجري (جنب العصا) ---
            var sprintBtn = CreateButton("SprintBtn", root, "جري", new Vector2(0f, 0f), new Vector2(0f, 0f), Yellow, Navy, 22, () =>
            {
                if (_playerCtrl != null) _playerCtrl.IsSprinting = !_playerCtrl.IsSprinting;
                StationAudio.Instance?.PlayClick();
            });
            SetPixelRect(sprintBtn.GetComponent<RectTransform>(), 220f, 55f, 315f, 130f);

            // --- زر التابلت الإداري (يمين تحت) ---
            var tabletOpenBtn = CreateButton("OpenTablet", root, "التابلت الإداري", new Vector2(1f, 0f), new Vector2(1f, 0f), Navy, Yellow, 22, () =>
            {
                ToggleTablet(true);
                StationAudio.Instance?.PlayClick();
            });
            SetPixelRect(tabletOpenBtn.GetComponent<RectTransform>(), -230f, 40f, -35f, 115f);

            // --- زر «فوّل» السياقي بضغطة واحدة ---
            _fuelBtn = CreateButton("FuelBtn", root, "فوّل", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Green, Color.white, 24, () =>
            {
                FuelingSystem.Instance?.TryServeNearest();
            });
            SetPixelRect(_fuelBtn.GetComponent<RectTransform>(), -155f, 135f, 155f, 225f);
            _fuelBtnText = _fuelBtn.GetComponentInChildren<Text>();
            _fuelBtn.gameObject.SetActive(false);

            // --- أزرار اختيار نوع الوقود ---
            BuildFuelSelectorBar(root);

            // --- التابلت الإداري (4 تابات) ---
            BuildTablet(root);

            // --- شاشة البداية ---
            BuildStartScreen(root);
        }

        private void BuildFuelSelectorBar(Transform root)
        {
            var bar = CreatePanel("FuelBar", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-430f, 135f), new Vector2(-35f, 195f), DarkPanel);
            FuelType[] list = { FuelType.Gasoline92, FuelType.Gasoline95, FuelType.Gasoline80, FuelType.Diesel, FuelType.NaturalGas };
            string[] labels = { "92", "95", "80", "سولار", "غاز" };
            for (int i = 0; i < list.Length; i++)
            {
                FuelType ft = list[i];
                float x0 = i * 0.2f + 0.01f;
                float x1 = (i + 1) * 0.2f - 0.01f;
                CreateButton("F_" + labels[i], bar, labels[i], new Vector2(x0, 0.1f), new Vector2(x1, 0.9f), Navy, Yellow, 18, () =>
                {
                    if (FuelingSystem.Instance != null) FuelingSystem.Instance.SelectedFuel = ft;
                    ShowToast($"المسدس الآن على: {GameData.Fuels[ft].ArabicName}", false);
                    StationAudio.Instance?.PlayClick();
                });
            }
        }

        private void BuildTablet(Transform root)
        {
            _tabletPanel = CreatePanel("TabletPanel", root, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), Vector2.zero, Vector2.zero, DarkPanel).gameObject;
            var header = CreatePanel("Header", _tabletPanel.transform, new Vector2(0f, 0.88f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, Navy);
            CreateText("Title", header, "تابلت محطة مصر للبترول", new Vector2(0.03f, 0f), new Vector2(0.75f, 1f), 28, Yellow, TextAnchor.MiddleLeft);
            CreateButton("Close", header, "إغلاق", new Vector2(0.84f, 0.15f), new Vector2(0.97f, 0.85f), Red, Color.white, 20, () => ToggleTablet(false));

            string[] tabs = { "التطويرات والتراخيص", "الأراضي والشكل", "الوقود والخزانات", "الإعدادات" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int idx = i;
                float x0 = i * 0.25f + 0.01f;
                float x1 = (i + 1) * 0.25f - 0.01f;
                CreateButton("Tab" + i, _tabletPanel.transform, tabs[i], new Vector2(x0, 0.77f), new Vector2(x1, 0.86f), new Color(0.14f, 0.26f, 0.48f), Color.white, 19, () =>
                {
                    _activeTab = idx;
                    RebuildTabletContent();
                    StationAudio.Instance?.PlayClick();
                });
            }

            var contentBg = CreatePanel("Content", _tabletPanel.transform, new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.75f), Vector2.zero, Vector2.zero, new Color(0.09f, 0.12f, 0.20f, 0.95f));
            _tabletContent = contentBg;
            _tabletPanel.SetActive(false);
        }

        private void ToggleTablet(bool open)
        {
            if (_tabletPanel == null) return;
            _tabletPanel.SetActive(open);
            if (open) RebuildTabletContent();
        }

        private void RebuildTabletContent()
        {
            if (_tabletContent == null || GameManager.Instance == null) return;
            foreach (Transform ch in _tabletContent) Destroy(ch.gameObject);

            if (_activeTab == 0) // المراحل + التطويرات
            {
                int curStage = GameManager.Instance.GetCurrentStage();
                CreateText("StageInfo", _tabletContent, $"المرحلة الحالية: {curStage} / 7  •  الأسعار ثابتة بالترتيب التسلسلي", new Vector2(0.02f, 0.90f), new Vector2(0.98f, 0.98f), 22, Yellow, TextAnchor.MiddleLeft);

                int row = 0;
                foreach (var item in GameData.StageItems)
                {
                    if (item.StageNum > curStage + 1) continue;
                    if (row >= 6) break;
                    bool owned = GameManager.Instance.HasItem(item.Id);
                    float y1 = 0.86f - row * 0.135f;
                    float y0 = y1 - 0.115f;
                    var r = CreatePanel("Item_" + item.Id, _tabletContent, new Vector2(0.02f, y0), new Vector2(0.98f, y1), Vector2.zero, Vector2.zero, new Color(0.13f, 0.18f, 0.28f));
                    string priceTxt = item.Price == 0 ? "ببلاش" : $"{item.Price} ج.م";
                    CreateText("Lbl", r, $"م{item.StageNum} • {item.ArabicName}  ({priceTxt})", new Vector2(0.02f, 0.05f), new Vector2(0.72f, 0.95f), 20, Color.white, TextAnchor.MiddleLeft);
                    string id = item.Id;
                    CreateButton("Buy", r, owned ? "مفعل ✓" : "شراء", new Vector2(0.75f, 0.12f), new Vector2(0.97f, 0.88f), owned ? Green : Yellow, owned ? Color.white : Navy, 19, () =>
                    {
                        if (GameManager.Instance.TryBuyStageItem(id, out string msg))
                        {
                            StationAudio.Instance?.PlayUnlock();
                            RebuildTabletContent();
                        }
                        else
                        {
                            ShowToast(msg, true);
                            StationAudio.Instance?.PlayError();
                        }
                    });
                    row++;
                }
            }
            else if (_activeTab == 1) // الأراضي والشكل
            {
                CreateText("LandTxt", _tabletContent, "أراضي التطوير جاهزة ومربوطة بـ Assets/Resources/Models/\nمظلة مصر للبترول • يافطة الأسعار • الماركت • المغسلة • معرض موبيل ١", new Vector2(0.04f, 0.2f), new Vector2(0.96f, 0.85f), 24, Color.white, TextAnchor.MiddleCenter);
            }
            else if (_activeTab == 2) // الوقود والخزانات
            {
                FuelType[] types = { FuelType.Gasoline92, FuelType.Gasoline95, FuelType.Gasoline80, FuelType.Diesel, FuelType.NaturalGas };
                for (int i = 0; i < types.Length; i++)
                {
                    FuelType ft = types[i];
                    var fdef = GameData.Fuels[ft];
                    float lvl = GameManager.Instance.GetTankLevel(ft);
                    float max = GameManager.Instance.GetTankMax();
                    float y1 = 0.92f - i * 0.175f;
                    float y0 = y1 - 0.145f;
                    var r = CreatePanel("Tank_" + i, _tabletContent, new Vector2(0.02f, y0), new Vector2(0.98f, y1), Vector2.zero, Vector2.zero, new Color(0.13f, 0.18f, 0.28f));
                    CreateText("Lbl", r, $"{fdef.ArabicName} ({fdef.PricePerLiter:0.00} ج.م)  •  {lvl:0} / {max:0} لتر", new Vector2(0.02f, 0.1f), new Vector2(0.70f, 0.9f), 21, Color.white, TextAnchor.MiddleLeft);
                    CreateButton("Refill", r, "اطلب صهريج", new Vector2(0.73f, 0.14f), new Vector2(0.97f, 0.86f), Yellow, Navy, 19, () =>
                    {
                        if (GameManager.Instance.TryRefillTank(ft, out string msg))
                        {
                            StationAudio.Instance?.PlayCash();
                            RebuildTabletContent();
                        }
                        else
                        {
                            ShowToast(msg, true);
                            StationAudio.Instance?.PlayError();
                        }
                    });
                }
            }
            else if (_activeTab == 3) // الإعدادات
            {
                bool muted = GameManager.Instance.Data.Muted;
                CreateButton("MuteToggle", _tabletContent, muted ? "تشغيل الصوت" : "كتم الصوت", new Vector2(0.25f, 0.58f), new Vector2(0.75f, 0.78f), Navy, Yellow, 24, () =>
                {
                    GameManager.Instance.ToggleMute();
                    RebuildTabletContent();
                });
                CreateButton("ResetBtn", _tabletContent, "إعادة بدء من الصفر", new Vector2(0.25f, 0.28f), new Vector2(0.75f, 0.48f), Red, Color.white, 24, () =>
                {
                    GameManager.Instance.ResetFromScratch();
                    ShowToast("تمت إعادة اللعبة من البداية!", false);
                    RebuildTabletContent();
                });
            }
        }

        private void BuildStartScreen(Transform root)
        {
            _startScreen = CreatePanel("StartScreen", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Navy).gameObject;
            CreateText("LogoTitle", _startScreen.transform, "محطة مصر للبترول", new Vector2(0.1f, 0.62f), new Vector2(0.9f, 0.82f), 54, Yellow, TextAnchor.MiddleCenter);
            CreateText("Sub", _startScreen.transform, "MISR PETROLEUM STATION  •  v1.0.0", new Vector2(0.15f, 0.52f), new Vector2(0.85f, 0.62f), 26, Color.white, TextAnchor.MiddleCenter);
            CreateButton("PlayBtn", _startScreen.transform, "ابدأ اللعب", new Vector2(0.32f, 0.28f), new Vector2(0.68f, 0.43f), Yellow, Navy, 32, () =>
            {
                _startScreen.SetActive(false);
                StationAudio.Instance?.PlayUnlock();
            });
        }

        private void RefreshHUD()
        {
            if (GameManager.Instance == null) return;
            var d = GameManager.Instance.Data;
            if (_hudCash != null)   _hudCash.text   = $"{d.Cash:0.##} ج.م";
            if (_hudEnergy != null) _hudEnergy.text = $"طاقة {d.Energy:0}/{d.MaxEnergy:0}";
            if (_hudRating != null) _hudRating.text = $"★ {d.Rating:0.0}";
        }

        private void ShowToast(string msg, bool isWarning)
        {
            if (_toastText == null) return;
            _toastText.text = msg;
            _toastText.color = isWarning ? new Color(1f, 0.48f, 0.42f) : Yellow;
            _toastText.transform.parent.gameObject.SetActive(true);
            _toastTimer = 3.2f;
        }

        private RectTransform CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        private Text CreateText(string name, Transform parent, string text, Vector2 anchorMin, Vector2 anchorMax, int size, Color color, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return t;
        }

        private Button CreateButton(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Color bg, Color fg, int size, UnityEngine.Events.UnityAction onClick)
        {
            var rt = CreatePanel(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero, bg);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            CreateText("Text", rt, label, Vector2.zero, Vector2.one, size, fg, TextAnchor.MiddleCenter);
            return btn;
        }

        private static void SetPixelRect(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(right, top);
        }
    }
}
