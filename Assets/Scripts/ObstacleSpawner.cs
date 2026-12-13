using UnityEngine;

/// <summary>
/// Her düz iskele parçasına engel, ateş böceği ve bazen güç eşyası yerleştirir.
/// Oyuncu ilerledikçe engeller sıklaşır. Her sırada en az bir geçiş yolu (zıpla / eğil / kaç) bırakılır.
/// </summary>
public class ObstacleSpawner : MonoBehaviour
{
    [Header("Malzemeler")]
    public Material barkMaterial;
    public Material logEndMaterial;
    public Material mossMaterial;
    public Material vineMaterial;
    public Material leafMaterial;
    public Material postMaterial;
    public Material crocMaterial;
    public Material crocBellyMaterial;
    public Material crocEyeMaterial;
    [Header("Altın ve güç eşyaları")]
    public Material coinMaterial;
    public Material coinInnerMaterial;
    public Material magnetMaterial;
    public Material metalMaterial;
    public Material shoeMaterial;
    public Material soleMaterial;
    public Material springMaterial;
    public Material rocketMaterial;
    public Material rocketRedMaterial;
    public Material flameMaterial;
    public Material shieldMaterial;
    public Material gemMaterial;

    [Header("Zorluk")]
    [Tooltip("Engel sıklığı en yükseğe kaç metrede ulaşsın")]
    public float fullDifficultyDistance = 2500f;
    [Range(0f, 1f)] public float minObstacleChance = 0.45f;
    [Range(0f, 1f)] public float maxObstacleChance = 0.9f;
    [Range(0f, 1f)] public float powerUpChance = 0.07f;

    [Header("Altınlar")]
    public int firefliesPerLine = 6;
    [Range(0f, 1f)] public float fireflyLineChance = 0.8f;

    enum Row { None, LogAll, VinesAll, TallSome, LogSome, Mixed, Croc }

    float laneWidth = 3f;
    int coinLane;

    public float Difficulty(float distance) => Mathf.Clamp01(distance / fullDifficultyDistance);

    public bool RollGap(float difficulty) => Random.value < Mathf.Lerp(0.05f, 0.12f, difficulty);

    /// Çürük tahta (şeritte delik) gelsin mi?
    public bool RollLaneHoles(float difficulty) => Random.value < Mathf.Lerp(0.06f, 0.14f, difficulty);

    /// holeMask: delikli şeritler (bit 0 = sol, 1 = orta, 2 = sağ).
    public void Populate(Transform piece, float length, float laneW, float difficulty,
        bool allowObstacles, bool hasGap, int holeMask = 0)
    {
        laneWidth = laneW;
        if (Random.value < 0.25f) coinLane = Mathf.Clamp(coinLane + (Random.value < 0.5f ? -1 : 1), -1, 1);

        if (hasGap)
        {
            FireflyLine(piece, coinLane, length, 0f, 2.2f);
            return;
        }
        if (holeMask != 0)
        {
            // Altın çizgisi delikli şeritteyse deliğin üstünden zıplama yayı çizer
            bool holeInLane = (holeMask & (1 << (coinLane + 1))) != 0;
            FireflyLine(piece, coinLane, length, 0f, holeInLane ? 2.2f : 0f);
            return;
        }

        float rowZ = Random.Range(-1.5f, 1.5f);
        Row row = Row.None;
        if (allowObstacles && Random.value < Mathf.Lerp(minObstacleChance, maxObstacleChance, difficulty))
            row = PickRow(difficulty);

        bool[] blocked = new bool[3];
        bool lineDone = false;

        switch (row)
        {
            case Row.LogAll:
                LowLog(piece, -1, 1, rowZ);
                FireflyLine(piece, coinLane, length, rowZ, 2f);
                lineDone = true;
                break;

            case Row.VinesAll:
                Vines(piece, rowZ, length);
                FireflyLine(piece, coinLane, length, rowZ, 0f, 0.45f);
                lineDone = true;
                break;

            case Row.TallSome:
            {
                int free = Random.Range(-1, 2);
                int count = Random.value < 0.5f ? 1 : 2;
                int placed = 0;
                foreach (int l in Shuffled())
                {
                    if (l == free || placed >= count) continue;
                    TallStump(piece, l, rowZ);
                    blocked[l + 1] = true;
                    placed++;
                }
                coinLane = free;
                break;
            }

            case Row.LogSome:
            {
                int a = Random.Range(-1, 2);
                LowLog(piece, a, a, rowZ);
                blocked[a + 1] = true;
                if (Random.value < 0.4f)
                {
                    int b = Mathf.Clamp(a + (Random.value < 0.5f ? -1 : 1), -1, 1);
                    if (b != a) { LowLog(piece, b, b, rowZ); blocked[b + 1] = true; }
                }
                if (blocked[coinLane + 1])
                {
                    FireflyLine(piece, coinLane, length, rowZ, 2f);
                    lineDone = true;
                }
                break;
            }

            case Row.Mixed:
            {
                int[] lanes = Shuffled();
                TallStump(piece, lanes[0], rowZ);
                LowLog(piece, lanes[1], lanes[1], rowZ);
                blocked[lanes[0] + 1] = true;
                blocked[lanes[1] + 1] = true;
                coinLane = lanes[2];
                break;
            }

            case Row.Croc:
                CrocodileAt(piece, rowZ);
                FireflyLine(piece, coinLane, length, rowZ, 1.6f);
                lineDone = true;
                break;
        }

        if (!lineDone && !blocked[coinLane + 1] && Random.value < fireflyLineChance)
            FireflyLine(piece, coinLane, length, rowZ, 0f);

        // Güç eşyası
        if (allowObstacles && Random.value < powerUpChance)
        {
            int lane = coinLane;
            for (int i = 0; i < 3 && lane == coinLane; i++) lane = Random.Range(-1, 2);
            float z = rowZ - 4f;
            PowerUp(piece, (PowerUpType)Random.Range(0, PowerUpInfo.Count), lane, z);
        }
    }

