using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Mixamo'dan (ya da başka yerden) indirilen FBX karakter modellerini ve animasyonlarını oyuna hazırlar.
///
/// Klasörler:  Assets/Modeller/Defne, Assets/Modeller/Canavar, Assets/Modeller/Bora ... (her karakter için)
/// - Klasördeki deri/mesh içeren FBX = karakter modeli.
/// - Diğer FBX'ler = animasyonlar. Dosya adından ne olduğu anlaşılır:
///     kosu/run, zipla/jump, kayma/slide, dusme/fall, olum/death/dying, bekle/idle, tokezle/stumble, ucus/fly, kukre/roar
/// - Animasyonu olmayan karakterler Defne'nin animasyonlarını kullanır (insansı modellerde otomatik uyar).
/// </summary>
public static class ModelKurulumu
{
    public const string Root = "Assets/Modeller";
    public const string MonsterFolder = "Canavar";

    public class Result
    {
        public GameObject model;
        public RuntimeAnimatorController controller;
        public Material material;
        public List<string> clipNames = new List<string>();
    }

    // Durum adı -> dosya adında aranacak kelimeler
    static readonly (string state, string[] keys)[] Roles =
    {
        ("DeathForward", new[] { "forward death", "death forward", "yuzustu", "dying forward" }),
        ("Death", new[] { "death", "dying", "olum", "olme" }),
        ("Stumble", new[] { "stumble", "tokez", "trip" }),
        ("Slide", new[] { "slide", "kayma", "kaydir" }),
        ("Jump", new[] { "jump", "zipla", "leap" }),
        ("Fall", new[] { "fall", "dusme", "dusus" }),
        ("Fly", new[] { "fly", "flying", "ucus", "ucma", "superhero" }),
        ("Roar", new[] { "roar", "kukre", "scream" }),
        ("Idle", new[] { "idle", "bekle", "breathing", "standing" }),
        ("Run", new[] { "run", "kosu", "kosma", "sprint", "jog", "jogging", "walk", "yuru" }),
    };

    static readonly HashSet<string> LoopStates = new HashSet<string> { "Run", "Idle", "Fly" };

    [MenuItem("Bataklık Kaçışı/Model Klasörlerini Aç ve Hazırla")]
    public static void MenuPrepare()
    {
        EnsureFolders();
        var sb = new System.Text.StringBuilder();
        Result defne = Prepare(CharacterDef.All[0].folder, null);
        sb.AppendLine(Describe("Defne", defne));
        for (int i = 1; i < CharacterDef.All.Length; i++)
            sb.AppendLine(Describe(CharacterDef.All[i].name, Prepare(CharacterDef.All[i].folder, defne)));
        sb.AppendLine(Describe("Canavar", Prepare(MonsterFolder, defne)));
        sb.AppendLine("\nSonra: Bataklık Kaçışı → Test Sahnesini Kur.");
        EditorUtility.DisplayDialog("Bataklık Kaçışı - Modeller", sb.ToString(), "Tamam");
        EditorUtility.RevealInFinder($"{Root}/Defne");
    }

    static string Describe(string name, Result r)
    {
        if (r == null || r.model == null) return $"{name}: model yok (basit model kullanılacak)";
        return $"{name}: model VAR, animasyonlar: {(r.clipNames.Count > 0 ? string.Join(", ", r.clipNames) : "Defne'ninkiler")}";
    }

