using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bataklık Canavarı: Defne'nin koştuğu yolu iz iz takip eder (dönüşlerde de aynı yoldan gelir).
/// Oyun başında hemen arkandadır, sonra geride kalır. Alçak kütüğe ya da sarmaşığa takılıp tökezlersen
/// birkaç saniye yine yaklaşır; o sırada bir daha tökezlersen yakalar. Oyun bitince üstüne atılır ve kükrer.
/// </summary>
public class MonsterChaser : MonoBehaviour
{
    public PlayerController player;

    [Header("Mesafe")]
    [Tooltip("Oyun başında ve tökezleyince ne kadar yakından gelsin (metre)")]
    public float closeGap = 3f;
    [Tooltip("Normalde ne kadar geride kalsın (kameranın arkası, görünmez)")]
    public float farGap = 16f;
    public float introTime = 3f;
    public float closeTime = 4f;

    [Header("Eklemler")]
    public Transform model;
    public Transform torso, head, jaw;
    public Transform shoulderL, elbowL, shoulderR, elbowR;
    public Transform hipL, kneeL, hipR, kneeR;

    public bool IsClose => closeTimer > 0f && !player.IsDead;

    struct Crumb { public Vector3 pos; public float dist; }
    readonly List<Crumb> trail = new List<Crumb>(512);
    float gap;
    float closeTimer;
    float phase;
    float lastRecorded;
    float roarTime = -1f;

    void Start()
    {
        if (!player) { enabled = false; return; }
        closeTime = player.stumbleWindow; // canavar, tökezleme süresi boyunca yakında kalır
        player.OnStumble += () =>
        {
            closeTimer = player.stumbleWindow;
            SoundFx.Play(SoundFx.Id.Growl);
        };
        // Menüde canavar uzakta saklanır; "Oyna"ya basılınca koşarak gelir
        player.OnBegin += () =>
        {
            closeTimer = introTime;
            SoundFx.Play(SoundFx.Id.Roar, 0.7f);
        };
        // Reklamla devam edilince canavar geri çekilir
        player.OnRevive += () =>
        {
            closeTimer = 0f;
            roarTime = -1f;
            gap = Mathf.Max(gap, closeGap + 2f);
        };
        gap = farGap;

        // Başlangıçta oyuncunun arkasına düz bir iz koy, canavar oradan gelsin
        Vector3 p = Flat(player.transform.position);
        Vector3 back = -player.Direction;
        for (int i = 30; i >= 1; i--)
            trail.Add(new Crumb { pos = p + back * i, dist = -i });
        trail.Add(new Crumb { pos = p, dist = 0f });
        lastRecorded = 0f;
        Place(-gap, 1f);
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
        bool dead = player.IsDead;
        // Menüde canavar görünmez (kamera Defne'ye önden baktığı için arkada belirmesin)
        bool show = player.IsRunning;
        if (renderers == null) renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0 && renderers[0].enabled != show)
            foreach (var r in renderers) r.enabled = show;
        if (!show)
        {
            Place(-gap, dt);
            return;
        }

        // Oyuncunun izini kaydet (sadece canlıyken)
        if (!dead && player.Distance - lastRecorded >= 0.25f)
        {
            lastRecorded = player.Distance;
            trail.Add(new Crumb { pos = Flat(player.transform.position), dist = player.Distance });
            // Çok eski izleri sil
            int remove = 0;
            while (remove < trail.Count - 2 && trail[remove + 1].dist < lastRecorded - 60f) remove++;
            if (remove > 0) trail.RemoveRange(0, remove);
        }

        closeTimer -= dt;
        float targetGap;
        float approach;
        if (dead)
        {
            switch (player.Cause)
            {
                case PlayerController.DeathCause.Water: targetGap = 3f; break;
                case PlayerController.DeathCause.Monster: targetGap = 1f; break;
                default: targetGap = 2.4f; break;
            }
            approach = 14f;
            if (roarTime < 0f && Mathf.Abs(gap - targetGap) < 0.3f)
            {
                roarTime = Time.time;
                SoundFx.Play(SoundFx.Id.Roar);
            }
        }
        else if (player.IsFlying || player.IsZipping)
        {
            targetGap = farGap + 10f;
            approach = 6f;
        }
        else
        {
            targetGap = closeTimer > 0f ? closeGap : farGap;
            approach = closeTimer > 0f ? 10f : 3f;
        }
        gap = Mathf.MoveTowards(gap, targetGap, approach * dt);

