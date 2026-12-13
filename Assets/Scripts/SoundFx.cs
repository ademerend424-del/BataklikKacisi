using UnityEngine;

/// <summary>
/// Oyunun tüm sesleri, ses dosyası gerektirmeden kodla üretilir (oyun açılırken bir kez):
/// altın, zıplama, kayma, şerit değiştirme, adım, güç alma, roket, tökezleme, kırılma, çarpma,
/// suya düşme, canavar kükremesi, menü tıklaması; ayrıca bataklık ortam sesi (kurbağa, cırcır böceği,
/// su/rüzgâr) ve döngüsel müzik.
/// İleride gerçek ses dosyalarıyla değiştirmek için ilgili "override" alanına dosyayı sürüklemek yeter.
/// </summary>
public class SoundFx : MonoBehaviour
{
    public enum Id { Coin, Jump, SuperJump, Slide, Whoosh, Land, Step, PowerUp, Rocket, Stumble, Smash, Hit, Fall, Splash, Roar, Growl, Click, Buy, Count }

    [Header("Ses seviyeleri")]
    [Range(0f, 1f)] public float sfxVolume = 0.8f;
    [Range(0f, 1f)] public float ambienceVolume = 0.45f;
    [Range(0f, 1f)] public float musicVolume = 0.35f;

    [Header("İsteğe bağlı: gerçek ses dosyaları (boşsa kodla üretilen ses çalar)")]
    public AudioClip musicOverride;
    public AudioClip ambienceOverride;

    const int SR = 22050;
    static SoundFx I;

    static AudioClip[] cachedClips;
    static AudioClip cachedAmbience, cachedMusic;
    AudioClip[] clips;
    AudioSource[] pool;
    int next;
    AudioSource ambience, music;
    float lastCoinTime;
    int coinCombo;

    void Awake()
    {
        I = this;
        // Sesler bir kez üretilir; "Tekrar Oyna" ile sahne yeniden yüklenince tekrar üretilmez
        if (cachedClips == null || cachedClips[0] == null)
        {
            cachedClips = new AudioClip[(int)Id.Count];
            for (int i = 0; i < cachedClips.Length; i++) cachedClips[i] = Build((Id)i);
            cachedAmbience = MakeAmbience();
            cachedMusic = MakeMusic();
        }
        clips = cachedClips;

        pool = new AudioSource[10];
        for (int i = 0; i < pool.Length; i++) pool[i] = NewSource(false);

        ambience = NewSource(true);
        ambience.clip = ambienceOverride ? ambienceOverride : cachedAmbience;
        music = NewSource(true);
        music.clip = musicOverride ? musicOverride : cachedMusic;
        ApplySettings();
        ambience.Play();
        music.Play();
    }

    void OnDestroy() { if (I == this) I = null; }

    AudioSource NewSource(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f;
        return s;
    }

    /// Ses / müzik açma-kapama ayarlarını uygular.
    public static void ApplySettings()
    {
        if (!I) return;
        I.ambience.volume = SaveData.SoundOn ? I.ambienceVolume : 0f;
        I.music.volume = SaveData.MusicOn ? I.musicVolume : 0f;
    }

    public static void Play(Id id, float volume = 1f)
    {
        if (!I || !SaveData.SoundOn) return;
        float pitch = 1f + Random.Range(-0.04f, 0.04f);
        if (id == Id.Coin)
        {
            // Art arda toplanan altınlarda ses biraz incelir (hoş bir seri hissi)
            coinComboUpdate(ref pitch);
        }
        else if (id == Id.Step) volume *= 0.35f;

        var s = I.pool[I.next];
        I.next = (I.next + 1) % I.pool.Length;
        s.pitch = pitch;
        s.PlayOneShot(I.clips[(int)id], volume * I.sfxVolume);
    }

    static void coinComboUpdate(ref float pitch)
    {
        I.coinCombo = Time.time - I.lastCoinTime < 0.35f ? Mathf.Min(I.coinCombo + 1, 8) : 0;
        I.lastCoinTime = Time.time;
        pitch = Mathf.Pow(1.0595f, I.coinCombo); // her altında yarım ses yukarı
    }

    // ================= Ses sentezi =================

    static float Noise(ref uint seed)
    {
        seed = seed * 1664525u + 1013904223u;
        return ((seed >> 9) / 4194304f) - 1f;
    }

    static AudioClip Clip(string name, float[] data)
    {
        var c = AudioClip.Create(name, data.Length, 1, SR, false);
        c.SetData(data, 0);
        return c;
    }

    static float[] Buf(float seconds) => new float[Mathf.CeilToInt(seconds * SR)];

