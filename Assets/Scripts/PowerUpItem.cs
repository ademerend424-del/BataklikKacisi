using UnityEngine;

/// <summary>Yolda duran güç eşyası: döner, süzülür, toplanınca kaybolur.</summary>
public class PowerUpItem : MonoBehaviour
{
    public PowerUpType type;
    Vector3 basePos;

    void Start() { basePos = transform.localPosition; }

    void Update()
    {
        transform.localPosition = basePos + Vector3.up * (Mathf.Sin(Time.time * 2.5f) * 0.15f);
        transform.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
    }

    public void Collect()
    {
        EffectsHub.PowerUp(transform.position);
        gameObject.SetActive(false);
    }
}
