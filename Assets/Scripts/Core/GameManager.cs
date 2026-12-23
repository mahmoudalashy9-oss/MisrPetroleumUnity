using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MisrPetroleum.Core
{
    [Serializable]
    public class SaveData
    {
        public float Cash = 500f;
        public int Scrap = 20;
        public float Energy = 50f;
        public float MaxEnergy = 50f;
        public float Rating = 3.1f;
        public int Day = 1;
        public float GameMinutes = 480f; // 08:00
        public List<string> OwnedItems = new List<string> { "pump1_92" };
        public List<string> OwnedUpgrades = new List<string>();
        public float Tank92 = 450f, Tank95 = 450f, Tank80 = 450f, TankDiesel = 450f, TankGas = 450f;
        public int FueledCount = 0;
        public bool Muted = false;
        public long LastSavedUtcTicks = 0;
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public SaveData Data { get; private set; } = new SaveData();

        public event Action<string, bool> OnAnnouncement;
        public event Action OnStateChanged;

        private const string SaveKey = "MISR_PETROLEUM_UNITY_SAVE_V1";
        private float _autoSaveTimer;
        private float _energyTimer;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
        }

        private void Update()
        {
            Data.GameMinutes += Time.deltaTime * 2f;
            if (Data.GameMinutes >= 1440f)
            {
                Data.GameMinutes -= 1440f;
                Data.Day++;
                Data.Energy = Data.MaxEnergy;
                Announce($"صباح يوم {Data.Day}! طاقتك اتجددت بالكامل.", false);
            }

            _energyTimer += Time.deltaTime;
            float regenSec = HasItem("cafeteria") ? 2.5f : 4.2f;
            if (_energyTimer >= regenSec)
            {
                _energyTimer = 0f;
                if (Data.Energy < Data.MaxEnergy) Data.Energy = Mathf.Min(Data.MaxEnergy, Data.Energy + 1f);
            }

            _autoSaveTimer += Time.deltaTime;
            if (_autoSaveTimer >= 15f) { _autoSaveTimer = 0f; Save(); }
        }

        public bool HasItem(string id) => Data.OwnedItems.Contains(id);
        public bool HasUpgrade(string id) => Data.OwnedUpgrades.Contains(id);
        public float GetTankMax() => HasUpgrade("u_giant_tanks") ? 2000f : 500f;

        public float GetTankLevel(FuelType ft)
        {
            switch (ft)
            {
                case FuelType.Gasoline92: return Data.Tank92;
                case FuelType.Gasoline95: return Data.Tank95;
                case FuelType.Gasoline80: return Data.Tank80;
                case FuelType.Diesel:     return Data.TankDiesel;
                case FuelType.NaturalGas: return Data.TankGas;
                default: return 0f;
            }
        }

        public void ConsumeFuel(FuelType ft, float liters)
        {
            switch (ft)
            {
                case FuelType.Gasoline92: Data.Tank92 = Mathf.Max(0f, Data.Tank92 - liters); break;
                case FuelType.Gasoline95: Data.Tank95 = Mathf.Max(0f, Data.Tank95 - liters); break;
                case FuelType.Gasoline80: Data.Tank80 = Mathf.Max(0f, Data.Tank80 - liters); break;
                case FuelType.Diesel:     Data.TankDiesel = Mathf.Max(0f, Data.TankDiesel - liters); break;
                case FuelType.NaturalGas: Data.TankGas = Mathf.Max(0f, Data.TankGas - liters); break;
            }
            OnStateChanged?.Invoke();
        }

        public bool TryRefillTank(FuelType ft, out string message)
        {
            float max = GetTankMax();
            float cur = GetTankLevel(ft);
            float needed = Mathf.Max(0f, max - cur);
            if (needed < 10f) { message = "الخزان مليان بالفعل"; return false; }
            float unitCost = GameData.Fuels[ft].WholesaleCostPerLiter;
            if (HasUpgrade("u_bulk_discount")) unitCost *= 0.85f;
            int cost = Mathf.RoundToInt(needed * unitCost);
            if (Data.Cash < cost) { message = $"ناقصك {cost - Mathf.FloorToInt(Data.Cash)} ج.م لطلب الصهريج"; return false; }

            Data.Cash = Mathf.Round((Data.Cash - cost) * 100f) / 100f;
            switch (ft)
            {
                case FuelType.Gasoline92: Data.Tank92 = max; break;
                case FuelType.Gasoline95: Data.Tank95 = max; break;
                case FuelType.Gasoline80: Data.Tank80 = max; break;
                case FuelType.Diesel:     Data.TankDiesel = max; break;
                case FuelType.NaturalGas: Data.TankGas = max; break;
            }
            message = $"تم تفريغ صهريج {GameData.Fuels[ft].ArabicName} (-{cost} ج.م)";
            Announce(message, false);
            Save();
            OnStateChanged?.Invoke();
            return true;
        }

        public bool IsStageComplete(int stageNum) =>
            GameData.StageItems.Where(i => i.StageNum == stageNum).All(i => HasItem(i.Id));

        public int GetCurrentStage()
        {
            for (int s = 1; s <= 7; s++) if (!IsStageComplete(s)) return s;
            return 7;
        }

        public bool HasAnyWorker() =>
            HasItem("w_karim") || HasItem("w_youssef") || HasItem("w_hossam") ||
            HasItem("w_tarek") || HasItem("w_mohamed") || HasItem("w_hassan");

        public bool TryBuyStageItem(string itemId, out string message)
        {
            var item = GameData.StageItems.FirstOrDefault(i => i.Id == itemId);
            if (item == null) { message = "عنصر غير موجود"; return false; }
            if (HasItem(itemId)) { message = "تم شراؤه بالفعل"; return false; }
            if (item.StageNum > 1 && !IsStageComplete(item.StageNum - 1))
            {
                message = $"مقفول — أتمم مرحلة {item.StageNum - 1} أولاً";
                return false;
            }
            if (Data.Cash < item.Price)
            {
                message = $"ناقصك {Mathf.CeilToInt(item.Price - Data.Cash)} ج.م";
                return false;
            }
            Data.Cash = Mathf.Round((Data.Cash - item.Price) * 100f) / 100f;
            Data.OwnedItems.Add(item.Id);
            Data.Rating = Mathf.Min(5.0f, Data.Rating + 0.15f);
            message = $"تم تفعيل: {item.ArabicName} {(item.Price > 0 ? $"(-{item.Price} ج.م)" : "(ببلاش)")}";
            Announce(message, false);
            Save();
            OnStateChanged?.Invoke();
            return true;
        }

        public bool TryBuyUpgrade(string upgradeId, out string message)
        {
            var u = GameData.Upgrades.FirstOrDefault(x => x.Id == upgradeId);
            if (u == null) { message = "ترقية غير موجودة"; return false; }
            if (HasUpgrade(upgradeId)) { message = "مفعلة بالفعل"; return false; }
            if (GetCurrentStage() < u.MinStage) { message = $"مقفولة — بتفتح من مرحلة {u.MinStage}"; return false; }
            if (!string.IsNullOrEmpty(u.PreviousUpgradeId) && !HasUpgrade(u.PreviousUpgradeId))
            { message = "مقفولة — افتح الترقية اللي قبلها أولاً"; return false; }
            if (!string.IsNullOrEmpty(u.RequiredOwnedItem) && !HasItem(u.RequiredOwnedItem))
            { message = "مقفولة — ابني المرفق بتاعها الأول"; return false; }
            if (u.RequiresAnyWorker && !HasAnyWorker())
            { message = "مقفولة — وظّف عامل واحد على الأقل"; return false; }
            if (Data.Cash < u.Price) { message = $"ناقصك {Mathf.CeilToInt(u.Price - Data.Cash)} ج.م"; return false; }

            Data.Cash = Mathf.Round((Data.Cash - u.Price) * 100f) / 100f;
            Data.OwnedUpgrades.Add(u.Id);
            if (u.Id == "u_energy100") { Data.MaxEnergy = 100f; Data.Energy = 100f; }
            message = $"تمت الترقية: {u.ArabicName} (-{u.Price} ج.م)";
            Announce(message, false);
            Save();
            OnStateChanged?.Invoke();
            return true;
        }

        public void AddCash(float amount, string reason)
        {
            float exact = Mathf.Round(amount * 100f) / 100f;
            Data.Cash = Mathf.Round((Data.Cash + exact) * 100f) / 100f;
            Announce($"+{exact:0.##} ج.م • {reason}", false);
            OnStateChanged?.Invoke();
        }

        public void ToggleMute()
        {
            Data.Muted = !Data.Muted;
            Save();
            OnStateChanged?.Invoke();
        }

        public void Announce(string msg, bool isWarning) => OnAnnouncement?.Invoke(msg, isWarning);

        public void Save()
        {
            Data.LastSavedUtcTicks = DateTime.UtcNow.Ticks;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        public void Load()
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                try { Data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey)); }
                catch { Data = new SaveData(); }
            }
        }

        public void ResetFromScratch()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            Data = new SaveData();
            Save();
            OnStateChanged?.Invoke();
        }
    }
}
