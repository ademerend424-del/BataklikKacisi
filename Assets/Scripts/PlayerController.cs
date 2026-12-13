using UnityEngine;

/// <summary>
/// Defne'nin hareketi: ileri koşu, 3 şerit, zıplama, eğilme ve kavşaklarda 90 derece dönüş.
/// Altında tahta yoksa (kavşakta dönmediysen) düşer ve suya düşünce oyun biter.
/// </summary>
[RequireComponent(typeof(SwipeInput))]
public class PlayerController : MonoBehaviour
{
    [Header("Hız")]
    public float startSpeed = 9f;
    public float maxSpeed = 20f;
    [Tooltip("Saniyede ne kadar hızlanacağı")]
    public float acceleration = 0.15f;

    [Header("Şerit Değiştirme")]
    public float laneChangeSpeed = 16f;

    [Header("Zıplama / Eğilme")]
    public float jumpHeight = 2.2f;
    public float gravity = 35f;
    public float fastFallSpeed = 20f;
    public float slideDuration = 0.8f;

    [Header("Dönüş")]
    [Tooltip("Kavşaktan kaç metre önce dönüş komutu kabul edilsin")]
    public float turnWindowBefore = 12f;
    [Tooltip("Dönüş, kavşak ortasından kaç metre önce gerçekleşsin (büyüdükçe daha erken döner)")]
    public float turnExecuteBefore = 2.5f;
    public float turnVisualSpeed = 22f;

    [Header("Güçler")]
    [Tooltip("Mıknatıs açıkken altınları kaç metreden çeksin")]
    public float magnetRadius = 9f;
    [Tooltip("Zıplayan Ayakkabı açıkken zıplama yüksekliği")]
    public float superJumpHeight = 4.5f;
    [Tooltip("Roketle uçuş yüksekliği")]
    public float rocketHeight = 6f;
    [Tooltip("Roketle uçarken kaç metrede bir altın çıksın")]
    public float rocketCoinSpacing = 2.2f;

    [Header("Bağlantılar")]
    public TrackGenerator track;

    [Header("Halat ve vagon")]
    [Tooltip("Vagondayken hız çarpanı")]
    public float cartSpeedBonus = 1.2f;
    [Tooltip("Halata tutunurken yükselme hızı")]
    public float zipCatchSpeed = 14f;

    [Header("Tökezleme")]
    [Tooltip("Tökezledikten sonra kaç saniye içinde tekrar tökezlersen canavar yakalar")]
    public float stumbleWindow = 4f;

    public enum DeathCause { None, Water, Obstacle, Monster }

    /// Son tökezleme anı (Time.time). Görsel tökezleme pozu için.
    public float LastStumbleTime { get; private set; } = -100f;

    public float Speed { get; private set; }
    public int Coins { get; private set; }
    public bool IsFlying => HasPower(PowerUpType.Roket) && !IsDead;
    public DeathCause Cause { get; private set; }
    public string DeathMessage { get; private set; } = "";
    public float VerticalVelocity => verticalVelocity;
    public bool IsInvulnerable => invulnerable > 0f;
    public System.Action<PowerUpType> OnPowerUp;
    /// Yana kayma hızı (sağa +). Görsel eğilme için kullanılır.
    public float LateralVelocity { get; private set; }
    public float Distance { get; private set; }
    public bool IsDead { get; private set; }
    public bool IsGrounded => grounded;
    public bool IsSliding => slideTimer > 0f;
    public int CurrentPieceIndex { get; private set; }
    public Vector3 Direction => dir;
    public System.Action OnDied;
    /// Kalkan bir engelde kırıldığında (tökezleme): canavar yaklaşır.
    public System.Action OnStumble;
    /// Reklam izleyip devam edince.
    public System.Action OnRevive;

    /// Halata asılı kayıyor mu?
    public bool IsZipping => zip != null && !IsDead;
    /// Vagonda mı?
    public bool InCart { get; private set; }
    /// Ayağının altındaki son pist parçası.
    public TrackPiece CurrentPiece { get; private set; }

