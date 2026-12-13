using UnityEngine;

/// <summary>
/// Defne'nin eklemli (kol, dirsek, bacak, diz, gövde, baş, saç örgüsü) gövdesini kodla canlandırır:
/// koşu adımları ve kol sallama, zıplama toplanması, kayarak eğilme, iniş esnemesi,
/// şerit değiştirirken yana yatma, çarpınca sırtüstü düşme, suya düşünce çırpınma.
/// Ayrıca güçlerin görsellerini (elde mıknatıs, parlayan ayakkabılar, sırtta roket, kalkan kabarcığı) açıp kapatır.
/// </summary>
public class PlayerVisuals : MonoBehaviour
{
    public PlayerController player;
    [Tooltip("Ayak hizasındaki görsel kök")]
    public Transform model;

    [Header("Eklemler")]
    public Transform hips;
    public Transform spine;
    public Transform head;
    public Transform shoulderL, elbowL, shoulderR, elbowR;
    public Transform hipL, kneeL, hipR, kneeR;
    public Transform braid;

    [Header("Güç görselleri")]
    public Renderer[] bootRenderers;
    public Material bootNormal;
    public Material bootPower;
    [Tooltip("Mıknatıs gücü açıkken elde görünen mıknatıs")]
    public GameObject magnetInHand;
    [Tooltip("Roket gücü açıkken sırtta görünen roket")]
    public GameObject rocketPack;
    public ParticleSystem rocketFlame;
    public GameObject shieldBubble;

    [Header("Efektler")]
    public ParticleSystem runDust;
    public ParticleSystem landDust;
    public ParticleSystem splash;
    public float waterLevel = -0.8f;

    [Header("Ayarlar")]
    public float poseSmooth = 24f;
    public float leanAngle = 14f;

    [Header("Gerçek 3D modeller (varsa)")]
    [Tooltip("Karakter sırasına göre gerçek modeller. Boş olan karakter için basit (kutulu) model kullanılır.")]
    public GameObject[] realModels;
    public RuntimeAnimatorController[] realControllers;

    [Header("Basit model görünüşü")]
    public Material coatMaterial;
    public Material pantsMaterial;
    public Material hairMaterial;
    public GameObject hood;
    [Tooltip("CharacterDef.accessory sırasına göre (0 = yok/kapüşon)")]
    public GameObject[] accessories;

    float hipsBaseY;
    float phase;
    bool wasGrounded = true;
    bool splashed;
    float landTimer;
    float lean;
    float deathTilt;
    bool bootsPowered;
    float stepTimer;

    Animator animator;
    Transform realRoot;
    string animState = "";
    float lastJumpVelocity;

    Transform magnetParent, rocketParent;
    UnityEngine.Pose magnetLocal, rocketLocal;

    void Awake()
    {
        if (magnetInHand)
        {
            magnetParent = magnetInHand.transform.parent;
            magnetLocal = new UnityEngine.Pose(magnetInHand.transform.localPosition, magnetInHand.transform.localRotation);
        }
        if (rocketPack)
        {
            rocketParent = rocketPack.transform.parent;
            rocketLocal = new UnityEngine.Pose(rocketPack.transform.localPosition, rocketPack.transform.localRotation);
        }
    }

    [Header("Vagon")]
    [Tooltip("Vagondayken karakter vagonun tabanında dursun diye ne kadar yükselsin")]
    public float cartLift = 0.45f;
    float lift;
    Vector3 realBasePos;

    void Start()
    {
        if (hips) hipsBaseY = hips.localPosition.y;
        SetupCharacter(SaveData.SelectedCharacter);
        if (player) player.OnRevive += ResetAfterRevive;
    }

    /// Reklamla devam edince ölüm pozunu sıfırla.
    void ResetAfterRevive()
    {
        deathTilt = 0f;
        splashed = false;
        animState = "";
        if (model)
        {
            model.localRotation = Quaternion.identity;
            model.localPosition = Vector3.zero;
        }
    }

    bool materialsCloned;

