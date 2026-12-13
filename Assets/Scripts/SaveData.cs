using UnityEngine;

/// <summary>Telefonda kalıcı saklanan bilgiler: cüzdandaki altın, rekor, açılan karakterler, seçili karakter, ses ayarı.</summary>
public static class SaveData
{
    const string WalletKey = "Cuzdan";
    const string BestKey = "EnIyiSkor";
    const string SelectedKey = "SeciliKarakter";
    const string SoundKey = "SesAcik";
    const string MusicKey = "MuzikAcik";
    const string OwnedPrefix = "KarakterAcik_";

    public static int Wallet
    {
        get => PlayerPrefs.GetInt(WalletKey, 0);
        set { PlayerPrefs.SetInt(WalletKey, Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    public static int Best
    {
        get => PlayerPrefs.GetInt(BestKey, 0);
        set { PlayerPrefs.SetInt(BestKey, value); PlayerPrefs.Save(); }
    }

    public static int SelectedCharacter
    {
        get
        {
            int i = Mathf.Clamp(PlayerPrefs.GetInt(SelectedKey, 0), 0, CharacterDef.All.Length - 1);
            return IsOwned(i) ? i : 0;
        }
        set { PlayerPrefs.SetInt(SelectedKey, value); PlayerPrefs.Save(); }
    }

    public static bool SoundOn
    {
        get => PlayerPrefs.GetInt(SoundKey, 1) == 1;
        set { PlayerPrefs.SetInt(SoundKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool MusicOn
    {
        get => PlayerPrefs.GetInt(MusicKey, 1) == 1;
        set { PlayerPrefs.SetInt(MusicKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool IsOwned(int index) =>
        index == 0 || CharacterDef.All[index].price == 0 || PlayerPrefs.GetInt(OwnedPrefix + index, 0) == 1;

    /// Yeterli altın varsa karakteri satın alır.
    public static bool TryBuy(int index)
    {
        if (IsOwned(index)) return true;
        int price = CharacterDef.All[index].price;
        if (Wallet < price) return false;
        Wallet -= price;
        PlayerPrefs.SetInt(OwnedPrefix + index, 1);
        PlayerPrefs.Save();
        return true;
    }
}
