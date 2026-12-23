# مشروع Unity 3D — لعبة «محطة مصر للبترول» (مع تصدير APK سحابي عبر GitHub Actions)

المشروع ده مبني على **Unity 2022.3 LTS (URP Mobile)** — نفس محرك لعبة *My Gas Station Simulator* — ومجهز بالكامل عشان ترفعه على GitHub وتطلع منه ملف **Android APK** أوتوماتيك من السحابة من غير ما تحتاج كمبيوتر قوي.

## محتويات المشروع
- `.github/workflows/build-android-apk.yml`: ملف البناء السحابي الجاهز (GameCI) لتصدير الـ APK تلقائيًا.
- `Assets/Editor/BuildScript.cs`: سكربت يبني المشهد ويظبط إعدادات الأندرويد ويصدر `MisrPetroleumStation.apk`.
- `Assets/Scripts/Core/GameData.cs`: كل بيانات الاسكريبت بالظبط (أسعار الوقود، قاعدة الوقود الصارمة بالعامية المصرية، الـ١٢ عربية، الـ٧ مراحل بإجمالي 6720 ج.م، والـ١٤ ترقية).
- `Assets/Scripts/Core/GameManager.cs`: نظام الكاش، الخردة، الطاقة، التقييم، الحفظ التلقائي، أرباح الأوفلاين، والإعلانات.
- `Assets/Scripts/Player/PlayerController.cs` و `StationCameraFollow.cs`: حركة العامل البالغ بعصا التحكم والجري والكاميرا المائلة.

## خطوات التصدير السحابي لملف APK (من غير كمبيوتر قوي)
1. اعمل Repository جديد (خاص أو عام) على حسابك في **GitHub** وارفع فيه ملفات المجلد ده.
2. استخرج ملف ترخيص Unity الشخصي المجاني (`Unity_v2022.x.ulf`) مرة واحدة بس عبر خطوات **GameCI Activation** المجانية، وحط محتواه في:
   `Settings → Secrets and variables → Actions → New repository secret` باسم `UNITY_LICENSE` (ومعاه `UNITY_EMAIL` و `UNITY_PASSWORD`).
3. ادخل على تاب **Actions** في GitHub واضغط **Run workflow** على `Build Misr Petroleum Android APK`.
4. بعد ~10 دقايق هتلاقي ملف **`MisrPetroleumStation-APK`** جاهز للتحميل مباشرة على تليفونك وتثبيته!

## إزاي توصل لجرافيك My Gas Station Simulator بالظبط؟
سكربتات اللعبة جاهزة لتحميل مجسمات 3D حقيقية تلقائيًا من مجلد `Assets/Resources/Models/`:
- **العربيات الـ12 (`veh_sedan`, `veh_taxi`, `veh_tuktuk`, `veh_truck`, ...):** نزل مجسمات Low-Poly Stylized مجانية بصيغة `.fbx` أو `.glb` من **Kenney Car Kit** أو **Sketchfab (CC0)** وحطها في `Assets/Resources/Models/`.
- **شخصية العامل البالغ بمفاصل (`worker_player`):** نزل شخصية رجل بالغ من **Mixamo.com** (مجانًا بالكامل) مع أنيميشن `Idle`, `Walking`, `Running` جاهزين للـ Animator!
- **مباني المحطة ومعرض Mobil 1:** نزل حزمة **Gas Station 3D Props** من Unity Asset Store (النسخ المجانية) وأضف شعار مصر للبترول وشعار Mobil 1 على الواجهات.
