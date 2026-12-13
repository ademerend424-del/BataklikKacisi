using UnityEngine;

/// <summary>Şeritler arasında bir sağa bir sola gezen timsah. Ağzını açıp kapatır, kuyruğunu sallar.</summary>
public class Crocodile : MonoBehaviour
{
    public float laneWidth = 3f;
    public float speed = 2.2f;
    public Transform upperJaw;
    public Transform tail;
    public Transform body;   // yöne göre döndürülen görsel kök

    float x;
    int moveDir = 1;
    float t;

    void Start()
    {
        x = transform.localPosition.x;
        moveDir = Random.value < 0.5f ? -1 : 1;
        t = Random.value * 10f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        x += moveDir * speed * dt;
        if (x > laneWidth) { x = laneWidth; moveDir = -1; }
        if (x < -laneWidth) { x = -laneWidth; moveDir = 1; }

        Vector3 p = transform.localPosition;
        transform.localPosition = new Vector3(x, p.y, p.z);

        if (body)
        {
            Quaternion want = Quaternion.Euler(0f, moveDir > 0 ? 0f : 180f, 0f);
            body.localRotation = Quaternion.RotateTowards(body.localRotation, want, 400f * dt);
        }
        if (upperJaw) upperJaw.localRotation = Quaternion.Euler(0f, 0f, Mathf.Max(0f, Mathf.Sin(t * 2.5f)) * 35f);
        if (tail) tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 6f) * 20f, 0f);
    }
}
