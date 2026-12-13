using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyuncunun önüne sürekli yeni iskele parçaları ekler, arkada kalanları siler.
/// Birkaç düz parçadan sonra bir kavşak gelir ve yol sağa ya da sola 90 derece döner.
/// Ara sıra özel bölümler gelir:
///  - Halat (zip line): su üstünde iskele yok, halata asılıp kayarak geçilir.
///  - Vagon yolu: raylı bölüm, oyuncu vagona biner; kirişin altından eğil, bariyerden kaç, kırık raydan zıpla.
///  - Çürük tahtalar: bir ya da iki şeritte delik; şerit değiştir ya da zıpla.
/// </summary>
public class TrackGenerator : MonoBehaviour
{
    [Header("Boyutlar (metre)")]
    public float laneWidth = 3f;
    public float tileLength = 10f;
    public float tileThickness = 0.5f;

    [Header("Üretim")]
    [Tooltip("Oyuncunun önünde kaç parça hazır dursun")]
    public int piecesAhead = 14;
    [Tooltip("Oyuncunun arkasında kaç parça kalsın")]
    public int piecesBehind = 3;
    public int minStraightBeforeTurn = 4;
    public int maxStraightBeforeTurn = 8;
    [Tooltip("Oyun başında ilk kavşaktan önceki düz parça sayısı")]
    public int safeStartTiles = 5;

    [Header("Malzemeler")]
    public Material plankMaterial;
    public Material plankAltMaterial;
    public Material junctionMaterial;
    public Material lineMaterial;
    public Material signMaterial;

    [Header("Bağlantılar")]
    public PlayerController player;
    [Tooltip("Varsa iskelenin etrafına bataklık dekoru koyar")]
    public SwampDecorator decorator;
    [Tooltip("Varsa engel, ateş böceği ve güç eşyası yerleştirir")]
    public ObstacleSpawner spawner;
    [Tooltip("Kırık tahta boşluğunun uzunluğu")]
    public float gapLength = 3f;
    [Tooltip("Çürük tahta deliğinin uzunluğu")]
    public float holeLength = 3.2f;

    [Header("Özel bölümler (halat, vagon)")]
    public bool specialSections = true;
    [Tooltip("İlk özel bölüm en erken kaç metrede gelsin")]
    public float firstSectionDistance = 180f;
    [Tooltip("İki özel bölüm arası en az kaç metre olsun")]
    public float minSectionSpacing = 140f;
    [Range(0f, 1f)] public float sectionChance = 0.15f;
    public int zipTiles = 3;
    public int cartTiles = 6;
    public float zipStartHeight = 5.8f;
    public float zipEndHeight = 3.4f;
    public float zipSag = 0.6f;

    public float TrackWidth => laneWidth * 3f;

    /// Su üstündeki bir halat: oyuncu buna asılıp kayar.
    public class ZipLine
    {
        public int firstIndex, lastIndex;
        public Vector3 start;     // halat bölümünün başı (yer seviyesi)
        public Vector3 dir;
        public float length;
        public float hStart, hEnd, sag;
        public const float HangOffset = 2.15f; // halat ile ayak arası

        public float RopeY(float along)
        {
            float t = Mathf.Clamp01(along / length);
            return Mathf.Lerp(hStart, hEnd, t) - sag * Mathf.Sin(t * Mathf.PI);
        }
        public float FeetY(float along) => RopeY(along) - HangOffset;
    }

    readonly List<TrackPiece> pieces = new List<TrackPiece>();
    readonly List<ZipLine> zipLines = new List<ZipLine>();
    Vector3 cursor;                       // bir sonraki parçanın başlayacağı nokta
    Vector3 direction = Vector3.forward;  // yolun şu anki yönü
    int nextIndex;
    int straightsUntilTurn;
    float spawnedDistance;
    bool justTurned;

    int cartLeft;                 // vagon bölümünde kalan parça sayısı
    TrackPiece cartSectionStart;
    int safeAfter;                // özel bölümden sonra kaç parça engelsiz kalsın
    float lastSectionEnd = -1000f;

    void Start()
    {
        cursor = new Vector3(0f, 0f, -tileLength * 1.5f);
        direction = Vector3.forward;
        straightsUntilTurn = safeStartTiles + Random.Range(0, 3);
        for (int i = 0; i < piecesAhead; i++) SpawnNext();
        // Yeni tahtaların fizik dünyasında hemen yerinde olması için
        Physics.SyncTransforms();
    }