    /// Kısa, sönümlenen bir nota (hafif harmonikli). Tıkırtı olmasın diye başta çok kısa yükselir.
    static void Tone(float[] d, float start, float dur, float freq, float amp, float decay, float harm = 0.25f, float freqEnd = -1f)
    {
        int s0 = (int)(start * SR), n = (int)(dur * SR);
        float ph = 0f;
        for (int i = 0; i < n && s0 + i < d.Length; i++)
        {
            float t = i / (float)SR;
            float f = freqEnd > 0f ? Mathf.Lerp(freq, freqEnd, i / (float)n) : freq;
            ph += 2f * Mathf.PI * f / SR;
            float env = Mathf.Min(1f, t / 0.004f) * Mathf.Exp(-t * decay) * Mathf.Min(1f, (n - i) / (0.01f * SR));
            d[s0 + i] += amp * env * (Mathf.Sin(ph) + harm * Mathf.Sin(2f * ph));
        }
    }

    /// Filtrelenmiş gürültü (rüzgâr, sıçrama, hışırtı).
    static void NoiseBurst(float[] d, float start, float dur, float amp, float attack, float decay, float cutoffStart, float cutoffEnd, uint seed)
    {
        int s0 = (int)(start * SR), n = (int)(dur * SR);
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n && s0 + i < d.Length; i++)
        {
            float t = i / (float)SR;
            float cutoff = Mathf.Lerp(cutoffStart, cutoffEnd, i / (float)n);
            float a = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / SR);
            lp += a * (Noise(ref seed) - lp);
            lp2 += a * (lp - lp2);
            float env = Mathf.Min(1f, t / attack) * Mathf.Exp(-t * decay) * Mathf.Min(1f, (n - i) / (0.02f * SR));
            d[s0 + i] += amp * env * lp2 * 2.5f;
        }
    }

    static void Normalize(float[] d, float peak)
    {
        float m = 0.0001f;
        foreach (float v in d) m = Mathf.Max(m, Mathf.Abs(v));
        float k = peak / m;
        for (int i = 0; i < d.Length; i++) d[i] *= k;
    }

    AudioClip Build(Id id)
    {
        float[] d;
        switch (id)
        {
            case Id.Coin:
                d = Buf(0.35f);
                Tone(d, 0f, 0.08f, 988f, 0.5f, 25f, 0.3f);
                Tone(d, 0.06f, 0.29f, 1319f, 0.6f, 11f, 0.3f);
                break;
            case Id.Jump:
                d = Buf(0.25f);
                Tone(d, 0f, 0.22f, 260f, 0.6f, 9f, 0.4f, 620f);
                NoiseBurst(d, 0f, 0.15f, 0.25f, 0.01f, 20f, 3000f, 1500f, 11);
                break;
            case Id.SuperJump:
                d = Buf(0.5f);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)SR;
                    float f = Mathf.Lerp(180f, 650f, t / 0.5f) + Mathf.Sin(t * 2f * Mathf.PI * 28f) * 40f;
                    d[i] = Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 4f) * Mathf.Min(1f, t / 0.005f) * 0.6f;
                }
                break;
            case Id.Slide:
                d = Buf(0.45f);
                NoiseBurst(d, 0f, 0.45f, 0.8f, 0.08f, 4f, 900f, 2200f, 21);
                break;
            case Id.Whoosh:
                d = Buf(0.22f);
                NoiseBurst(d, 0f, 0.22f, 0.7f, 0.05f, 10f, 700f, 3500f, 31);
                break;
            case Id.Land:
            case Id.Step:
                d = Buf(0.12f);
                Tone(d, 0f, 0.12f, 140f, 0.8f, 40f, 0.5f, 90f);
                NoiseBurst(d, 0f, 0.05f, 0.4f, 0.002f, 60f, 2500f, 1200f, id == Id.Step ? 41u : 43u);
                break;
            case Id.PowerUp:
                d = Buf(0.55f);
                float[] notes = { 523f, 659f, 784f, 1047f };
                for (int i = 0; i < notes.Length; i++) Tone(d, i * 0.07f, 0.3f, notes[i], 0.45f, 9f, 0.5f);
                break;
            case Id.Rocket:
                d = Buf(1.0f);
                NoiseBurst(d, 0f, 1.0f, 0.9f, 0.05f, 2.5f, 300f, 2500f, 51);
                Tone(d, 0f, 0.9f, 120f, 0.35f, 2f, 0.6f, 420f);
                break;
            case Id.Stumble:
                d = Buf(0.35f);
                Tone(d, 0f, 0.15f, 110f, 0.8f, 30f, 0.5f, 70f);
                Tone(d, 0.05f, 0.25f, 300f, 0.35f, 10f, 0.8f, 190f); // "ıh!"
                NoiseBurst(d, 0f, 0.12f, 0.4f, 0.002f, 30f, 2000f, 800f, 61);
                break;
            case Id.Smash:
                d = Buf(0.5f);
                NoiseBurst(d, 0f, 0.5f, 0.9f, 0.002f, 9f, 4000f, 1200f, 71);
                uint s = 7;
                for (int k = 0; k < 10; k++)
                    Tone(d, Mathf.Abs(Noise(ref s)) * 0.3f, 0.05f, 600f + Mathf.Abs(Noise(ref s)) * 900f, 0.25f, 70f, 0.8f);
                Tone(d, 0f, 0.15f, 90f, 0.7f, 25f, 0.4f);
                break;
            case Id.Hit:
                d = Buf(0.5f);
                Tone(d, 0f, 0.4f, 85f, 1f, 9f, 0.6f, 50f);
                NoiseBurst(d, 0f, 0.3f, 0.6f, 0.002f, 14f, 1800f, 400f, 81);
                break;
            case Id.Fall:
                d = Buf(0.6f);
                Tone(d, 0f, 0.6f, 620f, 0.45f, 3f, 0.4f, 180f);
                break;
            case Id.Splash:
                d = Buf(1.0f);
                NoiseBurst(d, 0f, 1.0f, 1f, 0.005f, 4f, 2500f, 500f, 91);
                uint b = 13;
                for (int k = 0; k < 9; k++) // kabarcıklar
                {
                    float st = 0.1f + Mathf.Abs(Noise(ref b)) * 0.7f;
                    float f = 500f + Mathf.Abs(Noise(ref b)) * 700f;
                    Tone(d, st, 0.06f, f, 0.18f, 40f, 0f, f * 1.8f);
                }
                break;
            case Id.Roar:
            case Id.Growl:
            {
                float dur = id == Id.Roar ? 1.5f : 0.7f;
                d = Buf(dur);
                uint ns = id == Id.Roar ? 101u : 103u;
                float ph1 = 0f, ph2 = 0f, lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)SR;
                    float vib = 1f + 0.08f * Mathf.Sin(t * 2f * Mathf.PI * 7f);
                    ph1 += 2f * Mathf.PI * 68f * vib / SR;
                    ph2 += 2f * Mathf.PI * 103f * vib / SR;
                    float saw = (Mathf.Repeat(ph1 / (2f * Mathf.PI), 1f) * 2f - 1f) + 0.6f * (Mathf.Repeat(ph2 / (2f * Mathf.PI), 1f) * 2f - 1f);
                    float raw = saw * 0.6f + Noise(ref ns) * 0.7f;
                    float open = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI); // ağız açılıp kapanır
                    float cutoff = 300f + 1500f * open;
                    lp += (1f - Mathf.Exp(-2f * Mathf.PI * cutoff / SR)) * (raw - lp);
                    float env = Mathf.Min(1f, t / 0.08f) * Mathf.Min(1f, (dur - t) / 0.3f);
                    d[i] = lp * env;
                }
                break;
            }
            case Id.Click:
                d = Buf(0.06f);
                Tone(d, 0f, 0.06f, 1800f, 0.5f, 70f, 0.2f);
                break;
            default: // Buy
                d = Buf(0.6f);
                float[] buy = { 784f, 988f, 1175f, 1568f };
                for (int i = 0; i < buy.Length; i++) Tone(d, i * 0.06f, 0.35f, buy[i], 0.45f, 8f, 0.3f);
                break;
        }
        Normalize(d, id == Id.Step ? 0.6f : 0.9f);
        return Clip(id.ToString(), d);
    }

    /// 16 saniyelik, kesintisiz dönen bataklık ortam sesi: su/rüzgâr uğultusu, cırcır böcekleri, kurbağalar.
    static AudioClip MakeAmbience()
    {
        const float len = 16f, fade = 1f;
        float[] d = Buf(len + fade);
        uint seed = 777;

        // Uğultu: çok alçak, yavaşça dalgalanan gürültü
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            lp += 0.02f * (Noise(ref seed) - lp);
            lp2 += 0.02f * (lp - lp2);
            d[i] += lp2 * 3.5f * (0.7f + 0.3f * Mathf.Sin(t * 0.7f));
        }

        // Cırcır böcekleri: hızlı, ince cıvıltı grupları
        for (float t = 0.3f; t < len - 0.5f; t += 0.9f + Mathf.Abs(Noise(ref seed)) * 0.8f)
        {
            float f = 4200f + Noise(ref seed) * 300f;
            for (int k = 0; k < 4; k++) Tone(d, t + k * 0.045f, 0.03f, f, 0.05f, 60f, 0f);
        }

        // Kurbağalar: derin, titreşimli "vırak"
        float[] frogTimes = { 1.2f, 3.9f, 4.4f, 7.6f, 10.1f, 10.6f, 13.3f };
        foreach (float ft in frogTimes)
        {
            float baseF = 140f + Mathf.Abs(Noise(ref seed)) * 90f;
            int s0 = (int)(ft * SR), n = (int)(0.32f * SR);
            float ph = 0f;
            for (int i = 0; i < n && s0 + i < d.Length; i++)
            {
                float t = i / (float)SR;
                ph += 2f * Mathf.PI * baseF / SR;
                float pulse = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * 22f)), 3f);
                float env = Mathf.Sin(Mathf.PI * i / n);
                float tone = Mathf.Sin(ph) + 0.5f * Mathf.Sin(2f * ph) + 0.25f * Mathf.Sin(3f * ph);
                d[s0 + i] += tone * pulse * env * 0.22f;
            }
        }

        return LoopClip("Bataklik_Ortam", d, len, fade, 0.5f);
    }

    /// 96 BPM, Lam - Fa - Do - Sol akorlarında, gizemli ama hareketli 20 saniyelik müzik döngüsü.
    static AudioClip MakeMusic()
    {
        const float bpm = 96f;
        float beat = 60f / bpm;
        int bars = 8;
        float len = bars * 4 * beat;
        float[] d = Buf(len + 0.6f);

        // Akor kökleri (Hz) ve arpej notaları
        float[][] chords =
        {
            new[] { 220f, 261.6f, 329.6f, 440f },  // Lam
            new[] { 174.6f, 220f, 261.6f, 349.2f }, // Fa
            new[] { 130.8f, 196f, 261.6f, 329.6f }, // Do
            new[] { 196f, 246.9f, 293.7f, 392f },   // Sol
        };
        int[] arp = { 0, 1, 2, 3, 2, 1, 2, 3 };
        float[] melody = { 659.3f, 0f, 587.3f, 523.3f, 0f, 440f, 523.3f, 0f, 587.3f, 0f, 659.3f, 0f, 784f, 659.3f, 587.3f, 0f };

        for (int bar = 0; bar < bars; bar++)
        {
            float[] ch = chords[bar % 4];
            float barStart = bar * 4 * beat;

            // Bas (her vuruşta, üçgen dalgaya yakın yumuşak ton)
            for (int q = 0; q < 4; q++)
                Tone(d, barStart + q * beat, beat * 0.9f, ch[0] * 0.5f, 0.32f, 3f, 0.15f);

            // Arpej (sekizlik)
            for (int e = 0; e < 8; e++)
                Tone(d, barStart + e * beat * 0.5f, beat * 0.9f, ch[arp[e]] * 2f, 0.11f, 6f, 0.35f);

            // Davul: 1 ve 3'te tok vuruş, sekizliklerde hafif hışırtı
            for (int q = 0; q < 4; q += 2) Tone(d, barStart + q * beat, 0.25f, 95f, 0.6f, 18f, 0.2f, 50f);
            for (int e = 0; e < 8; e++)
                NoiseBurst(d, barStart + e * beat * 0.5f, 0.05f, e % 2 == 1 ? 0.12f : 0.06f, 0.002f, 70f, 7000f, 5000f, (uint)(bar * 8 + e + 1));

            // İkinci yarıda melodi
            if (bar >= 4)
                for (int s = 0; s < 4; s++)
                {
                    float f = melody[((bar - 4) * 4 + s) % melody.Length];
                    if (f > 0f) Tone(d, barStart + s * beat, beat * 1.1f, f, 0.16f, 2.5f, 0.2f);
                }
        }

        return LoopClip("Muzik", d, len, 0.5f, 0.8f);
    }

    /// Sondaki taşan kısmı başa karıştırarak kesintisiz döngü yapar.
    static AudioClip LoopClip(string name, float[] d, float len, float fade, float peak)
    {
        int n = (int)(len * SR), f = Mathf.Min((int)(fade * SR), d.Length - n);
        var outBuf = new float[n];
        System.Array.Copy(d, outBuf, n);
        for (int i = 0; i < f; i++)
        {
            float k = i / (float)f;
            outBuf[i] = outBuf[i] * k + d[n + i] * (1f - k);
        }
        Normalize(outBuf, peak);
        return Clip(name, outBuf);
    }
}
