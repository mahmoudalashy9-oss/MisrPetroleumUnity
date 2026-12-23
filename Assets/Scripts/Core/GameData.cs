using System;
using System.Collections.Generic;

namespace MisrPetroleum.Core
{
    public enum FuelType { Gasoline92, Gasoline95, Gasoline80, Diesel, NaturalGas }
    public enum FuelFamily { Gasoline, Diesel, NaturalGas }

    [Serializable]
    public class FuelDef
    {
        public FuelType Type;
        public FuelFamily Family;
        public string ArabicName;
        public string ShortLabel;
        public float PricePerLiter;
        public float WholesaleCostPerLiter;
    }

    [Serializable]
    public class VehicleDef
    {
        public string Id;
        public string ArabicName;
        public FuelFamily RequiredFuel;
        public bool Prefer95;
        public float MinLiters;
        public float MaxLiters;
        public int MinTip;
        public int MaxTip;
        public float Length;
        public float Width;
        public float Height;
        public string ModelPrefabName; // Drop matching .glb/.fbx into Assets/Resources/Models/
    }

    [Serializable]
    public class StageItemDef
    {
        public string Id;
        public int StageNum;
        public string ArabicName;
        public string Description;
        public int Price;
        public string Category; // building, license, worker
        public FuelType? UnlocksFuel;
        public string WorkerId;
    }

    [Serializable]
    public class UpgradeDef
    {
        public string Id;
        public string TrackId;
        public string TrackArabicName;
        public string ArabicName;
        public string Description;
        public int Price;
        public int MinStage;
        public string RequiredOwnedItem;
        public bool RequiresAnyWorker;
        public string PreviousUpgradeId;
    }

    public static class GameData
    {
        // Exact Fuel Prices (Section 4)
        public static readonly Dictionary<FuelType, FuelDef> Fuels = new Dictionary<FuelType, FuelDef>
        {
            { FuelType.Gasoline80, new FuelDef { Type = FuelType.Gasoline80, Family = FuelFamily.Gasoline, ArabicName = "بنزين ٨٠", ShortLabel = "٨٠", PricePerLiter = 22.75f, WholesaleCostPerLiter = 10.0f } },
            { FuelType.Gasoline92, new FuelDef { Type = FuelType.Gasoline92, Family = FuelFamily.Gasoline, ArabicName = "بنزين ٩٢", ShortLabel = "٩٢", PricePerLiter = 24.50f, WholesaleCostPerLiter = 11.0f } },
            { FuelType.Gasoline95, new FuelDef { Type = FuelType.Gasoline95, Family = FuelFamily.Gasoline, ArabicName = "بنزين ٩٥", ShortLabel = "٩٥", PricePerLiter = 26.50f, WholesaleCostPerLiter = 12.0f } },
            { FuelType.Diesel,     new FuelDef { Type = FuelType.Diesel,     Family = FuelFamily.Diesel,   ArabicName = "سولار",    ShortLabel = "سولار", PricePerLiter = 22.50f, WholesaleCostPerLiter = 9.5f } },
            { FuelType.NaturalGas, new FuelDef { Type = FuelType.NaturalGas, Family = FuelFamily.NaturalGas, ArabicName = "غاز",    ShortLabel = "غاز", PricePerLiter = 15.50f, WholesaleCostPerLiter = 6.5f } }
        };

        // Strict Fuel Compatibility Rule (Section 5)
        public static bool ValidateFuelForVehicle(FuelType chosen, VehicleDef vehicle, out string rejectionMessage)
        {
            var fuel = Fuels[chosen];
            if (fuel.Family == vehicle.RequiredFuel)
            {
                rejectionMessage = string.Empty;
                return true;
            }
            if (vehicle.RequiredFuel == FuelFamily.Diesel && fuel.Family == FuelFamily.Gasoline)
                rejectionMessage = "دي عربية سولار، مش بنزين!";
            else if (vehicle.RequiredFuel == FuelFamily.Diesel && fuel.Family == FuelFamily.NaturalGas)
                rejectionMessage = "دي عربية سولار، مش غاز!";
            else if (vehicle.RequiredFuel == FuelFamily.Gasoline && fuel.Family == FuelFamily.Diesel)
                rejectionMessage = "دي عربية بنزين، مش سولار!";
            else if (vehicle.RequiredFuel == FuelFamily.Gasoline && fuel.Family == FuelFamily.NaturalGas)
                rejectionMessage = "دي عربية بنزين، مش غاز!";
            else
                rejectionMessage = "دي عربية غاز طبيعي يا ريس!";
            return false;
        }