    void Update()
    {
        if (player == null) return;
        int current = player.CurrentPieceIndex;

        bool spawned = false;
        while (nextIndex <= current + piecesAhead)
        {
            SpawnNext();
            spawned = true;
        }
        if (spawned) Physics.SyncTransforms();

        while (pieces.Count > 0 && pieces[0].index < current - piecesBehind)
        {
            Destroy(pieces[0].gameObject);
            pieces.RemoveAt(0);
        }
        zipLines.RemoveAll(z => z.lastIndex < current - piecesBehind);
    }

    /// Verilen sıradan itibaren henüz kullanılmamış ilk kavşak.
    public TrackPiece GetNextJunction(int fromIndex)
    {
        foreach (var p in pieces)
            if (p.isJunction && !p.used && p.index >= fromIndex) return p;
        return null;
    }

    /// Oyuncu bu noktada, bu yöne giderken bir halatın altındaysa o halatı döndürür.
    public ZipLine ZipAt(Vector3 position, Vector3 moveDir)
    {
        foreach (var z in zipLines)
        {
            if (Vector3.Dot(z.dir, moveDir) < 0.9f) continue;
            Vector3 rel = Flat(position) - Flat(z.start);
            float along = Vector3.Dot(rel, z.dir);
            float lat = Vector3.Dot(rel, Vector3.Cross(Vector3.up, z.dir));
            if (along >= -0.2f && along < z.length - 0.3f && Mathf.Abs(lat) < TrackWidth) return z;
        }
        return null;
    }

    void SpawnNext()
    {
        if (straightsUntilTurn > 0)
        {
            if (cartLeft > 0)
            {
                SpawnStraight(PieceKind.Cart);
                cartLeft--;
                straightsUntilTurn--;
                return;
            }
            if (TryStartSection()) return;
            SpawnStraight(PieceKind.Normal);
            straightsUntilTurn--;
        }
        else
        {
            SpawnJunction();
            straightsUntilTurn = Random.Range(minStraightBeforeTurn, maxStraightBeforeTurn + 1);
        }
    }

    bool TryStartSection()
    {
        if (!specialSections || spawner == null) return false;
        if (justTurned || nextIndex < safeStartTiles + 2) return false;
        if (spawnedDistance < firstSectionDistance || spawnedDistance - lastSectionEnd < minSectionSpacing) return false;
        if (Random.value > sectionChance) return false;

        bool zip = Random.value < 0.5f;
        int need = (zip ? zipTiles : cartTiles) + 2;
        // Bölümün ortasında kavşak olmasın
        straightsUntilTurn = Mathf.Max(straightsUntilTurn, need);

        if (zip)
        {
            SpawnZipSection();
            straightsUntilTurn -= zipTiles;
        }
        else
        {
            cartLeft = cartTiles;
            cartSectionStart = null;
            lastSectionEnd = spawnedDistance + cartTiles * tileLength;
            SpawnStraight(PieceKind.Cart);
            cartLeft--;
            straightsUntilTurn--;
        }
        return true;
    }

    // ================= Düz parça =================