        Place(lastRecorded - gap, dt);
        if (animator)
        {
            if (dead && roarTime >= 0f) PlayAnim("Roar", 1f);
            else PlayAnim("Run", Mathf.Lerp(1f, 1.3f, Mathf.InverseLerp(player.startSpeed, player.maxSpeed, player.Speed)));
        }
        else Animate(dt, dead);
    }

    [Header("Gerçek 3D model (varsa)")]
    [Tooltip("Gerçek canavar modelinin Animator'ı. Doluysa basit eklemler yerine bu oynatılır.")]
    public Animator animator;
    string animState = "";
    Renderer[] renderers;

    void PlayAnim(string state, float speed)
    {
        animator.speed = speed;
        if (state == animState) return;
        int hash = Animator.StringToHash(state);
        if (!animator.HasState(0, hash)) hash = Animator.StringToHash("Run");
        animator.CrossFadeInFixedTime(hash, 0.2f, 0, 0f);
        animState = state;
    }

    void Place(float dist, float dt)
    {
        if (trail.Count < 2) return;
        int i = trail.Count - 2;
        while (i > 0 && trail[i].dist > dist) i--;
        Crumb a = trail[i], b = trail[i + 1];
        float t = b.dist > a.dist ? Mathf.Clamp01((dist - a.dist) / (b.dist - a.dist)) : 0f;
        Vector3 pos = Vector3.Lerp(a.pos, b.pos, t);
        transform.position = pos;

        // Yüzü: dönüşlerde yumuşakça yeni yöne
        Vector3 look = b.pos - a.pos;
        if (player.IsDead) look = Flat(player.transform.position) - pos;
        if (look.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look.normalized),
                Mathf.Clamp01(10f * dt));
    }

    void Animate(float dt, bool dead)
    {
        float k = 1f - Mathf.Exp(-18f * dt);
        bool roaring = dead && roarTime >= 0f;

        if (roaring)
        {
            float shake = Mathf.Sin(Time.time * 30f) * 3f;
            Pose(torso, new Vector3(-5f, 0f, shake), k);
            Pose(head, new Vector3(-30f, 0f, 0f), k);
            Pose(jaw, new Vector3(40f, 0f, 0f), k);
            Pose(shoulderL, new Vector3(-150f, 0f, -30f), k); Pose(elbowL, new Vector3(-30f, 0f, 0f), k);
            Pose(shoulderR, new Vector3(-150f, 0f, 30f), k); Pose(elbowR, new Vector3(-30f, 0f, 0f), k);
            Pose(hipL, new Vector3(-10f, 0f, -8f), k); Pose(kneeL, new Vector3(20f, 0f, 0f), k);
            Pose(hipR, new Vector3(10f, 0f, 8f), k); Pose(kneeR, new Vector3(20f, 0f, 0f), k);
            if (model) model.localPosition = Vector3.zero;
            return;
        }

        float speed = dead ? 10f : player.Speed;
        phase += speed * 0.75f * dt;
        float s = Mathf.Sin(phase), c = Mathf.Cos(phase);

        Pose(torso, new Vector3(28f, s * 10f, 0f), k);
        Pose(head, new Vector3(-22f, -s * 6f, 0f), k);
        Pose(jaw, new Vector3(12f + 10f * Mathf.Max(0f, Mathf.Sin(Time.time * 4f)), 0f, 0f), k);
        // Uzun kollar ileri uzanıp sallanır (yakalamaya çalışıyormuş gibi)
        Pose(shoulderL, new Vector3(-55f + 45f * s, 0f, -15f), k); Pose(elbowL, new Vector3(-35f, 0f, 0f), k);
        Pose(shoulderR, new Vector3(-55f - 45f * s, 0f, 15f), k); Pose(elbowR, new Vector3(-35f, 0f, 0f), k);
        Pose(hipL, new Vector3(-40f * s, 0f, 0f), k); Pose(kneeL, new Vector3(15f + 60f * Mathf.Max(0f, c), 0f, 0f), k);
        Pose(hipR, new Vector3(40f * s, 0f, 0f), k); Pose(kneeR, new Vector3(15f + 60f * Mathf.Max(0f, -c), 0f, 0f), k);
        if (model) model.localPosition = new Vector3(0f, Mathf.Abs(c) * 0.12f, 0f);
    }

    static void Pose(Transform joint, Vector3 euler, float k)
    {
        if (!joint) return;
        joint.localRotation = Quaternion.Slerp(joint.localRotation, Quaternion.Euler(euler), k);
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
