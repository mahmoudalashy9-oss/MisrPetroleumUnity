using System.Collections.Generic;
using UnityEngine;
using MisrPetroleum.Core;

namespace MisrPetroleum.Gameplay
{
    public class ActiveCustomer
    {
        public VehicleDef Def;
        public GameObject Go;
        public Vector3 WaitPosition;
        public float Liters;
        public FuelType DesiredFuel;
        public int Tip;
        public float Patience;
        public float MaxPatience;
        public bool Shouted;
        public bool AutoFueling;
        public float TotalBill => Mathf.Round((Liters * GameData.Fuels[DesiredFuel].PricePerLiter + Tip) * 100f) / 100f;
    }

    /// <summary>
    /// يدير طابور العربيات، قاعدة الوقود الصارمة، التموين بضغطة واحدة،
    /// الصبر وصياح الزباين بالعامية المصرية، ودخل العمال التلقائي المعلن.
    /// </summary>
    public class FuelingSystem : MonoBehaviour
    {
        public static FuelingSystem Instance { get; private set; }

        public FuelType SelectedFuel = FuelType.Gasoline92;
        public float ServeProximity = 6.5f; // نقطة قرب واسعة ومريحة حول العربية

        private readonly List<ActiveCustomer> _customers = new List<ActiveCustomer>();
        private Transform _player;
        private float _spawnTimer = 1.5f;
        private float _workerIncomeTimer = 0f;
        private float _autoFuelTimer = 0f;

        private readonly Vector3[] _laneSlots =
        {
            new Vector3(-3.0f, 0f, -5.0f),
            new Vector3(5.0f,  0f, -5.0f),
            new Vector3(12.5f, 0f, -5.6f),
            new Vector3(19.5f, 0f, -7.2f)
        };

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            var p = GameObject.Find("StationAttendant");
            if (p != null) _player = p.transform;
            SpawnCustomer();
        }

        private void Update()
        {
            if (GameManager.Instance == null) return;
            if (_player == null)
            {
                var p = GameObject.Find("StationAttendant");
                if (p != null) _player = p.transform;
            }

            // توليد زباين حسب حجم المحطة
            int maxCustomers = GameManager.Instance.HasItem("lane_pump2") ? 2 : 1;
            if (GameManager.Instance.HasItem("lic_diesel")) maxCustomers = 3;
            if (GameManager.Instance.HasItem("truck_lane")) maxCustomers = 4;

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f && _customers.Count < maxCustomers)
            {
                SpawnCustomer();
                _spawnTimer = Random.Range(4.5f, 7.5f);
            }

            // عداد صبر الزباين
            for (int i = _customers.Count - 1; i >= 0; i--)
            {
                var c = _customers[i];
                c.Patience -= Time.deltaTime;
                if (!c.Shouted && c.Patience < c.MaxPatience * 0.35f)
                {
                    c.Shouted = true;
                    string shout = GameData.ImpatientShouts[Random.Range(0, GameData.ImpatientShouts.Length)];
                    GameManager.Instance.Announce($"{c.Def.ArabicName}: «{shout}»", true);
                }
                if (c.Patience <= 0f)
                {
                    GameManager.Instance.Announce($"زبون {c.Def.ArabicName} مشي من الانتظار!", true);
                    GameManager.Instance.Data.Rating = Mathf.Max(1.0f, GameManager.Instance.Data.Rating - 0.08f);
                    if (c.Go != null) Destroy(c.Go);
                    _customers.RemoveAt(i);
                }
            }

            // العامل كريم أحمد بيموّن أوتوماتيك لما تشتريه في المرحلة 2
            if (GameManager.Instance.HasItem("w_karim") && _customers.Count > 0)
            {
                _autoFuelTimer += Time.deltaTime;
                float interval = GameManager.Instance.HasUpgrade("u_training") ? 4.8f : 7.0f;
                if (_autoFuelTimer >= interval)
                {
                    _autoFuelTimer = 0f;
                    var target = _customers[0];
                    if (GameManager.Instance.GetTankLevel(target.DesiredFuel) >= target.Liters)
                    {
                        CompleteFueling(target, true, "كريم أحمد");
                    }
                }
            }