    Row PickRow(float d)
    {
        float[] w =
        {
            0f,                          // None
            0.22f,                       // LogAll
            0.2f,                        // VinesAll
            0.25f,                       // TallSome
            0.15f,                       // LogSome
            d > 0.15f ? 0.12f : 0f,      // Mixed
            d > 0.08f ? 0.12f : 0f       // Croc
        };
        float sum = 0f;
        foreach (float x in w) sum += x;
        float r = Random.value * sum;
        for (int i = 0; i < w.Length; i++)
        {
            r -= w[i];
            if (r <= 0f && w[i] > 0f) return (Row)i;
        }
        return Row.TallSome;
    }

    static int[] Shuffled()
    {
        int[] a = { -1, 0, 1 };
        for (int i = 2; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (a[i], a[j]) = (a[j], a[i]);
        }
        return a;
    }

    float LaneX(int lane) => lane * laneWidth;

    // ---------------- Altınlar ----------------

    /// arcHeight > 0 ise rowZ çevresinde zıplama yayı çizer.
    void FireflyLine(Transform piece, int lane, float length, float rowZ, float arcHeight, float baseHeight = 0.9f)
    {
        float spacing = 1.6f;
        float start = rowZ - spacing * (firefliesPerLine - 1) * 0.5f;
        for (int i = 0; i < firefliesPerLine; i++)
        {
            float z = start + i * spacing;
            if (z < -length * 0.5f + 0.3f || z > length * 0.5f - 0.3f) continue;
            float k = Mathf.Clamp01(1f - Mathf.Pow((z - rowZ) / 4f, 2f));
            float y = baseHeight + arcHeight * k;
            Firefly(piece, new Vector3(LaneX(lane), y, z));
        }
    }

    void Firefly(Transform parent, Vector3 pos) => MakeCoin(parent, pos);

    /// Roketle uçarken havada altın çıkarmak için (dünya konumunda, bir parçaya bağlı değil).
    public GameObject SpawnCoinWorld(Vector3 worldPos) => MakeCoin(null, worldPos).gameObject;

    Transform MakeCoin(Transform parent, Vector3 pos)
    {
        var root = Prim.Empty("Altın", parent, pos);
        var col = root.gameObject.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.6f;

        // Dönen para: dış kenar + iki yüzde kabartma
        var spin = Prim.Empty("Para", root, Vector3.zero);
        Quaternion face = Quaternion.Euler(90f, 0f, 0f);
        Prim.Make(PrimitiveType.Cylinder, spin, Vector3.zero, new Vector3(0.62f, 0.045f, 0.62f), coinMaterial, false, face);
        Prim.Make(PrimitiveType.Cylinder, spin, Vector3.zero, new Vector3(0.44f, 0.06f, 0.44f), coinInnerMaterial, false, face);
        Prim.Make(PrimitiveType.Cube, spin, Vector3.zero, new Vector3(0.08f, 0.24f, 0.15f), coinMaterial, false);

        root.gameObject.AddComponent<Collectible>().spinner = spin;
        return root;
    }

