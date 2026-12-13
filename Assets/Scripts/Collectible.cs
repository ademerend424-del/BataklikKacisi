using UnityEngine;

/// <summary>Toplanabilir altın para: kendi etrafında döner, hafifçe süzülür; Mıknatıs açıkken oyuncuya uçar.</summary>
public class Collectible : MonoBehaviour
{
    public int value = 1;
    [Tooltip("Dönen görsel (paranın kendisi)")]
    public Transform spinner;

    Vector3 basePos;
    float phase;
    Transform target;
    float attractSpeed;

    void Start()
    {
        basePos = transform.localPosition;
        phase = Random.value * 10f;
    }

    void Update()
    {
        if (target)
        {
            attractSpeed += 45f * Time.deltaTime;
            transform.position = Vector3.MoveTowards(transform.position, target.position + Vector3.up * 0.9f,
                attractSpeed * Time.deltaTime);
        }
        else
        {
            transform.localPosition = basePos + Vector3.up * (Mathf.Sin(Time.time * 3f + phase) * 0.08f);
        }

        if (spinner) spinner.localRotation = Quaternion.Euler(0f, Time.time * 220f + phase * 40f, 0f);
    }

    public void Attract(Transform player)
    {
        if (target) return;
        target = player;
        attractSpeed = 16f;
    }

    public void Collect()
    {
        EffectsHub.Collect(transform.position);
        gameObject.SetActive(false);
    }
}