            // دخل دوري معلن من العمال التانيين
            _workerIncomeTimer += Time.deltaTime;
            if (_workerIncomeTimer >= 18f)
            {
                _workerIncomeTimer = 0f;
                float passive = 0f;
                if (GameManager.Instance.HasItem("w_youssef")) passive += 35f;
                if (GameManager.Instance.HasItem("w_hossam"))  passive += 20f;
                if (GameManager.Instance.HasItem("w_tarek"))   passive += 55f;
                if (GameManager.Instance.HasItem("w_mohamed")) passive += 75f;
                if (GameManager.Instance.HasItem("w_hassan"))  passive += 85f;
                if (passive > 0f)
                {
                    if (GameManager.Instance.HasUpgrade("u_promo")) passive *= 1.25f;
                    GameManager.Instance.AddCash(Mathf.Round(passive), "دخل العمال والمحطة");
                    StationAudio.Instance?.PlayCash();
                }
            }
        }

        public ActiveCustomer GetNearestCustomerToPlayer()
        {
            if (_player == null || _customers.Count == 0) return null;
            ActiveCustomer best = null;
            float bestDist = ServeProximity;
            foreach (var c in _customers)
            {
                if (c.Go == null) continue;
                float d = Vector3.Distance(_player.position, c.Go.transform.position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = c;
                }
            }
            return best;
        }

        public void TryServeNearest()
        {
            var c = GetNearestCustomerToPlayer();
            if (c == null)
            {
                GameManager.Instance.Announce("قرّب من العربية عشان تموّنها", true);
                StationAudio.Instance?.PlayError();
                return;
            }

            // قاعدة الوقود الصارمة: رفض بدون أي خصم
            if (!GameData.ValidateFuelForVehicle(SelectedFuel, c.Def, out string reject))
            {
                GameManager.Instance.Announce(reject, true);
                StationAudio.Instance?.PlayError();
                return;
            }

            // التحقق من وجود الوقود في الخزان
            if (GameManager.Instance.GetTankLevel(SelectedFuel) < c.Liters)
            {
                GameManager.Instance.Announce($"خزان {GameData.Fuels[SelectedFuel].ArabicName} فاضي! اطلب صهريج.", true);
                StationAudio.Instance?.PlayError();
                return;
            }

            CompleteFueling(c, false, "تموين يدوي");
        }

        private void CompleteFueling(ActiveCustomer c, bool auto, string source)
        {
            float bill = c.TotalBill;
            GameManager.Instance.ConsumeFuel(c.DesiredFuel, c.Liters);
            GameManager.Instance.Data.FueledCount++;
            GameManager.Instance.Data.Energy = Mathf.Max(0f, GameManager.Instance.Data.Energy - (auto ? 0f : 1.5f));
            GameManager.Instance.AddCash(bill, $"{source} • {c.Def.ArabicName}");

            string thanks = GameData.ThanksPhrases[Random.Range(0, GameData.ThanksPhrases.Length)];
            GameManager.Instance.Announce($"«{thanks}» (+{bill:0.##} ج.م)", false);
            StationAudio.Instance?.PlayFuel();
            StationAudio.Instance?.PlayCash();

            if (c.Go != null) Destroy(c.Go);
            _customers.Remove(c);
        }

        private void SpawnCustomer()
        {
            // اختيار عربية تناسب التراخيص المفتوحة
            var pool = new List<VehicleDef>();
            bool dieselOpen = GameManager.Instance.HasItem("lic_diesel");
            bool gasOpen    = GameManager.Instance.HasItem("lic_gas");

            foreach (var v in GameData.Vehicles)
            {
                if (v.RequiredFuel == FuelFamily.Diesel && !dieselOpen) continue;
                if (v.RequiredFuel == FuelFamily.NaturalGas && !gasOpen) continue;
                pool.Add(v);
            }
            if (pool.Count == 0) return;

            var def = pool[Random.Range(0, pool.Count)];
            FuelType desired = PickFuelFor(def);

            // اختيار خانة فاضية
            Vector3 pos = _laneSlots[_customers.Count % _laneSlots.Length];
            string modelName = MapVehicleToModelName(def.Id);
            GameObject prefab = Resources.Load<GameObject>("Models/" + modelName);

            GameObject go;
            if (prefab != null)
            {
                go = new GameObject("Customer_" + def.Id);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                var m = Instantiate(prefab, go.transform);
                m.transform.localPosition = Vector3.zero;
                m.transform.localRotation = Quaternion.identity;
                NormalizeLength(m, go.transform, def.Length);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Customer_" + def.Id + "_Placeholder";
                go.transform.localScale = new Vector3(def.Width, def.Height, def.Length);
                go.transform.position = new Vector3(pos.x, def.Height * 0.5f, pos.z);
                go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                var rend = go.GetComponent<Renderer>();
                if (rend != null)
                {
                    var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    if (sh != null)
                    {
                        var mat = new Material(sh);
                        mat.color = def.RequiredFuel == FuelFamily.Diesel
                            ? new Color(0.92f, 0.65f, 0.14f)
                            : (def.RequiredFuel == FuelFamily.NaturalGas
                                ? new Color(0.15f, 0.72f, 0.45f)
                                : new Color(0.22f, 0.52f, 0.88f));
                        rend.material = mat;
                    }
                }
            }

            float liters = Mathf.Round(Random.Range(def.MinLiters, def.MaxLiters));
            int tip = Random.Range(def.MinTip, def.MaxTip + 1);
            float maxPatience = 55f; // صبر معقول يوصل اللاعب للزبون بسهولة

            var cust = new ActiveCustomer
            {
                Def = def,
                Go = go,
                WaitPosition = pos,
                Liters = liters,
                DesiredFuel = desired,
                Tip = tip,
                Patience = maxPatience,
                MaxPatience = maxPatience
            };
            _customers.Add(cust);
        }

        private FuelType PickFuelFor(VehicleDef def)
        {
            if (def.RequiredFuel == FuelFamily.Diesel) return FuelType.Diesel;
            if (def.RequiredFuel == FuelFamily.NaturalGas) return FuelType.NaturalGas;
            if (def.Prefer95 && GameManager.Instance.HasItem("lic_b95")) return FuelType.Gasoline95;
            if (GameManager.Instance.HasItem("lic_b80") && Random.value < 0.25f) return FuelType.Gasoline80;
            return FuelType.Gasoline92;
        }

        private static string MapVehicleToModelName(string id)
        {
            switch (id)
            {
                case "moto":      return "motorcycle";
                case "tuktuk":    return "tuktuk";
                case "taxi":
                case "sedan":
                case "luxury":
                case "gastaxi":   return "taxi";
                case "microbus":  return "microbus";
                case "dabbaba":
                case "pickup":    return "dabbaba";
                case "truck":     return "heavy_truck";
                case "loader":    return "loader";
                case "excavator": return "excavator";
                default:          return "taxi";
            }
        }

        private static void NormalizeLength(GameObject model, Transform root, float targetLength)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers == null || renderers.Length == 0) return;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            float cur = Mathf.Max(b.size.x, b.size.z);
            if (cur > 0.001f) model.transform.localScale *= (targetLength / cur);
            renderers = model.GetComponentsInChildren<Renderer>();
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            model.transform.position += new Vector3(root.position.x - b.center.x, root.position.y - b.min.y, root.position.z - b.center.z);
        }
    }
}
