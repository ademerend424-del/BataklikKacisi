using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// İskele parçalarının etrafına basit şekillerden bataklık dekoru yerleştirir:
/// iskele direkleri, yosunlu ölü ağaçlar, yapraklı ağaçlar, sazlar, nilüferler, kütük ve taşlar.
/// Hepsi sadece görseldir (çarpışma yok).
/// </summary>
public class SwampDecorator : MonoBehaviour
{
    [Header("Malzemeler")]
    public Material postMaterial;
    public Material barkMaterial;
    public Material mossMaterial;
    public Material leafMaterial;
    public Material reedMaterial;
    public Material cattailMaterial;
    public Material lilyMaterial;
    public Material flowerMaterial;
    public Material rockMaterial;

    [Header("Ayarlar")]
    public float waterLevel = -0.8f;
    [Range(0f, 1f)] public float density = 0.8f;
    [Tooltip("Dekorun iskeleden en fazla ne kadar uzağa konacağı")]
    public float maxDistance = 13f;

    public void DecorateStraight(Transform piece, float length, float trackWidth)
    {
        float half = trackWidth * 0.5f;

        // İskele direkleri
        for (int side = -1; side <= 1; side += 2)
            for (int k = -1; k <= 1; k += 2)
                Post(piece, new Vector3(side * (half + 0.05f), 0f, k * length * 0.25f));

        // İki yana dekor
        for (int side = -1; side <= 1; side += 2)
        {
            int count = Mathf.RoundToInt(Random.Range(1f, 3.5f) * density);
            for (int i = 0; i < count; i++)
            {
                float z = Random.Range(-length * 0.5f + 1f, length * 0.5f - 1f);
                float dist = Random.Range(1.2f, maxDistance);
                Vector3 pos = new Vector3(side * (half + dist), 0f, z);
                float r = Random.value;

                if (dist > 3.5f && r < 0.30f) Tree(piece, pos);
                else if (r < 0.62f) Reeds(piece, pos);
                else if (r < 0.90f) Lilies(piece, pos);
                else Rock(piece, pos);
            }
        }
    }

    public void DecorateJunction(Transform piece, float trackWidth)
    {
        float h = trackWidth * 0.5f + 0.05f;
        Post(piece, new Vector3(-h, 0f, h));
        Post(piece, new Vector3(h, 0f, h));
        Reeds(piece, new Vector3(0f, 0f, h + 2.5f));
    }

    // ---------------- Parçalar ----------------

    void Post(Transform parent, Vector3 pos)
    {
        Make(PrimitiveType.Cylinder, parent, pos + new Vector3(0f, -1.1f, 0f), Quaternion.identity,
            new Vector3(0.28f, 1.6f, 0.28f), postMaterial, true);
    }

    void Tree(Transform parent, Vector3 pos)
    {
        var root = new GameObject("Ağaç").transform;
        root.SetParent(parent, false);
        root.localPosition = new Vector3(pos.x, waterLevel, pos.z);
        root.localRotation = Quaternion.Euler(Random.Range(-6f, 6f), Random.Range(0f, 360f), Random.Range(-6f, 6f));

        float h = Random.Range(4.5f, 8.5f);
        float d = Random.Range(0.3f, 0.55f);
        Make(PrimitiveType.Cylinder, root, new Vector3(0f, h * 0.5f - 0.3f, 0f), Quaternion.identity,
            new Vector3(d, h * 0.5f, d), barkMaterial, true);
        // Kök şişkinliği
        Make(PrimitiveType.Cylinder, root, new Vector3(0f, 0.1f, 0f), Quaternion.identity,
            new Vector3(d * 1.8f, 0.3f, d * 1.8f), barkMaterial, true);

        bool leafy = Random.value < 0.45f;
        int branches = Random.Range(2, 4);
        for (int i = 0; i < branches; i++)
        {
            float bh = h * Random.Range(0.55f, 0.9f);
            float blen = Random.Range(1.2f, 2.4f);
            Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), Random.Range(45f, 70f));
            Vector3 start = new Vector3(0f, bh, 0f);
            Vector3 end = start + rot * Vector3.up * blen;
            Make(PrimitiveType.Cylinder, root, (start + end) * 0.5f, rot,
                new Vector3(d * 0.45f, blen * 0.5f, d * 0.45f), barkMaterial, true);

