using UnityEngine;

/// <summary>
/// Oyun açık kaldığı sürece (sahne yeniden yüklense bile) hatırlanan bilgiler.
/// Unity 6'da statik değişkenler sahne yüklenince sıfırlanabildiği için bunları sahneler arası yaşayan bir nesnede tutarız.
/// </summary>
public class Session : MonoBehaviour
{
    public bool quickStart;
    public bool dailyShown;

    static Session s;

    public static Session Get()
    {
        if (!s) s = FindAnyObjectByType<Session>();
        if (!s)
        {
            var go = new GameObject("Oturum");
            DontDestroyOnLoad(go);
            s = go.AddComponent<Session>();
        }
        return s;
    }
}