    /// Renk değiştirirken proje dosyasındaki malzemeler bozulmasın diye kopyalarıyla çalış.
    void CloneMaterials()
    {
        if (materialsCloned || !model) return;
        materialsCloned = true;
        Material coat = coatMaterial ? new Material(coatMaterial) : null;
        Material pants = pantsMaterial ? new Material(pantsMaterial) : null;
        Material hair = hairMaterial ? new Material(hairMaterial) : null;
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            if (coat && r.sharedMaterial == coatMaterial) r.sharedMaterial = coat;
            else if (pants && r.sharedMaterial == pantsMaterial) r.sharedMaterial = pants;
            else if (hair && r.sharedMaterial == hairMaterial) r.sharedMaterial = hair;
        }
        coatMaterial = coat;
        pantsMaterial = pants;
        hairMaterial = hair;
    }

    static void RestoreParent(GameObject go, ref Transform parent, UnityEngine.Pose local)
    {
        if (!go || !parent || go.transform.parent == parent) return;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = local.position;
        go.transform.localRotation = local.rotation;
    }

    /// Seçili karakterin görünüşünü kurar: gerçek modeli varsa onu açar, yoksa basit modeli boyar.
    public void SetupCharacter(int index)
    {
        CharacterDef def = CharacterDef.All[index];
        animator = null;
        realRoot = null;
        if (realModels != null)
            for (int i = 0; i < realModels.Length; i++)
                if (realModels[i]) realModels[i].SetActive(i == index);

        GameObject real = realModels != null && index < realModels.Length ? realModels[index] : null;
        if (real)
        {
            realRoot = real.transform;
            realBasePos = realRoot.localPosition;
            animator = real.GetComponentInChildren<Animator>();
            if (animator)
            {
                if (realControllers != null && index < realControllers.Length && realControllers[index])
                    animator.runtimeAnimatorController = realControllers[index];
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animState = "";
            }
            // Mıknatıs ve roket basit modelin içinde; gerçek modelde oyuncuya bağla, kemiklere her karede taşınır
            if (magnetInHand) magnetInHand.transform.SetParent(player.transform, true);
            if (rocketPack) rocketPack.transform.SetParent(player.transform, true);
            // Gerçek modele göre makul boyut: roket ~0.75 m, mıknatıs ~0.35 m
            if (!propsFitted)
            {
                propsFitted = true;
                FitHeight(rocketPack, 0.75f);
                FitHeight(magnetInHand, 0.35f);
            }
            if (model) model.gameObject.SetActive(false);
            return;
        }

        if (model) model.gameObject.SetActive(true);
        CloneMaterials();
        RestoreParent(magnetInHand, ref magnetParent, magnetLocal);
        RestoreParent(rocketPack, ref rocketParent, rocketLocal);
        if (coatMaterial) coatMaterial.SetColor("_BaseColor", def.coat);
        if (pantsMaterial) pantsMaterial.SetColor("_BaseColor", def.pants);
        if (hairMaterial) hairMaterial.SetColor("_BaseColor", def.hair);
        if (hood) hood.SetActive(def.accessory == 0 || def.accessory == 2);
        if (accessories != null)
            for (int i = 0; i < accessories.Length; i++)
                if (accessories[i]) accessories[i].SetActive(i == def.accessory);
    }

    void LateUpdate()
    {
        if (player == null || model == null) return;
        float dt = Time.deltaTime;
        float k = 1f - Mathf.Exp(-poseSmooth * dt);
        UpdatePowerVisuals();
        UpdateSplash();

        if (animator)
        {
            UpdateAnimator(dt);
            return;
        }

        if (!player.IsRunning)
        {
            IdlePose(k);
            SetRunDust(false);
            return;
        }

        if (player.IsDead)
        {
            DeathPose(dt, k);
            SetRunDust(false);
            return;
        }

        bool grounded = player.IsGrounded;
        bool sliding = player.IsSliding;

        // İniş
        if (grounded && !wasGrounded)
        {
            landTimer = 0.18f;
            if (landDust) landDust.Play();
            SoundFx.Play(SoundFx.Id.Land, 0.7f);
        }
        wasGrounded = grounded;
        landTimer -= dt;
        Footsteps(dt, grounded && !sliding && !player.IsFlying && !player.InCart);

        // Adım ritmi (hız arttıkça adımlar sıklaşır)
        float speed01 = Mathf.InverseLerp(player.startSpeed, player.maxSpeed, player.Speed);
        if (grounded && !sliding) phase += Mathf.Lerp(12f, 17f, speed01) * dt;
        float s = Mathf.Sin(phase);
        float c = Mathf.Cos(phase);

        // Hedef poz
        float hipsY = hipsBaseY;
        Vector3 spineE, headE, shLE, elLE, shRE, elRE, hipLE, knLE, hipRE, knRE, braidE;

        lift = Mathf.MoveTowards(lift, player.InCart ? cartLift : 0f, 4f * dt);

        if (player.IsZipping)
        {
            // Halata asılı: kollar yukarıda, bacaklar öne doğru sallanır
            float sw = Mathf.Sin(Time.time * 5f);
            hipsY = hipsBaseY;
            spineE = new Vector3(-6f + sw * 3f, 0f, 0f);
            headE = new Vector3(-12f, 0f, 0f);
            shLE = new Vector3(-175f, 0f, -12f); elLE = new Vector3(-5f, 0f, 0f);
            shRE = new Vector3(-175f, 0f, 12f); elRE = new Vector3(-5f, 0f, 0f);
            hipLE = new Vector3(-35f + sw * 10f, 0f, -4f); knLE = new Vector3(30f, 0f, 0f);
            hipRE = new Vector3(-25f - sw * 10f, 0f, 4f); knRE = new Vector3(25f, 0f, 0f);
            braidE = new Vector3(70f + sw * 8f, 0f, 0f);
        }
        else if (player.InCart && grounded && !sliding)
        {
            // Vagonda: dizler hafif bükük, eller kenarı tutar, sarsıntı
            float bump = Mathf.Sin(Time.time * 22f) * 0.015f;
            hipsY = hipsBaseY - 0.08f + bump;
            spineE = new Vector3(12f, 0f, 0f);
            headE = new Vector3(-8f, 0f, 0f);
            shLE = new Vector3(-30f, 0f, -25f); elLE = new Vector3(-35f, 0f, 0f);
            shRE = new Vector3(-30f, 0f, 25f); elRE = new Vector3(-35f, 0f, 0f);
            hipLE = new Vector3(-25f, 0f, -6f); knLE = new Vector3(40f, 0f, 0f);
            hipRE = new Vector3(-25f, 0f, 6f); knRE = new Vector3(40f, 0f, 0f);
            braidE = new Vector3(55f, 0f, 0f);
        }
        else if (player.IsFlying)
        {
            // Roketle uçuş: öne eğik, kollar yanda, bacaklar hafif bükük, hafif sallanma
            float wob = Mathf.Sin(Time.time * 6f);
            hipsY = hipsBaseY + wob * 0.03f;
            spineE = new Vector3(22f, 0f, wob * 3f);
            headE = new Vector3(-18f, 0f, 0f);
            shLE = new Vector3(-15f, 0f, -70f + wob * 6f); elLE = new Vector3(-15f, 0f, 0f);
            shRE = new Vector3(-15f, 0f, 70f - wob * 6f); elRE = new Vector3(-15f, 0f, 0f);
            hipLE = new Vector3(15f, 0f, -4f); knLE = new Vector3(30f, 0f, 0f);
            hipRE = new Vector3(25f, 0f, 4f); knRE = new Vector3(45f, 0f, 0f);
            braidE = new Vector3(75f + wob * 8f, 0f, 0f);
        }
        else if (sliding)
        {
            hipsY = 0.38f;
            spineE = new Vector3(-55f, 0f, 0f);
            headE = new Vector3(40f, 0f, 0f);
            shLE = new Vector3(30f, 0f, -55f); elLE = new Vector3(-20f, 0f, 0f);
            shRE = new Vector3(-30f, 0f, 60f); elRE = new Vector3(-35f, 0f, 0f);
            hipLE = new Vector3(-82f, 0f, -4f); knLE = new Vector3(12f, 0f, 0f);
            hipRE = new Vector3(-70f, 0f, 4f); knRE = new Vector3(40f, 0f, 0f);
            braidE = new Vector3(-20f, 0f, 0f);
        }
        else if (!grounded)
        {
            float rising = Mathf.Clamp01(player.VerticalVelocity / 8f);
            spineE = new Vector3(6f, 0f, 0f);
            headE = new Vector3(-8f, 0f, 0f);
            shLE = new Vector3(Mathf.Lerp(-20f, -60f, rising), 0f, -35f); elLE = new Vector3(-40f, 0f, 0f);
            shRE = new Vector3(Mathf.Lerp(-20f, -60f, rising), 0f, 35f); elRE = new Vector3(-40f, 0f, 0f);
            hipLE = new Vector3(-75f, 0f, 0f); knLE = new Vector3(95f, 0f, 0f);
            hipRE = new Vector3(Mathf.Lerp(-35f, -10f, rising), 0f, 0f); knRE = new Vector3(Mathf.Lerp(50f, 75f, rising), 0f, 0f);
            braidE = new Vector3(Mathf.Lerp(70f, 10f, rising), 0f, 0f);
        }
        else
        {
            // Koşu döngüsü
            hipsY = hipsBaseY - 0.04f + Mathf.Abs(c) * 0.06f;
            spineE = new Vector3(Mathf.Lerp(8f, 14f, speed01), s * 8f, 0f);
            headE = new Vector3(-6f, -s * 5f, 0f);
            shLE = new Vector3(40f * s, 0f, -7f); elLE = new Vector3(-70f - 20f * Mathf.Max(0f, -s), 0f, 0f);
            shRE = new Vector3(-40f * s, 0f, 7f); elRE = new Vector3(-70f - 20f * Mathf.Max(0f, s), 0f, 0f);
            hipLE = new Vector3(-42f * s, 0f, 0f); knLE = new Vector3(10f + 75f * Mathf.Max(0f, c), 0f, 0f);
            hipRE = new Vector3(42f * s, 0f, 0f); knRE = new Vector3(10f + 75f * Mathf.Max(0f, -c), 0f, 0f);
            braidE = new Vector3(25f + 15f * Mathf.Sin(phase * 2f), s * 15f, 0f);

            if (landTimer > 0f) // inişte dizleri kır
            {
                hipsY -= 0.12f;
                knLE.x += 35f; knRE.x += 35f;
                hipLE.x -= 20f; hipRE.x -= 20f;
            }
        }

        // Tökezleme: öne doğru sendeler, kollar dengeyi bulmak için öne savrulur
        float st = Time.time - player.LastStumbleTime;
        if (st < 0.45f && !player.IsFlying)
        {
            float w = Mathf.Sin(st / 0.45f * Mathf.PI);
            spineE.x += 38f * w;
            headE.x += 20f * w;
            shLE = Vector3.Lerp(shLE, new Vector3(-95f, 0f, -35f), w); elLE = Vector3.Lerp(elLE, new Vector3(-10f, 0f, 0f), w);
            shRE = Vector3.Lerp(shRE, new Vector3(-80f, 0f, 40f), w); elRE = Vector3.Lerp(elRE, new Vector3(-10f, 0f, 0f), w);
            hipsY -= 0.1f * w;
        }

        if (hips) hips.localPosition = new Vector3(0f, Mathf.Lerp(hips.localPosition.y, hipsY, k), 0f);
        Pose(spine, spineE, k); Pose(head, headE, k); Pose(braid, braidE, k);
        Pose(shoulderL, shLE, k); Pose(elbowL, elLE, k);
        Pose(shoulderR, shRE, k); Pose(elbowR, elRE, k);
        Pose(hipL, hipLE, k); Pose(kneeL, knLE, k);
        Pose(hipR, hipRE, k); Pose(kneeR, knRE, k);

        // Yana yatma
        float targetLean = -Mathf.Clamp(player.LateralVelocity / 16f, -1f, 1f) * leanAngle;
        lean = Mathf.Lerp(lean, targetLean, k);
        model.localRotation = Quaternion.Euler(0f, 0f, lean);
        model.localPosition = Vector3.up * lift;

        SetRunDust(grounded && !sliding && !player.IsFlying && !player.InCart);
    }

    void DeathPose(float dt, float k)
    {
        float t = Time.time;
        if (player.Cause == PlayerController.DeathCause.Water)
        {
            // Kollar havada çırpınır
            float f = Mathf.Sin(t * 14f) * 25f;
            Pose(shoulderL, new Vector3(-160f + f, 0f, -25f), k); Pose(elbowL, new Vector3(-20f, 0f, 0f), k);
            Pose(shoulderR, new Vector3(-160f - f, 0f, 25f), k); Pose(elbowR, new Vector3(-20f, 0f, 0f), k);
            Pose(hipL, new Vector3(-30f + f, 0f, 0f), k); Pose(kneeL, new Vector3(40f, 0f, 0f), k);
            Pose(hipR, new Vector3(-30f - f, 0f, 0f), k); Pose(kneeR, new Vector3(40f, 0f, 0f), k);
            Pose(head, new Vector3(-25f, 0f, 0f), k);
        }
        else if (player.Cause == PlayerController.DeathCause.Monster)
        {
            // Canavar arkadan yakaladı: yüzüstü kapaklanır, kollar öne
            deathTilt = Mathf.MoveTowards(deathTilt, 80f, 300f * dt);
            model.localRotation = Quaternion.Euler(deathTilt, 0f, 0f);
            model.localPosition = new Vector3(0f, 0.15f, 0f);
            Pose(spine, new Vector3(10f, 0f, 0f), k);
            Pose(shoulderL, new Vector3(-150f, 0f, -30f), k); Pose(elbowL, new Vector3(-20f, 0f, 0f), k);
            Pose(shoulderR, new Vector3(-150f, 0f, 30f), k); Pose(elbowR, new Vector3(-20f, 0f, 0f), k);
            Pose(hipL, new Vector3(10f, 0f, -8f), k); Pose(kneeL, new Vector3(40f, 0f, 0f), k);
            Pose(hipR, new Vector3(5f, 0f, 8f), k); Pose(kneeR, new Vector3(25f, 0f, 0f), k);
            Pose(head, new Vector3(-30f, 0f, 0f), k);
        }
        else
        {
            // Sırtüstü düşer
            deathTilt = Mathf.MoveTowards(deathTilt, -85f, 300f * dt);
            model.localRotation = Quaternion.Euler(deathTilt, 0f, 0f);
            model.localPosition = new Vector3(0f, 0.15f, 0f);
            Pose(spine, new Vector3(-10f, 0f, 0f), k);
            Pose(shoulderL, new Vector3(-120f, 0f, -60f), k); Pose(elbowL, new Vector3(-30f, 0f, 0f), k);
            Pose(shoulderR, new Vector3(-120f, 0f, 60f), k); Pose(elbowR, new Vector3(-30f, 0f, 0f), k);
            Pose(hipL, new Vector3(-30f, 0f, -10f), k); Pose(kneeL, new Vector3(30f, 0f, 0f), k);
            Pose(hipR, new Vector3(-10f, 0f, 10f), k); Pose(kneeR, new Vector3(10f, 0f, 0f), k);
            Pose(head, new Vector3(20f, 0f, 0f), k);
        }
    }

    void UpdateSplash()
    {
        if (splashed || !player.IsDead || player.Cause != PlayerController.DeathCause.Water) return;
        if (player.transform.position.y > waterLevel + 0.3f) return;
        Vector3 p = player.transform.position;
        if (splash)
        {
            splash.transform.position = new Vector3(p.x, waterLevel, p.z);
            splash.Play();
        }
        SoundFx.Play(SoundFx.Id.Splash);
        splashed = true;
    }

    void Footsteps(float dt, bool running)
    {
        if (!running) { stepTimer = 0.05f; return; }
        stepTimer -= dt;
        if (stepTimer > 0f) return;
        stepTimer = Mathf.Lerp(0.3f, 0.21f, Mathf.InverseLerp(player.startSpeed, player.maxSpeed, player.Speed));
        SoundFx.Play(SoundFx.Id.Step);
    }

    /// Menüde bekleme: hafif nefes alıp verme, ara sıra etrafa bakma.
    void IdlePose(float k)
    {
        float t = Time.time;
        float breath = Mathf.Sin(t * 2f);
        if (hips) hips.localPosition = new Vector3(0f, Mathf.Lerp(hips.localPosition.y, hipsBaseY + breath * 0.008f, k), 0f);
        Pose(spine, new Vector3(2f + breath * 1.5f, 0f, 0f), k);
        Pose(head, new Vector3(-4f, Mathf.Sin(t * 0.6f) * 25f, 0f), k);
        Pose(braid, new Vector3(5f, 0f, 0f), k);
        Pose(shoulderL, new Vector3(0f, 0f, -8f - breath * 2f), k); Pose(elbowL, new Vector3(-12f, 0f, 0f), k);
        Pose(shoulderR, new Vector3(0f, 0f, 8f + breath * 2f), k); Pose(elbowR, new Vector3(-12f, 0f, 0f), k);
        Pose(hipL, new Vector3(0f, 0f, -3f), k); Pose(kneeL, new Vector3(3f, 0f, 0f), k);
        Pose(hipR, new Vector3(0f, 0f, 3f), k); Pose(kneeR, new Vector3(3f, 0f, 0f), k);
        model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.identity, k);
        model.localPosition = Vector3.zero;
    }

    // ---------------- Gerçek model (Animator) ----------------

    void UpdateAnimator(float dt)
    {
        string state;
        float speed = 1f;
        // Kısa süreli yerden kesilmeler (tahta geçişleri vb.) zıplama animasyonunu tetiklemesin
        airTimer = player.IsGrounded ? 0f : airTimer + dt;
        bool grounded = player.IsGrounded || (airTimer < 0.12f && player.VerticalVelocity <= 0.5f);

        if (!player.IsRunning) state = "Idle";
        else if (player.IsDead)
        {
            switch (player.Cause)
            {
                case PlayerController.DeathCause.Water: state = "Fall"; break;
                case PlayerController.DeathCause.Monster: state = "DeathForward"; break;
                default: state = "Death"; break;
            }
        }
        else if (player.IsFlying) state = "Fly";
        else if (player.IsZipping) state = animator.HasState(0, Animator.StringToHash("Zip")) ? "Zip" : "Fly";
        else if (player.IsSliding) state = "Slide";
        else if (player.InCart && grounded) state = "Idle";
        else if (!grounded) state = "Jump";
        else if (Time.time - player.LastStumbleTime < 0.5f) state = "Stumble";
        else
        {
            state = "Run";
            // Oyundaki koşu hızı Mixamo koşusundan çok daha hızlı: bacaklar kaymasın diye animasyonu hızlandır
            speed = Mathf.Lerp(1.05f, 1.35f, Mathf.InverseLerp(player.startSpeed, player.maxSpeed, player.Speed));
        }

        // Bekleme animasyonu yoksa koşu pozunun ilk karesinde dur (yerinde koşmasın)
        bool frozenIdle = state == "Idle" && !animator.HasState(0, Animator.StringToHash("Idle"));
        if (frozenIdle) speed = 0f;

        // Yeni bir zıplama başladıysa zıplama animasyonunu baştan oynat
        bool newJump = state == "Jump" && player.VerticalVelocity > 0f && lastJumpVelocity <= 0f;
        if (newJump) jumpAirTime = Mathf.Max(0.3f, 2f * player.VerticalVelocity / Mathf.Max(1f, player.gravity));
        lastJumpVelocity = player.VerticalVelocity;

        if (state != animState || newJump)
        {
            int hash = Animator.StringToHash(state);
            if (frozenIdle)
            {
                // Bekleme animasyonu yok: düşme animasyonunun ilk karesi dik duruş, onu kullan
                int fall = Animator.StringToHash("Fall");
                hash = animator.HasState(0, fall) ? fall : Animator.StringToHash("Run");
                animator.Play(hash, 0, 0f);
            }
            else
            {
                if (!animator.HasState(0, hash)) { hash = Animator.StringToHash("Run"); }
                animator.CrossFadeInFixedTime(hash, state == "Jump" ? 0.06f : 0.12f, 0, 0f);
            }
            animState = state;
        }

        // Mixamo animasyonları oyunun süresine uysun: zıplama havada kalınan süre kadar, kayma kayma süresi kadar sürsün
        if (state == "Jump" || state == "Slide")
        {
            float len = PlayingClipLength();
            float want = state == "Jump" ? jumpAirTime : player.slideDuration;
            if (len > 0f && want > 0f) speed = Mathf.Clamp(len / want, 0.6f, 3.5f);
        }
        animator.speed = speed;

        lift = Mathf.MoveTowards(lift, player.InCart && !player.IsDead ? cartLift : 0f, 4f * dt);
        realRoot.localPosition = realBasePos + Vector3.up * lift;

        // İniş tozu, adım sesi, yana yatma
        if (player.IsRunning && !player.IsDead)
        {
            if (grounded && !wasGrounded)
            {
                if (landDust) landDust.Play();
                SoundFx.Play(SoundFx.Id.Land, 0.7f);
            }
            wasGrounded = grounded;
            Footsteps(dt, grounded && !player.IsSliding && !player.IsFlying && !player.InCart);
            float targetLean = -Mathf.Clamp(player.LateralVelocity / 16f, -1f, 1f) * leanAngle * 0.7f;
            lean = Mathf.Lerp(lean, targetLean, 1f - Mathf.Exp(-12f * dt));
            realRoot.localRotation = Quaternion.Euler(0f, 0f, lean);
        }
        else realRoot.localRotation = Quaternion.Slerp(realRoot.localRotation, Quaternion.identity, 1f - Mathf.Exp(-8f * dt));

        SetRunDust(player.IsRunning && !player.IsDead && grounded && !player.IsSliding && !player.IsFlying);
    }

    float jumpAirTime = 0.7f;
    bool propsFitted;

    /// Nesneyi, görünen yüksekliği h metre olacak şekilde ölçekler (kapalıysa ölçerken kısa süre açar).
    static void FitHeight(GameObject go, float h)
    {
        if (!go) return;
        bool was = go.activeSelf;
        go.SetActive(true);
        Bounds b = default;
        bool any = false;
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (any && b.size.y > 0.01f) go.transform.localScale *= h / b.size.y;
        go.SetActive(was);
    }
    float airTimer;

    /// Oynayan (geçişteyse geçilen) animasyonun süresi.
    float PlayingClipLength()
    {
        var infos = animator.IsInTransition(0) ? animator.GetNextAnimatorClipInfo(0) : animator.GetCurrentAnimatorClipInfo(0);
        return infos.Length > 0 && infos[0].clip ? infos[0].clip.length : 0f;
    }

    /// Gerçek modelde mıknatısı sağ ele, roketi sırta yerleştirir.
    void AttachToBones()
    {
        if (!animator || !animator.isHuman) return;
        Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        Transform chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
        if (!chest) chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        Transform pl = player.transform;
        if (magnetInHand && magnetInHand.activeSelf && hand)
        {
            magnetInHand.transform.position = hand.position + pl.forward * 0.08f;
            magnetInHand.transform.rotation = pl.rotation * Quaternion.Euler(90f, 0f, 0f);
        }
        if (rocketPack && rocketPack.activeSelf && chest)
        {
            rocketPack.transform.position = chest.position - pl.forward * 0.25f;
            rocketPack.transform.rotation = pl.rotation;
        }
    }

    void UpdatePowerVisuals()
    {
        bool alive = !player.IsDead;
        if (magnetInHand) magnetInHand.SetActive(alive && player.HasPower(PowerUpType.Miknatis));
        bool flying = alive && player.IsFlying;
        if (rocketPack && rocketPack.activeSelf != flying) rocketPack.SetActive(flying);
        if (rocketFlame)
        {
            var em = rocketFlame.emission;
            em.enabled = flying;
        }
        if (shieldBubble) shieldBubble.SetActive(alive &&
            (player.HasPower(PowerUpType.Kalkan) ||
             (player.IsInvulnerable && Time.time - player.LastStumbleTime > 1.1f && Mathf.Repeat(Time.time * 10f, 1f) < 0.5f)));

        AttachToBones();

        bool power = player.HasPower(PowerUpType.ZiplayanAyakkabi);
        if (power != bootsPowered && bootRenderers != null)
        {
            bootsPowered = power;
            foreach (var r in bootRenderers)
                if (r) r.sharedMaterial = power ? bootPower : bootNormal;
        }
    }

    static void Pose(Transform joint, Vector3 euler, float k)
    {
        if (!joint) return;
        joint.localRotation = Quaternion.Slerp(joint.localRotation, Quaternion.Euler(euler), k);
    }

    void SetRunDust(bool on)
    {
        if (!runDust) return;
        var em = runDust.emission;
        em.enabled = on;
    }
}
