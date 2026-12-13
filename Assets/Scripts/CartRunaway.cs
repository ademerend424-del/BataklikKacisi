using UnityEngine;

/// <summary>Oyuncu indikten sonra boş vagon biraz daha yuvarlanır, sonra suya devrilip kaybolur.</summary>
public class CartRunaway : MonoBehaviour
{
    public Vector3 velocity;
    float t;
    float fall;

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        velocity = Vector3.MoveTowards(velocity, Vector3.zero, 3f * dt);
        if (t > 0.25f)
        {
            fall += 9f * dt;
            transform.Rotate(70f * dt, 0f, 25f * dt, Space.Self);
        }
        transform.position += velocity * dt + Vector3.down * fall * dt;
        if (t > 2f) Destroy(gameObject);
    }
}
