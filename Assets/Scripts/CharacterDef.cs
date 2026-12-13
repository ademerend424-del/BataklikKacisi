using UnityEngine;

/// <summary>Seçilebilen karakterler: görünüşleri, fiyatları ve özel güçleri.</summary>
public class CharacterDef
{
    public string name;
    [Tooltip("Gerçek 3D modelin konacağı klasör: Assets/Modeller/<folder>")]
    public string folder;
    public string role;
    public string ability;
    public int price;

    // Görünüş
    public Color coat;
    public Color pants;
    public Color hair;
    public int accessory;       // 0 kapüşon, 1 balıkçı şapkası, 2 saç bandı, 3 kaptan şapkası + sakal, 4 kafa lambası

    // Özel güçler
    public float powerDurationMultiplier = 1f;
    public float jumpMultiplier = 1f;
    public float stumbleWindow = 4f;
    public bool startWithShield;
    public int coinMultiplier = 1;

    public static readonly CharacterDef[] All =
    {
        new CharacterDef
        {
            name = "Defne", folder = "Defne", role = "Bataklık rehberi", price = 0,
            ability = "Dengeli. Bataklığı en iyi o tanır.",
            coat = new Color(1f, 0.8f, 0.08f), pants = new Color(0.16f, 0.22f, 0.32f), hair = new Color(0.25f, 0.14f, 0.08f),
            accessory = 0
        },
        new CharacterDef
        {
            name = "Bora", folder = "Bora", role = "Balıkçı", price = 1000,
            ability = "Tüm güçler %50 daha uzun sürer.",
            coat = new Color(0.15f, 0.42f, 0.85f), pants = new Color(0.3f, 0.28f, 0.22f), hair = new Color(0.08f, 0.06f, 0.05f),
            accessory = 1, powerDurationMultiplier = 1.5f
        },
        new CharacterDef
        {
            name = "Ela", folder = "Ela", role = "Kurbağa avcısı", price = 2500,
            ability = "Daha yükseğe zıplar. Tökezleyince canavar daha kısa süre peşinde kalır.",
            coat = new Color(0.3f, 0.75f, 0.25f), pants = new Color(0.2f, 0.2f, 0.22f), hair = new Color(0.75f, 0.35f, 0.12f),
            accessory = 2, jumpMultiplier = 1.25f, stumbleWindow = 2.5f
        },
        new CharacterDef
        {
            name = "Nuri Kaptan", folder = "NuriKaptan", role = "Yaşlı kayıkçı", price = 4000,
            ability = "Her oyuna Kalkanla başlar.",
            coat = new Color(0.85f, 0.4f, 0.12f), pants = new Color(0.15f, 0.17f, 0.25f), hair = new Color(0.82f, 0.82f, 0.8f),
            accessory = 3, startWithShield = true
        },
        new CharacterDef
        {
            name = "Zümrüt", folder = "Zumrut", role = "Hazine avcısı", price = 7500,
            ability = "Topladığı her altın 2 sayılır.",
            coat = new Color(0.55f, 0.2f, 0.75f), pants = new Color(0.12f, 0.12f, 0.14f), hair = new Color(0.1f, 0.07f, 0.06f),
            accessory = 4, coinMultiplier = 2
        },
    };
}