    // ---------------- Engeller ----------------

    Transform ObstacleRoot(string name, Transform piece, Vector3 pos, ObstacleType type, Vector3 colSize, Vector3 colCenter)
    {
        var root = Prim.Empty(name, piece, pos);
        var box = root.gameObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = colSize;
        box.center = colCenter;
        root.gameObject.AddComponent<Obstacle>().type = type;
        return root;
    }

    void LowLog(Transform piece, int fromLane, int toLane, float z)
    {
        float width = (toLane - fromLane + 1) * laneWidth - 0.3f;
        float x = (fromLane + toLane) * 0.5f * laneWidth;
        var root = ObstacleRoot("Kütük", piece, new Vector3(x, 0f, z), ObstacleType.Kutuk,
            new Vector3(width, 0.7f, 0.6f), new Vector3(0f, 0.35f, 0f));

        Quaternion side = Quaternion.Euler(0f, 0f, 90f);
        Prim.Make(PrimitiveType.Cylinder, root, new Vector3(0f, 0.36f, 0f), new Vector3(0.72f, width * 0.5f, 0.72f), barkMaterial, true, side);
        Prim.Make(PrimitiveType.Cylinder, root, new Vector3(-width * 0.5f, 0.36f, 0f), new Vector3(0.62f, 0.02f, 0.62f), logEndMaterial, false, side);
        Prim.Make(PrimitiveType.Cylinder, root, new Vector3(width * 0.5f, 0.36f, 0f), new Vector3(0.62f, 0.02f, 0.62f), logEndMaterial, false, side);
        // Dal kalıntıları ve yosun
        int stubs = Mathf.Max(1, Mathf.RoundToInt(width / 2.5f));
        for (int i = 0; i < stubs; i++)
        {
            float sx = Random.Range(-width * 0.4f, width * 0.4f);
            Prim.Make(PrimitiveType.Cylinder, root, new Vector3(sx, 0.75f, 0.05f), new Vector3(0.12f, 0.18f, 0.12f), barkMaterial, true,
                Quaternion.Euler(Random.Range(-30f, 30f), 0f, Random.Range(-30f, 30f)));
            Prim.Make(PrimitiveType.Sphere, root, new Vector3(sx + 0.4f, 0.66f, -0.1f), new Vector3(0.5f, 0.12f, 0.4f), mossMaterial, false);
        }
    }

    void TallStump(Transform piece, int lane, float z)
    {
        var root = ObstacleRoot("Yüksek Kütük", piece, new Vector3(LaneX(lane), 0f, z), ObstacleType.YuksekKutuk,
            new Vector3(1.6f, 3f, 1.6f), new Vector3(0f, 1.5f, 0f));
        Prim.Make(PrimitiveType.Cylinder, root, new Vector3(0f, 1.4f, 0f), new Vector3(1.4f, 1.4f, 1.4f), barkMaterial);
        Prim.Make(PrimitiveType.Cylinder, root, new Vector3(0f, 2.81f, 0f), new Vector3(1.25f, 0.02f, 1.25f), logEndMaterial, false);
        // Kırık tepe
        Prim.Make(PrimitiveType.Cube, root, new Vector3(0.3f, 3.05f, 0.2f), new Vector3(0.35f, 0.6f, 0.3f), barkMaterial, true,
            Quaternion.Euler(0f, 30f, 12f));
        for (int i = 0; i < 3; i++)
        {
            Quaternion r = Quaternion.Euler(0f, i * 120f + Random.Range(-20f, 20f), 0f);
            Prim.Make(PrimitiveType.Cylinder, root, r * new Vector3(0f, 0.12f, 0.75f), new Vector3(0.3f, 0.35f, 0.3f), barkMaterial, true,
                r * Quaternion.Euler(60f, 0f, 0f));
        }
        Prim.Make(PrimitiveType.Sphere, root, new Vector3(-0.35f, 1.9f, -0.45f), new Vector3(0.7f, 0.9f, 0.35f), mossMaterial, false);
    }