    public static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets", "Modeller");
        foreach (var c in CharacterDef.All)
            if (!AssetDatabase.IsValidFolder($"{Root}/{c.folder}")) AssetDatabase.CreateFolder(Root, c.folder);
        if (!AssetDatabase.IsValidFolder($"{Root}/{MonsterFolder}")) AssetDatabase.CreateFolder(Root, MonsterFolder);
    }

    /// Bir klasördeki modeli ve animasyonları hazırlar. Animasyon yoksa fallback'in (Defne) kliplerini kullanır.
    public static Result Prepare(string folder, Result fallback)
    {
        string dir = $"{Root}/{folder}";
        if (!AssetDatabase.IsValidFolder(dir)) return null;

        string[] fbxs = Directory.GetFiles(dir, "*.fbx", SearchOption.TopDirectoryOnly);
        if (fbxs.Length == 0) return null;

        var result = new Result();
        var clips = new Dictionary<string, AnimationClip>();

        // 1) Hepsini insansı (Humanoid) olarak içe aktar
        foreach (string f in fbxs)
        {
            string path = f.Replace('\\', '/');
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) continue;
            bool changed = false;
            if (imp.animationType != ModelImporterAnimationType.Human)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                changed = true;
            }
            if (imp.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription)
            {
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                changed = true;
            }
            if (changed) imp.SaveAndReimport();
        }

        // 1b) Modeli (deri/mesh olan dosya) bul. Animasyon dosyaları onun iskeletini kullansın:
        //     Mixamo'nun "Without Skin" dosyalarının kendi iskelet ayarı kollarda/bacaklarda bükülmeye yol açar.
        string modelPath = null;
        foreach (string f in fbxs)
        {
            string path = f.Replace('\\', '/');
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go != null && go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null &&
                (modelPath == null || RoleOf(Path.GetFileNameWithoutExtension(path)) == null))
                modelPath = path;
        }
        Avatar modelAvatar = null;
        if (modelPath != null)
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(modelPath))
                if (o is Avatar av && av.isValid && av.isHuman) { modelAvatar = av; break; }
        if (modelAvatar != null)
        {
            foreach (string f in fbxs)
            {
                string path = f.Replace('\\', '/');
                if (path == modelPath) continue;
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;
                if (imp.avatarSetup == ModelImporterAvatarSetup.CopyFromOther && imp.sourceAvatar == modelAvatar) continue;
                imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                imp.sourceAvatar = modelAvatar;
                imp.SaveAndReimport();
            }
        }

        // 2) Modeli bul, animasyon rollerini ayarla
        foreach (string f in fbxs)
        {
            string path = f.Replace('\\', '/');
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (imp == null || go == null) continue;

            string role = RoleOf(Path.GetFileNameWithoutExtension(path));
            bool hasMesh = go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null;
            if (hasMesh && (result.model == null || role == null)) result.model = go;
            if (hasMesh && path == modelPath) result.material = BuildMaterial(path, imp, folder);

            if (role == null || clips.ContainsKey(role)) continue;
            SetupClip(imp, role, path);
            var clip = FirstClip(path);
            if (clip) { clips[role] = clip; result.clipNames.Add(role); }
        }

        if (result.model == null) return result;

        // 3) Animasyon kontrolcüsü: bu klasörde klip yoksa Defne'ninkini kullan
        if (clips.Count == 0 && fallback != null) result.controller = fallback.controller;
        else if (clips.Count > 0) result.controller = BuildController($"{dir}/{folder}_Animasyon.controller", clips);
        return result;
    }

    static string RoleOf(string fileName)
    {
        string n = fileName.ToLowerInvariant()
            .Replace('ı', 'i').Replace('ş', 's').Replace('ğ', 'g').Replace('ü', 'u').Replace('ö', 'o').Replace('ç', 'c')
            .Replace('_', ' ').Replace('-', ' ');
        foreach (var (state, keys) in Roles)
            foreach (string k in keys)
                if (n.Contains(k)) return state;
        return null;
    }

    static void SetupClip(ModelImporter imp, string role, string path)
    {
        // Her seferinde dosyadaki tam animasyondan başla (menü tekrar çalıştırılınca da aynı sonucu versin)
        var clips = imp.defaultClipAnimations;
        if (clips.Length == 0) return;
        bool loop = LoopStates.Contains(role);
        bool trim = role == "Jump" || role == "Slide";

        // 1) Kırpılacaksa önce yüksekliği serbest bırakıp içe aktar, gövdenin ne zaman havada / yerde olduğunu ölç
        foreach (var c in clips) Configure(c, loop, !trim);
        imp.clipAnimations = clips;
        imp.SaveAndReimport();
        if (!trim) return;

        var clip = FirstClip(path);
        if (clip != null && FindActiveWindow(clip, role == "Jump", out float t0, out float t1))
        {
            float fr = clip.frameRate > 0f ? clip.frameRate : 30f;
            clips = imp.clipAnimations;
            foreach (var c in clips)
            {
                float start = c.firstFrame;
                c.firstFrame = start + Mathf.Floor(t0 * fr);
                c.lastFrame = Mathf.Min(c.lastFrame, start + Mathf.Ceil(t1 * fr));
            }
            imp.clipAnimations = clips;
            Debug.Log($"{path}: {role} animasyonu {t0:0.00}-{t1:0.00} sn arasına kırpıldı.");
        }
        // 2) Yüksekliği kilitle: zıplama yüksekliğini oyunun kodu yapar, animasyon ayrıca kaldırmasın
        clips = imp.clipAnimations;
        foreach (var c in clips) Configure(c, loop, true);
        imp.clipAnimations = clips;
        imp.SaveAndReimport();
    }

    static void Configure(ModelImporterClipAnimation c, bool loop, bool lockHeight)
    {
        c.loopTime = loop;
        c.loopPose = loop;
        // Karakter yerinde kalsın: yatay hareket ve dönüş pozun içinde kalır, ileri kaymaz
        c.lockRootRotation = true;
        c.lockRootPositionXZ = true;
        // Gövde (kütle merkezi) hep ortada kalsın, yönü kalçaya göre: koşarken sağa sola titreme/salınma olmaz
        c.keepOriginalOrientation = false;
        c.keepOriginalPositionXZ = false;
        c.lockRootHeightY = lockHeight;
        c.keepOriginalPositionY = true;
        c.heightFromFeet = false;
    }

    /// Zıplamada gövdenin havada olduğu, kaymada yere yakın olduğu zaman aralığını bulur
    /// (hazırlanma ve kalkma kısımları atılır).
    static bool FindActiveWindow(AnimationClip clip, bool up, out float t0, out float t1)
    {
        t0 = 0f;
        t1 = clip.length;
        AnimationCurve curve = null;
        foreach (var b in AnimationUtility.GetCurveBindings(clip))
            if (b.propertyName == "RootT.y") { curve = AnimationUtility.GetEditorCurve(clip, b); break; }
        if (curve == null || curve.length < 2 || clip.length < 0.3f) return false;

        int n = Mathf.Max(2, Mathf.CeilToInt(clip.length * 60f));
        float startV = curve.Evaluate(0f), ext = startV;
        for (int i = 0; i <= n; i++)
        {
            float v = curve.Evaluate(clip.length * i / n);
            ext = up ? Mathf.Max(ext, v) : Mathf.Min(ext, v);
        }
        float range = Mathf.Abs(ext - startV);
        if (range < 0.05f) return false;

        float thr = up ? startV + range * 0.12f : startV - range * 0.35f;
        bool found = false;
        for (int i = 0; i <= n; i++)
        {
            float t = clip.length * i / n;
            float v = curve.Evaluate(t);
            if (up ? v > thr : v < thr)
            {
                if (!found) { t0 = t; found = true; }
                t1 = t;
            }
        }
        if (!found) return false;
        t0 = Mathf.Max(0f, t0 - (up ? 0.1f : 0.05f));
        t1 = Mathf.Min(clip.length, t1 + 0.05f);
        return t1 - t0 > 0.2f;
    }

    static AnimationClip FirstClip(string path)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is AnimationClip c && !c.name.StartsWith("__preview__")) return c;
        return null;
    }

    /// Modelin dokularını çıkarır ve URP'ye uygun bir malzeme yapar (renk + normal haritası).
    static Material BuildMaterial(string path, ModelImporter imp, string folder)
    {
        string dir = Path.GetDirectoryName(path).Replace('\\', '/');
        string texDir = dir + "/Dokular";
        if (!AssetDatabase.IsValidFolder(texDir))
        {
            AssetDatabase.CreateFolder(dir, "Dokular");
            imp.ExtractTextures(texDir);
            AssetDatabase.Refresh();
        }

        Texture2D baseMap = null, normalMap = null;
        foreach (string g in AssetDatabase.FindAssets("t:Texture2D", new[] { texDir }))
        {
            string tp = AssetDatabase.GUIDToAssetPath(g);
            string n = Path.GetFileNameWithoutExtension(tp).ToLowerInvariant();
            if (n.Contains("normal"))
            {
                var ti = AssetImporter.GetAtPath(tp) as TextureImporter;
                if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    ti.SaveAndReimport();
                }
                normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
            }
            else if (n.Contains("diffuse") || n.Contains("basecolor") || n.Contains("albedo") || n.Contains("color"))
                baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
        }
        // Telefonda hafif olsun: büyük dokuları 2048'e düşür
        foreach (var t in new[] { baseMap, normalMap })
        {
            if (!t) continue;
            var ti = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) as TextureImporter;
            if (ti != null && ti.maxTextureSize > 2048) { ti.maxTextureSize = 2048; ti.SaveAndReimport(); }
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        string matPath = $"{dir}/{folder}_Malzeme.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.shader = shader;
        mat.SetColor("_BaseColor", Color.white);
        if (baseMap) { mat.SetTexture("_BaseMap", baseMap); mat.SetTexture("_MainTex", baseMap); }
        if (normalMap)
        {
            mat.SetTexture("_BumpMap", normalMap);
            mat.EnableKeyword("_NORMALMAP");
        }
        mat.SetFloat("_Smoothness", 0.25f);
        mat.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        if (!baseMap) Debug.LogWarning($"{folder}: renk dokusu (Diffuse) bulunamadı, model düz renkli görünecek.");
        return mat;
    }

    static AnimatorController BuildController(string path, Dictionary<string, AnimationClip> clips)
    {
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm = ctrl.layers[0].stateMachine;

        // Eksik durumlar için yedek klipler
        AnimationClip Get(params string[] names)
        {
            foreach (string n in names) if (clips.TryGetValue(n, out var c)) return c;
            return null;
        }
        var states = new (string name, AnimationClip clip)[]
        {
            ("Idle", Get("Idle")),   // yoksa oyun koşu pozunda durdurur
            ("Run", Get("Run", "Idle")),
            ("Jump", Get("Jump", "Fly", "Run")),
            ("Slide", Get("Slide", "Run")),
            ("Fall", Get("Fall", "Death", "Jump")),
            ("Death", Get("Death", "Fall")),
            ("DeathForward", Get("DeathForward", "Death", "Fall")),
            ("Stumble", Get("Stumble")),
            ("Fly", Get("Fly", "Jump", "Run")),
            ("Roar", Get("Roar", "Idle")),
        };
        foreach (var (name, clip) in states)
        {
            if (clip == null) continue;
            var st = sm.AddState(name);
            st.motion = clip;
            if (name == "Idle" || (name == "Run" && sm.defaultState == null)) sm.defaultState = st;
        }
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    /// Modeli sahneye koyar: boyunu ayarlar, çarpışma kutularını siler, gölgeyi açar.
    public static GameObject Instantiate(Result r, Transform parent, float targetHeight, string name)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(r.model);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;

        // Boyu ayarla (Mixamo modelleri genelde ~1.8 m)
        Bounds b = new Bounds(go.transform.position, Vector3.zero);
        bool any = false;
        foreach (var rend in go.GetComponentsInChildren<Renderer>(true))
        {
            if (!any) { b = rend.bounds; any = true; } else b.Encapsulate(rend.bounds);
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (r.material)
            {
                var mats = rend.sharedMaterials;
                for (int m = 0; m < mats.Length; m++) mats[m] = r.material;
                rend.sharedMaterials = mats;
            }
            if (rend is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
        }
        if (any && b.size.y > 0.01f)
        {
            float s = targetHeight / b.size.y;
            go.transform.localScale = Vector3.one * s;
            // Ayaklar yere bassın
            float bottom = (b.min.y - parent.position.y) * s;
            go.transform.localPosition = new Vector3(0f, -bottom, 0f);
        }

        var anim = go.GetComponentInChildren<Animator>();
        if (!anim) anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = r.controller;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        if (anim.avatar == null)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(r.model)))
                if (o is Avatar av) { anim.avatar = av; break; }
        }
        return go;
    }
}
