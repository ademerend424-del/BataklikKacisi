using UnityEngine;

/// <summary>
/// Oyuncuyla birlikte taşınan büyük su yüzeyi. Doku dünyaya sabit kalır ve yavaşça akar,
/// böylece su "kayıyormuş" gibi görünmez.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class WaterSurface : MonoBehaviour
{
    public Transform follow;
    public float size = 400f;
    [Tooltip("Dokunun kaç metrede bir tekrar edeceği")]
    public float textureWorldSize = 14f;
    public Vector2 flow = new Vector2(0.015f, 0.03f);
    public float level = -0.8f;

    Material mat;

    void Awake()
    {
        float h = size * 0.5f;
        var verts = new[]
        {
            new Vector3(-h, 0f, -h), new Vector3(h, 0f, -h),
            new Vector3(-h, 0f, h), new Vector3(h, 0f, h)
        };
        var uvs = new Vector2[4];
        for (int i = 0; i < 4; i++) uvs[i] = new Vector2(verts[i].x, verts[i].z) / textureWorldSize;

        var mesh = new Mesh { name = "Su" };
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = new[] { 0, 2, 3, 0, 3, 1 };
        mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;

        mat = GetComponent<MeshRenderer>().material;
    }

    void LateUpdate()
    {
        if (follow) transform.position = new Vector3(follow.position.x, level, follow.position.z);
        Vector3 p = transform.position;
        Vector2 offset = new Vector2(p.x, p.z) / textureWorldSize + flow * Time.time;
        offset.x -= Mathf.Floor(offset.x);
        offset.y -= Mathf.Floor(offset.y);
        if (mat) mat.SetTextureOffset("_BaseMap", offset);
    }
}
