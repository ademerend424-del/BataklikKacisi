using System;
using UnityEngine;

/// <summary>
/// Günlük ödül (7 günlük seri) ve görevler (aynı anda 3 görev).
/// Hepsi PlayerPrefs ile telefonda saklanır.
/// </summary>
public static class Progress
{
    // ================= Günlük ödül =================

    public static readonly int[] DailyRewards = { 100, 150, 200, 300, 400, 600, 1000 };

    const string DailyLastKey = "GunlukSonTarih";
    const string DailyStreakKey = "GunlukSeri";

    static string Today => DateTime.Now.ToString("yyyyMMdd");
    static string Yesterday => DateTime.Now.AddDays(-1).ToString("yyyyMMdd");

    /// Bugünkü ödül henüz alınmadı mı?
    public static bool CanClaimDaily => PlayerPrefs.GetString(DailyLastKey, "") != Today;

    /// Bugün alınacak ödülün günü (0..6). Dün alınmadıysa seri baştan başlar.
    public static int DailyDayIndex
    {
        get
        {
            string last = PlayerPrefs.GetString(DailyLastKey, "");
            int streak = PlayerPrefs.GetInt(DailyStreakKey, 0);
            if (last == Today) return streak;                  // bugün zaten alındı
            if (last == Yesterday) return (streak + 1) % DailyRewards.Length;
            return 0;
        }
    }

    /// Ödülü cüzdana ekler, verilen altını döndürür (0 = bugün zaten alınmış).
    public static int ClaimDaily(bool doubled = false)
    {
        if (!CanClaimDaily) return 0;
        int day = DailyDayIndex;
        int reward = DailyRewards[day] * (doubled ? 2 : 1);
        PlayerPrefs.SetInt(DailyStreakKey, day);
        PlayerPrefs.SetString(DailyLastKey, Today);
        SaveData.Wallet += reward; // Wallet kaydederken PlayerPrefs.Save() çağırır
        return reward;
    }

    // ================= Görevler =================

    public enum MissionType
    {
        CoinsRun, DistanceRun, ScoreRun,           // tek koşuda
        Jumps, Slides, Turns, Zips, Carts, PowerUps, Runs  // toplam (birden çok koşuda)
    }

    public const int Slots = 3;
    const string LevelKey = "GorevSeviye";

    public static int Level => PlayerPrefs.GetInt(LevelKey, 0);

    public struct Mission
    {
        public MissionType type;
        public int target;
        public int progress;
        public int reward;
        public bool Done => progress >= target;
    }

    static string K(int slot, string field) => $"Gorev{slot}_{field}";

    public static Mission Get(int slot)
    {
        EnsureMissions();
        return new Mission
        {
            type = (MissionType)PlayerPrefs.GetInt(K(slot, "Tip"), 0),
            target = PlayerPrefs.GetInt(K(slot, "Hedef"), 1),
            progress = PlayerPrefs.GetInt(K(slot, "Ilerleme"), 0),
            reward = PlayerPrefs.GetInt(K(slot, "Odul"), 100)
        };
    }

    static void Set(int slot, Mission m)
    {
        PlayerPrefs.SetInt(K(slot, "Tip"), (int)m.type);
        PlayerPrefs.SetInt(K(slot, "Hedef"), m.target);
        PlayerPrefs.SetInt(K(slot, "Ilerleme"), m.progress);
        PlayerPrefs.SetInt(K(slot, "Odul"), m.reward);
    }

    static void EnsureMissions()
    {
        if (PlayerPrefs.HasKey(K(0, "Tip"))) return;
        for (int i = 0; i < Slots; i++) Set(i, NewMission(i, 0));
        PlayerPrefs.Save();
    }

    static bool SingleRun(MissionType t) =>
        t == MissionType.CoinsRun || t == MissionType.DistanceRun || t == MissionType.ScoreRun;