    void Vines(Transform piece, float z, float length)
    {
        float trackW = laneWidth * 3f;
        var root = ObstacleRoot("Sarmaşık", piece, new Vector3(0f, 0f, z), ObstacleType.Sarmasik,
            new Vector3(trackW, 1.8f, 0.5f), new Vector3(0f, 1.95f, 0f));

        float half = trackW * 0.5f + 0.25f;
        Prim.Make(PrimitiveType.Cylinder, root, new Vector3(-half, 1.4f, 0f), new Vector3(0.3f, 1.6f, 0.3f), postMaterial);
        Prim.Make(PrimitiveType.Cylinder, root, new Vector3(half, 1.4f, 0f), new Vector3(0.3f, 1.6f, 0.3f), postMaterial);
        Prim.Make(PrimitiveType.Cylinder, root, new Vector3(0f, 2.9f, 0f), new Vector3(0.25f, half + 0.2f, 0.25f), postMaterial, true,
            Quaternion.Euler(0f, 0f, 90f));

        for (float x = -trackW * 0.5f + 0.3f; x <= trackW * 0.5f - 0.2f; x += 0.55f)
        {
            float bottom = 1.1f + Random.Range(0f, 0.2f);
            float len = 2.85f - bottom;
            float zOff = Random.Range(-0.12f, 0.12f);
            Prim.Make(PrimitiveType.Cube, root, new Vector3(x, bottom + len * 0.5f, zOff), new Vector3(0.07f, len, 0.07f), vineMaterial, false);
            Prim.Make(PrimitiveType.Sphere, root, new Vector3(x + 0.06f, bottom + Random.Range(0.1f, len * 0.7f), zOff),
                new Vector3(0.22f, 0.12f, 0.16f), leafMaterial, false, Quaternion.Euler(0f, 0f, Random.Range(-40f, 40f)));
        }
    }

    void CrocodileAt(Transform piece, float z)
    {
        var root = ObstacleRoot("Timsah", piece, new Vector3(Random.Range(-laneWidth, laneWidth), 0f, z), ObstacleType.Timsah,
            new Vector3(3.2f, 0.65f, 0.9f), new Vector3(0f, 0.32f, 0f));
        var croc = root.gameObject.AddComponent<Crocodile>();
        croc.laneWidth = laneWidth;

        var body = Prim.Empty("Gövde", root, Vector3.zero);
        croc.body = body;
        Prim.Make(PrimitiveType.Cube, body, new Vector3(0f, 0.3f, 0f), new Vector3(1.7f, 0.42f, 0.75f), crocMaterial);
        Prim.Make(PrimitiveType.Cube, body, new Vector3(0f, 0.13f, 0f), new Vector3(1.6f, 0.12f, 0.65f), crocBellyMaterial, false);
        for (int i = 0; i < 5; i++)
            Prim.Make(PrimitiveType.Cube, body, new Vector3(-0.7f + i * 0.35f, 0.54f, 0f), new Vector3(0.18f, 0.1f, 0.3f), crocMaterial, false,
                Quaternion.Euler(45f, 0f, 0f));
        // Kafa ve çeneler
        Prim.Make(PrimitiveType.Cube, body, new Vector3(1.1f, 0.3f, 0f), new Vector3(0.6f, 0.34f, 0.55f), crocMaterial);
        Prim.Make(PrimitiveType.Sphere, body, new Vector3(1.05f, 0.5f, 0.17f), Vector3.one * 0.14f, crocEyeMaterial, false);
        Prim.Make(PrimitiveType.Sphere, body, new Vector3(1.05f, 0.5f, -0.17f), Vector3.one * 0.14f, crocEyeMaterial, false);
        Prim.Make(PrimitiveType.Cube, body, new Vector3(1.7f, 0.17f, 0f), new Vector3(0.7f, 0.1f, 0.38f), crocBellyMaterial, false);
        var jaw = Prim.Empty("Üst Çene", body, new Vector3(1.35f, 0.3f, 0f));
        croc.upperJaw = jaw;
        Prim.Make(PrimitiveType.Cube, jaw, new Vector3(0.36f, 0f, 0f), new Vector3(0.72f, 0.14f, 0.4f), crocMaterial, false);
        for (int i = 0; i < 4; i++)
            Prim.Make(PrimitiveType.Cube, jaw, new Vector3(0.12f + i * 0.17f, -0.09f, 0.16f), new Vector3(0.04f, 0.07f, 0.04f), crocEyeMaterial, false);
        // Kuyruk
        var tail = Prim.Empty("Kuyruk", body, new Vector3(-0.85f, 0.28f, 0f));
        croc.tail = tail;
        Prim.Make(PrimitiveType.Cube, tail, new Vector3(-0.5f, 0f, 0f), new Vector3(1f, 0.3f, 0.45f), crocMaterial);
        Prim.Make(PrimitiveType.Cube, tail, new Vector3(-1.2f, -0.03f, 0f), new Vector3(0.6f, 0.2f, 0.25f), crocMaterial);
        // Bacaklar
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Prim.Make(PrimitiveType.Cube, body, new Vector3(sx * 0.55f, 0.1f, sz * 0.45f), new Vector3(0.22f, 0.2f, 0.25f), crocMaterial, false);
    }

