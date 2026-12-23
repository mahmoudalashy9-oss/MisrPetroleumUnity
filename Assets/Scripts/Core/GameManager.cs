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

        public bool IsStageComplete(int stageNum) =>
            GameData.StageItems.Where(i => i.StageNum == stageNum).All(i => HasItem(i.Id));

        public int GetCurrentStage()
        {
            for (int s = 1; s <= 7; s++) if (!IsStageComplete(s)) return s;
            return 7;
        }

        public bool TryBuyStageItem(string itemId, out string message)
        {
            var item = GameData.StageItems.FirstOrDefault(i => i.Id == itemId);
            if (item == null) { message = "عنصر غير موجود"; return false; }
            if (HasItem(itemId)) { message = "تم شراؤه بالفعل"; return false; }
            if (item.StageNum > 1 && !IsStageComplete(item.StageNum - 1))
            {
                message = $"مقفول — أتمم مرحلة {item.StageNum - 1} بالكامل أولاً";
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

        public void AddCash(float amount, string reason)
        {
            float exact = Mathf.Round(amount * 100f) / 100f;
            Data.Cash = Mathf.Round((Data.Cash + exact) * 100f) / 100f;
            Announce($"+{exact:0.##} ج.م • {reason}", false);
            OnStateChanged?.Invoke();
        }

        public void Announce(string msg, bool isWarning) => OnAnnouncement?.Invoke(msg, isWarning);

        public int ComputeOfflineEarnings()
        {
            if (Data.LastSavedUtcTicks <= 0) return 0;
            double secs = (DateTime.UtcNow - new DateTime(Data.LastSavedUtcTicks, DateTimeKind.Utc)).TotalSeconds;
            if (secs < 45) return 0;
            double mins = Math.Min(240.0, secs / 60.0);
            float ratePerMin = 25f
                + (HasItem("w_karim") ? 40f : 0f)
                + (HasItem("w_youssef") ? 35f : 0f)
                + (HasItem("w_tarek") ? 45f : 0f)
                + (HasItem("w_mohamed") ? 60f : 0f)
                + (HasItem("w_hassan") ? 65f : 0f);
            return Mathf.Max(20, Mathf.RoundToInt((float)(mins * ratePerMin)));
        }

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
