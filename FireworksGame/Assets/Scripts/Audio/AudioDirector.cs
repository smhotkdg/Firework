using System.Collections.Generic;
using UnityEngine;

namespace Fireworks
{
    /// <summary>
    /// 코드로 합성한 효과음 (사용 권리 문제가 없는 자체 제작 음원).
    /// 근경은 짧고 선명하게, 강 건너 꽃은 조금 늦고 부드럽게 (§11). 동시 발음 수를 제한한다.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        public static AudioDirector I { get; private set; }

        const int Rate = 44100;
        AudioClip launch, whistle, boomA, boomB, crackle, coin, buy, unlock, link, ambience, cheer;
        readonly List<AudioSource> pool = new List<AudioSource>();
        AudioSource amb;
        int next;

        public float Master = 1f;

        void Awake()
        {
            I = this;
            var r = new System.Random(99);
            launch = Make("launch", 0.55f, t => Launch(t, r));
            whistle = Make("rise", 0.8f, t => Rise(t, r));
            boomA = Make("boomA", 3.2f, t => Boom(t, r, 1f));
            boomB = Make("boomB", 3.2f, t => Boom(t, r, 0.82f));
            crackle = MakeCrackle(1.6f, r);
            coin = Make("coin", 0.25f, t => Chime(t, 1568f, 2093f, 9f) * 0.5f);
            buy = Make("buy", 0.7f, t => Chime(t, 784f, 1175f, 5f) * 0.35f + Chime(t - 0.09f, 1175f, 1568f, 5f) * 0.35f + Chime(t - 0.18f, 1568f, 2349f, 4f) * 0.35f);
            unlock = Make("unlock", 1.2f, t => Chime(t, 659f, 988f, 3f) * 0.3f + Chime(t - 0.15f, 988f, 1319f, 3f) * 0.3f);
            link = Make("link", 0.6f, Shimmer);
            cheer = MakeCheer(1.8f, r);
            ambience = MakeAmbience(12f, r);

            for (int i = 0; i < 32; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                pool.Add(s);
            }
            amb = gameObject.AddComponent<AudioSource>();
            amb.clip = ambience;
            amb.loop = true;
            amb.volume = 0.32f;
            amb.Play();
        }

        // ---------- 재생 ----------
        AudioSource Src()
        {
            for (int k = 0; k < pool.Count; k++)
            {
                var s = pool[(next + k) % pool.Count];
                if (!s.isPlaying) { next = (next + k + 1) % pool.Count; return s; }
            }
            var o = pool[next];
            next = (next + 1) % pool.Count;
            return o;
        }

        void Play(AudioClip c, float vol, float pan, float pitch = 1f, float delay = 0f)
        {
            var s = Src();
            s.Stop();
            s.clip = c;
            s.volume = vol * Master;
            s.panStereo = Mathf.Clamp(pan, -1f, 1f);
            s.pitch = pitch;
            if (delay > 0f) s.PlayDelayed(delay); else s.Play();
        }

        readonly float[] boomTimes = { -9f, -9f, -9f, -9f };
        int boomSlot;

        /// <summary>연사용 짧은 발사음: 휘파람 없이 퍽 소리만, 빠를수록 살짝 높게.</summary>
        public void PlayLaunchRapid(float pan, float heat)
        {
            Play(launch, 0.5f, pan * 0.3f, Random.Range(1.02f, 1.12f) + heat * 0.12f);
        }

        public void PlayLaunch(float pan)
        {
            Play(launch, 0.75f, pan * 0.3f, Random.Range(0.94f, 1.06f));
            Play(whistle, 0.3f, pan * 0.4f, Random.Range(0.95f, 1.08f), 0.03f);
        }

        /// <summary>개화음. 거리만큼 늦게 들린다 (약 0.15~0.2초).</summary>
        public void PlayBoom(float pan, float distance, float size, bool manual)
        {
            // 동시 폭발은 한 덩어리로: 최근 0.12초 안에 3번까지만 (연사는 0.1초 간격이라 모두 들린다)
            float now = Time.unscaledTime;
            int recent = 0;
            for (int i = 0; i < boomTimes.Length; i++) if (now - boomTimes[i] < 0.12f) recent++;
            if (recent >= 3) return;
            boomTimes[boomSlot] = now;
            boomSlot = (boomSlot + 1) % boomTimes.Length;
            float delay = Mathf.Clamp(distance / 343f * 0.95f, 0.05f, 0.3f);
            float vol = (manual ? 0.85f : 0.6f) * Mathf.Lerp(0.85f, 1.1f, size);
            Play(Random.value < 0.5f ? boomA : boomB, vol, pan * 0.6f, Random.Range(0.9f, 1.04f) - size * 0.06f, delay);
            Play(crackle, 0.22f * vol, pan * 0.7f, Random.Range(0.95f, 1.1f), delay + 0.55f);
        }