    // ---------------- Vagon yolu ----------------

    enum CartRow { None, Beam, Barrier, BarrierBeam }

    /// Vagon bölümü: kiriş (eğil), bariyer (şerit değiştir ya da zıpla). Boşluk varsa sadece altın yayı.
    public void PopulateCart(Transform piece, float length, float laneW, float difficulty, bool withObstacles, bool hasGap)
    {
        laneWidth = laneW;
        if (Random.value < 0.3f) coinLane = Mathf.Clamp(coinLane + (Random.value < 0.5f ? -1 : 1), -1, 1);

        if (hasGap || !withObstacles)
        {
            FireflyLine(piece, coinLane, length, 0f, hasGap ? 2.2f : 0f);
            return;
        }

        float z = Random.Range(-1.5f, 1.5f);
        float r = Random.value;
        CartRow row = r < 0.38f ? CartRow.Beam : r < 0.8f ? CartRow.Barrier : (difficulty > 0.2f ? CartRow.BarrierBeam : CartRow.Barrier);

        switch (row)
        {
            case CartRow.Beam:
                Beam(piece, z);
                FireflyLine(piece, coinLane, length, z, 0f, 0.45f);
                break;

            case CartRow.Barrier:
            {
                int free = Random.Range(-1, 2);
                int count = Random.value < 0.55f ? 1 : 2;
                int placed = 0;
                foreach (int l in Shuffled())
                {
                    if (l == free || placed >= count) continue;
                    Barrier(piece, l, z);
                    placed++;
                }
                coinLane = free;
                FireflyLine(piece, coinLane, length, z, 0f);
                break;
            }

            case CartRow.BarrierBeam:
            {
                // Bir şeritte bariyer, biraz ileride kiriş
                int l = Random.Range(-1, 2);
                Barrier(piece, l, z - 2f);
                Beam(piece, z + 2.5f);
                if (coinLane == l) coinLane = l == 0 ? 1 : 0;
                FireflyLine(piece, coinLane, length, z + 2.5f, 0f, 0.45f);
                break;
            }
        }

        if (Random.value < powerUpChance * 0.6f)
        {
            int lane = coinLane == 0 ? (Random.value < 0.5f ? -1 : 1) : 0;
            PowerUp(piece, (PowerUpType)Random.Range(0, PowerUpInfo.Count), lane, z - 4f);
        }
    }

    /// Bütün yolu kaplayan alçak tavan kirişi: altından eğilerek geçilir.
    void Beam(Transform piece, float z)
    {
        float trackW = laneWidth * 3f;
        var root = ObstacleRoot("Kiriş", piece, new Vector3(0f, 0f, z), ObstacleType.Kiris,
            new Vector3(trackW, 1.9f, 0.5f), new Vector3(0f, 2.15f, 0f));
        float half = trackW * 0.5f + 0.25f;
        Prim.Make(PrimitiveType.Cube, root, new Vector3(-half, 1.6f, 0f), new Vector3(0.35f, 3.6f, 0.35f), postMaterial);
        Prim.Make(PrimitiveType.Cube, root, new Vector3(half, 1.6f, 0f), new Vector3(0.35f, 3.6f, 0.35f), postMaterial);
        Prim.Make(PrimitiveType.Cube, root, new Vector3(0f, 1.55f, 0f), new Vector3(trackW + 0.9f, 0.45f, 0.4f), barkMaterial);
        // Uyarı şeritleri
        for (float x = -trackW * 0.5f + 0.6f; x < trackW * 0.5f; x += 1.4f)
            Prim.Make(PrimitiveType.Cube, root, new Vector3(x, 1.55f, -0.21f), new Vector3(0.5f, 0.42f, 0.02f), rocketRedMaterial, false,
                Quaternion.Euler(0f, 0f, 35f));
        // Üstünde biraz daha tavan tahtası
        Prim.Make(PrimitiveType.Cube, root, new Vector3(0f, 3.45f, 0f), new Vector3(trackW + 0.9f, 0.3f, 0.5f), postMaterial);
    }