            if (leafy)
            {
                float s = Random.Range(1.8f, 2.8f);
                Make(PrimitiveType.Sphere, root, end + Vector3.up * 0.3f, Quaternion.identity,
                    new Vector3(s, s * 0.6f, s), leafMaterial, true);
            }
            else
            {
                // Sarkan yosun
                int strands = Random.Range(2, 4);
                for (int k = 0; k < strands; k++)
                {
                    float len = Random.Range(0.8f, 2f);
                    Vector3 at = Vector3.Lerp(start, end, Random.Range(0.4f, 1f));
                    Make(PrimitiveType.Cube, root, at + Vector3.down * len * 0.5f,
                        Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                        new Vector3(0.12f, len, 0.04f), mossMaterial, false);
                }
            }
        }
        if (leafy)
        {
            float s = Random.Range(2.5f, 3.5f);
            Make(PrimitiveType.Sphere, root, new Vector3(0f, h, 0f), Quaternion.identity,
                new Vector3(s, s * 0.65f, s), leafMaterial, true);
        }
    }

    void Reeds(Transform parent, Vector3 pos)
    {
        var root = new GameObject("Sazlar").transform;
        root.SetParent(parent, false);
        root.localPosition = new Vector3(pos.x, waterLevel, pos.z);

        int n = Random.Range(5, 10);
        for (int i = 0; i < n; i++)
        {
            Vector2 o = Random.insideUnitCircle * 0.7f;
            float h = Random.Range(0.9f, 2.0f);
            Quaternion tilt = Quaternion.Euler(Random.Range(-12f, 12f), 0f, Random.Range(-12f, 12f));
            Vector3 basePos = new Vector3(o.x, 0f, o.y);
            Make(PrimitiveType.Cylinder, root, basePos + tilt * Vector3.up * h * 0.5f, tilt,
                new Vector3(0.05f, h * 0.5f, 0.05f), reedMaterial, false);
            if (Random.value < 0.4f)
                Make(PrimitiveType.Capsule, root, basePos + tilt * Vector3.up * (h + 0.05f), tilt,
                    new Vector3(0.1f, 0.13f, 0.1f), cattailMaterial, false);
        }
    }

    void Lilies(Transform parent, Vector3 pos)
    {
        int n = Random.Range(2, 6);
        for (int i = 0; i < n; i++)
        {
            Vector2 o = Random.insideUnitCircle * 1.6f;
            float r = Random.Range(0.5f, 1.1f);
            Vector3 p = new Vector3(pos.x + o.x, waterLevel + 0.02f, pos.z + o.y);
            Make(PrimitiveType.Cylinder, parent, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                new Vector3(r, 0.01f, r), lilyMaterial, false);
            if (Random.value < 0.25f)
                Make(PrimitiveType.Sphere, parent, p + Vector3.up * 0.08f, Quaternion.identity,
                    new Vector3(0.22f, 0.16f, 0.22f), flowerMaterial, false);
        }
    }

    void Rock(Transform parent, Vector3 pos)
    {
        if (Random.value < 0.5f)
        {
            float s = Random.Range(0.6f, 1.4f);
            Make(PrimitiveType.Sphere, parent, new Vector3(pos.x, waterLevel, pos.z),
                Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), new Vector3(s * 1.3f, s * 0.6f, s), rockMaterial, true);
        }
        else
        {
            float d = Random.Range(0.6f, 1.0f);
            Make(PrimitiveType.Cylinder, parent, new Vector3(pos.x, waterLevel + 0.15f, pos.z), Quaternion.identity,
                new Vector3(d, 0.35f, d), barkMaterial, true);
        }
    }

    static GameObject Make(PrimitiveType type, Transform parent, Vector3 localPos, Quaternion localRot,
        Vector3 scale, Material mat, bool castShadows)
    {
        var go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        if (mat) r.sharedMaterial = mat;
        r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }
}