        // All 12 Vehicles (Section 6)
        public static readonly List<VehicleDef> Vehicles = new List<VehicleDef>
        {
            new VehicleDef { Id="tuktuk",    ArabicName="توك توك",       RequiredFuel=FuelFamily.Gasoline, MinLiters=4,  MaxLiters=8,  MinTip=12, MaxTip=24, Length=2.4f, Width=1.4f, Height=1.6f, ModelPrefabName="veh_tuktuk" },
            new VehicleDef { Id="moto",      ArabicName="موتوسيكل",      RequiredFuel=FuelFamily.Gasoline, MinLiters=3,  MaxLiters=6,  MinTip=10, MaxTip=20, Length=2.1f, Width=0.8f, Height=1.2f, ModelPrefabName="veh_moto" },
            new VehicleDef { Id="sedan",     ArabicName="عربية ملاكي",   RequiredFuel=FuelFamily.Gasoline, MinLiters=10, MaxLiters=18, MinTip=25, MaxTip=45, Length=4.3f, Width=1.85f,Height=1.45f,ModelPrefabName="veh_sedan" },
            new VehicleDef { Id="taxi",      ArabicName="تاكسي أبيض",    RequiredFuel=FuelFamily.Gasoline, MinLiters=12, MaxLiters=20, MinTip=25, MaxTip=42, Length=4.3f, Width=1.85f,Height=1.45f,ModelPrefabName="veh_taxi" },
            new VehicleDef { Id="luxury",    ArabicName="عربية فاخرة",   RequiredFuel=FuelFamily.Gasoline, Prefer95=true, MinLiters=16, MaxLiters=25, MinTip=55, MaxTip=95, Length=4.8f, Width=1.95f,Height=1.38f,ModelPrefabName="veh_luxury" },
            new VehicleDef { Id="dabbaba",   ArabicName="دبابة ربع نقل", RequiredFuel=FuelFamily.Diesel,   MinLiters=18, MaxLiters=30, MinTip=40, MaxTip=70, Length=5.0f, Width=1.95f,Height=1.85f,ModelPrefabName="veh_dabbaba" },
            new VehicleDef { Id="pickup",    ArabicName="ربع نقل",       RequiredFuel=FuelFamily.Diesel,   MinLiters=16, MaxLiters=26, MinTip=35, MaxTip=60, Length=4.7f, Width=1.9f, Height=1.75f,ModelPrefabName="veh_pickup" },
            new VehicleDef { Id="microbus",  ArabicName="ميكروباص",      RequiredFuel=FuelFamily.Diesel,   MinLiters=20, MaxLiters=32, MinTip=42, MaxTip=72, Length=5.2f, Width=2.0f, Height=2.15f,ModelPrefabName="veh_microbus" },
            new VehicleDef { Id="gastaxi",   ArabicName="تاكسي غاز",     RequiredFuel=FuelFamily.NaturalGas, MinLiters=14, MaxLiters=24, MinTip=35, MaxTip=65, Length=4.35f,Width=1.85f,Height=1.45f,ModelPrefabName="veh_gastaxi" },
            new VehicleDef { Id="truck",     ArabicName="نقل ثقيل",      RequiredFuel=FuelFamily.Diesel,   MinLiters=32, MaxLiters=50, MinTip=80, MaxTip=130,Length=7.0f, Width=2.35f,Height=2.85f,ModelPrefabName="veh_truck" },
            new VehicleDef { Id="loader",    ArabicName="لودر",          RequiredFuel=FuelFamily.Diesel,   MinLiters=28, MaxLiters=44, MinTip=75, MaxTip=120,Length=5.6f, Width=2.25f,Height=2.55f,ModelPrefabName="veh_loader" },
            new VehicleDef { Id="excavator", ArabicName="حفار",          RequiredFuel=FuelFamily.Diesel,   MinLiters=30, MaxLiters=48, MinTip=85, MaxTip=135,Length=5.8f, Width=2.3f, Height=2.65f,ModelPrefabName="veh_excavator" }
        };

        public static readonly string[] ImpatientShouts = { "انجز يا بارد!", "خلص يا بيضة!", "يا جلنف خلص!" };
        public static readonly string[] ThanksPhrases = { "تسلم إيدك يا ريس!", "أحلى محطة في مصر!", "الله يباركلك يا بطل!" };