    /// Tek şeridi kapatan tahta bariyer: şerit değiştir ya da üstünden zıpla.
    void Barrier(Transform piece, int lane, float z)
    {
        var root = ObstacleRoot("Bariyer", piece, new Vector3(LaneX(lane), 0f, z), ObstacleType.Bariyer,
            new Vector3(2.2f, 1.4f, 0.6f), new Vector3(0f, 0.7f, 0f));
        for (int s = -1; s <= 1; s += 2)
            Prim.Make(PrimitiveType.Cube, root, new Vector3(s * 1f, 0.7f, 0f), new Vector3(0.22f, 1.4f, 0.22f), postMaterial);
        Prim.Make(PrimitiveType.Cube, root, new Vector3(0f, 1.05f, 0f), new Vector3(2.3f, 0.32f, 0.12f), barkMaterial);
        Prim.Make(PrimitiveType.Cube, root, new Vector3(0f, 0.55f, 0f), new Vector3(2.3f, 0.32f, 0.12f), barkMaterial);
        for (int i = -1; i <= 1; i++)
            Prim.Make(PrimitiveType.Cube, root, new Vector3(i * 0.7f, 1.05f, -0.07f), new Vector3(0.28f, 0.3f, 0.02f), rocketRedMaterial, false,
                Quaternion.Euler(0f, 0f, 35f));
    }

    /// Bir parçaya bağlı, dünya konumunda altın (halat boyunca).
    public void PlaceCoinWorld(Transform parent, Vector3 worldPos)
    {
        Transform t = MakeCoin(parent, Vector3.zero);
        t.position = worldPos;
    }

    // ---------------- Güç eşyaları ----------------

    void PowerUp(Transform piece, PowerUpType type, int lane, float z)
    {
        var root = Prim.Empty(PowerUpInfo.Name(type), piece, new Vector3(LaneX(lane), 1.1f, z));
        var col = root.gameObject.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.7f;
        root.gameObject.AddComponent<PowerUpItem>().type = type;

        switch (type)
        {
            case PowerUpType.Miknatis: BuildMagnet(root, 1f); break;
            case PowerUpType.ZiplayanAyakkabi: BuildShoes(root); break;
            case PowerUpType.Roket: BuildRocket(root, 1f); break;
            default: BuildShield(root); break;
        }
    }

    /// Kırmızı U mıknatıs, gümüş uçlar. Oyuncunun elindeki mıknatıs da bununla aynı.
    public void BuildMagnet(Transform root, float s)
    {
        var m = Prim.Empty("Mıknatıs", root, Vector3.zero);
        m.localScale = Vector3.one * s;
        Prim.Make(PrimitiveType.Cube, m, new Vector3(-0.19f, 0.05f, 0f), new Vector3(0.16f, 0.42f, 0.16f), magnetMaterial, false);
        Prim.Make(PrimitiveType.Cube, m, new Vector3(0.19f, 0.05f, 0f), new Vector3(0.16f, 0.42f, 0.16f), magnetMaterial, false);
        Prim.Make(PrimitiveType.Cube, m, new Vector3(0f, -0.2f, 0f), new Vector3(0.54f, 0.16f, 0.16f), magnetMaterial, false);
        Prim.Make(PrimitiveType.Cube, m, new Vector3(-0.19f, 0.31f, 0f), new Vector3(0.165f, 0.12f, 0.165f), metalMaterial, false);
        Prim.Make(PrimitiveType.Cube, m, new Vector3(0.19f, 0.31f, 0f), new Vector3(0.165f, 0.12f, 0.165f), metalMaterial, false);
        // Çekim kıvılcımları
        Prim.Make(PrimitiveType.Sphere, m, new Vector3(-0.19f, 0.45f, 0f), Vector3.one * 0.07f, springMaterial, false);
        Prim.Make(PrimitiveType.Sphere, m, new Vector3(0.19f, 0.45f, 0f), Vector3.one * 0.07f, springMaterial, false);
    }

