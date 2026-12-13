﻿using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Oyunun ekranları: ana menü, karakter dükkânı, görevler, günlük ödül, oyun içi gösterge,
/// duraklatma, "devam et" (reklam) ve oyun sonu.
/// Toplanan altınlar cüzdanda birikir; cüzdandaki altınla yeni karakterler açılır.
/// </summary>
public class GameManager : MonoBehaviour
{
    public PlayerController player;
    public PlayerVisuals visuals;
    public MonsterChaser monster;
    [Tooltip("Her altın skora kaç puan ekler")]
    public int pointsPerFirefly = 10;
    [Tooltip("'Devam et' teklifi kaç saniye ekranda kalsın")]
    public float continueSeconds = 7f;

    enum Screen_ { Menu, Shop, Missions, Daily, Playing, Paused, Continue, Dead }
    Screen_ screen = Screen_.Menu;
    float screenTime;           // ekran açıldığı an (gerçek zaman)

    /// "Tekrar Oyna"ya basıldığında sahne yeniden yüklenir ve menü atlanır.
    public static bool QuickStart
    {
        get => Session.Get().quickStart;
        set => Session.Get().quickStart = value;
    }
    static bool dailyShownThisSession
    {
        get => Session.Get().dailyShown;
        set => Session.Get().dailyShown = value;
    }

    float deadTime = -1f;
    bool finalized;
    bool newRecord;
    int best;
    int earned;
    bool doubled;
    int missionsDone;
    int shopIndex;
    bool started;

    // Bildirim (ekranın ortasında kısa yazı)
    string toast;
    float toastTime = -10f;
    Color toastColor = Color.white;

    // Koşu sırasında görev takibi
    readonly Progress.Mission[] runMissions = new Progress.Mission[Progress.Slots];
    readonly bool[] runNotified = new bool[Progress.Slots];

    // Görünüm
    float S;                    // ekran birimi (dikey telefon için genişliğin 1/9'u)
    int stylesForHeight = -1;
    GUIStyle label, labelRight, labelLeftMid, title, big, center, small, smallCenter, smallLeft, tiny, btn, btnAlt, btnAd, btnSmall,
        btnDisabled, btnText, panel, card, cardGold, pill, power, badge, tile;
    Texture2D coinTex, panelTex, cardTex, cardGoldTex, btnTex, btnAltTex, btnAdTex, btnDisTex, pillTex, barBg, barFill, barGreen,
        fadeTex, badgeTex, tileTex;

    public int Score => player ? Mathf.FloorToInt(player.Distance) + player.Coins * pointsPerFirefly : 0;

    /// Bu sahne "Tekrar Oyna" ile mi açıldı (menü atlanır)?
    public bool StartedQuick { get; private set; }

    void Awake()
    {
        // Bayrağı sahne açılır açılmaz oku ve sil
        StartedQuick = QuickStart;
        QuickStart = false;
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep; // oynarken telefon ekranı kararmasın
        Time.timeScale = 1f;
        AudioListener.pause = false;
        best = SaveData.Best;
    }

    void Start()
    {
        if (player) player.OnPowerUp += t => Toast(PowerUpInfo.Name(t) + "!", new Color(1f, 0.86f, 0.35f));
        shopIndex = SaveData.SelectedCharacter;
        if (StartedQuick) StartRun();
        else if (!dailyShownThisSession && Progress.CanClaimDaily)
        {
            dailyShownThisSession = true;
            Go(Screen_.Daily);
        }
    }

    void LateUpdate()
    {
        // (Tekrar Oyna bayrağı artık Awake'te okunup siliniyor)
    }

    void Go(Screen_ s)
    {
        screen = s;
        screenTime = Time.unscaledTime;
    }

    float Since => Time.unscaledTime - screenTime;

    void Toast(string text, Color color)
    {
        toast = text;
        toastColor = color;
        toastTime = Time.unscaledTime;
    }

    void StartRun()
    {
        if (!player) return;
        Go(Screen_.Playing);
        started = true;
        for (int i = 0; i < Progress.Slots; i++)
        {
            runMissions[i] = Progress.Get(i);
            runNotified[i] = runMissions[i].Done;
        }
        player.Begin();
    }

