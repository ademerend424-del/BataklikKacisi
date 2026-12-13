using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Basit şekil (küp, küre, silindir...) oluşturma yardımcısı. Görsel parçalar çarpışmasız oluşturulur.</summary>
public static class Prim
{
    public static GameObject Make(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale,
        Material mat, bool castShadows = true, Quaternion? localRot = null, string name = null)
    {
        var go = GameObject.CreatePrimitive(type);
        if (name != null) go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot ?? Quaternion.identity;
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        if (mat) r.sharedMaterial = mat;
        r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return go;
    }

    public static Transform Empty(string name, Transform parent, Vector3 localPos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = localPos;
        return t;
    }
}