    void SpawnStraight(PieceKind kind)
    {
        Vector3 center = cursor + direction * (tileLength * 0.5f);
        TrackPiece piece = CreatePiece(kind == PieceKind.Cart ? "Vagon Yolu" : "İskele", center, direction);
        piece.kind = kind;

        float difficulty = spawner ? spawner.Difficulty(spawnedDistance) : 0f;
        bool lastBeforeTurn = straightsUntilTurn == 1;
        bool allowObstacles = spawner && nextIndex >= safeStartTiles && !lastBeforeTurn && !justTurned && safeAfter == 0;
        if (safeAfter > 0 && kind == PieceKind.Normal) safeAfter--;
        justTurned = false;

        Material deck = (nextIndex % 2 == 0 || plankAltMaterial == null) ? plankMaterial : plankAltMaterial;

        if (kind == PieceKind.Cart)
        {
            BuildCartPiece(piece, difficulty);
            Register(piece);
            cursor += direction * tileLength;
            spawnedDistance += tileLength;
            return;
        }

        bool gap = allowObstacles && spawner.RollGap(difficulty);
        int holeMask = 0;
        if (!gap && allowObstacles && spawner.RollLaneHoles(difficulty))
        {
            int a = Random.Range(0, 3);
            holeMask = 1 << a;
            if (difficulty > 0.25f && Random.value < 0.45f)
            {
                int b = (a + (Random.value < 0.5f ? 1 : 2)) % 3;
                holeMask |= 1 << b;
            }
        }

        if (gap)
        {
            // Ortada kırık tahta boşluğu: üzerinden zıplanmalı
            float g = gapLength * 0.5f;
            BuildDeckSection(piece.transform, -tileLength * 0.5f, -g, deck);
            BuildDeckSection(piece.transform, g, tileLength * 0.5f, deck);
            BrokenEdges(piece.transform, -g, g, -TrackWidth * 0.45f, TrackWidth * 0.45f, deck, 4);
        }
        else if (holeMask != 0)
        {
            // Çürük tahtalar: bazı şeritlerde delik
            float g = holeLength * 0.5f;
            BuildDeckSection(piece.transform, -tileLength * 0.5f, -g, deck);
            BuildDeckSection(piece.transform, g, tileLength * 0.5f, deck);
            for (int lane = -1; lane <= 1; lane++)
            {
                float x = lane * laneWidth;
                if ((holeMask & (1 << (lane + 1))) == 0)
                    CreateBox(piece.transform, new Vector3(x, -tileThickness * 0.5f, 0f),
                        new Vector3(laneWidth, tileThickness, holeLength), deck, true);
                else
                    BrokenEdges(piece.transform, -g, g, x - laneWidth * 0.4f, x + laneWidth * 0.4f, deck, 3);
            }
        }
        else
        {
            BuildDeckSection(piece.transform, -tileLength * 0.5f, tileLength * 0.5f, deck);
        }

        if (decorator) decorator.DecorateStraight(piece.transform, tileLength, TrackWidth);
        // İlk parçalarda altın yok: menüde kamera karakteri önden gösterirken altınlar önünü kapatmasın
        if (spawner && nextIndex >= 3) spawner.Populate(piece.transform, tileLength, laneWidth, difficulty, allowObstacles, gap, holeMask);

        Register(piece);
        cursor += direction * tileLength;
        spawnedDistance += tileLength;
    }

    /// Boşluğun kenarlarına sarkan kırık tahta parçaları (sadece görsel).
    void BrokenEdges(Transform parent, float zFrom, float zTo, float xMin, float xMax, Material mat, int count)
    {
        for (int i = 0; i < count; i++)
        {
            bool front = i % 2 == 0;
            float side = front ? zFrom : zTo;
            float x = Random.Range(xMin, xMax);
            CreateBox(parent, new Vector3(x, -0.35f, side + (front ? 0.3f : -0.3f)),
                new Vector3(0.35f, 0.08f, 1.1f), mat, false).transform.localRotation =
                Quaternion.Euler(front ? 25f : -25f, Random.Range(-15f, 15f), 0f);
        }
    }

    void BuildDeckSection(Transform parent, float zFrom, float zTo, Material deck)
    {
        float len = zTo - zFrom;
        float zc = (zFrom + zTo) * 0.5f;
        CreateBox(parent, new Vector3(0f, -tileThickness * 0.5f, zc),
            new Vector3(TrackWidth, tileThickness, len), deck, true);

        // Şerit ayırıcı çizgiler (sadece görsel)
        for (int s = -1; s <= 1; s += 2)
            CreateBox(parent, new Vector3(s * laneWidth * 0.5f, 0.005f, zc),
                new Vector3(0.08f, 0.02f, len), lineMaterial, false);
    }

    // ================= Vagon yolu =================

