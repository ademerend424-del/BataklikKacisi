using UnityEngine;

public enum ObstacleType { Kutuk, Sarmasik, YuksekKutuk, Timsah, Kiris, Bariyer }

/// <summary>
/// Engel. Alçak kütük ve sarmaşık sadece tökezletir (canavar yaklaşır); yüksek kütük ve timsah oyunu bitirir.
/// Kalkan açıksa her engel kırılır.
/// </summary>
public class Obstacle : MonoBehaviour
{
    public ObstacleType type;

    /// Bu engele çarpınca ölmek yerine tökezlenir mi?
    public bool CausesStumble => type == ObstacleType.Kutuk || type == ObstacleType.Sarmasik;

    public string DeathMessage
    {
        get
        {
            switch (type)
            {
                case ObstacleType.Kutuk: return "Kütüğe takıldın!";
                case ObstacleType.Sarmasik: return "Sarmaşıklara dolandın!";
                case ObstacleType.YuksekKutuk: return "Kocaman kütüğe çarptın!";
                case ObstacleType.Kiris: return "Kirişe çarptın! Eğilmeliydin.";
                case ObstacleType.Bariyer: return "Vagon bariyere çarptı!";
                default: return "Timsah seni yakaladı!";
            }
        }
    }

    public void Smash()
    {
        EffectsHub.Smash(transform.position + Vector3.up);
        gameObject.SetActive(false);
    }
}