    static Mission NewMission(int slot, int level)
    {
        // Diğer görevlerle aynı türde olmasın
        MissionType type = MissionType.CoinsRun;
        int count = Enum.GetValues(typeof(MissionType)).Length;
        for (int tries = 0; tries < 30; tries++)
        {
            type = (MissionType)UnityEngine.Random.Range(0, count);
            // Halat ve vagon ilk seviyelerde gelmesin (henüz görülmemiş olabilir)
            if (level < 2 && (type == MissionType.Zips || type == MissionType.Carts)) continue;
            bool clash = false;
            for (int i = 0; i < Slots; i++)
                if (i != slot && PlayerPrefs.HasKey(K(i, "Tip")) && PlayerPrefs.GetInt(K(i, "Tip")) == (int)type) clash = true;
            if (!clash) break;
        }

        int L = level;
        int target;
        switch (type)
        {
            case MissionType.CoinsRun: target = Mathf.Min(400, 30 + 15 * L); break;
            case MissionType.DistanceRun: target = Mathf.Min(8000, 500 + 250 * L); break;
            case MissionType.ScoreRun: target = Mathf.Min(40000, 2000 + 1500 * L); break;
            case MissionType.Jumps: target = 20 + 10 * L; break;
            case MissionType.Slides: target = 15 + 8 * L; break;
            case MissionType.Turns: target = 15 + 8 * L; break;
            case MissionType.Zips: target = 1 + L / 3; break;
            case MissionType.Carts: target = 1 + L / 3; break;
            case MissionType.PowerUps: target = 3 + L; break;
            default: target = 3 + L / 2; break;
        }
        return new Mission { type = type, target = target, progress = 0, reward = Mathf.Min(1000, 100 + 50 * L) };
    }

    public static string Describe(Mission m)
    {
        switch (m.type)
        {
            case MissionType.CoinsRun: return $"Tek koşuda {m.target} altın topla";
            case MissionType.DistanceRun: return $"Tek koşuda {m.target} m koş";
            case MissionType.ScoreRun: return $"Tek koşuda {m.target} puan yap";
            case MissionType.Jumps: return $"{m.target} kez zıpla";
            case MissionType.Slides: return $"{m.target} kez kay";
            case MissionType.Turns: return $"{m.target} kez dön";
            case MissionType.Zips: return $"{m.target} kez halatla kay";
            case MissionType.Carts: return $"{m.target} kez vagona bin";
            case MissionType.PowerUps: return $"{m.target} güç eşyası topla";
            default: return $"{m.target} kez oyna";
        }
    }

    /// Bu koşudaki değerle birlikte görevin şu anki ilerlemesi (kaydetmeden).
    public static int LiveProgress(Mission m, PlayerController p, int score)
    {
        int run = RunValue(m.type, p, score);
        return SingleRun(m.type) ? Mathf.Max(m.progress, run) : m.progress + run;
    }

    static int RunValue(MissionType t, PlayerController p, int score)
    {
        if (!p) return 0;
        switch (t)
        {
            case MissionType.CoinsRun: return p.Coins;
            case MissionType.DistanceRun: return Mathf.FloorToInt(p.Distance);
            case MissionType.ScoreRun: return score;
            case MissionType.Jumps: return p.Jumps;
            case MissionType.Slides: return p.Slides;
            case MissionType.Turns: return p.Turns;
            case MissionType.Zips: return p.ZipsRidden;
            case MissionType.Carts: return p.CartsRidden;
            case MissionType.PowerUps: return p.PowerUpsTaken;
            default: return 1; // Runs: bu koşu
        }
    }

    /// Koşu bitince ilerlemeyi kaydeder. Bu koşuda yeni tamamlanan görev sayısını döndürür.
    public static int CommitRun(PlayerController p, int score)
    {
        int newlyDone = 0;
        for (int i = 0; i < Slots; i++)
        {
            Mission m = Get(i);
            if (m.Done) continue;
            m.progress = Mathf.Min(m.target, LiveProgress(m, p, score));
            if (m.Done) newlyDone++;
            Set(i, m);
        }
        PlayerPrefs.Save();
        return newlyDone;
    }

    /// Tamamlanan görevin ödülünü verir ve yerine yeni görev koyar.
    public static int ClaimMission(int slot)
    {
        Mission m = Get(slot);
        if (!m.Done) return 0;
        int level = Level + 1;
        PlayerPrefs.SetInt(LevelKey, level);
        Set(slot, NewMission(slot, level));
        SaveData.Wallet += m.reward;
        return m.reward;
    }

    /// Ödülü alınmayı bekleyen görev sayısı (menüdeki kırmızı nokta için).
    public static int ReadyToClaim
    {
        get
        {
            int n = 0;
            for (int i = 0; i < Slots; i++) if (Get(i).Done) n++;
            return n;
        }
    }
}