    void BuildCartPiece(TrackPiece piece, float difficulty)
    {
        bool first = cartSectionStart == null;
        if (first) cartSectionStart = piece;
        piece.sectionStart = cartSectionStart;
        bool last = cartLeft == 1;
        bool withObstacles = !first && !last;
        bool gap = withObstacles && Random.value < Mathf.Lerp(0.2f, 0.32f, difficulty);

        Material deck = plankAltMaterial ? plankAltMaterial : plankMaterial;
        float h = tileLength * 0.5f;
        if (gap)
        {
            float g = gapLength * 0.5f;
            BuildRailSection(piece.transform, -h, -g, deck);
            BuildRailSection(piece.transform, g, h, deck);
            BrokenEdges(piece.transform, -g, g, -TrackWidth * 0.45f, TrackWidth * 0.45f, deck, 3);
            // Kopuk, eğri ray uçları
            Material metal = spawner ? spawner.metalMaterial : lineMaterial;
            for (int lane = -1; lane <= 1; lane++)
                for (int s = -1; s <= 1; s += 2)
                    CreateBox(piece.transform, new Vector3(lane * laneWidth + s * 0.55f, -0.2f, -g + 0.4f),
                        new Vector3(0.1f, 0.1f, 1f), metal, false).transform.localRotation = Quaternion.Euler(30f, s * 8f, 0f);
        }
        else BuildRailSection(piece.transform, -h, h, deck);

        if (first)
        {
            var carts = new GameObject[3];
            for (int lane = -1; lane <= 1; lane++)
                carts[lane + 1] = BuildCart(piece.transform, new Vector3(lane * laneWidth, 0f, -h + 3f)).gameObject;
            piece.waitingCarts = carts;
            // "VAGON" tabelası
            if (signMaterial)
            {
                CreateBox(piece.transform, new Vector3(-TrackWidth * 0.5f - 0.6f, 1.3f, -h + 1f), new Vector3(0.2f, 3.2f, 0.2f), spawner.postMaterial, false);
                CreateBox(piece.transform, new Vector3(-TrackWidth * 0.5f - 0.6f, 2.6f, -h + 1f), new Vector3(1.4f, 0.8f, 0.1f), signMaterial, false);
            }
        }
        if (last)
        {
            // Çıkış kemeri
            Material post = spawner ? spawner.postMaterial : junctionMaterial;
            for (int s = -1; s <= 1; s += 2)
                CreateBox(piece.transform, new Vector3(s * (TrackWidth * 0.5f + 0.3f), 2.2f, h - 0.3f), new Vector3(0.3f, 5.2f, 0.3f), post, false);
            CreateBox(piece.transform, new Vector3(0f, 4.7f, h - 0.3f), new Vector3(TrackWidth + 1f, 0.5f, 0.25f), signMaterial ? signMaterial : post, false);
            cartSectionStart = null;
            safeAfter = 1;
        }

        if (decorator) decorator.DecorateStraight(piece.transform, tileLength, TrackWidth);
        if (spawner) spawner.PopulateCart(piece.transform, tileLength, laneWidth, difficulty, withObstacles, gap);
    }

    void BuildRailSection(Transform parent, float zFrom, float zTo, Material deck)
    {
        float len = zTo - zFrom;
        float zc = (zFrom + zTo) * 0.5f;
        // Zemin (çarpışmalı)
        CreateBox(parent, new Vector3(0f, -tileThickness * 0.5f, zc), new Vector3(TrackWidth, tileThickness, len), deck, true);

        Material metal = spawner ? spawner.metalMaterial : lineMaterial;
        Material sleeper = spawner ? spawner.postMaterial : lineMaterial;
        for (int lane = -1; lane <= 1; lane++)
        {
            float x = lane * laneWidth;
            for (int s = -1; s <= 1; s += 2)
                CreateBox(parent, new Vector3(x + s * 0.55f, 0.06f, zc), new Vector3(0.1f, 0.12f, len), metal, false);
            for (float z = zFrom + 0.5f; z < zTo - 0.2f; z += 1.25f)
                CreateBox(parent, new Vector3(x, 0.02f, z), new Vector3(1.7f, 0.06f, 0.28f), sleeper, false);
        }
    }