    // Görevler için bu koşudaki sayaçlar
    public int Jumps { get; private set; }
    public int Slides { get; private set; }
    public int Turns { get; private set; }
    public int PowerUpsTaken { get; private set; }
    public int ZipsRidden { get; private set; }
    public int CartsRidden { get; private set; }
    public int Revives { get; private set; }

    TrackGenerator.ZipLine zip;
    Transform cartVisual;

    /// Sadece editörde test için (T tuşu): kendiliğinden döner, boşluktan atlar, engeller öldürmez.
    [HideInInspector] public bool testAutopilot;

    Vector3 Right => Vector3.Cross(Vector3.up, dir);

    Vector3 dir = Vector3.forward;
    Vector3 lineOrigin;          // şu anki yolun orta çizgisi üzerinde bir nokta
    int lane;                    // -1 sol, 0 orta, 1 sağ
    float verticalVelocity;
    bool grounded = true;
    float slideTimer;
    TrackPiece queuedJunction;   // dönüş komutu verilmiş kavşak
    float startGrace = 0.5f;     // başlangıçta düşmeye karşı kısa koruma
    readonly float[] powerTimers = new float[PowerUpInfo.Count];
    float invulnerable;          // muska kırıldıktan sonra kısa dokunulmazlık
    float deathTimer;
    bool wasFlying;
    float nextRocketCoin;
    readonly Collider[] hits = new Collider[48];

    SwipeInput swipe;
    CapsuleCollider capsule;
    float baseColliderHeight;
    Vector3 baseColliderCenter;

    void Start()
    {
        swipe = GetComponent<SwipeInput>();
        capsule = GetComponent<CapsuleCollider>();
        if (capsule)
        {
            baseColliderHeight = capsule.height;
            baseColliderCenter = capsule.center;
        }
        dir = Vector3.forward;
        lineOrigin = Flat(transform.position);
        transform.rotation = Quaternion.LookRotation(dir);
        Speed = startSpeed;
        ApplyCharacter(CharacterDef.All[SaveData.SelectedCharacter]);
    }

    // ---------------- Başlama / karakter ----------------

    /// Menüdeyken false: Defne yerinde bekler. "Oyna"ya basınca Begin() ile koşmaya başlar.
    public bool IsRunning { get; private set; }
    public System.Action OnBegin;

    CharacterDef character;
    float jumpMultiplier = 1f;
    float powerDurationMultiplier = 1f;
    int coinMultiplier = 1;

    public void ApplyCharacter(CharacterDef c)
    {
        character = c;
        jumpMultiplier = c.jumpMultiplier;
        powerDurationMultiplier = c.powerDurationMultiplier;
        coinMultiplier = c.coinMultiplier;
        stumbleWindow = c.stumbleWindow;
    }

    public void Begin()
    {
        if (IsRunning) return;
        IsRunning = true;
        startGrace = 0.5f;
        if (character != null && character.startWithShield) ActivatePower(PowerUpType.Kalkan);
        OnBegin?.Invoke();
    }

