using System;
using UnityEngine;
#if REKLAM_UNITY_ADS
using UnityEngine.Advertisements;
#endif

/// <summary>
/// Reklamlar.
///  - Ödüllü reklam: "İzle, devam et" ve "Altınları 2 katına çıkar".
///  - Geçiş reklamı: birkaç oyunda bir, oyun sonu ekranında.
///
/// Gerçek reklam için (para kazandıran):
///  1) Window > Package Management > Package Manager > Unity Registry > "Advertisement Legacy" (com.unity.ads) paketini kur.
///  2) unity.com > Dashboard > Monetization (Unity Ads) içinde proje aç, Android Game ID'yi aşağıya yaz.
///  3) Project Settings > Player > Android > Other Settings > Scripting Define Symbols'e REKLAM_UNITY_ADS ekle.
///  4) Mağazaya yüklemeden önce testMode = false yap.
/// Bu adımlar yapılmadan oyun "DENEME REKLAMI" gösterir (para kazandırmaz, sadece akışı test etmek için).
/// </summary>
public class AdManager : MonoBehaviour
#if REKLAM_UNITY_ADS
    , IUnityAdsInitializationListener, IUnityAdsLoadListener, IUnityAdsShowListener
#endif
{
    [Header("Unity Ads ayarları")]
    public string androidGameId = "BURAYA_ANDROID_GAME_ID";
    public string rewardedId = "Rewarded_Android";
    public string interstitialId = "Interstitial_Android";
    [Tooltip("Mağazaya yüklemeden önce kapat!")]
    public bool testMode = true;

    [Header("Geçiş reklamı")]
    [Tooltip("Kaç oyunda bir geçiş reklamı çıksın (0 = hiç)")]
    public int interstitialEvery = 3;
    [Tooltip("İlk kaç oyunda hiç geçiş reklamı çıkmasın")]
    public int freeRuns = 2;

    static AdManager inst;
    /// Sahne yeniden yüklense bile (Unity 6'da statikler sıfırlanabilir) reklam yöneticisini bulur ya da oluşturur.
    public static AdManager I
    {
        get
        {
            if (!inst) inst = FindAnyObjectByType<AdManager>();
            if (!inst) Boot();
            return inst;
        }
        private set => inst = value;
    }

    Action<bool> onRewardDone;
    bool showing;
    float savedTimeScale = 1f;
    int runsSinceInterstitial;
    int totalRuns;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst || FindAnyObjectByType<AdManager>()) return;
        var go = new GameObject("Reklam Yöneticisi");
        DontDestroyOnLoad(go);
        go.AddComponent<AdManager>();
    }

    void Awake()
    {
        if (inst && inst != this) { Destroy(gameObject); return; }
        inst = this;
#if REKLAM_UNITY_ADS
        if (!Advertisement.isInitialized && Advertisement.isSupported)
            Advertisement.Initialize(androidGameId, testMode, this);
#endif
    }

    /// Ödüllü reklam gösterilebilir mi?
    public static bool RewardedReady
    {
        get
        {
            if (!I) return false;
#if REKLAM_UNITY_ADS
            return I.rewardedLoaded;
#else
            return true;
#endif
        }
    }

    public static bool IsShowing => I && I.showing;

    /// Ödüllü reklam göster. done(true) = sonuna kadar izlendi, ödül ver.
    public static void ShowRewarded(Action<bool> done)
    {
        if (!I || I.showing) { done?.Invoke(false); return; }
        I.onRewardDone = done;
        I.BeginShow();
#if REKLAM_UNITY_ADS
        I.rewardedLoaded = false;
        Advertisement.Show(I.rewardedId, I);
#else
        I.fakeRewarded = true;
        I.fakeTimer = 3f;
#endif
    }

    /// Oyun bitince çağır: sırası geldiyse geçiş reklamı gösterir.
    public static void OnRunEnded()
    {
        if (!I) return;
        I.totalRuns++;
        I.runsSinceInterstitial++;
        if (I.interstitialEvery <= 0 || I.totalRuns <= I.freeRuns) return;
        if (I.runsSinceInterstitial < I.interstitialEvery) return;
        I.runsSinceInterstitial = 0;
        I.ShowInterstitial();
    }

    void ShowInterstitial()
    {
        if (showing) return;
#if REKLAM_UNITY_ADS
        if (!interstitialLoaded) return;
        interstitialLoaded = false;
        BeginShow();
        Advertisement.Show(interstitialId, this);
#else
        BeginShow();
        fakeRewarded = false;
        fakeTimer = 2f;
#endif
    }

    void BeginShow()
    {
        showing = true;
        savedTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    void EndShow(bool rewarded, bool wasRewardedAd)
    {
        showing = false;
        Time.timeScale = savedTimeScale;
        AudioListener.pause = false;
        if (wasRewardedAd)
        {
            var cb = onRewardDone;
            onRewardDone = null;
            cb?.Invoke(rewarded);
        }
    }

#if REKLAM_UNITY_ADS
    // ================= Gerçek Unity Ads =================
    bool rewardedLoaded, interstitialLoaded;

    public void OnInitializationComplete()
    {
        Advertisement.Load(rewardedId, this);
        Advertisement.Load(interstitialId, this);
    }

    public void OnInitializationFailed(UnityAdsInitializationError error, string message)
    {
        Debug.LogWarning($"Unity Ads başlatılamadı: {error} {message}");
    }

    public void OnUnityAdsAdLoaded(string placementId)
    {
        if (placementId == rewardedId) rewardedLoaded = true;
        else if (placementId == interstitialId) interstitialLoaded = true;
    }

    public void OnUnityAdsFailedToLoad(string placementId, UnityAdsLoadError error, string message)
    {
        Debug.LogWarning($"Reklam yüklenemedi ({placementId}): {error} {message}");
    }

    public void OnUnityAdsShowFailure(string placementId, UnityAdsShowError error, string message)
    {
        EndShow(false, placementId == rewardedId);
        Advertisement.Load(placementId, this);
    }

    public void OnUnityAdsShowStart(string placementId) { }
    public void OnUnityAdsShowClick(string placementId) { }

    public void OnUnityAdsShowComplete(string placementId, UnityAdsShowCompletionState state)
    {
        bool full = state == UnityAdsShowCompletionState.COMPLETED;
        EndShow(full, placementId == rewardedId);
        Advertisement.Load(placementId, this); // bir sonraki için hazırla
    }
#else
    // ================= Deneme reklamı (SDK yokken) =================
    bool fakeRewarded;
    float fakeTimer;
    Texture2D fakeBg;
    GUIStyle fakeBig, fakeSmall;

    void Update()
    {
        if (!showing) return;
        fakeTimer -= Time.unscaledDeltaTime;
        if (fakeTimer <= 0f) EndShow(true, fakeRewarded);
    }

    void OnGUI()
    {
        if (!showing) return;
        GUI.depth = -1000;
        if (!fakeBg)
        {
            fakeBg = new Texture2D(1, 1);
            fakeBg.SetPixel(0, 0, new Color(0.05f, 0.05f, 0.08f, 0.97f));
            fakeBg.Apply();
        }
        float s = Mathf.Min(Screen.width / 9f, Screen.height / 15f);
        if (fakeBig == null || fakeBig.fontSize != Mathf.RoundToInt(s * 0.8f))
        {
            fakeBig = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(s * 0.8f), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            fakeBig.normal.textColor = Color.white;
            fakeSmall = new GUIStyle(fakeBig) { fontSize = Mathf.RoundToInt(s * 0.4f), fontStyle = FontStyle.Normal };
        }
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), fakeBg);
        GUI.Label(new Rect(0, Screen.height * 0.38f, Screen.width, s * 1.2f), "DENEME REKLAMI", fakeBig);
        GUI.Label(new Rect(0, Screen.height * 0.48f, Screen.width, s), $"{Mathf.CeilToInt(Mathf.Max(0f, fakeTimer))}", fakeBig);
        GUI.Label(new Rect(s * 0.5f, Screen.height * 0.58f, Screen.width - s, s * 2f),
            "Gerçek reklam için AdManager.cs dosyasındaki adımları uygula.", fakeSmall);
    }
#endif
}