    /// Basit maden vagonu. Kökü raylar seviyesinde, ileri yön +Z.
    public Transform BuildCart(Transform parent, Vector3 localPos)
    {
        var root = Prim.Empty("Vagon", parent, localPos);
        Material wood = plankAltMaterial ? plankAltMaterial : plankMaterial;
        Material metal = spawner ? spawner.metalMaterial : lineMaterial;
        Quaternion wheelRot = Quaternion.Euler(0f, 0f, 90f);
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Prim.Make(PrimitiveType.Cylinder, root, new Vector3(sx * 0.55f, 0.22f, sz * 0.5f), new Vector3(0.44f, 0.05f, 0.44f), metal, true, wheelRot);
        Prim.Make(PrimitiveType.Cube, root, new Vector3(0f, 0.42f, 0f), new Vector3(1.3f, 0.1f, 1.6f), wood);
        Prim.Make(PrimitiveType.Cube, root, new Vector3(0f, 0.75f, 0.8f), new Vector3(1.4f, 0.65f, 0.08f), wood);
        Prim.Make(PrimitiveType.Cube, root, new Vector3(0f, 0.75f, -0.8f), new Vector3(1.4f, 0.65f, 0.08f), wood);
        Prim.Make(PrimitiveType.Cube, root, new Vector3(-0.68f, 0.75f, 0f), new Vector3(0.08f, 0.65f, 1.6f), wood);
        Prim.Make(PrimitiveType.Cube, root, new Vector3(0.68f, 0.75f, 0f), new Vector3(0.08f, 0.65f, 1.6f), wood);
        // Metal kenarlar
        Prim.Make(PrimitiveType.Cube, root, new Vector3(0f, 1.08f, 0.8f), new Vector3(1.46f, 0.06f, 0.12f), metal, false);
        Prim.Make(PrimitiveType.Cube, root, new Vector3(0f, 1.08f, -0.8f), new Vector3(1.46f, 0.06f, 0.12f), metal, false);
        Prim.Make(PrimitiveType.Cube, root, new Vector3(-0.68f, 1.08f, 0f), new Vector3(0.12f, 0.06f, 1.66f), metal, false);
        Prim.Make(PrimitiveType.Cube, root, new Vector3(0.68f, 1.08f, 0f), new Vector3(0.12f, 0.06f, 1.66f), metal, false);
        for (int sx = -1; sx <= 1; sx += 2)
            Prim.Make(PrimitiveType.Cube, root, new Vector3(sx * 0.69f, 0.75f, 0f), new Vector3(0.1f, 0.06f, 1.62f), metal, false);
        return root;
    }

    // ================= Halat (zip line) =================

    void SpawnZipSection()
    {
        float len = zipTiles * tileLength;
        var zl = new ZipLine
        {
            firstIndex = nextIndex,
            lastIndex = nextIndex + zipTiles - 1,
            start = cursor,
            dir = direction,
            length = len,
            hStart = zipStartHeight,
            hEnd = zipEndHeight,
            sag = zipSag
        };

        TrackPiece first = null, last = null;
        for (int i = 0; i < zipTiles; i++)
        {
            Vector3 c = cursor + direction * (tileLength * 0.5f);
            TrackPiece p = CreatePiece("Halat", c, direction);
            p.kind = PieceKind.Zip;
            if (decorator) decorator.DecorateStraight(p.transform, tileLength, TrackWidth);

            // Halat boyunca altınlar (asılı dururken tam ele gelecek yükseklikte)
            if (spawner)
            {
                for (float a = i * tileLength + 1f; a < (i + 1) * tileLength; a += 2f)
                {
                    if (a < 3f || a > len - 2f) continue;
                    Vector3 w = zl.start + zl.dir * a + Vector3.up * (zl.FeetY(a) + 1.1f);
                    spawner.PlaceCoinWorld(p.transform, w);
                }
            }

            Register(p);
            cursor += direction * tileLength;
            spawnedDistance += tileLength;
            if (i == 0) first = p;
            last = p;
        }

        BuildZipTower(first.transform, zl.start, zipStartHeight);
        BuildZipTower(last.transform, zl.start + zl.dir * len, zipEndHeight);
        BuildRope(last.transform, zl);
        zipLines.Add(zl);
        lastSectionEnd = spawnedDistance;
        safeAfter = 1;
    }

    void BuildZipTower(Transform parent, Vector3 worldBase, float height)
    {
        Material post = spawner ? spawner.postMaterial : junctionMaterial;
        Vector3 b = parent.InverseTransformPoint(worldBase);
        float half = TrackWidth * 0.5f + 0.4f;
        float top = height + 0.45f;
        for (int s = -1; s <= 1; s += 2)
            CreateBox(parent, new Vector3(s * half, (top - 1f) * 0.5f, b.z), new Vector3(0.35f, top + 1f, 0.35f), post, false);
        CreateBox(parent, new Vector3(0f, height + 0.3f, b.z), new Vector3(half * 2f + 0.4f, 0.3f, 0.3f), post, false);
        // Çaprazlar
        for (int s = -1; s <= 1; s += 2)
            CreateBox(parent, new Vector3(s * half * 0.5f, height * 0.6f, b.z), new Vector3(0.15f, height * 1.2f, 0.15f), post, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, s * 40f);
        if (signMaterial)
            CreateBox(parent, new Vector3(0f, height + 0.6f, b.z), new Vector3(2.2f, 0.35f, 0.1f), signMaterial, false);
    }