    void Update()
    {
        if (player == null) return;
        if (AdManager.IsShowing) return;

        // Telefonun geri tuşu / Esc
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            switch (screen)
            {
                case Screen_.Playing: Pause(true); break;
                case Screen_.Paused: Pause(false); break;
                case Screen_.Shop: CloseShop(); break;
                case Screen_.Missions:
                case Screen_.Daily: Go(Screen_.Menu); break;
                case Screen_.Continue: EndRun(); break;
            }
        }
#if UNITY_EDITOR
        // T: test pilotu (sadece editörde). Halat ve vagon bölümleri sık gelir, karakter kendiliğinden döner.
        if (kb != null && kb.tKey.wasPressedThisFrame)
        {
            player.testAutopilot = !player.testAutopilot;
            if (player.testAutopilot && player.track)
            {
                player.track.firstSectionDistance = 0f;
                player.track.minSectionSpacing = 40f;
                player.track.sectionChance = 1f;
            }
            Toast(player.testAutopilot ? "TEST PİLOTU AÇIK" : "TEST PİLOTU KAPALI", Color.cyan);
        }
#endif
        // Menüde Space / Enter ile de başlasın (bilgisayarda deneme kolaylığı)
        if (screen == Screen_.Menu && kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            StartRun();

        if (screen == Screen_.Playing) CheckMissionsLive();

        if (!player.IsDead) return;

        if (screen == Screen_.Playing)
        {
            deadTime = Time.time;
            // Bir kez reklamla devam etme hakkı
            if (player.Revives == 0 && AdManager.RewardedReady && player.Distance > 50f) Go(Screen_.Continue);
            else EndRun();
        }

        if (screen == Screen_.Continue && Since > continueSeconds) EndRun();

        if (screen == Screen_.Dead && kb != null && Time.time - deadTime > 1f &&
            (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            Restart(true);
    }

    void CheckMissionsLive()
    {
        for (int i = 0; i < Progress.Slots; i++)
        {
            if (runNotified[i]) continue;
            if (Progress.LiveProgress(runMissions[i], player, Score) < runMissions[i].target) continue;
            runNotified[i] = true;
            Toast("Görev tamam!\n" + Progress.Describe(runMissions[i]), new Color(0.5f, 1f, 0.55f));
            SoundFx.Play(SoundFx.Id.Buy);
        }
    }

    /// Oyun gerçekten bitti: rekor, cüzdan ve görevleri kaydet.
    void EndRun()
    {
        if (finalized) return;
        finalized = true;
        Go(Screen_.Dead);
        deadTime = Time.time;

        int score = Score;
        if (score > best)
        {
            best = score;
            newRecord = true;
            SaveData.Best = best;
        }
        earned = player.Coins;
        SaveData.Wallet += earned;
        missionsDone = Progress.CommitRun(player, score);
        AdManager.OnRunEnded();
    }

    void ContinueWithAd()
    {
        AdManager.ShowRewarded(ok =>
        {
            if (ok && player.IsDead)
            {
                player.Revive();
                Go(Screen_.Playing);
            }
            else EndRun();
        });
    }

    void DoubleCoinsWithAd()
    {
        AdManager.ShowRewarded(ok =>
        {
            if (!ok || doubled) return;
            doubled = true;
            SaveData.Wallet += earned;
            earned *= 2;
            SoundFx.Play(SoundFx.Id.Buy);
            Toast("Altınlar 2 katı!", new Color(1f, 0.86f, 0.35f));
        });
    }

    void Pause(bool on)
    {
        Go(on ? Screen_.Paused : Screen_.Playing);
        Time.timeScale = on ? 0f : 1f;
        AudioListener.pause = on;
    }

    void Restart(bool quick)
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        QuickStart = quick;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OpenShop()
    {
        shopIndex = SaveData.SelectedCharacter;
        Go(Screen_.Shop);
    }

    void CloseShop()
    {
        int sel = SaveData.SelectedCharacter;
        if (visuals) visuals.SetupCharacter(sel);
        player.ApplyCharacter(CharacterDef.All[sel]);
        Go(Screen_.Menu);
    }

    void ShowShopCharacter(int i)
    {
        shopIndex = (i + CharacterDef.All.Length) % CharacterDef.All.Length;
        if (visuals) visuals.SetupCharacter(shopIndex);
    }

    // ================= Çizim =================

    void OnGUI()
    {
        if (player == null) return;
        MakeStyles();

        switch (screen)
        {
            case Screen_.Menu: DrawMenu(); break;
            case Screen_.Shop: DrawShop(); break;
            case Screen_.Missions: DrawMissions(); break;
            case Screen_.Daily: DrawMenu(true); DrawDaily(); break;
            case Screen_.Playing: DrawHud(); break;
            case Screen_.Paused: DrawHud(); DrawPause(); break;
            case Screen_.Continue: DrawContinue(); break;
            case Screen_.Dead: DrawDead(); break;
        }
        DrawToast();
    }

    float W => Screen.width;
    float H => Screen.height;
    float T => Time.unscaledTime;

    /// Ekrana girerken yumuşak belirme (0→1).
    float Appear(float delay = 0f) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Since - delay) * 4f));

    // ---------------- Ana menü ----------------

    void DrawMenu(bool behindPopup = false)
    {
        // Açılır pencerenin arkasındayken menü düğmeleri tıklanmasın
        GUI.enabled = !behindPopup;

        // Üst çubuk: rekor (sol), cüzdan (sağ)
        Pill(new Rect(S * 0.3f, S * 0.35f, S * 3.4f, S * 0.85f), $"Rekor  {best}", null);
        DrawWallet();

        // Ses / müzik
        float sy = S * 1.4f;
        if (SmallToggle(new Rect(S * 0.3f, sy, S * 1.6f, S * 0.7f), "SES", SaveData.SoundOn))
        {
            SaveData.SoundOn = !SaveData.SoundOn;
            SoundFx.ApplySettings();
        }
        if (SmallToggle(new Rect(S * 2.05f, sy, S * 1.65f, S * 0.7f), "MÜZİK", SaveData.MusicOn))
        {
            SaveData.MusicOn = !SaveData.MusicOn;
            SoundFx.ApplySettings();
        }

        // Başlık (hafifçe süzülür)
        float bob = Mathf.Sin(T * 1.6f) * S * 0.08f;
        float ty0 = S * 2.5f + H * 0.03f;
        Shadowed(new Rect(0, ty0 + bob, W, S * 2.8f), "BATAKLIK\nKAÇIŞI", title, 4);
        Shadowed(new Rect(0, ty0 + S * 2.85f, W, S * 0.6f), "Canavardan kaç, altınları topla!", smallCenter);

        // Alt kısım
        float bw = Mathf.Min(W * 0.8f, S * 7.4f), bh = S * 1.35f;
        float bx = (W - bw) * 0.5f;
        float by = H - S * 5.4f;

        float pulse = 1f + Mathf.Sin(T * 4f) * 0.025f;
        Rect play = Inflate(new Rect(bx, by, bw, bh), pulse);
        if (Button(play, "OYNA", btn)) StartRun();

        float gap = S * 0.25f;
        float tw = (bw - gap * 2f) / 3f, th = S * 1.6f;
        float ty = by + bh + S * 0.35f;
        Rect t1 = new Rect(bx, ty, tw, th), t2 = new Rect(bx + tw + gap, ty, tw, th), t3 = new Rect(bx + (tw + gap) * 2f, ty, tw, th);
        if (Button(t1, "KARAKTER", tile)) OpenShop();
        if (Button(t2, "GÖREVLER", tile)) Go(Screen_.Missions);
        if (Button(t3, "GÜNLÜK\nÖDÜL", tile)) Go(Screen_.Daily);
        Badge(t2, Progress.ReadyToClaim);
        Badge(t3, Progress.CanClaimDaily ? 1 : 0);

        Shadowed(new Rect(S * 0.3f, H - S * 1.25f, W - S * 0.6f, S * 1.1f),
            "Kaydır: sağ/sol şerit ve dönüş  •  yukarı zıpla  •  aşağı kay", smallCenter);
        GUI.enabled = true;
    }

    // ---------------- Günlük ödül ----------------

    void DrawDaily()
    {
        GUI.DrawTexture(new Rect(0, 0, W, H), fadeTex);
        float a = Appear();
        float pw = W - S * 0.7f, ph = S * 9.6f;
        Rect p = new Rect((W - pw) * 0.5f, (H - ph) * 0.5f + (1f - a) * S * 2f, pw, ph);
        GUI.color = new Color(1, 1, 1, a);
        GUI.Box(p, GUIContent.none, panel);

        float y = p.y + S * 0.35f;
        GUI.Label(new Rect(p.x, y, pw, S), "GÜNLÜK ÖDÜL", big);
        y += S * 0.95f;
        GUI.Label(new Rect(p.x + S * 0.3f, y, pw - S * 0.6f, S * 1.1f), "Her gün gir, ödül büyüsün! Bir gün kaçırırsan baştan başlar.", smallCenter);
        y += S * 1.2f;

        int today = Progress.DailyDayIndex;
        bool can = Progress.CanClaimDaily;
        float cg = S * 0.18f;
        float cw = (pw - S * 0.6f - cg * 3f) / 4f, ch = S * 1.65f;
        for (int i = 0; i < 7; i++)
        {
            int row = i < 4 ? 0 : 1;
            int col = i < 4 ? i : i - 4;
            float rowW = row == 0 ? cw * 4f + cg * 3f : cw * 3f + cg * 2f;
            float rx = p.x + (pw - rowW) * 0.5f + col * (cw + cg);
            Rect c = new Rect(rx, y + row * (ch + cg), cw, ch);
            bool isToday = i == today;
            bool claimed = i < today || (i == today && !can);
            if (isToday && can) c = Inflate(c, 1f + Mathf.Sin(T * 5f) * 0.03f);
            GUI.Box(c, GUIContent.none, isToday ? cardGold : card);
            GUI.Label(new Rect(c.x, c.y + S * 0.12f, c.width, S * 0.5f), $"{i + 1}. Gün", smallCenter);
            GUI.DrawTexture(new Rect(c.center.x - S * 0.25f, c.y + S * 0.62f, S * 0.5f, S * 0.5f), coinTex);
            GUI.Label(new Rect(c.x, c.y + S * 1.12f, c.width, S * 0.5f), claimed ? "ALINDI" : $"{Progress.DailyRewards[i]}",
                claimed ? smallCenter : center);
        }
        y += ch * 2f + cg + S * 0.5f;

        float bw = pw - S * 1.2f, bh = S * 1.05f, bx = p.x + S * 0.6f;
        if (can)
        {
            int reward = Progress.DailyRewards[today];
            if (Button(new Rect(bx, y, bw, bh), $"AL  (+{reward})", btn)) ClaimDaily(false);
            y += bh + S * 0.25f;
            if (AdManager.RewardedReady && Button(new Rect(bx, y, bw, bh * 0.9f), $"2 KAT AL  (+{reward * 2})  •  Reklam", btnAd))
                AdManager.ShowRewarded(ok => { if (ok) ClaimDaily(true); });
        }
        else
        {
            GUI.Box(new Rect(bx, y, bw, bh), "Yarın yine gel!", btnDisabled);
            y += bh + S * 0.25f;
            if (Button(new Rect(bx, y, bw, bh * 0.9f), "KAPAT", btnAlt)) Go(Screen_.Menu);
        }
        if (can && Button(new Rect(p.xMax - S * 1.05f, p.y + S * 0.25f, S * 0.8f, S * 0.8f), "X", btnSmall)) Go(Screen_.Menu);
        GUI.color = Color.white;
    }

    void ClaimDaily(bool doubleIt)
    {
        int got = Progress.ClaimDaily(doubleIt);
        if (got <= 0) return;
        SoundFx.Play(SoundFx.Id.Buy);
        Toast($"+{got} altın!", new Color(1f, 0.86f, 0.35f));
    }

    // ---------------- Görevler ----------------

    void DrawMissions()
    {
        GUI.DrawTexture(new Rect(0, 0, W, H), fadeTex);
        DrawWallet();
        if (Button(new Rect(S * 0.3f, S * 0.3f, S * 2.2f, S * 0.85f), "< GERİ", btnSmall)) Go(Screen_.Menu);

        Shadowed(new Rect(0, S * 1.6f, W, S), "GÖREVLER", big);
        Shadowed(new Rect(S * 0.5f, S * 2.5f, W - S, S * 1.1f), "Görevleri bitir, altın kazan! Her görevden sonra yenisi gelir.", smallCenter);
        Shadowed(new Rect(0, S * 3.55f, W, S * 0.6f), $"Görev seviyesi: {Progress.Level + 1}", smallCenter);

        float cw = W - S * 0.8f, ch = S * 2.45f;
        float y = S * 4.3f;
        for (int i = 0; i < Progress.Slots; i++)
        {
            float a = Appear(i * 0.08f);
            Rect c = new Rect(S * 0.4f + (1f - a) * W * 0.3f, y, cw, ch);
            DrawMissionCard(c, i, Progress.Get(i), true);
            y += ch + S * 0.3f;
        }
    }

    void DrawMissionCard(Rect c, int slot, Progress.Mission m, bool claimable, int live = -1)
    {
        GUI.Box(c, GUIContent.none, m.Done ? cardGold : card);
        float x = c.x + S * 0.35f, w = c.width - S * 0.7f;
        float rightW = S * 2.3f;
        GUI.Label(new Rect(x, c.y + S * 0.25f, w - rightW, S * 1.1f), Progress.Describe(m), smallLeft);

        int prog = Mathf.Min(m.target, live >= 0 ? live : m.progress);
        float frac = m.target > 0 ? Mathf.Clamp01(prog / (float)m.target) : 0f;
        Rect bar = new Rect(x, c.yMax - S * 0.75f, w - rightW - S * 0.2f, S * 0.3f);
        GUI.DrawTexture(bar, barBg);
        GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * frac, bar.height), frac >= 1f ? barGreen : barFill);
        GUI.Label(new Rect(bar.x, bar.y - S * 0.5f, bar.width, S * 0.5f), $"{prog} / {m.target}", tiny);

        Rect r = new Rect(c.xMax - rightW - S * 0.25f, c.y + S * 0.3f, rightW, S * 0.7f);
        GUI.DrawTexture(new Rect(r.x, r.y + S * 0.08f, S * 0.5f, S * 0.5f), coinTex);
        GUI.Label(new Rect(r.x + S * 0.6f, r.y, r.width, r.height), $"{m.reward}", label);
        if (claimable && m.Done)
        {
            Rect b = Inflate(new Rect(r.x, c.yMax - S * 1.15f, rightW, S * 0.85f), 1f + Mathf.Sin(T * 6f) * 0.04f);
            if (Button(b, "AL", btn))
            {
                int got = Progress.ClaimMission(slot);
                if (got > 0)
                {
                    SoundFx.Play(SoundFx.Id.Buy);
                    Toast($"+{got} altın!", new Color(1f, 0.86f, 0.35f));
                }
            }
        }
    }

    // ---------------- Karakter dükkânı ----------------

    void DrawShop()
    {
        CharacterDef c = CharacterDef.All[shopIndex];
        bool owned = SaveData.IsOwned(shopIndex);
        bool selected = SaveData.SelectedCharacter == shopIndex;

        Shadowed(new Rect(0, S * 1.3f, W, S), "KARAKTERLER", big);
        Shadowed(new Rect(0, S * 2.2f, W, S * 0.6f), $"{shopIndex + 1} / {CharacterDef.All.Length}", smallCenter);
        DrawWallet();

        // Ok tuşları (karakter ortada görünüyor)
        float ab = S * 1.2f;
        if (Button(new Rect(S * 0.3f, H * 0.42f, ab, ab), "<", btnAlt)) ShowShopCharacter(shopIndex - 1);
        if (Button(new Rect(W - ab - S * 0.3f, H * 0.42f, ab, ab), ">", btnAlt)) ShowShopCharacter(shopIndex + 1);

        // Bilgi paneli
        float pw = W - S * 0.8f, ph = S * 4.6f;
        Rect p = new Rect(S * 0.4f, H - ph - S * 2.7f, pw, ph);
        GUI.Box(p, GUIContent.none, panel);
        float px = p.x + S * 0.4f, pwi = p.width - S * 0.8f, py = p.y + S * 0.3f;
        GUI.Label(new Rect(px, py, pwi, S * 0.8f), c.name, big);
        py += S * 0.85f;
        GUI.Label(new Rect(px, py, pwi, S * 0.6f), c.role, smallCenter);
        py += S * 0.7f;
        GUI.Label(new Rect(px, py, pwi, S * 1.5f), c.ability, center);
        py += S * 1.6f;
        string status = selected ? "Şu an bu karakterle oynuyorsun" :
                        owned ? "Açık" : $"Fiyat: {c.price} altın";
        GUI.Label(new Rect(px, py, pwi, S * 0.6f), status, smallCenter);

        // Satın al / seç
        float bw = Mathf.Min(W * 0.8f, S * 7.4f), bh = S * 1.15f;
        Rect b = new Rect((W - bw) * 0.5f, H - S * 2.4f, bw, bh);
        if (selected) GUI.Box(b, "SEÇİLİ", btnDisabled);
        else if (owned)
        {
            if (Button(b, "SEÇ", btn))
            {
                SaveData.SelectedCharacter = shopIndex;
                player.ApplyCharacter(c);
            }
        }
        else if (SaveData.Wallet >= c.price)
        {
            if (Button(b, $"SATIN AL  ({c.price})", btn) && SaveData.TryBuy(shopIndex))
            {
                SaveData.SelectedCharacter = shopIndex;
                player.ApplyCharacter(c);
                SoundFx.Play(SoundFx.Id.Buy);
                Toast($"{c.name} açıldı!", new Color(1f, 0.86f, 0.35f));
            }
        }
        else GUI.Box(b, $"{c.price - SaveData.Wallet} altın daha lazım", btnDisabled);

        if (Button(new Rect(S * 0.3f, S * 0.3f, S * 2.2f, S * 0.85f), "< GERİ", btnSmall)) CloseShop();
    }

    // ---------------- Oyun içi ----------------

    void DrawHud()
    {
        float pad = S * 0.3f;
        // Sol üst: altın ve mesafe
        Rect cp = new Rect(pad, pad, S * 2.8f, S * 0.85f);
        GUI.Box(cp, GUIContent.none, pill);
        GUI.DrawTexture(new Rect(cp.x + S * 0.15f, cp.y + S * 0.13f, S * 0.6f, S * 0.6f), coinTex);
        GUI.Label(new Rect(cp.x + S * 0.9f, cp.y, cp.width, cp.height), $"{player.Coins}", labelLeftMid);
        Shadowed(new Rect(pad + S * 0.1f, pad + S * 0.95f, W, S * 0.7f), $"{player.Distance:0} m", label);

        // Sağ üst: skor ve rekor
        Rect sp = new Rect(W - pad - S * 3f, pad, S * 3f, S * 0.85f);
        GUI.Box(sp, GUIContent.none, pill);
        GUI.Label(new Rect(sp.x, sp.y, sp.width - S * 0.25f, sp.height), $"{Score}", labelRightMid);
        Shadowed(new Rect(0, pad + S * 0.95f, W - pad - S * 0.1f, S * 0.7f), $"Rekor {best}", smallRight);

        // Duraklat
        float pb = S * 1.0f;
        if (screen == Screen_.Playing && Button(new Rect((W - pb) * 0.5f, pad, pb, pb), "II", btnSmall)) Pause(true);

        // Açık güçler: isim + kalan süre çubuğu
        float y = pad + S * 1.9f;
        for (int i = 0; i < PowerUpInfo.Count; i++)
        {
            var t = (PowerUpType)i;
            if (!player.HasPower(t)) continue;
            Shadowed(new Rect(pad, y, W, S * 0.6f), PowerUpInfo.Name(t), power);
            float frac = Mathf.Clamp01(player.PowerRemaining(t) / PowerUpInfo.Duration(t));
            GUI.DrawTexture(new Rect(pad, y + S * 0.62f, S * 3f, S * 0.16f), barBg);
            GUI.DrawTexture(new Rect(pad, y + S * 0.62f, S * 3f * frac, S * 0.16f), barFill);
            y += S * 1f;
        }

        if (screen != Screen_.Playing) return;
        if (player.IsZipping) Shadowed(new Rect(0, H * 0.2f, W, S), "Halata tutun!", center);
        else if (player.InCart && Mathf.Repeat(T, 6f) < 1.5f) Shadowed(new Rect(0, H * 0.2f, W, S), "Kirişte eğil, bariyerden kaç!", center);

        if (T - toastTime > 1.4f && monster && monster.IsClose && Mathf.Repeat(T * 3f, 1f) < 0.7f)
            Shadowed(new Rect(0, H * 0.28f, W, S * 2.4f), "Kaç! Canavar arkanda!", big);
    }

    void DrawPause()
    {
        GUI.DrawTexture(new Rect(0, 0, W, H), fadeTex);
        Shadowed(new Rect(0, H * 0.12f, W, S * 1.2f), "DURAKLATILDI", big);

        // Görevler (canlı ilerleme)
        float cw = W - S * 0.8f, ch = S * 2.2f, y = H * 0.12f + S * 1.5f;
        for (int i = 0; i < Progress.Slots; i++)
        {
            Progress.Mission m = runMissions[i];
            DrawMissionCard(new Rect(S * 0.4f, y, cw, ch), i, m, false, Progress.LiveProgress(m, player, Score));
            y += ch + S * 0.2f;
        }

        float bw = Mathf.Min(W * 0.8f, S * 7.4f), bh = S * 1.15f, bx = (W - bw) * 0.5f;
        y += S * 0.3f;
        if (Button(new Rect(bx, y, bw, bh), "DEVAM", btn)) Pause(false);
        if (Button(new Rect(bx, y + bh + S * 0.3f, bw, bh), "ANA MENÜ", btnAlt)) Restart(false);
    }

    void DrawContinue()
    {
        GUI.DrawTexture(new Rect(0, 0, W, H), fadeTex);
        float a = Appear();
        GUI.color = new Color(1, 1, 1, a);
        Shadowed(new Rect(S * 0.3f, H * 0.16f, W - S * 0.6f, S * 2f), player.DeathMessage, big);
        Shadowed(new Rect(0, H * 0.3f, W, S * 1.4f), "DEVAM?", title, 4);

        // Kalan süre çubuğu
        float left = Mathf.Clamp01(1f - Since / continueSeconds);
        float bw = Mathf.Min(W * 0.8f, S * 7.4f), bx = (W - bw) * 0.5f;
        Rect bar = new Rect(bx, H * 0.3f + S * 1.7f, bw, S * 0.28f);
        GUI.DrawTexture(bar, barBg);
        GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * left, bar.height), barFill);

        Shadowed(new Rect(0, bar.yMax + S * 0.3f, W, S * 0.8f), $"Skor: {Score}   •   {player.Coins} altın", center);

        float bh = S * 1.5f;
        Rect b = Inflate(new Rect(bx, H * 0.55f, bw, bh), 1f + Mathf.Sin(T * 6f) * 0.03f);
        if (Button(b, "DEVAM ET\n(Reklam izle)", btnAd)) ContinueWithAd();
        if (Button(new Rect(bx, b.yMax + S * 0.5f, bw, S * 0.9f), "Hayır, teşekkürler", btnText)) EndRun();
        GUI.color = Color.white;
    }

    void DrawDead()
    {
        GUI.DrawTexture(new Rect(0, 0, W, H), fadeTex);
        Shadowed(new Rect(S * 0.3f, H * 0.1f, W - S * 0.6f, S * 2f), player.DeathMessage, big);

        float a = Appear();
        float pw = W - S * 1.2f, ph = S * 5.1f;
        Rect p = new Rect(S * 0.6f, H * 0.24f + (1f - a) * S, pw, ph);
        GUI.color = new Color(1, 1, 1, a);
        GUI.Box(p, GUIContent.none, newRecord ? cardGold : panel);
        float px = p.x, py = p.y + S * 0.35f;
        GUI.Label(new Rect(px, py, pw, S * 0.9f), $"Skor: {Score}", big);
        py += S * 1.0f;
        GUI.Label(new Rect(px, py, pw, S * 0.8f), newRecord ? "YENİ REKOR!" : $"Rekor: {best}", center);
        py += S * 0.85f;
        GUI.Label(new Rect(px, py, pw, S * 0.8f), $"Mesafe: {player.Distance:0} m", center);
        py += S * 0.85f;
        GUI.Label(new Rect(px, py, pw, S * 0.8f), $"+{earned} altın  (cüzdan: {SaveData.Wallet})", center);
        py += S * 0.85f;
        if (missionsDone > 0)
            GUI.Label(new Rect(px, py, pw, S * 0.8f), $"{missionsDone} görev tamamlandı! Menüden ödülünü al.", smallCenter);
        GUI.color = Color.white;

        if (Time.time - deadTime < 1f) return;
        float bw = Mathf.Min(W * 0.8f, S * 7.4f), bh = S * 1.15f, bx = (W - bw) * 0.5f;
        float by = p.yMax + S * 0.6f;
        if (!doubled && earned > 0 && AdManager.RewardedReady)
        {
            if (Button(new Rect(bx, by, bw, bh), "2 KAT ALTIN  •  Reklam izle", btnAd)) DoubleCoinsWithAd();
            by += bh + S * 0.3f;
        }
        if (Button(new Rect(bx, by, bw, bh), "TEKRAR OYNA", btn)) Restart(true);
        if (Button(new Rect(bx, by + bh + S * 0.3f, bw, bh), "ANA MENÜ", btnAlt)) Restart(false);
    }

    // ---------------- Ortak parçalar ----------------

    void DrawToast()
    {
        float age = T - toastTime;
        if (age > 1.6f || string.IsNullOrEmpty(toast)) return;
        float a = Mathf.Clamp01((1.6f - age) * 3f) * Mathf.Clamp01(age * 8f);
        float rise = age * S * 0.4f;
        Color keep = big.normal.textColor;
        Rect r = new Rect(0, H * 0.3f - rise, W, S * 2.4f);
        big.normal.textColor = new Color(0f, 0f, 0f, 0.55f * a);
        GUI.Label(new Rect(r.x + 3, r.y + 3, r.width, r.height), toast, big);
        big.normal.textColor = new Color(toastColor.r, toastColor.g, toastColor.b, a);
        GUI.Label(r, toast, big);
        big.normal.textColor = keep;
    }

    void DrawWallet()
    {
        string txt = SaveData.Wallet.ToString();
        float tw = labelRight.CalcSize(new GUIContent(txt)).x;
        float w = tw + S * 1.25f;
        Rect r = new Rect(W - S * 0.3f - w, S * 0.35f, w, S * 0.85f);
        GUI.Box(r, GUIContent.none, pill);
        GUI.DrawTexture(new Rect(r.x + S * 0.15f, r.y + S * 0.13f, S * 0.6f, S * 0.6f), coinTex);
        GUI.Label(new Rect(r.x, r.y, r.width - S * 0.25f, r.height), txt, labelRightMid);
    }

    void Pill(Rect r, string text, Texture2D icon)
    {
        GUI.Box(r, GUIContent.none, pill);
        float x = r.x + S * 0.3f;
        if (icon)
        {
            GUI.DrawTexture(new Rect(r.x + S * 0.15f, r.y + S * 0.13f, S * 0.6f, S * 0.6f), icon);
            x = r.x + S * 0.9f;
        }
        GUI.Label(new Rect(x, r.y, r.width, r.height), text, labelLeftMid);
    }

    bool SmallToggle(Rect r, string text, bool on)
    {
        Color old = GUI.color;
        if (!on) GUI.color = new Color(old.r * 0.6f, old.g * 0.6f, old.b * 0.6f, old.a);
        bool hit = Button(r, on ? text : text + " X", btnSmall);
        GUI.color = old;
        return hit;
    }

    void Badge(Rect r, int count)
    {
        if (count <= 0) return;
        float bs = S * 0.62f;
        float pop = 1f + Mathf.Max(0f, Mathf.Sin(T * 5f)) * 0.12f;
        Rect b = Inflate(new Rect(r.xMax - bs * 0.75f, r.y - bs * 0.3f, bs, bs), pop);
        GUI.Box(b, count.ToString(), badge);
    }

    static Rect Inflate(Rect r, float scale)
    {
        float w = r.width * scale, h = r.height * scale;
        return new Rect(r.center.x - w * 0.5f, r.center.y - h * 0.5f, w, h);
    }

    bool Button(Rect r, string text, GUIStyle st)
    {
        if (AdManager.IsShowing) { GUI.Box(r, text, st); return false; }
        if (!GUI.Button(r, text, st)) return false;
        SoundFx.Play(SoundFx.Id.Click);
        return true;
    }

    void Shadowed(Rect r, string text, GUIStyle st, float offset = 2f)
    {
        Color c = st.normal.textColor;
        st.normal.textColor = new Color(0f, 0f, 0f, 0.55f * GUI.color.a);
        GUI.Label(new Rect(r.x + offset, r.y + offset, r.width, r.height), text, st);
        st.normal.textColor = c;
        GUI.Label(r, text, st);
    }

    // ================= Stiller =================

    GUIStyle labelRightMid, smallRight;

    void MakeStyles()
    {
        if (stylesForHeight == Screen.height && label != null) return;
        stylesForHeight = Screen.height;
        S = Mathf.Min(W / 9f, H / 15f);

        if (!coinTex)
        {
            coinTex = Circle(64, new Color(1f, 0.8f, 0.2f), new Color(0.8f, 0.5f, 0.05f));
            panelTex = Rounded(64, 18, new Color(0.04f, 0.1f, 0.07f, 0.9f), new Color(0.9f, 0.75f, 0.3f, 0.9f));
            cardTex = Rounded(64, 16, new Color(0.08f, 0.16f, 0.12f, 0.92f), new Color(0.35f, 0.55f, 0.4f, 0.9f));
            cardGoldTex = Rounded(64, 16, new Color(0.22f, 0.18f, 0.05f, 0.94f), new Color(1f, 0.8f, 0.25f, 1f));
            btnTex = Rounded(64, 22, new Color(1f, 0.74f, 0.16f), new Color(0.55f, 0.3f, 0.02f));
            btnAltTex = Rounded(64, 22, new Color(0.13f, 0.45f, 0.38f), new Color(0.05f, 0.2f, 0.16f));
            btnAdTex = Rounded(64, 22, new Color(0.45f, 0.25f, 0.85f), new Color(0.2f, 0.08f, 0.45f));
            btnDisTex = Rounded(64, 22, new Color(0.3f, 0.3f, 0.3f, 0.85f), new Color(0.15f, 0.15f, 0.15f));
            tileTex = Rounded(64, 18, new Color(0.1f, 0.3f, 0.25f, 0.95f), new Color(0.6f, 0.85f, 0.6f, 0.9f));
            pillTex = Rounded(64, 30, new Color(0f, 0f, 0f, 0.45f), new Color(1f, 1f, 1f, 0.18f));
            badgeTex = Rounded(64, 31, new Color(0.9f, 0.15f, 0.12f), new Color(1f, 1f, 1f));
            barBg = Solid(new Color(0f, 0f, 0f, 0.5f));
            barFill = Solid(new Color(1f, 0.85f, 0.3f));
            barGreen = Solid(new Color(0.45f, 0.9f, 0.4f));
            fadeTex = Solid(new Color(0.02f, 0.05f, 0.03f, 0.66f));
        }

        int fs = Mathf.RoundToInt(S * 0.55f);
        label = new GUIStyle(GUI.skin.label) { fontSize = fs, fontStyle = FontStyle.Bold, wordWrap = false };
        label.normal.textColor = Color.white;
        labelRight = new GUIStyle(label) { alignment = TextAnchor.UpperRight };
        labelRightMid = new GUIStyle(label) { alignment = TextAnchor.MiddleRight };
        labelLeftMid = new GUIStyle(label) { alignment = TextAnchor.MiddleLeft };
        center = new GUIStyle(label) { alignment = TextAnchor.UpperCenter, wordWrap = true, fontSize = Mathf.RoundToInt(S * 0.48f) };
        small = new GUIStyle(label) { fontSize = Mathf.RoundToInt(S * 0.38f), fontStyle = FontStyle.Normal, wordWrap = true };
        smallCenter = new GUIStyle(small) { alignment = TextAnchor.UpperCenter };
        smallCenter.normal.textColor = new Color(0.9f, 0.95f, 0.85f);
        smallLeft = new GUIStyle(small) { alignment = TextAnchor.UpperLeft, fontSize = Mathf.RoundToInt(S * 0.44f), fontStyle = FontStyle.Bold };
        smallRight = new GUIStyle(small) { alignment = TextAnchor.UpperRight };
        tiny = new GUIStyle(small) { fontSize = Mathf.RoundToInt(S * 0.32f), alignment = TextAnchor.LowerLeft };
        tiny.normal.textColor = new Color(0.85f, 0.9f, 0.8f);
        big = new GUIStyle(label) { fontSize = Mathf.RoundToInt(S * 0.8f), alignment = TextAnchor.UpperCenter, wordWrap = true };
        big.normal.textColor = new Color(1f, 0.86f, 0.35f);
        title = new GUIStyle(big) { fontSize = Mathf.RoundToInt(S * 1.25f) };
        power = new GUIStyle(label) { fontSize = Mathf.RoundToInt(S * 0.42f) };
        power.normal.textColor = new Color(1f, 0.92f, 0.55f);

        btn = ButtonStyle(btnTex, new Color(0.25f, 0.13f, 0.02f), Mathf.RoundToInt(S * 0.58f));
        btnAlt = ButtonStyle(btnAltTex, Color.white, Mathf.RoundToInt(S * 0.48f));
        btnAd = ButtonStyle(btnAdTex, Color.white, Mathf.RoundToInt(S * 0.42f));
        btnSmall = ButtonStyle(btnAltTex, Color.white, Mathf.RoundToInt(S * 0.34f));
        btnDisabled = ButtonStyle(btnDisTex, new Color(0.85f, 0.85f, 0.85f), Mathf.RoundToInt(S * 0.42f));
        tile = ButtonStyle(tileTex, Color.white, Mathf.RoundToInt(S * 0.3f));
        tile.wordWrap = false;
        btnText = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(S * 0.4f), alignment = TextAnchor.MiddleCenter };
        btnText.normal.textColor = btnText.hover.textColor = btnText.active.textColor = new Color(0.85f, 0.9f, 0.85f);

        panel = BoxStyle(panelTex, 20);
        card = BoxStyle(cardTex, 18);
        cardGold = BoxStyle(cardGoldTex, 18);
        pill = BoxStyle(pillTex, 28);
        badge = BoxStyle(badgeTex, 0);
        badge.fontSize = Mathf.RoundToInt(S * 0.34f);
        badge.fontStyle = FontStyle.Bold;
        badge.alignment = TextAnchor.MiddleCenter;
        badge.normal.textColor = Color.white;
    }

    static GUIStyle BoxStyle(Texture2D tex, int border)
    {
        var st = new GUIStyle(GUI.skin.box) { border = new RectOffset(border, border, border, border), padding = new RectOffset(0, 0, 0, 0) };
        st.normal.background = tex;
        return st;
    }

    GUIStyle ButtonStyle(Texture2D tex, Color text, int size)
    {
        var st = new GUIStyle(GUI.skin.button)
        {
            fontSize = size,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            border = new RectOffset(24, 24, 24, 24),
            wordWrap = true
        };
        st.normal.background = tex;
        st.hover.background = tex;
        st.active.background = Darken(tex);
        st.focused.background = tex;
        st.normal.textColor = st.hover.textColor = st.active.textColor = st.focused.textColor = text;
        return st;
    }

    static Texture2D Solid(Color c)
    {
        var t = new Texture2D(1, 1);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    /// Yuvarlak köşeli, kenarlıklı kutu dokusu (9 parçaya bölünerek her boyuta uyar).
    static Texture2D Rounded(int size, int radius, Color fill, Color edge)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float edgeW = 3f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                float dist = Mathf.Sqrt(dx * dx + dy * dy);       // köşe merkezine uzaklık
                float inside = Mathf.Clamp01(radius - dist + 0.5f);
                float border = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                bool onEdge = dist > radius - edgeW || (dx == 0f && dy == 0f && border < edgeW);
                Color c = onEdge ? edge : fill;
                // Üst kısım hafif açık: kabarık görünüm
                if (!onEdge) c = Color.Lerp(c, Color.white, 0.12f * (y / (float)size));
                c.a *= inside;
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    static Texture2D Circle(int size, Color fill, Color edge)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                Color c = d > r - 5f ? edge : (d < r * 0.55f && d > r * 0.45f ? edge : fill);
                c.a = Mathf.Clamp01(r - d);
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    static Texture2D Darken(Texture2D src)
    {
        var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = src.GetPixels();
        for (int i = 0; i < px.Length; i++) px[i] = new Color(px[i].r * 0.75f, px[i].g * 0.75f, px[i].b * 0.75f, px[i].a);
        t.SetPixels(px);
        t.Apply();
        return t;
    }
}