        // 7 Sequential Stages (Total = 6720, Workers = 1650) — Section 8
        public static readonly List<StageItemDef> StageItems = new List<StageItemDef>
        {
            // Stage 1
            new StageItemDef { Id="pump1_92", StageNum=1, ArabicName="طلمبة بنزين ٩٢", Price=0, Category="building", Description="طلمبة البداية الأساسية." },
            // Stage 2 (Total 410)
            new StageItemDef { Id="lane_pump2", StageNum=2, ArabicName="حارة وطلمبة ٢", Price=150, Category="building", Description="توسعة حارة وطلمبة تانية." },
            new StageItemDef { Id="lic_b95", StageNum=2, ArabicName="ترخيص بنزين ٩٥", Price=0, Category="license", UnlocksFuel=FuelType.Gasoline95, Description="فتح بنزين ٩٥ (26.50 ج.م)." },
            new StageItemDef { Id="market_basic", StageNum=2, ArabicName="الماركت الأساسي (أرفف وكاشير)", Price=0, Category="building", Description="كشك مصر للبترول بواجهة زجاج وثلاجة." },
            new StageItemDef { Id="w_karim", StageNum=2, ArabicName="عامل طلمبات: كريم أحمد", Price=260, Category="worker", WorkerId="karim", Description="بيموّن تلقائيًا." },
            // Stage 3 (Total 740)
            new StageItemDef { Id="warehouse", StageNum=3, ArabicName="مخزن خلفي واستلام", Price=280, Category="building", Description="مخزن بضائع واستلام." },
            new StageItemDef { Id="lic_b80", StageNum=3, ArabicName="ترخيص بنزين ٨٠", Price=0, Category="license", UnlocksFuel=FuelType.Gasoline80, Description="فتح بنزين ٨٠ (22.75 ج.م)." },
            new StageItemDef { Id="lic_diesel", StageNum=3, ArabicName="ترخيص سولار", Price=0, Category="license", UnlocksFuel=FuelType.Diesel, Description="فتح السولار (22.50 ج.م) ودخول النقل." },
            new StageItemDef { Id="w_youssef", StageNum=3, ArabicName="كاشير ماركت: يوسف سامي", Price=220, Category="worker", WorkerId="youssef", Description="كاشير الماركت بدخل دوري معلن." },
            new StageItemDef { Id="w_hossam", StageNum=3, ArabicName="عامل أرفف وتنضيف: حسام علي", Price=240, Category="worker", WorkerId="hossam", Description="أرفف وتنضيف ورفع التقييم." },
            // Stage 4 (Total 820)
            new StageItemDef { Id="cafeteria", StageNum=4, ArabicName="ركن فواكه طازة وقهوة", Price=340, Category="building", Description="كافيتريا وركن قهوة وفواكه." },
            new StageItemDef { Id="market_exp", StageNum=4, ArabicName="توسعة أرفف الماركت وركن عربيات", Price=480, Category="building", Description="توسعة الماركت وموقف عربيات." },
            // Stage 5 (Total 1320)
            new StageItemDef { Id="carwash", StageNum=5, ArabicName="أرض ومبنى مغسلة", Price=620, Category="building", Description="مغسلة سيارات كاملة." },
            new StageItemDef { Id="lic_gas", StageNum=5, ArabicName="ترخيص غاز", Price=420, Category="license", UnlocksFuel=FuelType.NaturalGas, Description="فتح الغاز (15.50 ج.م) وتاكسي الغاز." },
            new StageItemDef { Id="w_tarek", StageNum=5, ArabicName="فني مغسلة: طارق عادل", Price=280, Category="worker", WorkerId="tarek", Description="فني مغسلة بدخل دوري." },
            // Stage 6 (Total 2280)
            new StageItemDef { Id="workshop", StageNum=6, ArabicName="ورشة زيت وكاوتش + معرض موبيل ١", Price=880, Category="building", Description="معرض موبيل ١ الأبيض الزجاجي للزيوت والفلاتر + ورشة زيت وكاوتش." },
            new StageItemDef { Id="island_34", StageNum=6, ArabicName="جزيرة طلمبات ٣ و٤", Price=750, Category="building", Description="جزيرة طلمبات إضافية ٣ و٤." },
            new StageItemDef { Id="w_mohamed", StageNum=6, ArabicName="بتاع موبيل ١: محمد عبد الله", Price=310, Category="worker", WorkerId="mohamed", Description="بيع وتغيير زيوت وفلاتر موبيل ١." },
            new StageItemDef { Id="w_hassan", StageNum=6, ArabicName="ميكانيكي زيت وكاوتش: الأسطى حسن", Price=340, Category="worker", WorkerId="hassan", Description="ميكانيكي الورشة." },
            // Stage 7 (Total 1150)
            new StageItemDef { Id="truck_lane", StageNum=7, ArabicName="محطة سولار وشاحنات ٥ و٦", Price=1150, Category="building", Description="حارة الشاحنات الكبرى ٥ و٦." }
        };

