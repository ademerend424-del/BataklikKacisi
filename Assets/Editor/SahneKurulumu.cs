using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Üst menüye "Bataklık Kaçışı > Test Sahnesini Kur" ekler.
/// Tıklayınca oynanabilir test sahnesini (Assets/Scenes/Oyun.unity) dokular, ışık,
/// görsel efektler, dekor ve parçacıklarla birlikte kurar.
/// </summary>
public static class SahneKurulumu
{
    const string ScenePath = "Assets/Scenes/Oyun.unity";
    const string MatFolder = "Assets/Materials";
    const string TexFolder = "Assets/Textures";
    const string ProfilePath = "Assets/Settings/BataklikEfektleri.asset";

    [MenuItem("Bataklık Kaçışı/Test Sahnesini Kur")]
    public static void Kur()
    {
        if (File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("Bataklık Kaçışı",
                "Oyun sahnesi zaten var. Baştan kurulsun mu?\n(O sahnede elle yaptığın değişiklikler silinir.)",
                "Evet, yeniden kur", "Vazgeç"))
            return;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder(MatFolder);
        EnsureFolder(TexFolder);

        // ---------------- Dokular ----------------
        Texture2D plankTex = SaveTexture("Tahta_Doku", MakePlankTexture(), TextureWrapMode.Repeat, false);
        Texture2D waterTex = SaveTexture("Su_Doku", MakeWaterTexture(), TextureWrapMode.Repeat, false);
        Texture2D dotTex = SaveTexture("Yumusak_Nokta", MakeDotTexture(), TextureWrapMode.Clamp, true);

        // ---------------- Malzemeler ----------------
        Material plank = MakeMat("Tahta", new Color(1f, 1f, 1f), 0.15f, plankTex, new Vector2(1f, 8f));
        Material plankAlt = MakeMat("Tahta_Koyu", new Color(0.86f, 0.84f, 0.8f), 0.15f, plankTex, new Vector2(1f, 8f));
        Material junction = MakeMat("Kavsak", new Color(1.1f, 1.05f, 0.95f), 0.15f, plankTex, new Vector2(1f, 7f));
        Material line = MakeMat("SeritCizgisi", new Color(0.2f, 0.13f, 0.07f), 0f);
        Material sign = MakeMat("Tabela", new Color(1f, 0.55f, 0.1f), 0.3f);
        Material water = MakeMat("BataklikSuyu", new Color(0.9f, 1f, 0.9f), 0.92f, waterTex, Vector2.one);

        Material post = MakeMat("Direk", new Color(0.24f, 0.17f, 0.11f), 0.05f);
        Material bark = MakeMat("AgacKabugu", new Color(0.27f, 0.23f, 0.18f), 0.05f);
        Material moss = MakeMat("Yosun", new Color(0.42f, 0.5f, 0.3f), 0f);
        Material leaf = MakeMat("Yaprak", new Color(0.2f, 0.33f, 0.14f), 0.1f);
        Material reed = MakeMat("Saz", new Color(0.45f, 0.55f, 0.22f), 0.1f);
        Material cattail = MakeMat("SazPuskulu", new Color(0.35f, 0.2f, 0.1f), 0.1f);
        Material lily = MakeMat("Nilufer", new Color(0.22f, 0.45f, 0.16f), 0.5f);
        Material flower = MakeMat("NiluferCicegi", new Color(1f, 0.75f, 0.85f), 0.3f);
        Material rock = MakeMat("Tas", new Color(0.33f, 0.36f, 0.3f), 0.2f);

        Material raincoat = MakeMat("Defne_Yagmurluk", new Color(1f, 0.8f, 0.08f), 0.65f);
        Material skin = MakeMat("Defne_Ten", new Color(0.93f, 0.74f, 0.58f), 0.3f);
        Material boots = MakeMat("Defne_Bot", new Color(0.18f, 0.3f, 0.22f), 0.5f);
        Material bag = MakeMat("Defne_Canta", new Color(0.45f, 0.28f, 0.15f), 0.2f);
        Material eye = MakeMat("Defne_Goz", new Color(0.08f, 0.06f, 0.05f), 0.8f);
        Material pants = MakeMat("Defne_Pantolon", new Color(0.16f, 0.22f, 0.32f), 0.2f);
        Material hair = MakeMat("Defne_Sac", new Color(0.25f, 0.14f, 0.08f), 0.4f);
        Material mouth = MakeMat("Defne_Agiz", new Color(0.65f, 0.3f, 0.28f), 0.3f);

        Material logEnd = MakeMat("KutukKesiti", new Color(0.72f, 0.56f, 0.36f), 0.1f);
        Material vine = MakeMat("Sarmasik", new Color(0.22f, 0.38f, 0.12f), 0.1f);
        Material croc = MakeMat("Timsah", new Color(0.2f, 0.32f, 0.16f), 0.45f);
        Material crocBelly = MakeMat("Timsah_Karin", new Color(0.62f, 0.62f, 0.4f), 0.3f);
        Material crocEye = MakeUnlit("Timsah_Goz", new Color(1.6f, 1.3f, 0.2f));
        // Altın ve güç eşyaları (hafif kendi ışığı var, alacakaranlıkta da net görünsün)
        Material coin = MakeShiny("Altin", new Color(1f, 0.76f, 0.18f), new Color(0.75f, 0.45f, 0.05f), 0.4f, 0.85f);
        Material coinInner = MakeShiny("Altin_Ic", new Color(0.92f, 0.6f, 0.1f), new Color(0.45f, 0.25f, 0.02f), 0.4f, 0.7f);
        Material magnetRed = MakeShiny("Miknatis", new Color(0.9f, 0.08f, 0.06f), new Color(0.35f, 0.02f, 0.01f), 0f, 0.6f);
        Material metal = MakeShiny("Metal", new Color(0.85f, 0.87f, 0.9f), new Color(0.25f, 0.26f, 0.28f), 0.3f, 0.85f);
        Material shoe = MakeShiny("Ayakkabi", new Color(0.1f, 0.75f, 0.65f), new Color(0.02f, 0.25f, 0.2f), 0f, 0.5f);
        Material sole = MakeShiny("Ayakkabi_Taban", new Color(0.95f, 0.95f, 0.92f), new Color(0.2f, 0.2f, 0.2f), 0f, 0.3f);
        Material spring = MakeUnlit("Yay_Isik", new Color(0.5f, 2.6f, 2.2f));
        Material rocketBody = MakeShiny("Roket", new Color(0.92f, 0.92f, 0.95f), new Color(0.2f, 0.2f, 0.22f), 0.2f, 0.8f);
        Material rocketRed = MakeShiny("Roket_Kirmizi", new Color(0.95f, 0.2f, 0.08f), new Color(0.3f, 0.05f, 0.01f), 0.1f, 0.7f);
        Material flame = MakeUnlit("Roket_Alev", new Color(4f, 1.8f, 0.4f));
        Material shieldGlow = MakeUnlit("Kalkan", new Color(0.3f, 1.3f, 2.6f));
        Material gem = MakeUnlit("Kalkan_Tas", new Color(2.6f, 1.9f, 0.4f));

        // Bataklık Canavarı
        Material monsterSkin = MakeMat("Canavar_Deri", new Color(0.16f, 0.2f, 0.12f), 0.35f);
        Material monsterMoss = MakeMat("Canavar_Yosun", new Color(0.3f, 0.38f, 0.16f), 0.05f);
        Material monsterEye = MakeUnlit("Canavar_Goz", new Color(3f, 2.4f, 0.3f));
        Material monsterTeeth = MakeMat("Canavar_Dis", new Color(0.86f, 0.82f, 0.68f), 0.4f);
        Material monsterMouth = MakeMat("Canavar_Agiz", new Color(0.3f, 0.05f, 0.05f), 0.3f);

        Material fireflyMat = MakeParticleMat("AtesBocegi_Isik", dotTex, new Color(3.2f, 2.8f, 0.7f, 1f), true);
        Material splashMat = MakeParticleMat("Su_Sicramasi", dotTex, new Color(0.75f, 0.9f, 0.75f, 0.9f), false);
        Material dustMat = MakeParticleMat("Toz", dotTex, new Color(0.65f, 0.52f, 0.36f, 0.6f), false);
        Material chipMat = MakeParticleMat("TahtaParcasi", dotTex, new Color(0.45f, 0.3f, 0.15f, 1f), false);
        Material shieldMat = MakeParticleMat("Kalkan_Kabarcik", dotTex, new Color(0.3f, 1.2f, 1.6f, 0.35f), true);
        Material mistMat = MakeParticleMat("Su_Sisi", dotTex, new Color(0.62f, 0.72f, 0.58f, 0.16f), false);

        // ---------------- Sahne ----------------
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Işık ve bataklık havası: alacakaranlık
        // Güneş ufka yakın (12°), turuncu-sıcak; sis yeşilimsi.
        Color fogColor = new Color(0.36f, 0.45f, 0.35f);
        var sun = new GameObject("Güneş (Alacakaranlık)").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.72f, 0.48f);
        sun.intensity = 1.3f;
        sun.shadows = LightShadows.Hard;          // mobilde yumuşak gölge pahalı
        sun.shadowStrength = 0.75f;
        sun.transform.rotation = Quaternion.Euler(12f, 150f, 0f);
        RenderSettings.sun = sun;

