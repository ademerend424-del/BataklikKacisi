using UnityEngine;

public enum PowerUpType
{
    Miknatis = 0,           // çevredeki altınları kendine çeker
    ZiplayanAyakkabi = 1,   // çok yükseğe zıplatır
    Roket = 2,              // havada uçarak ilerler, havadaki altınları toplar
    Kalkan = 3              // bir çarpmadan korur
}

public static class PowerUpInfo
{
    public const int Count = 4;

    public static string Name(PowerUpType t)
    {
        switch (t)
        {
            case PowerUpType.Miknatis: return "Mıknatıs";
            case PowerUpType.ZiplayanAyakkabi: return "Zıplayan Ayakkabı";
            case PowerUpType.Roket: return "Roket";
            default: return "Kalkan";
        }
    }

    public static float Duration(PowerUpType t)
    {
        switch (t)
        {
            case PowerUpType.Miknatis: return 12f;
            case PowerUpType.ZiplayanAyakkabi: return 10f;
            case PowerUpType.Roket: return 7f;
            default: return 20f;
        }
    }
}
