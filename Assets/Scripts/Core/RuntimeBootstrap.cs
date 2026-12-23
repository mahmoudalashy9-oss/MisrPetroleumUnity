using System;
using System.Collections.Generic;
using UnityEngine;
using MisrPetroleum.Player;
using MisrPetroleum.Gameplay;
using MisrPetroleum.UI;

namespace MisrPetroleum.Core
{
    /// <summary>
    /// يقوم بتجهيز مشهد محطة مصر للبترول بالكامل وقت التشغيل:
    /// يحمّل الـ 16 مجسم من Assets/Resources/Models/ ويضبط الحجم والارتفاع والاتجاه تلقائيًا،
    /// ولو أي مجسم ناقص يضع بديلًا مؤقتًا بنفس المقاس من غير ما اللعبة تقع.
    /// </summary>
    public class RuntimeBootstrap : MonoBehaviour
    {
        private const string ModelsResourcePath = "Models/";

        [Serializable]
        private struct ModelPlacement
        {
            public string ModelName;
            public string DisplayName;
            public Vector3 Position;
            public float YawDegrees;
            public float TargetSize;      // الطول أو الارتفاع المستهدف بالمتر
            public bool ScaleByHeight;    // true للمباني/الشخصيات/الطلمبات، false للعربيات
            public Vector3 FallbackScale; // مقاس البديل المؤقت لو المجسم ناقص
            public Color FallbackColor;   // لون البديل المؤقت
            public bool IsVehicle;        // لوضعها في مسار السيارات
        }

        private Transform _worldRoot;
        private Transform _buildingsRoot;
        private Transform _vehiclesRoot;

        // قائمة التحقق السريعة بأسماء الـ 16 مجسم
        public static readonly string[] AllRequiredModelNames =
        {
            "worker_player",
            "canopy",
            "price_totem",
            "pump_92",
            "kiosk_market",
            "car_wash",
            "mobil1_shop",
            "tuktuk",
            "dabbaba",
            "taxi",
            "microbus",
            "heavy_truck",
            "loader",
            "excavator",
            "motorcycle",
            "tanker_truck"
        };

        private void Start()
        {
            EnsureGameManager();
            SetupEnvironment();

            _worldRoot = new GameObject("MisrPetroleumWorld").transform;
            _buildingsRoot = new GameObject("StationBuildings").transform;
            _buildingsRoot.SetParent(_worldRoot);
            _vehiclesRoot = new GameObject("StationVehiclesShowcase").transform;
            _vehiclesRoot.SetParent(_worldRoot);

            BuildGroundAndLanes();
            SpawnPlayer();
            SpawnStationStructures();
            SpawnVehicles();

            AttachGameplaySystems();
            LogMissingModelsSummary();
        }

        private void EnsureGameManager()
        {
            if (GameManager.Instance == null)
            {
                var gm = new GameObject("GameManager");
                gm.AddComponent<GameManager>();
            }
        }