        Material skyMat = MakeSkybox(sun.transform.forward, fogColor);

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.52f, 0.52f, 0.64f);     // morumsu akşam göğü
        RenderSettings.ambientEquatorColor = new Color(0.48f, 0.5f, 0.38f);  // yeşil-sarı ufuk
        RenderSettings.ambientGroundColor = new Color(0.1f, 0.13f, 0.09f);   // koyu bataklık suyu
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;            // en ucuz sis türü
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogStartDistance = 12f;
        RenderSettings.fogEndDistance = 85f;
        RenderSettings.skybox = skyMat;

        // Post-processing (parlama, renk tonu, kenar karartma)
        var volume = new GameObject("Görsel Efektler (Post Process)").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = MakeVolumeProfile();

        // Kamera
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.backgroundColor = fogColor;
        cam.fieldOfView = 62f;
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = 130f;
        camGo.AddComponent<AudioListener>();
        var camData = cam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        camData.renderShadows = true;

        // Su
        var waterGo = new GameObject("Su");
        waterGo.AddComponent<MeshFilter>();
        var waterRenderer = waterGo.AddComponent<MeshRenderer>();
        waterRenderer.sharedMaterial = water;
        waterRenderer.shadowCastingMode = ShadowCastingMode.Off;
        waterGo.transform.position = new Vector3(0f, -0.8f, 0f);
        var waterSurface = waterGo.AddComponent<WaterSurface>();

        // ---------------- Defne ----------------
        var player = new GameObject("Defne") { layer = 2 }; // Ignore Raycast: zemin kontrolü kendine çarpmasın
        var model = new GameObject("Model");
        model.layer = 2;
        model.transform.SetParent(player.transform, false);
        Transform m = model.transform;

        // Eklemli iskelet: her eklem boş bir nokta, görünen parçalar onun çocuğu
        Transform hips = Joint("Kalça", m, new Vector3(0f, 0.93f, 0f));
        Part(PrimitiveType.Cube, hips, "Bel", new Vector3(0f, -0.02f, 0f), new Vector3(0.3f, 0.16f, 0.2f), pants);
        Part(PrimitiveType.Cylinder, hips, "Yağmurluk Etek", new Vector3(0f, -0.02f, 0f), new Vector3(0.42f, 0.11f, 0.3f), raincoat);

        Transform spine = Joint("Gövde", hips, new Vector3(0f, 0.05f, 0f));
        Part(PrimitiveType.Capsule, spine, "Yağmurluk", new Vector3(0f, 0.24f, 0f), new Vector3(0.36f, 0.27f, 0.25f), raincoat);
        Part(PrimitiveType.Cube, spine, "Çanta", new Vector3(0f, 0.27f, -0.18f), new Vector3(0.3f, 0.34f, 0.14f), bag);
        Part(PrimitiveType.Cube, spine, "Çanta Kapağı", new Vector3(0f, 0.4f, -0.2f), new Vector3(0.31f, 0.1f, 0.15f), boots);
        Part(PrimitiveType.Cylinder, spine, "Boyun", new Vector3(0f, 0.5f, 0f), new Vector3(0.1f, 0.05f, 0.1f), skin);

        Transform head = Joint("Baş", spine, new Vector3(0f, 0.52f, 0f));
        Part(PrimitiveType.Sphere, head, "Yüz", new Vector3(0f, 0.13f, 0.01f), new Vector3(0.23f, 0.26f, 0.24f), skin);
        var hood = Part(PrimitiveType.Sphere, head, "Kapüşon", new Vector3(0f, 0.16f, -0.045f), new Vector3(0.28f, 0.29f, 0.28f), raincoat);
        Part(PrimitiveType.Sphere, head, "Perçem", new Vector3(0f, 0.22f, 0.07f), new Vector3(0.2f, 0.07f, 0.12f), hair);
        Part(PrimitiveType.Sphere, head, "Sol Göz", new Vector3(-0.045f, 0.14f, 0.11f), new Vector3(0.035f, 0.045f, 0.03f), eye);
        Part(PrimitiveType.Sphere, head, "Sağ Göz", new Vector3(0.045f, 0.14f, 0.11f), new Vector3(0.035f, 0.045f, 0.03f), eye);
        Part(PrimitiveType.Sphere, head, "Burun", new Vector3(0f, 0.11f, 0.125f), new Vector3(0.035f, 0.04f, 0.04f), skin);
        Part(PrimitiveType.Cube, head, "Ağız", new Vector3(0f, 0.065f, 0.112f), new Vector3(0.05f, 0.012f, 0.02f), mouth);
        // Karakterlere özel aksesuarlar (CharacterDef.accessory sırasıyla; 0 = sadece kapüşon)
        Material hatOlive = MakeMat("Sapka_Haki", new Color(0.4f, 0.42f, 0.25f), 0.2f);
        Material bandRed = MakeMat("SacBandi", new Color(0.85f, 0.12f, 0.1f), 0.3f);
        Material capWhite = MakeMat("KaptanSapkasi", new Color(0.92f, 0.92f, 0.9f), 0.4f);
        Material visorBlack = MakeMat("Siperlik", new Color(0.05f, 0.05f, 0.06f), 0.7f);
        Material headLampGlow = MakeUnlit("KafaLambasi_Isik", new Color(3f, 2.8f, 2f));
        var accessories = new GameObject[5];

        Transform fisherHat = Joint("Balıkçı Şapkası", head, Vector3.zero);
        Part(PrimitiveType.Cylinder, fisherHat, "Siper", new Vector3(0f, 0.25f, 0f), new Vector3(0.4f, 0.01f, 0.4f), hatOlive);
        Part(PrimitiveType.Cylinder, fisherHat, "Tepe", new Vector3(0f, 0.29f, -0.01f), new Vector3(0.25f, 0.05f, 0.25f), hatOlive);
        accessories[1] = fisherHat.gameObject;

        Transform headband = Joint("Saç Bandı", head, Vector3.zero);
        Part(PrimitiveType.Cylinder, headband, "Bant", new Vector3(0f, 0.2f, 0f), new Vector3(0.255f, 0.025f, 0.26f), bandRed);
        Part(PrimitiveType.Sphere, headband, "Fiyonk", new Vector3(0.1f, 0.24f, -0.06f), new Vector3(0.08f, 0.06f, 0.05f), bandRed);
        accessories[2] = headband.gameObject;

        Transform captain = Joint("Kaptan Şapkası", head, Vector3.zero);
        Part(PrimitiveType.Cylinder, captain, "Şapka", new Vector3(0f, 0.28f, -0.01f), new Vector3(0.27f, 0.06f, 0.27f), capWhite);
        Part(PrimitiveType.Cylinder, captain, "Şerit", new Vector3(0f, 0.24f, -0.01f), new Vector3(0.265f, 0.02f, 0.265f), visorBlack);
        Part(PrimitiveType.Cube, captain, "Siperlik", new Vector3(0f, 0.235f, 0.13f), new Vector3(0.17f, 0.015f, 0.09f), visorBlack);
        Part(PrimitiveType.Sphere, captain, "Arma", new Vector3(0f, 0.28f, 0.13f), Vector3.one * 0.04f, sign);
        Part(PrimitiveType.Sphere, captain, "Sakal", new Vector3(0f, 0.04f, 0.085f), new Vector3(0.19f, 0.14f, 0.13f), hair);
        accessories[3] = captain.gameObject;

        Transform headLamp = Joint("Kafa Lambası", head, Vector3.zero);
        Part(PrimitiveType.Cylinder, headLamp, "Lamba Bandı", new Vector3(0f, 0.2f, 0f), new Vector3(0.255f, 0.02f, 0.26f), visorBlack);
        Part(PrimitiveType.Cylinder, headLamp, "Lamba", new Vector3(0f, 0.2f, 0.13f), new Vector3(0.07f, 0.02f, 0.07f), headLampGlow)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        accessories[4] = headLamp.gameObject;
        for (int i = 1; i < accessories.Length; i++) accessories[i].SetActive(false);

        Transform braid = Joint("Saç Örgüsü", head, new Vector3(0f, 0.09f, -0.15f));
        Part(PrimitiveType.Capsule, braid, "Örgü 1", new Vector3(0f, -0.08f, 0f), new Vector3(0.075f, 0.09f, 0.075f), hair);
        Part(PrimitiveType.Capsule, braid, "Örgü 2", new Vector3(0f, -0.2f, 0f), new Vector3(0.06f, 0.07f, 0.06f), hair);
        Part(PrimitiveType.Sphere, braid, "Toka", new Vector3(0f, -0.28f, 0f), Vector3.one * 0.05f, boots);

        Transform shoulderL = Joint("Sol Omuz", spine, new Vector3(-0.2f, 0.42f, 0f));
        Part(PrimitiveType.Capsule, shoulderL, "Sol Üst Kol", new Vector3(0f, -0.13f, 0f), new Vector3(0.11f, 0.15f, 0.11f), raincoat);
        Transform elbowL = Joint("Sol Dirsek", shoulderL, new Vector3(0f, -0.27f, 0f));
        Part(PrimitiveType.Capsule, elbowL, "Sol Ön Kol", new Vector3(0f, -0.11f, 0f), new Vector3(0.095f, 0.13f, 0.095f), raincoat);
        Part(PrimitiveType.Sphere, elbowL, "Sol El", new Vector3(0f, -0.26f, 0f), new Vector3(0.08f, 0.09f, 0.07f), skin);

        Transform shoulderR = Joint("Sağ Omuz", spine, new Vector3(0.2f, 0.42f, 0f));
        Part(PrimitiveType.Capsule, shoulderR, "Sağ Üst Kol", new Vector3(0f, -0.13f, 0f), new Vector3(0.11f, 0.15f, 0.11f), raincoat);
        Transform elbowR = Joint("Sağ Dirsek", shoulderR, new Vector3(0f, -0.27f, 0f));
        Part(PrimitiveType.Capsule, elbowR, "Sağ Ön Kol", new Vector3(0f, -0.11f, 0f), new Vector3(0.095f, 0.13f, 0.095f), raincoat);
        Part(PrimitiveType.Sphere, elbowR, "Sağ El", new Vector3(0f, -0.26f, 0f), new Vector3(0.08f, 0.09f, 0.07f), skin);

        // Elde mıknatıs ve sırtta roket için bağlantı noktaları (içleri aşağıda, eşya üreticisiyle doldurulur)
        Transform magnetHold = Joint("Elde Mıknatıs", elbowR, new Vector3(0f, -0.36f, 0.04f));
        magnetHold.localRotation = Quaternion.Euler(90f, 0f, 0f); // uçları ileri baksın
        Transform rocketHold = Joint("Sırtta Roket", spine, new Vector3(0f, 0.3f, -0.3f));

        Transform hipL = Joint("Sol Bacak", hips, new Vector3(-0.1f, -0.05f, 0f));
        Part(PrimitiveType.Capsule, hipL, "Sol Uyluk", new Vector3(0f, -0.2f, 0f), new Vector3(0.14f, 0.22f, 0.14f), pants);
        Transform kneeL = Joint("Sol Diz", hipL, new Vector3(0f, -0.42f, 0f));
        var shinL = Part(PrimitiveType.Capsule, kneeL, "Sol Bot", new Vector3(0f, -0.19f, 0f), new Vector3(0.135f, 0.2f, 0.135f), boots);
        var footL = Part(PrimitiveType.Cube, kneeL, "Sol Ayak", new Vector3(0f, -0.4f, 0.05f), new Vector3(0.12f, 0.08f, 0.24f), boots);

        Transform hipR = Joint("Sağ Bacak", hips, new Vector3(0.1f, -0.05f, 0f));
        Part(PrimitiveType.Capsule, hipR, "Sağ Uyluk", new Vector3(0f, -0.2f, 0f), new Vector3(0.14f, 0.22f, 0.14f), pants);
        Transform kneeR = Joint("Sağ Diz", hipR, new Vector3(0f, -0.42f, 0f));
        var shinR = Part(PrimitiveType.Capsule, kneeR, "Sağ Bot", new Vector3(0f, -0.19f, 0f), new Vector3(0.135f, 0.2f, 0.135f), boots);
        var footR = Part(PrimitiveType.Cube, kneeR, "Sağ Ayak", new Vector3(0f, -0.4f, 0.05f), new Vector3(0.12f, 0.08f, 0.24f), boots);

        // Koruyucu Muska kabarcığı
        var bubble = Part(PrimitiveType.Sphere, player.transform, "Koruma Kabarcığı", new Vector3(0f, 0.9f, 0f), new Vector3(1.6f, 2.1f, 1.6f), shieldMat);
        bubble.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        bubble.SetActive(false);

        var capsule = player.AddComponent<CapsuleCollider>();
        capsule.center = new Vector3(0f, 0.85f, 0f);
        capsule.height = 1.7f;
        capsule.radius = 0.4f;
        capsule.isTrigger = true;
        var rb = player.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        player.AddComponent<SwipeInput>();
        var pc = player.AddComponent<PlayerController>();

        // Parçacık efektleri
        var fireflies = MakeFireflies(player.transform, fireflyMat);
        MakeWaterMist(player.transform, mistMat);
        var runDust = MakeRunDust(player.transform, dustMat);
        var landDust = MakeLandDust(player.transform, dustMat);
        var splash = MakeSplash(splashMat);

        var visuals = player.AddComponent<PlayerVisuals>();
        visuals.player = pc;
        visuals.model = m;
        visuals.hips = hips;
        visuals.spine = spine;
        visuals.head = head;
        visuals.braid = braid;
        visuals.shoulderL = shoulderL;
        visuals.elbowL = elbowL;
        visuals.shoulderR = shoulderR;
        visuals.elbowR = elbowR;
        visuals.hipL = hipL;
        visuals.kneeL = kneeL;
        visuals.hipR = hipR;
        visuals.kneeR = kneeR;
        visuals.bootRenderers = new[]
        {
            shinL.GetComponent<Renderer>(), footL.GetComponent<Renderer>(),
            shinR.GetComponent<Renderer>(), footR.GetComponent<Renderer>()
        };
        visuals.bootNormal = boots;
        visuals.bootPower = spring;
        visuals.shieldBubble = bubble;
        visuals.runDust = runDust;
        visuals.landDust = landDust;
        visuals.splash = splash;
        visuals.coatMaterial = raincoat;
        visuals.pantsMaterial = pants;
        visuals.hairMaterial = hair;
        visuals.hood = hood;
        visuals.accessories = accessories;

        // İndirilmiş gerçek 3D modeller varsa (Assets/Modeller/...) onları da ekle
        ModelKurulumu.EnsureFolders();
        var realModels = new GameObject[CharacterDef.All.Length];
        var realControllers = new RuntimeAnimatorController[CharacterDef.All.Length];
        ModelKurulumu.Result defneModel = ModelKurulumu.Prepare(CharacterDef.All[0].folder, null);
        for (int i = 0; i < CharacterDef.All.Length; i++)
        {
            var r = i == 0 ? defneModel : ModelKurulumu.Prepare(CharacterDef.All[i].folder, defneModel);
            if (r == null || r.model == null || r.controller == null) continue;
            var inst = ModelKurulumu.Instantiate(r, player.transform, 1.7f, "Gerçek Model - " + CharacterDef.All[i].name);
            inst.SetActive(false);
            realModels[i] = inst;
            realControllers[i] = r.controller;
        }
        visuals.realModels = realModels;
        visuals.realControllers = realControllers;

        // ---------------- Yol ve dekor ----------------
        var trackGo = new GameObject("Yol Üretici");
        var deco = trackGo.AddComponent<SwampDecorator>();
        deco.postMaterial = post;
        deco.barkMaterial = bark;
        deco.mossMaterial = moss;
        deco.leafMaterial = leaf;
        deco.reedMaterial = reed;
        deco.cattailMaterial = cattail;
        deco.lilyMaterial = lily;
        deco.flowerMaterial = flower;
        deco.rockMaterial = rock;

        var tg = trackGo.AddComponent<TrackGenerator>();
        tg.plankMaterial = plank;
        tg.plankAltMaterial = plankAlt;
        tg.junctionMaterial = junction;
        tg.lineMaterial = line;
        tg.signMaterial = sign;
        tg.player = pc;
        tg.decorator = deco;
        pc.track = tg;

        var spawner = trackGo.AddComponent<ObstacleSpawner>();
        spawner.barkMaterial = bark;
        spawner.logEndMaterial = logEnd;
        spawner.mossMaterial = moss;
        spawner.vineMaterial = vine;
        spawner.leafMaterial = leaf;
        spawner.postMaterial = post;
        spawner.crocMaterial = croc;
        spawner.crocBellyMaterial = crocBelly;
        spawner.crocEyeMaterial = crocEye;
        spawner.coinMaterial = coin;
        spawner.coinInnerMaterial = coinInner;
        spawner.magnetMaterial = magnetRed;
        spawner.metalMaterial = metal;
        spawner.shoeMaterial = shoe;
        spawner.soleMaterial = sole;
        spawner.springMaterial = spring;
        spawner.rocketMaterial = rocketBody;
        spawner.rocketRedMaterial = rocketRed;
        spawner.flameMaterial = flame;
        spawner.shieldMaterial = shieldGlow;
        spawner.gemMaterial = gem;
        tg.spawner = spawner;

        // Defne'nin elindeki mıknatıs ve sırtındaki roket (yoldaki eşyalarla aynı tasarım)
        spawner.BuildMagnet(magnetHold, 0.45f);
        magnetHold.gameObject.SetActive(false);
        spawner.BuildRocket(rocketHold, 1.3f);
        rocketHold.GetChild(0).localRotation = Quaternion.identity;
        var rocketFlame = MakeRocketFlame(rocketHold, fireflyMat);
        rocketHold.gameObject.SetActive(false);
        visuals.magnetInHand = magnetHold.gameObject;
        visuals.rocketPack = rocketHold.gameObject;
        visuals.rocketFlame = rocketFlame;

        // Kovalayan Bataklık Canavarı
        var monster = BuildMonster(pc, monsterSkin, monsterMoss, monsterEye, monsterTeeth, monsterMouth);
        // Canavarın kendi animasyonu yoksa Defne'nin animasyonlarını kullanır (insansı modellerde uyar)
        var monsterModel = ModelKurulumu.Prepare(ModelKurulumu.MonsterFolder, defneModel);
        if (monsterModel != null && monsterModel.model != null && monsterModel.controller != null)
        {
            var inst = ModelKurulumu.Instantiate(monsterModel, monster.transform, 2.4f, "Gerçek Canavar Modeli");
            monster.model.gameObject.SetActive(false); // basit canavarı gizle
            monster.animator = inst.GetComponentInChildren<Animator>();
        }

        // Sesler (müzik, ortam, efektler)
        new GameObject("Sesler").AddComponent<SoundFx>();

        // Anlık efektler (toplama parıltısı, güç alma, engel kırma)
        var hub = new GameObject("Efektler").AddComponent<EffectsHub>();
        hub.collectBurst = MakeBurst("Toplama Parıltısı", hub.transform, fireflyMat, 0.35f, 1.5f, 3.5f, 0.08f, 0.18f, 0f);
        hub.powerUpBurst = MakeBurst("Güç Parıltısı", hub.transform, fireflyMat, 0.6f, 2f, 6f, 0.12f, 0.3f, 0f);
        hub.smashBurst = MakeBurst("Kırılma", hub.transform, chipMat, 0.9f, 3f, 7f, 0.1f, 0.25f, 2f);

        waterSurface.follow = player.transform;

        // Kamera takibi ve oyun yöneticisi
        var follow = camGo.AddComponent<CameraFollow>();
        follow.target = pc;
        camGo.transform.position = new Vector3(0f, 3.2f, -6f);
        camGo.transform.LookAt(new Vector3(0f, 1f, 5f));

        var gm = new GameObject("Oyun Yöneticisi").AddComponent<GameManager>();
        gm.player = pc;
        gm.monster = monster;
        gm.visuals = visuals;

        // ---------------- Kaydet ----------------
        EditorSceneManager.SaveScene(scene, ScenePath);

        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(s => s.path == ScenePath);
        list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        AssetDatabase.SaveAssets();

        Selection.activeGameObject = player;
        EditorUtility.DisplayDialog("Bataklık Kaçışı",
            "Test sahnesi hazır!\n\nPlay (▶) tuşuna bas ve ok tuşlarıyla ya da fareyle kaydırarak dene.",
            "Tamam");
    }

    // ================= Yardımcılar =================

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static GameObject Part(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.layer = 2;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static Material MakeMat(string name, Color color, float smoothness, Texture2D tex = null, Vector2 tiling = default)
    {
        string path = $"{MatFolder}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        if (tex != null)
        {
            mat.SetTexture("_BaseMap", tex);
            mat.SetTextureScale("_BaseMap", tiling == default ? Vector2.one : tiling);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// Parlak, hafif kendi ışığı olan malzeme (altın, eşyalar).
    static Material MakeShiny(string name, Color color, Color emission, float metallic, float smoothness)
    {
        var mat = MakeMat(name, color, smoothness);
        mat.SetFloat("_Metallic", metallic);
        mat.SetColor("_EmissionColor", emission);
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static ParticleSystem MakeRocketFlame(Transform parent, Material mat)
    {
        var ps = NewSystem("Roket Alevi", parent, mat);
        ps.transform.localPosition = new Vector3(0f, -0.55f, 0f);
        ps.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // aşağı doğru
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        main.maxParticles = 40;
        var em = ps.emission;
        em.rateOverTime = 60f;
        em.enabled = false;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 10f;
        shape.radius = 0.05f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.1f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
        return ps;
    }

    /// Kambur, uzun kollu, yosunlu, parlayan gözlü bataklık canavarı. Ayak hizası kök noktasıdır.
    static MonsterChaser BuildMonster(PlayerController pc, Material skin, Material moss, Material eye, Material teeth, Material mouth)
    {
        var root = new GameObject("Bataklık Canavarı");
        root.transform.position = new Vector3(0f, 0f, -5f);
        var model = Joint("Model", root.transform, Vector3.zero);

        Transform hips = Joint("Kalça", model, new Vector3(0f, 0.95f, 0f));
        Part(PrimitiveType.Sphere, hips, "Bel", Vector3.zero, new Vector3(0.7f, 0.5f, 0.55f), skin);

        Transform torso = Joint("Gövde", hips, new Vector3(0f, 0.1f, 0f));
        Part(PrimitiveType.Sphere, torso, "Göğüs", new Vector3(0f, 0.4f, 0.05f), new Vector3(1.0f, 0.85f, 0.75f), skin);
        Part(PrimitiveType.Sphere, torso, "Kambur", new Vector3(0f, 0.62f, -0.2f), new Vector3(0.85f, 0.6f, 0.65f), moss);
        for (int i = 0; i < 7; i++)
        {
            float x = -0.42f + i * 0.14f;
            float len = 0.25f + Hash(i * 7 + 3) * 0.25f;
            Part(PrimitiveType.Cube, torso, "Yosun Saçak", new Vector3(x, 0.55f - len * 0.5f, -0.38f + Mathf.Abs(x) * 0.2f),
                new Vector3(0.07f, len, 0.05f), moss);
        }

        Transform head = Joint("Baş", torso, new Vector3(0f, 0.78f, 0.38f));
        Part(PrimitiveType.Sphere, head, "Kafa", new Vector3(0f, 0.05f, 0.05f), new Vector3(0.55f, 0.42f, 0.55f), skin);
        Part(PrimitiveType.Sphere, head, "Kafa Yosunu", new Vector3(0f, 0.2f, -0.02f), new Vector3(0.5f, 0.18f, 0.48f), moss);
        Part(PrimitiveType.Cube, head, "Kaş", new Vector3(0f, 0.13f, 0.26f), new Vector3(0.42f, 0.07f, 0.1f), skin);
        Part(PrimitiveType.Sphere, head, "Sol Göz", new Vector3(-0.12f, 0.07f, 0.27f), new Vector3(0.11f, 0.08f, 0.06f), eye);
        Part(PrimitiveType.Sphere, head, "Sağ Göz", new Vector3(0.12f, 0.07f, 0.27f), new Vector3(0.11f, 0.08f, 0.06f), eye);
        Part(PrimitiveType.Cube, head, "Ağız İçi", new Vector3(0f, -0.1f, 0.22f), new Vector3(0.34f, 0.08f, 0.14f), mouth);
        for (int i = 0; i < 4; i++)
            Part(PrimitiveType.Cube, head, "Üst Diş", new Vector3(-0.12f + i * 0.08f, -0.07f, 0.29f), new Vector3(0.035f, 0.07f, 0.035f), teeth);
        Transform jaw = Joint("Çene", head, new Vector3(0f, -0.1f, 0.08f));
        Part(PrimitiveType.Cube, jaw, "Alt Çene", new Vector3(0f, -0.05f, 0.14f), new Vector3(0.4f, 0.09f, 0.3f), skin);
        for (int i = 0; i < 3; i++)
            Part(PrimitiveType.Cube, jaw, "Alt Diş", new Vector3(-0.08f + i * 0.08f, 0.02f, 0.26f), new Vector3(0.035f, 0.06f, 0.035f), teeth);

        Transform[] shoulders = new Transform[2], elbows = new Transform[2];
        for (int s = 0; s < 2; s++)
        {
            float sx = s == 0 ? -1f : 1f;
            string side = s == 0 ? "Sol" : "Sağ";
            Transform sh = Joint(side + " Omuz", torso, new Vector3(sx * 0.5f, 0.6f, 0.05f));
            Part(PrimitiveType.Sphere, sh, side + " Omuz Yosunu", new Vector3(0f, 0.05f, 0f), new Vector3(0.32f, 0.22f, 0.32f), moss);
            Part(PrimitiveType.Capsule, sh, side + " Üst Kol", new Vector3(0f, -0.3f, 0f), new Vector3(0.2f, 0.32f, 0.2f), skin);
            Transform el = Joint(side + " Dirsek", sh, new Vector3(0f, -0.6f, 0f));
            Part(PrimitiveType.Capsule, el, side + " Ön Kol", new Vector3(0f, -0.28f, 0f), new Vector3(0.17f, 0.3f, 0.17f), skin);
            Part(PrimitiveType.Sphere, el, side + " El", new Vector3(0f, -0.62f, 0.02f), new Vector3(0.24f, 0.18f, 0.24f), skin);
            for (int f = -1; f <= 1; f++)
                Part(PrimitiveType.Cube, el, side + " Pençe", new Vector3(f * 0.07f, -0.75f, 0.06f), new Vector3(0.035f, 0.14f, 0.035f), teeth);
            shoulders[s] = sh;
            elbows[s] = el;
        }

        Transform[] hipJ = new Transform[2], knees = new Transform[2];
        for (int s = 0; s < 2; s++)
        {
            float sx = s == 0 ? -1f : 1f;
            string side = s == 0 ? "Sol" : "Sağ";
            Transform hj = Joint(side + " Bacak", hips, new Vector3(sx * 0.25f, -0.05f, 0f));
            Part(PrimitiveType.Capsule, hj, side + " Uyluk", new Vector3(0f, -0.22f, 0f), new Vector3(0.28f, 0.26f, 0.28f), skin);
            Transform kn = Joint(side + " Diz", hj, new Vector3(0f, -0.45f, 0f));
            Part(PrimitiveType.Capsule, kn, side + " Baldır", new Vector3(0f, -0.2f, 0f), new Vector3(0.22f, 0.22f, 0.22f), skin);
            Part(PrimitiveType.Cube, kn, side + " Ayak", new Vector3(0f, -0.42f, 0.1f), new Vector3(0.26f, 0.1f, 0.4f), skin);
            hipJ[s] = hj;
            knees[s] = kn;
        }

        // Canavar oyuncunun yerden çıkan ışınına takılmasın
        foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;

        var mc = root.AddComponent<MonsterChaser>();
        mc.player = pc;
        mc.model = model;
        mc.torso = torso;
        mc.head = head;
        mc.jaw = jaw;
        mc.shoulderL = shoulders[0]; mc.elbowL = elbows[0];
        mc.shoulderR = shoulders[1]; mc.elbowR = elbows[1];
        mc.hipL = hipJ[0]; mc.kneeL = knees[0];
        mc.hipR = hipJ[1]; mc.kneeR = knees[1];
        return mc;
    }

    static Transform Joint(string name, Transform parent, Vector3 pos)
    {
        var go = new GameObject(name) { layer = 2 };
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        return go.transform;
    }

    static Material MakeUnlit(string name, Color color)
    {
        string path = $"{MatFolder}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static ParticleSystem MakeBurst(string name, Transform parent, Material mat, float lifetime,
        float minSpeed, float maxSpeed, float minSize, float maxSize, float gravity)
    {
        var ps = NewSystem(name, parent, mat);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.gravityModifier = gravity;
        main.maxParticles = 300;

        var em = ps.emission;
        em.rateOverTime = 0f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FadeInOut(Color.white, 0.02f, 0.5f);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
        return ps;
    }

    static Material MakeParticleMat(string name, Texture2D tex, Color color, bool additive)
    {
        string path = $"{MatFolder}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Surface", 1f);                 // saydam
        mat.SetFloat("_Blend", additive ? 2f : 0f);   // 2 = toplamalı (parlayan), 0 = alfa
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static VolumeProfile MakeVolumeProfile()
    {
        AssetDatabase.DeleteAsset(ProfilePath);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, ProfilePath);

        // Bloom: sadece 1'in üstündeki (HDR) parlak şeyler parlar → ateş böcekleri, fener, muska.
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.95f);
        bloom.intensity.Override(1.1f);
        bloom.scatter.Override(0.6f);
        bloom.tint.Override(new Color(1f, 0.9f, 0.7f));
        bloom.highQualityFiltering.Override(false); // mobil için hafif
        bloom.downscale.Override(BloomDownscaleMode.Quarter);
        bloom.maxIterations.Override(5);

        var tone = profile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.ACES);

        // Alacakaranlık renk tonu: hafif sıcak, biraz kontrast
        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.45f);
        color.contrast.Override(18f);
        color.saturation.Override(12f);
        color.colorFilter.Override(new Color(1f, 0.93f, 0.82f));
        color.hueShift.Override(0f);

        // Kenarları koyu yeşilimsi karart
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.3f);
        vignette.smoothness.Override(0.5f);
        vignette.color.Override(new Color(0.03f, 0.07f, 0.04f));

        foreach (var c in profile.components)
        {
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, profile);
        }
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    // ---------------- Parçacıklar ----------------

    static ParticleSystem NewSystem(string name, Transform parent, Material mat)
    {
        var go = new GameObject(name);
        go.layer = 2;
        if (parent) go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        return ps;
    }

    static Gradient FadeInOut(Color c, float inT, float outT)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, inT), new GradientAlphaKey(1f, outT), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    static ParticleSystem MakeFireflies(Transform player, Material mat)
    {
        var ps = NewSystem("Ateş Böcekleri (ortam)", player, mat);
        ps.transform.localPosition = new Vector3(0f, 1.5f, 22f);
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.15f);
        main.maxParticles = 140;

        var em = ps.emission;
        em.rateOverTime = 22f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(34f, 4f, 50f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.7f;
        noise.frequency = 0.4f;
        noise.scrollSpeed = 0.4f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FadeInOut(Color.white, 0.15f, 0.8f);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        var curve = new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.25f, 1f), new Keyframe(0.5f, 0.5f),
            new Keyframe(0.75f, 1f), new Keyframe(1f, 0.6f));
        size.size = new ParticleSystem.MinMaxCurve(1f, curve);
        return ps;
    }

    // Su üstünde yavaşça süzülen sis bulutçukları. Az sayıda, düşük saydamlık;
    // ekranı kaplayan dev parçacık olmasın diye ekran boyutu sınırlı (mobil için önemli).
    static ParticleSystem MakeWaterMist(Transform player, Material mat)
    {
        var ps = NewSystem("Su Sisi", player, mat);
        ps.transform.localPosition = new Vector3(0f, -0.4f, 28f);
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
        main.startSize = new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.maxParticles = 45;

        var em = ps.emission;
        em.rateOverTime = 5f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(46f, 0.8f, 60f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);   // hafif rüzgâr
        vel.y = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FadeInOut(Color.white, 0.3f, 0.65f);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.3f));

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.maxParticleSize = 0.35f;   // ekranın en fazla %35'i kadar büyüyebilir
        r.sortingFudge = 10f;
        return ps;
    }

    // Alacakaranlık gökyüzü: ufukta sis rengine birebir uyan, güneş tarafı turuncu,
    // yukarısı morumsu bir renk geçişi. Tek bir küçük doku, mobilde çok ucuz.
    static Material MakeSkybox(Vector3 lightForward, Color fogColor)
    {
        const int W = 512, H = 256;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        Vector3 sunDir = -lightForward.normalized;
        Color horizonWarm = new Color(0.98f, 0.62f, 0.32f);
        Color low = new Color(0.55f, 0.55f, 0.45f);
        Color mid = new Color(0.36f, 0.38f, 0.5f);
        Color top = new Color(0.14f, 0.16f, 0.3f);
        var px = new Color[W * H];
        for (int y = 0; y < H; y++)
        {
            float v = (y + 0.5f) / H;
            float lat = (1f - v) * Mathf.PI;            // Unity Panoramic eşlemesiyle aynı
            float ny = Mathf.Cos(lat);
            for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f) / W;
                float lon = (0.5f - u) * 2f * Mathf.PI;
                var n = new Vector3(Mathf.Sin(lat) * Mathf.Cos(lon), ny, Mathf.Sin(lat) * Mathf.Sin(lon));
                Color c;
                if (ny <= 0f) c = fogColor;                         // ufkun altı = sis
                else
                {
                    float h = ny;
                    c = Color.Lerp(fogColor, low, Mathf.SmoothStep(0f, 1f, h / 0.08f));
                    c = Color.Lerp(c, mid, Mathf.SmoothStep(0f, 1f, (h - 0.06f) / 0.3f));
                    c = Color.Lerp(c, top, Mathf.SmoothStep(0f, 1f, (h - 0.35f) / 0.65f));
                }
                float d = Mathf.Max(0f, Vector3.Dot(n, sunDir));
                float band = Mathf.Exp(-Mathf.Abs(ny) * 9f);        // ufuk çizgisinde yoğun
                c += horizonWarm * (Mathf.Pow(d, 6f) * 0.55f * band + Mathf.Pow(d, 60f) * 0.5f);
                if (d > 0.9993f) c = new Color(1f, 0.9f, 0.7f);    // güneş diski
                px[y * W + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply();

        string texPath = $"{TexFolder}/Gokyuzu_Doku.png";
        File.WriteAllBytes(texPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
        imp.mipmapEnabled = false;                 // mipmap gökyüzünde dikiş izi yapar
        imp.wrapModeU = TextureWrapMode.Repeat;
        imp.wrapModeV = TextureWrapMode.Clamp;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.SaveAndReimport();
        var skyTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

        string path = $"{MatFolder}/Gokyuzu.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Skybox/Panoramic"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetTexture("_MainTex", skyTex);
        mat.SetFloat("_Mapping", 1f);      // Latitude-Longitude
        mat.SetFloat("_ImageType", 0f);    // 360°
        mat.SetFloat("_Exposure", 1f);
        mat.SetFloat("_Rotation", 0f);
        mat.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f)); // 0.5 = renk olduğu gibi
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static ParticleSystem MakeRunDust(Transform player, Material mat)
    {
        var ps = NewSystem("Koşu Tozu", player, mat);
        ps.transform.localPosition = new Vector3(0f, 0.05f, -0.2f);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        main.gravityModifier = -0.05f;
        main.maxParticles = 60;

        var em = ps.emission;
        em.rateOverTime = 14f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.2f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FadeInOut(Color.white, 0.1f, 0.4f);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
        return ps;
    }

    static ParticleSystem MakeLandDust(Transform player, Material mat)
    {
        var ps = NewSystem("İniş Tozu", player, mat);
        ps.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        ps.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.3f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
        main.maxParticles = 30;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 85f;
        shape.radius = 0.3f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FadeInOut(Color.white, 0.05f, 0.3f);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.8f));
        return ps;
    }

    static ParticleSystem MakeSplash(Material mat)
    {
        var ps = NewSystem("Su Sıçraması", null, mat);
        ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.4f);
        main.gravityModifier = 1.6f;
        main.maxParticles = 120;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 70), new ParticleSystem.Burst(0.1f, 25) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 28f;
        shape.radius = 0.5f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FadeInOut(Color.white, 0.02f, 0.6f);
        return ps;
    }

    // ---------------- Prosedürel dokular ----------------

    static Texture2D SaveTexture(string name, Texture2D tex, TextureWrapMode wrap, bool alpha)
    {
        string path = $"{TexFolder}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.wrapMode = wrap;
        imp.alphaIsTransparency = alpha;
        imp.mipmapEnabled = true;
        imp.anisoLevel = 4;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static float Hash(int n)
    {
        n = (n << 13) ^ n;
        return 1f - ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 1073741824f * 0.5f;
    }

    static Texture2D MakePlankTexture()
    {
        const int S = 256, rows = 4, rowH = S / rows;
        var tex = new Texture2D(S, S, TextureFormat.RGB24, true);
        Color light = new Color(0.62f, 0.45f, 0.27f);
        Color dark = new Color(0.38f, 0.25f, 0.13f);
        for (int y = 0; y < S; y++)
        {
            int row = y / rowH;
            int inRow = y % rowH;
            float tone = 0.8f + 0.25f * Hash(row * 17 + 3);
            int seam = (int)(Hash(row * 31 + 7) * S) % S;
            for (int x = 0; x < S; x++)
            {
                float grain = Mathf.PerlinNoise(x * 0.015f + row * 9.7f, y * 0.35f);
                float fine = Mathf.PerlinNoise(x * 0.08f + row * 3.1f, y * 1.3f);
                Color c = Color.Lerp(dark, light, grain * 0.7f + fine * 0.3f) * tone;
                if (inRow < 3 || Mathf.Abs(x - seam) < 2) c *= 0.35f;           // tahta araları
                else if (inRow < 5 || inRow > rowH - 3) c *= 0.8f;               // kenar gölgesi
                int nx = (seam + S / 2) % S;
                if (Mathf.Abs(x - nx) < 3 && (inRow == rowH / 3 || inRow == 2 * rowH / 3)) c = new Color(0.2f, 0.18f, 0.16f); // çiviler
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    static Texture2D MakeWaterTexture()
    {
        const int S = 256;
        var tex = new Texture2D(S, S, TextureFormat.RGB24, true);
        Color deep = new Color(0.08f, 0.15f, 0.09f);
        Color mid = new Color(0.17f, 0.27f, 0.15f);
        Color algae = new Color(0.27f, 0.38f, 0.13f);
        var waves = new[] { (2, 1, 0.3f), (-1, 3, 1.7f), (4, -2, 2.9f), (5, 4, 0.8f), (-6, 5, 4.1f), (9, 2, 5.3f) };
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                float sum = 0f, wsum = 0f;
                for (int i = 0; i < waves.Length; i++)
                {
                    var (fx, fy, ph) = waves[i];
                    float w = 1f / (1 + i);
                    sum += Mathf.Sin(2f * Mathf.PI * (fx * u + fy * v) + ph) * w;
                    wsum += w;
                }
                float n = 0.5f + 0.5f * sum / wsum;
                float spots = Mathf.Sin(2f * Mathf.PI * (3 * u + 7 * v) + 1.3f) * Mathf.Sin(2f * Mathf.PI * (-5 * u + 2 * v) + 0.4f);
                Color c = Color.Lerp(deep, mid, n);
                if (spots > 0.55f) c = Color.Lerp(c, algae, Mathf.InverseLerp(0.55f, 0.9f, spots));
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return tex;
    }

    static Texture2D MakeDotTexture()
    {
        const int S = 64;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, true);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a = Mathf.Pow(1f - d, 2.2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return tex;
    }
}