        public void PlayCoin() => Play(coin, 0.18f, -0.6f, Random.Range(0.98f, 1.04f));
        public void PlayBuy() => Play(buy, 0.5f, -0.5f);
        public void PlayUnlock() => Play(unlock, 0.45f, 0f);
        public void PlayLink(float pan) => Play(link, 0.28f, pan * 0.5f, Random.Range(0.97f, 1.05f), 0.05f);

        /// <summary>연쇄가 길어질수록 연결음이 한 음씩 올라간다 (반음 단위, 최대 한 옥타브).</summary>
        public void PlayLink(float pan, int chainN)
        {
            int step = Mathf.Clamp(chainN - 2, 0, 12);
            Play(link, 0.26f + 0.015f * step, pan * 0.5f, Mathf.Pow(2f, step / 12f), 0.05f);
        }

        float lastTick;
        /// <summary>금화가 금화 칸에 닿는 소리. 겹치면 음높이를 조금씩 바꿔 반짝이게 한다.</summary>
        public void PlayCoinTick()
        {
            float now = Time.unscaledTime;
            if (now - lastTick < 0.045f) return;
            lastTick = now;
            Play(coin, 0.09f, -0.7f, Random.Range(1.15f, 1.45f));
        }

        /// <summary>황금 대박: 큰 개화음 두 겹, 환호, 금화가 쏟아지는 소리.</summary>
        public void PlayJackpot(float pan)
        {
            Play(boomA, 1f, pan * 0.5f, 0.82f, 0.05f);
            Play(boomB, 0.7f, pan * 0.5f, 0.7f, 0.12f);
            Play(unlock, 0.5f, 0f, 1.12f, 0.1f);
            Play(cheer, 0.6f, -0.5f, 1.02f, 0.3f);
            Play(cheer, 0.6f, 0.5f, 0.96f, 0.4f);
            for (int i = 0; i < 6; i++) Play(coin, 0.14f, Random.Range(-0.8f, 0.2f), 1f + i * 0.06f, 0.35f + i * 0.07f);
            Play(crackle, 0.5f, pan * 0.7f, 0.9f, 1.1f);
        }
        public void PlayCheer(float pan, float vol) => Play(cheer, vol, pan, Random.Range(0.95f, 1.08f), 0.15f);

        // ---------- 합성 ----------
        delegate float Gen(float t);

        static AudioClip Make(string name, float seconds, Gen g)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = g((float)i / Rate);
            Normalize(d, 0.9f, true);
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        static void Normalize(float[] d, float peak, bool fadeEnd)
        {
            float m = 1e-6f;
            for (int i = 0; i < d.Length; i++) m = Mathf.Max(m, Mathf.Abs(d[i]));
            float k = peak / m;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
            if (!fadeEnd) return;
            int fade = Mathf.Min(400, d.Length / 4);
            for (int i = 0; i < fade; i++) d[d.Length - 1 - i] *= (float)i / fade;
        }

        static float N(System.Random r) => (float)r.NextDouble() * 2f - 1f;

        // 상태가 있는 단순 필터 (클립마다 t == 0 에서 초기화)
        float lp1, lp2, lp3, hp1, hpPrev, ph;

        float Launch(float t, System.Random r)
        {
            if (t == 0f) { lp1 = lp2 = 0; ph = 0; }
            // 쿵: 짧은 저음과 압축 공기가 터지는 소리
            float f = Mathf.Lerp(140f, 48f, Mathf.Clamp01(t / 0.12f));
            ph += f / Rate * Mathf.PI * 2f;
            float thump = Mathf.Sin(ph) * Mathf.Exp(-t * 20f);
            float n = N(r);
            lp1 += (n - lp1) * 0.25f;
            float pop = lp1 * Mathf.Exp(-t * 45f) * 1.4f;
            lp2 += (n - lp2) * 0.05f;
            float body = lp2 * Mathf.Exp(-t * 9f) * 2.2f;
            return thump * 0.9f + pop + body;
        }

        float Rise(float t, System.Random r)
        {
            if (t == 0f) { lp1 = 0; hpPrev = 0; hp1 = 0; }
            // 슝: 대역이 올라가며 사그라드는 쉿 소리
            float n = N(r);
            float cut = Mathf.Lerp(0.06f, 0.35f, t / 0.8f);
            lp1 += (n - lp1) * cut;
            hp1 = 0.97f * (hp1 + lp1 - hpPrev);
            hpPrev = lp1;
            float env = Mathf.Clamp01(t / 0.05f) * Mathf.Exp(-t * 3.2f);
            return hp1 * env;
        }