        private void SetupEnvironment()
        {
            // إضاءة دافية ناعمة تشبه ألعاب المحاكاة على Google Play
            RenderSettings.ambientLight = new Color(0.76f, 0.78f, 0.82f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.84f, 0.89f, 0.94f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 120f;

            if (FindObjectOfType<Light>() == null)
            {
                var sunGo = new GameObject("DirectionalSun");
                var sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.15f;
                sun.color = new Color(1.0f, 0.95f, 0.86f);
                sun.shadows = LightShadows.Soft;
                sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            }
        }

        private void BuildGroundAndLanes()
        {
            // أرضية خرسانية واسعة
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "ConcreteForecourt";
            ground.transform.SetParent(_worldRoot);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(10f, 1f, 8f); // 100m x 80m
            SetMaterialColor(ground, new Color(0.56f, 0.59f, 0.63f));

            // الطريق السريع أمام المحطة
            GameObject road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "MainHighway";
            road.transform.SetParent(_worldRoot);
            road.transform.position = new Vector3(0f, 0.01f, -20f);
            road.transform.localScale = new Vector3(100f, 0.02f, 10f);
            SetMaterialColor(road, new Color(0.20f, 0.22f, 0.25f));

            // جزيرة خرسانية تحت طلمبة ٩٢ الأساسية
            GameObject island1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            island1.name = "PumpIsland_1";
            island1.transform.SetParent(_buildingsRoot);
            island1.transform.position = new Vector3(-3f, 0.10f, -2f);
            island1.transform.localScale = new Vector3(4.2f, 0.20f, 1.8f);
            SetMaterialColor(island1, new Color(0.75f, 0.77f, 0.79f));

            // جزيرة خرسانية للطلمبة الثانية
            GameObject island2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            island2.name = "PumpIsland_2";
            island2.transform.SetParent(_buildingsRoot);
            island2.transform.position = new Vector3(5f, 0.10f, -2f);
            island2.transform.localScale = new Vector3(4.2f, 0.20f, 1.8f);
            SetMaterialColor(island2, new Color(0.75f, 0.77f, 0.79f));
        }

        private void SpawnPlayer()
        {
            Vector3 spawnPos = new Vector3(-6f, 0f, -5.5f);
            GameObject player = CreateModelInstance(
                modelName: "worker_player",
                displayName: "StationAttendant",
                position: spawnPos,
                yawDegrees: 0f,
                targetSize: 1.82f,
                scaleByHeight: true,
                fallbackScale: new Vector3(0.65f, 1.82f, 0.55f),
                fallbackColor: new Color(0.11f, 0.38f, 0.76f),
                parent: _worldRoot,
                isCapsuleFallback: true
            );

            // إضافة CharacterController لضمان حركة العامل بالمفاتيح أو عصا التحكم
            if (player.GetComponent<CharacterController>() == null)
            {
                var cc = player.AddComponent<CharacterController>();
                cc.height = 1.82f;
                cc.radius = 0.38f;
                cc.center = new Vector3(0f, 0.91f, 0f);
                cc.stepOffset = 0.3f;
            }

            if (player.GetComponent<PlayerController>() == null)
            {
                player.AddComponent<PlayerController>();
            }

            // ربط الكاميرا المائلة لمتابعة العامل من غير حجب الرؤية بالمظلة
            if (Camera.main != null)
            {
                var follow = Camera.main.GetComponent<StationCameraFollow>();
                if (follow == null)
                {
                    follow = Camera.main.gameObject.AddComponent<StationCameraFollow>();
                }
                follow.Target = player.transform;
                follow.Offset = new Vector3(0f, 18f, -18f);
                follow.SmoothSpeed = 6f;
            }
        }

        private void SpawnStationStructures()
        {
            var structures = new[]
            {
                // مظلة المحطة الرئيسية (فوق الجزر بحيث ما تحجبش الكاميرا)
                new ModelPlacement
                {
                    ModelName = "canopy",
                    DisplayName = "MisrCanopy",
                    Position = new Vector3(1f, 0f, -2f),
                    YawDegrees = 0f,
                    TargetSize = 6.2f,
                    ScaleByHeight = true,
                    FallbackScale = new Vector3(16f, 0.6f, 9f),
                    FallbackColor = new Color(0.08f, 0.22f, 0.49f)
                },
                // يافطة الأسعار العمودية عند المدخل (92 - 80 - غاز - سولار)
                new ModelPlacement
                {
                    ModelName = "price_totem",
                    DisplayName = "PriceTotemSign",
                    Position = new Vector3(-13.5f, 0f, -12.5f),
                    YawDegrees = 15f,
                    TargetSize = 6.0f,
                    ScaleByHeight = true,
                    FallbackScale = new Vector3(1.8f, 6.0f, 0.6f),
                    FallbackColor = new Color(0.95f, 0.77f, 0.14f)
                },
                // طلمبة بنزين ٩٢ الأساسية على الجزيرة الأولى
                new ModelPlacement
                {
                    ModelName = "pump_92",
                    DisplayName = "Pump_92_Main",
                    Position = new Vector3(-3f, 0.20f, -2f),
                    YawDegrees = 0f,
                    TargetSize = 2.15f,
                    ScaleByHeight = true,
                    FallbackScale = new Vector3(1.1f, 2.15f, 0.75f),
                    FallbackColor = new Color(0.84f, 0.18f, 0.18f)
                },
                // الماركت والكشك في الخلفية
                new ModelPlacement
                {
                    ModelName = "kiosk_market",
                    DisplayName = "MisrMarketKiosk",
                    Position = new Vector3(1f, 0f, 11.5f),
                    YawDegrees = 180f,
                    TargetSize = 4.2f,
                    ScaleByHeight = true,
                    FallbackScale = new Vector3(9.0f, 4.2f, 5.5f),
                    FallbackColor = new Color(0.92f, 0.94f, 0.97f)
                },
                // مغسلة السيارات (يمين المحطة - مرحلة 5)
                new ModelPlacement
                {
                    ModelName = "car_wash",
                    DisplayName = "CarWashBuilding",
                    Position = new Vector3(16.5f, 0f, 9f),
                    YawDegrees = -90f,
                    TargetSize = 4.5f,
                    ScaleByHeight = true,
                    FallbackScale = new Vector3(8.5f, 4.5f, 7.5f),
                    FallbackColor = new Color(0.14f, 0.45f, 0.80f)
                },
                // محل موبيل ١ الأبيض للزيوت والفلاتر (يسار المحطة - مرحلة 6)
                new ModelPlacement
                {
                    ModelName = "mobil1_shop",
                    DisplayName = "Mobil1Showroom",
                    Position = new Vector3(-15.5f, 0f, 9.5f),
                    YawDegrees = 90f,
                    TargetSize = 4.2f,
                    ScaleByHeight = true,
                    FallbackScale = new Vector3(8.5f, 4.2f, 6.0f),
                    FallbackColor = new Color(0.96f, 0.96f, 0.98f)
                }
            };

            foreach (var s in structures)
            {
                var go = CreateModelInstance(
                    s.ModelName,
                    s.DisplayName,
                    s.Position,
                    s.YawDegrees,
                    s.TargetSize,
                    s.ScaleByHeight,
                    s.FallbackScale,
                    s.FallbackColor,
                    _buildingsRoot,
                    false
                );

                // لو بديل المظلة المؤقت اتنشأ، ارفعه على ارتفاع 5.2م عشان ما يسدش الأرض
                if (s.ModelName == "canopy" && go.CompareTag("Untagged") && go.GetComponentInChildren<MeshFilter>() != null && go.name.EndsWith("_Placeholder"))
                {
                    go.transform.position = new Vector3(s.Position.x, 5.2f, s.Position.z);
                }
            }
        }

        private void SpawnVehicles()
        {
            // توزيع العربيات بأحجام واقعية نسبية لبعضها (أطوال حقيقية بالمتر)
            var vehicles = new[]
            {
                // حارة البنزين (الملاكي والتاكسي والتوك توك والموتوسيكل)
                new ModelPlacement { ModelName = "motorcycle",   DisplayName = "Vehicle_Motorcycle",  Position = new Vector3(-3.0f, 0f, -5.2f),  YawDegrees = 90f,  TargetSize = 2.0f,  ScaleByHeight = false, FallbackScale = new Vector3(0.7f, 1.2f, 2.0f),  FallbackColor = new Color(0.82f, 0.15f, 0.15f), IsVehicle = true },
                new ModelPlacement { ModelName = "tuktuk",       DisplayName = "Vehicle_TukTuk",      Position = new Vector3(-3.0f, 0f, -8.5f),  YawDegrees = 90f,  TargetSize = 2.7f,  ScaleByHeight = false, FallbackScale = new Vector3(1.3f, 1.8f, 2.7f),  FallbackColor = new Color(0.12f, 0.12f, 0.14f), IsVehicle = true },
                new ModelPlacement { ModelName = "taxi",         DisplayName = "Vehicle_CairoTaxi",   Position = new Vector3(5.0f, 0f, -5.6f),   YawDegrees = 90f,  TargetSize = 4.5f,  ScaleByHeight = false, FallbackScale = new Vector3(1.8f, 1.5f, 4.5f),  FallbackColor = new Color(0.95f, 0.95f, 0.95f), IsVehicle = true },
                new ModelPlacement { ModelName = "microbus",     DisplayName = "Vehicle_Microbus",    Position = new Vector3(5.0f, 0f, -10.0f),  YawDegrees = 90f,  TargetSize = 5.2f,  ScaleByHeight = false, FallbackScale = new Vector3(1.9f, 2.2f, 5.2f),  FallbackColor = new Color(0.88f, 0.91f, 0.96f), IsVehicle = true },

                // حارة السولار والشاحنات (الدبابة والنقل الثقيل واللودر والحفار)
                new ModelPlacement { ModelName = "dabbaba",      DisplayName = "Vehicle_Dabbaba",     Position = new Vector3(12.5f, 0f, -6.0f),  YawDegrees = 90f,  TargetSize = 5.1f,  ScaleByHeight = false, FallbackScale = new Vector3(1.9f, 2.1f, 5.1f),  FallbackColor = new Color(0.18f, 0.42f, 0.72f), IsVehicle = true },
                new ModelPlacement { ModelName = "heavy_truck",  DisplayName = "Vehicle_HeavyTruck",  Position = new Vector3(19.5f, 0f, -13.5f), YawDegrees = 90f,  TargetSize = 9.0f,  ScaleByHeight = false, FallbackScale = new Vector3(2.5f, 3.3f, 9.0f),  FallbackColor = new Color(0.16f, 0.46f, 0.78f), IsVehicle = true },
                new ModelPlacement { ModelName = "loader",       DisplayName = "Vehicle_Loader",      Position = new Vector3(23.0f, 0f, -2.5f),  YawDegrees = -90f, TargetSize = 6.8f,  ScaleByHeight = false, FallbackScale = new Vector3(2.6f, 3.1f, 6.8f),  FallbackColor = new Color(0.95f, 0.72f, 0.12f), IsVehicle = true },
                new ModelPlacement { ModelName = "excavator",    DisplayName = "Vehicle_Excavator",   Position = new Vector3(25.0f, 0f, 4.5f),   YawDegrees = -90f, TargetSize = 7.8f,  ScaleByHeight = false, FallbackScale = new Vector3(2.7f, 3.4f, 7.8f),  FallbackColor = new Color(0.92f, 0.68f, 0.10f), IsVehicle = true },

                // عربية صهريج مصر للبترول عند منطقة التفريغ
                new ModelPlacement { ModelName = "tanker_truck", DisplayName = "Vehicle_TankerTruck", Position = new Vector3(-21.0f, 0f, -4.5f), YawDegrees = 90f,  TargetSize = 13.5f, ScaleByHeight = false, FallbackScale = new Vector3(2.6f, 3.5f, 13.5f), FallbackColor = new Color(0.93f, 0.94f, 0.96f), IsVehicle = true }
            };

            foreach (var v in vehicles)
            {
                CreateModelInstance(
                    v.ModelName,
                    v.DisplayName,
                    v.Position,
                    v.YawDegrees,
                    v.TargetSize,
                    v.ScaleByHeight,
                    v.FallbackScale,
                    v.FallbackColor,
                    _vehiclesRoot,
                    false
                );
            }
        }

        private readonly List<string> _loadedModels = new List<string>();
        private readonly List<string> _missingModels = new List<string>();

        /// <summary>
        /// يحمّل المجسم من Resources/Models ويضبط مقاسه وأرضيته تلقائيًا، ولو غير موجود ينشئ بديلًا مؤقتًا آمنًا.
        /// </summary>
        private GameObject CreateModelInstance(
            string modelName,
            string displayName,
            Vector3 position,
            float yawDegrees,
            float targetSize,
            bool scaleByHeight,
            Vector3 fallbackScale,
            Color fallbackColor,
            Transform parent,
            bool isCapsuleFallback)
        {
            GameObject prefab = null;
            try
            {
                prefab = Resources.Load<GameObject>(ModelsResourcePath + modelName);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MisrPetroleum] تعذر تحميل المجسم '{modelName}': {ex.Message}");
            }

            if (prefab != null)
            {
                _loadedModels.Add(modelName);

                GameObject root = new GameObject(displayName);
                root.transform.SetParent(parent);
                root.transform.position = position;
                root.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);

                GameObject model = Instantiate(prefab, root.transform);
                model.name = modelName;
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;

                NormalizeAndGround(model, root.transform, targetSize, scaleByHeight);
                return root;
            }
            else
            {
                _missingModels.Add(modelName);

                GameObject fallback = GameObject.CreatePrimitive(
                    isCapsuleFallback ? PrimitiveType.Capsule : PrimitiveType.Cube
                );
                fallback.name = displayName + "_Placeholder";
                fallback.transform.SetParent(parent);
                fallback.transform.localScale = fallbackScale;
                fallback.transform.position = new Vector3(
                    position.x,
                    position.y + fallbackScale.y * 0.5f,
                    position.z
                );
                fallback.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
                SetMaterialColor(fallback, fallbackColor);

                // نشيل Collider الكبسولة للّاعب عشان CharacterController يشتغل بنعومة
                if (isCapsuleFallback)
                {
                    var col = fallback.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                }

                return fallback;
            }
        }