    void BuildRope(Transform parent, ZipLine zl)
    {
        Material rope = spawner && spawner.barkMaterial ? spawner.barkMaterial : lineMaterial;
        const int segments = 12;
        for (int i = 0; i < segments; i++)
        {
            float a0 = zl.length * i / segments, a1 = zl.length * (i + 1) / segments;
            Vector3 p0 = parent.InverseTransformPoint(zl.start + zl.dir * a0 + Vector3.up * zl.RopeY(a0));
            Vector3 p1 = parent.InverseTransformPoint(zl.start + zl.dir * a1 + Vector3.up * zl.RopeY(a1));
            Vector3 d = p1 - p0;
            Prim.Make(PrimitiveType.Cylinder, parent, (p0 + p1) * 0.5f, new Vector3(0.08f, d.magnitude * 0.5f, 0.08f), rope, true,
                Quaternion.FromToRotation(Vector3.up, d.normalized));
        }
    }

    // ================= Kavşak =================

    void SpawnJunction()
    {
        float half = TrackWidth * 0.5f;
        Vector3 center = cursor + direction * half;

        // Yolun hep "ileri" (+Z) tarafa doğru ilerlemesi için dönüş yönünü seç,
        // böylece yol kendi üstüne kıvrılıp çakışmaz.
        int turn;
        if (Mathf.Abs(Vector3.Dot(direction, Vector3.forward)) > 0.5f)
            turn = Random.value < 0.5f ? -1 : 1;
        else if (Vector3.Dot(direction, Vector3.right) > 0.5f)
            turn = -1; // doğuya gidiyorsak sola (kuzeye) dön
        else
            turn = 1;  // batıya gidiyorsak sağa (kuzeye) dön

        Vector3 right = Vector3.Cross(Vector3.up, direction);
        Vector3 newDir = turn > 0 ? right : -right;

        TrackPiece piece = CreatePiece(turn > 0 ? "Kavşak (Sağ)" : "Kavşak (Sol)", center, direction);
        piece.isJunction = true;
        piece.turnDirection = turn;
        piece.exitDirection = newDir;

        CreateBox(piece.transform, new Vector3(0f, -tileThickness * 0.5f, 0f),
            new Vector3(TrackWidth, tileThickness, TrackWidth), junctionMaterial, true);

        // Kavşağın ilerisinde (suyun içinde) dönüş yönünü gösteren tabela
        Material sign = signMaterial != null ? signMaterial : junctionMaterial;
        CreateBox(piece.transform, new Vector3(0f, 0.5f, half + 0.8f), new Vector3(0.25f, 2.6f, 0.25f), sign, false);
        CreateBox(piece.transform, new Vector3(turn * 0.7f, 1.5f, half + 0.8f), new Vector3(1.6f, 0.45f, 0.1f), sign, false);
        CreateBox(piece.transform, new Vector3(turn * 1.55f, 1.5f, half + 0.8f), new Vector3(0.3f, 0.75f, 0.1f), sign, false);

        if (decorator) decorator.DecorateJunction(piece.transform, TrackWidth);

        Register(piece);
        justTurned = true;
        direction = newDir;
        cursor = center + newDir * half;
    }

    TrackPiece CreatePiece(string name, Vector3 center, Vector3 dir)
    {
        var go = new GameObject(name + " #" + nextIndex);
        go.transform.SetParent(transform, false);
        go.transform.position = center;
        go.transform.rotation = Quaternion.LookRotation(dir);

        var piece = go.AddComponent<TrackPiece>();
        piece.index = nextIndex;
        piece.center = center;
        piece.entryDirection = dir;
        piece.exitDirection = dir;
        return piece;
    }

    void Register(TrackPiece piece)
    {
        pieces.Add(piece);
        nextIndex++;
    }

    static GameObject CreateBox(Transform parent, Vector3 localPos, Vector3 size, Material mat, bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
