using UnityEngine;

/// <summary>Toplama, güç alma ve engel kırma gibi anlık parçacık efektlerini tek yerden çalar.</summary>
public class EffectsHub : MonoBehaviour
{
    public static EffectsHub I;

    public ParticleSystem collectBurst;
    public ParticleSystem powerUpBurst;
    public ParticleSystem smashBurst;

    void Awake() { I = this; }

    static void Emit(ParticleSystem ps, Vector3 pos, int count)
    {
        if (!ps) return;
        var ep = new ParticleSystem.EmitParams { position = pos, applyShapeToPosition = true };
        ps.Emit(ep, count);
    }

    public static void Collect(Vector3 pos) { if (I) Emit(I.collectBurst, pos, 10); }
    public static void PowerUp(Vector3 pos) { if (I) Emit(I.powerUpBurst, pos, 40); }
    public static void Smash(Vector3 pos) { if (I) Emit(I.smashBurst, pos, 30); }
}
