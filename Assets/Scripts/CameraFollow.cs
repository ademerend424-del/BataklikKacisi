using UnityEngine;

/// <summary>Kamera Defne'nin arkasından takip eder, dönüşlerde yumuşakça döner, hızlandıkça görüş açısı genişler.</summary>
public class CameraFollow : MonoBehaviour
{
    public PlayerController target;

    public float distance = 5.2f;
    public float height = 3.7f;
    public float lookAhead = 6f;
    public float lookHeight = 1f;
    public float turnSmooth = 10f;
    public float heightSmooth = 5f;

    [Header("Hız Hissi")]
    public float baseFov = 62f;
    public float maxSpeedFovBonus = 10f;

    [Header("Menü görüntüsü")]
    public float menuDistance = 3.6f;

    Vector3 smoothDir = Vector3.forward;
    float menuBlend = 1f;
    float smoothY;
    Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (target) smoothDir = target.Direction;
        var gm = FindAnyObjectByType<GameManager>();
        if (gm && gm.StartedQuick) menuBlend = 0f; // "Tekrar Oyna": menü görüntüsü olmadan başla
    }

    void LateUpdate()
    {
        if (!target) return;
        float dt = Time.deltaTime;

        smoothDir = Vector3.Slerp(smoothDir, target.Direction, turnSmooth * dt).normalized;

        Vector3 p = target.transform.position;
        float targetY = target.IsDead ? smoothY : Mathf.Max(0f, p.y) * (target.IsFlying || target.IsZipping ? 0.8f : 0.5f);
        smoothY = Mathf.Lerp(smoothY, targetY, heightSmooth * dt);

        Vector3 basePos = new Vector3(p.x, smoothY, p.z);
        Vector3 camPos = basePos - smoothDir * distance + Vector3.up * height;
        Vector3 lookAt = basePos + smoothDir * lookAhead + Vector3.up * lookHeight;

        // Menüde: karakteri önden, hafif yandan gösteren vitrin görüntüsü. Oyun başlayınca yumuşakça arkaya geçer.
        menuBlend = Mathf.MoveTowards(menuBlend, target.IsRunning ? 0f : 1f, dt * 1.2f);
        if (menuBlend > 0f)
        {
            Vector3 right = Vector3.Cross(Vector3.up, smoothDir);
            Vector3 menuPos = basePos + smoothDir * menuDistance + right * 0.9f + Vector3.up * 1.45f;
            Vector3 menuLook = basePos + Vector3.up * 1.05f + right * 0.35f;
            float b = Mathf.SmoothStep(0f, 1f, menuBlend);
            camPos = Vector3.Lerp(camPos, menuPos, b);
            lookAt = Vector3.Lerp(lookAt, menuLook, b);
        }
        transform.position = camPos;
        transform.rotation = Quaternion.LookRotation(lookAt - transform.position);

        if (cam)
        {
            float t = Mathf.InverseLerp(target.startSpeed, target.maxSpeed, target.Speed);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov + maxSpeedFovBonus * t, 3f * dt);
        }
    }
}