        float Boom(float t, System.Random r, float tone)
        {
            if (t == 0f) { lp1 = lp2 = lp3 = 0; ph = 0; }
            float n = N(r);
            // 날카로운 첫 파열
            lp1 += (n - lp1) * 0.55f;
            float crack = lp1 * Mathf.Exp(-t * 60f) * 1.2f;
            // 두툼한 몸통
            lp2 += (n - lp2) * (0.035f * tone);
            float body = lp2 * (Mathf.Exp(-t * 4.5f) * 0.8f + Mathf.Exp(-t * 1.2f) * 0.25f) * 9f;
            // 깊은 울림
            float f = Mathf.Lerp(70f, 38f, Mathf.Clamp01(t / 0.4f)) * tone;
            ph += f / Rate * Mathf.PI * 2f;
            float sub = Mathf.Sin(ph) * Mathf.Exp(-t * 5f) * 0.7f;
            // 강 건너 메아리
            lp3 += (n - lp3) * 0.02f;
            float echo = t > 0.42f ? lp3 * Mathf.Exp(-(t - 0.42f) * 3f) * 3.5f : 0f;
            return crack + body + sub + echo;
        }

        static AudioClip MakeCrackle(float seconds, System.Random r)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            int pops = 90;
            for (int p = 0; p < pops; p++)
            {
                float t0 = Mathf.Pow((float)r.NextDouble(), 1.6f) * seconds * 0.9f;
                int s0 = (int)(t0 * Rate);
                float amp = (0.3f + (float)r.NextDouble() * 0.7f) * (1f - t0 / seconds);
                int len = 120 + r.Next(260);
                float lp = 0;
                for (int i = 0; i < len && s0 + i < n; i++)
                {
                    lp += (N(r) - lp) * 0.6f;
                    d[s0 + i] += lp * amp * Mathf.Exp(-i / (len * 0.25f));
                }
            }
            Normalize(d, 0.8f, true);
            var c = AudioClip.Create("crackle", n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        static float Chime(float t, float f1, float f2, float decay)
        {
            if (t < 0) return 0;
            float e = Mathf.Exp(-t * decay) * Mathf.Clamp01(t / 0.004f);
            return (Mathf.Sin(t * f1 * Mathf.PI * 2f) + 0.5f * Mathf.Sin(t * f2 * Mathf.PI * 2f) + 0.2f * Mathf.Sin(t * f1 * 3f * Mathf.PI * 2f)) * e;
        }

        static float Shimmer(float t)
        {
            float e = Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-t * 6f);
            float s = 0;
            for (int k = 0; k < 5; k++) s += Mathf.Sin(t * (1800f + k * 410f + Mathf.Sin(t * 30f + k) * 40f) * Mathf.PI * 2f) / (k + 1);
            return s * e * 0.4f;
        }

        static AudioClip MakeCheer(float seconds, System.Random r)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            float lp = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float nn = N(r);
                lp += (nn - lp) * 0.12f;
                lp2 += (lp - lp2) * 0.3f;
                float env = Mathf.Clamp01(t / 0.15f) * Mathf.Exp(-t * 1.6f);
                float formant = 1f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * (5f + 2f * Mathf.Sin(t * 3f)));
                // 작은 박수
                float clap = 0;
                float ct = (t * 7.3f) % 1f;
                if (ct < 0.02f) clap = N(r) * (1f - ct / 0.02f) * 0.6f;
                d[i] = (lp - lp2) * env * formant * 1.5f + clap * env;
            }
            Normalize(d, 0.7f, true);
            var c = AudioClip.Create("cheer", n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        /// <summary>강물·풀벌레 소리. 앞뒤가 이어지도록 교차 페이드한다.</summary>
        static AudioClip MakeAmbience(float seconds, System.Random r)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            float b = 0, lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                b += N(r) * 0.02f;
                b *= 0.998f;
                lp += (b - lp) * 0.08f;
                float water = lp * (0.8f + 0.2f * Mathf.Sin(t * 0.7f)) * 3f;
                // 풀벌레: 높은 음의 짧은 떨림
                float cr = 0f;
                float cyc = (t * 0.83f) % 1f;
                if (cyc < 0.45f)
                {
                    float trill = Mathf.Max(0, Mathf.Sin(t * 2f * Mathf.PI * 32f));
                    cr = Mathf.Sin(t * 2f * Mathf.PI * 4700f) * trill * trill * 0.05f * Mathf.Sin(cyc / 0.45f * Mathf.PI);
                }
                float cyc2 = (t * 0.61f + 0.3f) % 1f;
                if (cyc2 < 0.3f)
                {
                    float trill = Mathf.Max(0, Mathf.Sin(t * 2f * Mathf.PI * 27f));
                    cr += Mathf.Sin(t * 2f * Mathf.PI * 5300f) * trill * trill * 0.03f * Mathf.Sin(cyc2 / 0.3f * Mathf.PI);
                }
                d[i] = water + cr;
            }
            int xf = Rate;
            for (int i = 0; i < xf; i++)
            {
                float k = (float)i / xf;
                d[i] = d[i] * k + d[n - xf + i] * (1f - k);
            }
            var trimmed = new float[n - xf];
            System.Array.Copy(d, trimmed, n - xf);
            Normalize(trimmed, 0.5f, false);
            var c = AudioClip.Create("ambience", trimmed.Length, 1, Rate, false);
            c.SetData(trimmed, 0);
            return c;
        }
    }
}