        /// <summary>
        /// يضبط Scale المجسم بحيث يطابق الحجم الواقعي بالمتر، ويثبت أسفله على الأرض بدقة.
        /// </summary>
        private static void NormalizeAndGround(GameObject model, Transform root, float targetSize, bool scaleByHeight)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers == null || renderers.Length == 0) return;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            float currentMetric = scaleByHeight
                ? bounds.size.y
                : Mathf.Max(bounds.size.x, bounds.size.z);

            if (currentMetric > 0.001f && targetSize > 0.01f)
            {
                float factor = targetSize / currentMetric;
                model.transform.localScale = model.transform.localScale * factor;
            }

            // إعادة حساب الـ Bounds بعد التكبير/التصغير لضبط الارتفاع على الأرض
            renderers = model.GetComponentsInChildren<Renderer>();
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            float yOffset = root.position.y - bounds.min.y;
            Vector3 centerOffset = new Vector3(
                root.position.x - bounds.center.x,
                yOffset,
                root.position.z - bounds.center.z
            );
            model.transform.position += centerOffset;
        }

        private static void SetMaterialColor(GameObject go, Color color)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer == null) return;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader != null)
            {
                var mat = new Material(shader);
                mat.color = color;
                renderer.material = mat;
            }
        }


        private void AttachGameplaySystems()
        {
            if (FindObjectOfType<StationAudio>() == null)
                new GameObject("StationAudio").AddComponent<StationAudio>();
            if (FindObjectOfType<FuelingSystem>() == null)
                new GameObject("FuelingSystem").AddComponent<FuelingSystem>();
            if (FindObjectOfType<StationUI>() == null)
                new GameObject("StationUI").AddComponent<StationUI>();
        }

        private void LogMissingModelsSummary()
        {
            Debug.Log($"[MisrPetroleum] تم تحميل {_loadedModels.Count}/{AllRequiredModelNames.Length} مجسم بنجاح.");
            if (_missingModels.Count > 0)
            {
                Debug.LogWarning("[MisrPetroleum] المجسمات الناقصة (تم وضع بدائل مؤقتة لها): " + string.Join(", ", _missingModels));
            }
        }
    }
}