        // 4 Tracks, 14 Upgrades — Section 9
        public static readonly List<UpgradeDef> Upgrades = new List<UpgradeDef>
        {
            // Fuel Track (Stage 2)
            new UpgradeDef { Id="u_fast_nozzle",   TrackId="fuel", TrackArabicName="مسار الوقود", ArabicName="مسدسات طلمبات سريعة ×1.5", Price=220, MinStage=2 },
            new UpgradeDef { Id="u_giant_tanks",   TrackId="fuel", TrackArabicName="مسار الوقود", ArabicName="خزانات عملاقة 2000 لتر", Price=380, MinStage=2 },
            new UpgradeDef { Id="u_safety_valve",  TrackId="fuel", TrackArabicName="مسار الوقود", ArabicName="صمام أمان ضد التسريب والفيض", Price=310, MinStage=2 },
            new UpgradeDef { Id="u_bulk_discount", TrackId="fuel", TrackArabicName="مسار الوقود", ArabicName="عقد خصم جملة -15% على الصهريج", Price=450, MinStage=2 },
            // Store Track (Stage 2 + Market)
            new UpgradeDef { Id="u_barcode",   TrackId="store", TrackArabicName="مسار المتجر", ArabicName="ماسح باركود فوري ×2", Price=210, MinStage=2, RequiredOwnedItem="market_basic" },
            new UpgradeDef { Id="u_supplier",  TrackId="store", TrackArabicName="مسار المتجر", ArabicName="توصيل مجاني وخصم مورد 10%", Price=320, MinStage=2, RequiredOwnedItem="market_basic" },
            new UpgradeDef { Id="u_double_sh", TrackId="store", TrackArabicName="مسار المتجر", ArabicName="أرفف تخزين مضاعفة", Price=390, MinStage=2, RequiredOwnedItem="market_basic" },
            new UpgradeDef { Id="u_promo",     TrackId="store", TrackArabicName="مسار المتجر", ArabicName="عرض تسويقي يزود مشتريات الزبون", Price=460, MinStage=2, RequiredOwnedItem="market_basic" },
            // Service Track (Stage 5+)
            new UpgradeDef { Id="u_soap_gun",  TrackId="service", TrackArabicName="مسار الخدمات والصيانة", ArabicName="مسدسات ضغط موفرة للصابون", Price=420, MinStage=5, RequiredOwnedItem="carwash" },
            new UpgradeDef { Id="u_hydraulic", TrackId="service", TrackArabicName="مسار الخدمات والصيانة", ArabicName="معدات هواء وزيت هيدروليك", Price=580, MinStage=6, RequiredOwnedItem="workshop" },
            new UpgradeDef { Id="u_antirust",  TrackId="service", TrackArabicName="مسار الخدمات والصيانة", ArabicName="معدات ضد الأعطال والصدأ", Price=640, MinStage=6, RequiredOwnedItem="workshop" },
            // Management Track (Stage 1 Sequential)
            new UpgradeDef { Id="u_shoes",     TrackId="mgmt", TrackArabicName="مسار الإدارة", ArabicName="أحذية حركة سريعة +25%", Price=190, MinStage=1 },
            new UpgradeDef { Id="u_energy100", TrackId="mgmt", TrackArabicName="مسار الإدارة", ArabicName="طاقة يومية مضاعفة 100", Price=340, MinStage=1, PreviousUpgradeId="u_shoes" },
            new UpgradeDef { Id="u_training",  TrackId="mgmt", TrackArabicName="مسار الإدارة", ArabicName="تدريب طاقم شامل +35% سرعة", Price=560, MinStage=1, PreviousUpgradeId="u_energy100", RequiresAnyWorker=true }
        };
    }
}