    /// Altında parlayan yaylar olan iki spor ayakkabı.
    void BuildShoes(Transform root)
    {
        for (int sx = -1; sx <= 1; sx += 2)
        {
            var shoe = Prim.Empty("Ayakkabı", root, new Vector3(sx * 0.17f, 0.05f, 0f));
            shoe.localRotation = Quaternion.Euler(0f, sx * -8f, 0f);
            Prim.Make(PrimitiveType.Cube, shoe, new Vector3(0f, -0.02f, 0.02f), new Vector3(0.2f, 0.07f, 0.44f), soleMaterial, false);
            Prim.Make(PrimitiveType.Cube, shoe, new Vector3(0f, 0.09f, -0.06f), new Vector3(0.19f, 0.16f, 0.28f), shoeMaterial, false);
            Prim.Make(PrimitiveType.Sphere, shoe, new Vector3(0f, 0.05f, 0.14f), new Vector3(0.19f, 0.13f, 0.2f), shoeMaterial, false);
            Prim.Make(PrimitiveType.Cube, shoe, new Vector3(0f, 0.2f, -0.14f), new Vector3(0.17f, 0.1f, 0.1f), shoeMaterial, false);
            Prim.Make(PrimitiveType.Cube, shoe, new Vector3(0f, 0.13f, 0.02f), new Vector3(0.195f, 0.025f, 0.06f), soleMaterial, false);
            for (int i = 0; i < 3; i++)
                Prim.Make(PrimitiveType.Cylinder, shoe, new Vector3(0f, -0.1f - i * 0.06f, 0f), new Vector3(0.13f, 0.012f, 0.13f), springMaterial, false);
        }
    }

    /// Kırmızı burunlu, kanatçıklı küçük roket; alttan alev çıkar. Oyuncunun sırtındaki roket de bununla aynı.
    public void BuildRocket(Transform root, float s)
    {
        var r = Prim.Empty("Roket", root, Vector3.zero);
        r.localScale = Vector3.one * s;
        r.localRotation = Quaternion.Euler(0f, 0f, -20f);
        Prim.Make(PrimitiveType.Cylinder, r, Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), rocketMaterial, false);
        Prim.Make(PrimitiveType.Sphere, r, new Vector3(0f, 0.27f, 0f), new Vector3(0.24f, 0.3f, 0.24f), rocketRedMaterial, false);
        Prim.Make(PrimitiveType.Cylinder, r, new Vector3(0f, 0.05f, 0.12f), new Vector3(0.1f, 0.01f, 0.1f), metalMaterial, false,
            Quaternion.Euler(90f, 0f, 0f));
        for (int i = 0; i < 3; i++)
        {
            Quaternion q = Quaternion.Euler(0f, i * 120f, 0f);
            Prim.Make(PrimitiveType.Cube, r, q * new Vector3(0f, -0.19f, 0.14f), new Vector3(0.03f, 0.18f, 0.12f), rocketRedMaterial, false, q);
        }
        Prim.Make(PrimitiveType.Cylinder, r, new Vector3(0f, -0.27f, 0f), new Vector3(0.16f, 0.04f, 0.16f), metalMaterial, false);
        Prim.Make(PrimitiveType.Sphere, r, new Vector3(0f, -0.4f, 0f), new Vector3(0.13f, 0.22f, 0.13f), flameMaterial, false);
    }

    /// Mavi parlayan kalkan, ortasında altın taş.
    void BuildShield(Transform root)
    {
        Quaternion face = Quaternion.Euler(90f, 0f, 0f);
        Prim.Make(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(0.62f, 0.04f, 0.62f), metalMaterial, false, face);
        Prim.Make(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(0.52f, 0.06f, 0.52f), shieldMaterial, false, face);
        Prim.Make(PrimitiveType.Cube, root, Vector3.zero, new Vector3(0.08f, 0.38f, 0.14f), metalMaterial, false);
        Prim.Make(PrimitiveType.Cube, root, Vector3.zero, new Vector3(0.38f, 0.08f, 0.14f), metalMaterial, false);
        Prim.Make(PrimitiveType.Sphere, root, Vector3.zero, Vector3.one * 0.16f, gemMaterial, false);
    }
}