    void Update()
    {
        // Takılma olan karelerde (ör. oyunun ilk karesi) tek seferde çok büyük adım atılmasın
        float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
        if (!IsRunning) return;
        startGrace -= dt;
        if (IsDead)
        {
            UpdateDeathFall(dt);
            return;
        }

        Speed = Mathf.Min(maxSpeed, Speed + acceleration * dt);
        for (int i = 0; i < powerTimers.Length; i++) powerTimers[i] = Mathf.Max(0f, powerTimers[i] - dt);
        invulnerable -= dt;

        bool flying = HasPower(PowerUpType.Roket);
        if (wasFlying && !flying) invulnerable = Mathf.Max(invulnerable, 1.5f); // inişte kısa koruma
        wasFlying = flying;

        SwipeDirection input = swipe.ReadInput();
        if (zip == null) HandleInput(input); // halattayken kaydırma işe yaramaz
        if (flying || testAutopilot) AutoQueueTurn(); // roketle uçarken kavşaklarda kendiliğinden döner
        if (testAutopilot) AutopilotJump();

        float prevY = transform.position.y;

        // 1) İleri git (vagonda daha hızlı)
        float move = Speed * (InCart ? cartSpeedBonus : 1f) * dt;
        Vector3 flat = Flat(transform.position) + dir * move;
        Distance += move;

        // 2) Kavşağa gelindiyse dön
        TryExecuteTurn(flat);

        // 2b) Halatın başına gelindiyse tutun
        if (zip == null && !flying && track != null)
        {
            var z = track.ZipAt(flat, dir);
            if (z != null) EnterZip(z);
        }

        // 3) Şeride doğru yana kay
        Vector3 rel = flat - lineOrigin;
        float along = Vector3.Dot(rel, dir);
        float lat = Vector3.Dot(rel, Right);
        float newLat = Mathf.MoveTowards(lat, lane * track.laneWidth, laneChangeSpeed * dt);
        LateralVelocity = dt > 0f ? (newLat - lat) / dt : 0f;
        flat = lineOrigin + dir * along + Right * newLat;

        // 4) Yerçekimi ve zemin (halattaysa halatın yüksekliği)
        float y = zip != null ? UpdateZip(flat, prevY, dt) : UpdateVertical(flat, prevY, dt, flying);
        UpdateCart();

        transform.position = new Vector3(flat.x, y, flat.z);
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), turnVisualSpeed * dt);

        UpdateSlide(dt);

        if (startGrace > 0f && y < 0f && !grounded)
        {
            // Oyunun ilk anlarında zemin henüz hazır değilse düşme, yerde kal
            y = 0f;
            verticalVelocity = 0f;
            grounded = true;
            transform.position = new Vector3(flat.x, y, flat.z);
        }

        // 5) Altın, güç eşyası ve engel kontrolü
        if (HasPower(PowerUpType.Miknatis)) PullCoins();
        if (flying) SpawnRocketCoins();
        CheckOverlaps();

        if (!IsDead && y < -1f) Die(DeathCause.Water, "Suya düştün!");
    }

    // ---------------- Güçler ----------------

    public bool HasPower(PowerUpType t) => powerTimers[(int)t] > 0f;
    public float PowerRemaining(PowerUpType t) => powerTimers[(int)t];

    void ActivatePower(PowerUpType t)
    {
        powerTimers[(int)t] = PowerUpInfo.Duration(t) * powerDurationMultiplier;
        OnPowerUp?.Invoke(t);
        SoundFx.Play(t == PowerUpType.Roket ? SoundFx.Id.Rocket : SoundFx.Id.PowerUp);
    }

    void AutoQueueTurn()
    {
        if (queuedJunction != null || track == null) return;
        TrackPiece j = track.GetNextJunction(CurrentPieceIndex);
        if (j != null && Vector3.Dot(j.entryDirection, dir) > 0.9f) queuedJunction = j;
    }

    void SpawnRocketCoins()
    {
        if (track == null || track.spawner == null) return;
        if (PowerRemaining(PowerUpType.Roket) < 1.3f) return;   // inişe yakın altın çıkmasın
        if (Distance < nextRocketCoin) return;
        nextRocketCoin = Distance + rocketCoinSpacing;

        const float ahead = 20f;
        // Önümüzde kavşak varsa düz çizgideki altınlar yolun dışında kalır: kavşağı geçene kadar bekle
        TrackPiece j = track.GetNextJunction(CurrentPieceIndex);
        if (j != null && Vector3.Dot(j.center - Flat(transform.position), dir) < ahead + track.TrackWidth) return;

        Vector3 p = lineOrigin + dir * (Vector3.Dot(Flat(transform.position) - lineOrigin, dir) + ahead)
                    + Right * (lane * track.laneWidth) + Vector3.up * (rocketHeight + 0.9f);
        GameObject coin = track.spawner.SpawnCoinWorld(p);
        Destroy(coin, 4f);
    }

    void PullCoins()
    {
        int n = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up, magnetRadius, hits,
            Physics.AllLayers, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n; i++)
        {
            var c = hits[i].GetComponent<Collectible>();
            if (c) c.Attract(transform);
        }
    }

    void CheckOverlaps()
    {
        float h = capsule ? capsule.height : 1.7f;
        float r = capsule ? capsule.radius : 0.4f;
        Vector3 b = transform.position;
        Vector3 p0 = b + Vector3.up * r;
        Vector3 p1 = b + Vector3.up * Mathf.Max(r, h - r);
        int n = Physics.OverlapCapsuleNonAlloc(p0, p1, r, hits, Physics.AllLayers, QueryTriggerInteraction.Collide);

        for (int i = 0; i < n && !IsDead; i++)
        {
            Collider c = hits[i];
            if (!c || c.transform.IsChildOf(transform)) continue;

            var coin = c.GetComponent<Collectible>();
            if (coin)
            {
                Coins += coin.value * coinMultiplier;
                coin.Collect();
                SoundFx.Play(SoundFx.Id.Coin);
                continue;
            }

            var item = c.GetComponent<PowerUpItem>();
            if (item)
            {
                PowerUpsTaken++;
                ActivatePower(item.type);
                item.Collect();
                continue;
            }

            var obstacle = c.GetComponent<Obstacle>();
            if (obstacle) HitObstacle(obstacle);
        }
    }

    void HitObstacle(Obstacle obstacle)
    {
        if (invulnerable > 0f || HasPower(PowerUpType.Roket)) return;
        if (testAutopilot) { obstacle.Smash(); return; }
        if (HasPower(PowerUpType.Kalkan))
        {
            powerTimers[(int)PowerUpType.Kalkan] = 0f;
            invulnerable = 1f;
            obstacle.Smash();
            SoundFx.Play(SoundFx.Id.Smash);
            return;
        }
        if (obstacle.CausesStumble)
        {
            // İkinci tökezleme, canavar hâlâ yakındayken: yakalandın
            if (Time.time - LastStumbleTime < stumbleWindow)
            {
                Die(DeathCause.Monster, "Canavar seni yakaladı!");
                return;
            }
            LastStumbleTime = Time.time;
            invulnerable = 1f;
            obstacle.Smash();
            SoundFx.Play(SoundFx.Id.Stumble);
            OnStumble?.Invoke();
            return;
        }
        Die(DeathCause.Obstacle, obstacle.DeathMessage);
    }

    void HandleInput(SwipeDirection input)
    {
        switch (input)
        {
            case SwipeDirection.Left:
            case SwipeDirection.Right:
                int side = input == SwipeDirection.Right ? 1 : -1;
                if (TryQueueTurn(side)) SoundFx.Play(SoundFx.Id.Whoosh);
                else
                {
                    int newLane = Mathf.Clamp(lane + side, -1, 1);
                    if (newLane != lane) SoundFx.Play(SoundFx.Id.Whoosh);
                    lane = newLane;
                }
                break;

            case SwipeDirection.Up:
                if (grounded && !HasPower(PowerUpType.Roket))
                {
                    bool super = HasPower(PowerUpType.ZiplayanAyakkabi);
                    float h = (super ? superJumpHeight : jumpHeight) * jumpMultiplier;
                    verticalVelocity = Mathf.Sqrt(2f * gravity * h);
                    grounded = false;
                    slideTimer = 0f;
                    Jumps++;
                    SoundFx.Play(super ? SoundFx.Id.SuperJump : SoundFx.Id.Jump);
                }
                break;

            case SwipeDirection.Down:
                if (HasPower(PowerUpType.Roket)) break;
                if (!grounded) verticalVelocity = -fastFallSpeed; // havadaysa hızla in
                if (slideTimer <= 0f) { SoundFx.Play(SoundFx.Id.Slide); Slides++; }
                slideTimer = slideDuration;
                break;
        }
    }

    /// Yaklaşan kavşak bu yöne dönüyorsa ve yeterince yakınsa dönüşü sıraya al.
    bool TryQueueTurn(int side)
    {
        if (track == null) return false;
        TrackPiece j = track.GetNextJunction(CurrentPieceIndex);
        if (j == null || j.turnDirection != side) return false;
        if (Vector3.Dot(j.entryDirection, dir) < 0.9f) return false;

        float along = Vector3.Dot(j.center - Flat(transform.position), dir);
        float half = track.TrackWidth * 0.5f;
        if (along > turnWindowBefore + half || along < -half) return false;

        queuedJunction = j;
        return true;
    }

    void TryExecuteTurn(Vector3 flat)
    {
        if (queuedJunction == null) return;
        float along = Vector3.Dot(queuedJunction.center - flat, dir);
        if (along > turnExecuteBefore) return; // henüz kavşağa yeterince girmedik

        dir = queuedJunction.exitDirection;
        lineOrigin = queuedJunction.center;
        queuedJunction.used = true;
        queuedJunction = null;
        Turns++;

        float lat = Vector3.Dot(flat - lineOrigin, Right);
        lane = Mathf.Clamp(Mathf.RoundToInt(lat / track.laneWidth), -1, 1);
    }

    float UpdateVertical(Vector3 flat, float prevY, float dt, bool flying)
    {
        float y;
        if (flying)
        {
            // Roket: uçuş yüksekliğine çık ve orada kal
            verticalVelocity = 0f;
            y = Mathf.MoveTowards(prevY, rocketHeight, 12f * dt);
            slideTimer = 0f;
        }
        else
        {
            verticalVelocity -= gravity * dt;
            y = prevY + verticalVelocity * dt;
        }
        grounded = false;

        Vector3 origin = new Vector3(flat.x, Mathf.Max(prevY, y) + 1f, flat.z);
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 10f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            TrackPiece piece = hit.collider.GetComponentInParent<TrackPiece>();
            if (piece != null)
            {
                CurrentPieceIndex = piece.index;
                CurrentPiece = piece;
                float groundY = hit.point.y;
                if (!flying && verticalVelocity <= 0f && y <= groundY && prevY >= groundY - 0.05f)
                {
                    y = groundY;
                    verticalVelocity = 0f;
                    grounded = true;
                }
            }
        }
        return y;
    }

    /// Test pilotu: önünde zemin yoksa zıpla.
    void AutopilotJump()
    {
        if (!grounded || zip != null || HasPower(PowerUpType.Roket)) return;
        Vector3 ahead = transform.position + dir * Mathf.Max(2.5f, Speed * 0.25f) + Vector3.up;
        bool ground = Physics.Raycast(ahead, Vector3.down, out RaycastHit hit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                      && hit.collider.GetComponentInParent<TrackPiece>() != null;
        if (!ground && track.ZipAt(ahead, dir) == null) HandleInput(SwipeDirection.Up);
    }

    // ---------------- Halat (zip line) ----------------

    void EnterZip(TrackGenerator.ZipLine z)
    {
        zip = z;
        lane = 0;              // halat yolun ortasında
        slideTimer = 0f;
        verticalVelocity = 0f;
        ZipsRidden++;
        if (InCart) ExitCart(false);
        SoundFx.Play(SoundFx.Id.Whoosh);
    }

    float UpdateZip(Vector3 flat, float prevY, float dt)
    {
        float along = Vector3.Dot(flat - Flat(zip.start), zip.dir);
        if (along >= zip.length - 0.3f)
        {
            // Halatın sonu: bırak, iskeleye düş
            zip = null;
            verticalVelocity = 0f;
            invulnerable = Mathf.Max(invulnerable, 0.5f);
            return UpdateVertical(flat, prevY, dt, false);
        }
        CurrentPieceIndex = Mathf.Clamp(zip.firstIndex + Mathf.FloorToInt(Mathf.Max(0f, along) / track.tileLength),
            zip.firstIndex, zip.lastIndex);
        verticalVelocity = 0f;
        grounded = false;
        slideTimer = 0f;
        return Mathf.MoveTowards(prevY, zip.FeetY(along), zipCatchSpeed * dt);
    }

    // ---------------- Vagon ----------------

    void UpdateCart()
    {
        if (IsDead) return;
        TrackPiece p = CurrentPiece;
        bool onRails = p != null && p.kind == PieceKind.Cart;
        if (!InCart)
        {
            if (onRails && grounded && zip == null && !HasPower(PowerUpType.Roket)) EnterCart(p);
        }
        else if (HasPower(PowerUpType.Roket)) ExitCart(false);
        else if (p != null && !onRails && grounded) ExitCart(true);
    }

    void EnterCart(TrackPiece p)
    {
        InCart = true;
        CartsRidden++;
        TrackPiece start = p.sectionStart != null ? p.sectionStart : p;
        if (start.waitingCarts != null)
            foreach (var c in start.waitingCarts) if (c) c.SetActive(false);
        if (cartVisual == null && track != null) cartVisual = track.BuildCart(transform, Vector3.zero);
        if (cartVisual)
        {
            cartVisual.localPosition = Vector3.zero;
            cartVisual.localRotation = Quaternion.identity;
        }
        SoundFx.Play(SoundFx.Id.Whoosh);
    }

    void ExitCart(bool hop)
    {
        InCart = false;
        if (cartVisual)
        {
            cartVisual.SetParent(null, true);
            var run = cartVisual.gameObject.AddComponent<CartRunaway>();
            // Boş vagon öne ve yana yuvarlanıp suya düşsün (kameranın önünü kapatmasın)
            run.velocity = dir * Speed * 1.15f + Right * (Random.value < 0.5f ? -3.5f : 3.5f);
            cartVisual = null;
        }
        if (hop)
        {
            // Vagondan atla
            verticalVelocity = Mathf.Sqrt(2f * gravity * 1.3f);
            grounded = false;
            SoundFx.Play(SoundFx.Id.Jump);
        }
    }

    // ---------------- Devam et (reklam) ----------------

    /// Ölümden sonra kaldığı yerden devam: 3 saniye roketle uçar (boşluk ve engellerin üstünden geçer).
    public void Revive()
    {
        if (!IsDead) return;
        IsDead = false;
        Cause = DeathCause.None;
        DeathMessage = "";
        Revives++;
        zip = null;
        if (InCart) ExitCart(false);
        Vector3 p = transform.position;
        p.y = Mathf.Max(p.y, 0f);
        transform.position = p;
        verticalVelocity = 0f;
        slideTimer = 0f;
        UpdateSlide(0f);
        Speed = Mathf.Max(startSpeed, Speed * 0.9f);
        powerTimers[(int)PowerUpType.Roket] = 3f;
        wasFlying = true;
        invulnerable = 2.5f;
        LastStumbleTime = -100f;
        SoundFx.Play(SoundFx.Id.Rocket);
        OnRevive?.Invoke();
    }

    void UpdateSlide(float dt)
    {
        if (slideTimer > 0f && grounded) slideTimer -= dt;
        bool sliding = slideTimer > 0f;

        if (capsule)
        {
            capsule.height = sliding ? baseColliderHeight * 0.5f : baseColliderHeight;
            capsule.center = sliding ? baseColliderCenter * 0.5f : baseColliderCenter;
        }
    }

    public void Die(DeathCause cause, string message)
    {
        if (IsDead) return;
        IsDead = true;
        Cause = cause;
        DeathMessage = message;
        slideTimer = 0f;
        LateralVelocity = 0f;
        deathTimer = 0f;
        if (cause == DeathCause.Obstacle) verticalVelocity = Mathf.Max(verticalVelocity, 0f);
        UpdateSlide(0f);
        SoundFx.Play(cause == DeathCause.Water ? SoundFx.Id.Fall : SoundFx.Id.Hit);
        OnDied?.Invoke();
    }

    void UpdateDeathFall(float dt)
    {
        deathTimer += dt;
        if (Cause == DeathCause.Monster)
        {
            // Canavar arkadan yakaladı: olduğu yerde yere kapaklanır
            Vector3 p = transform.position;
            if (deathTimer < 0.25f) p += dir * 3f * dt;
            verticalVelocity -= gravity * dt;
            p.y = Mathf.Max(0f, p.y + verticalVelocity * dt);
            if (p.y <= 0f) verticalVelocity = 0f;
            transform.position = p;
            return;
        }
        if (Cause == DeathCause.Obstacle)
        {
            // Çarpınca geriye savrulup iskeleye düşer
            Vector3 p = transform.position;
            if (deathTimer < 0.3f) p -= dir * 4f * dt;
            verticalVelocity -= gravity * dt;
            p.y = Mathf.Max(0f, p.y + verticalVelocity * dt);
            if (p.y <= 0f) verticalVelocity = 0f;
            transform.position = p;
            return;
        }

        if (transform.position.y < -3f) return;
        Speed = Mathf.MoveTowards(Speed, 0f, 20f * dt);
        verticalVelocity -= gravity * dt;
        transform.position += dir * Speed * 0.3f * dt + Vector3.up * verticalVelocity * dt;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
