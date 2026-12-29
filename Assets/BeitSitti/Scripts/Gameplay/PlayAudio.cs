using System.Collections.Generic;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// أصوات مؤقتة مولّدة بالكود (ما بتحتاج ملفات): نقرة وتر متل العود (Karplus-Strong)،
    /// ونغمات من مقام البيات للمجمّعات (كل حبة أعلى من اللي قبلها)، ونطّة، ووقعة، وريح للهوي،
    /// وخرير مي وعصافير كخلفية. لاحقاً منبدّلها بأصوات وموسيقى حقيقية من غير ما نغيّر الكود.
    /// </summary>
    public class PlayAudio : MonoBehaviour
    {
        public static PlayAudio I;
        const int SR = 44100;

        // مقام البيات على ري: ري، مي نص بيمول، فا، صول، لا، سي بيمول، دو، ري
        static readonly float[] Bayati = { 293.66f, 320.2f, 349.23f, 392f, 440f, 466.16f, 523.25f, 587.33f, 640.4f, 698.46f, 783.99f };

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource sfx, glide;
        int sparkStep; float lastSparkTime;

        [Range(0, 1)] public float sfxVolume = 0.8f;

        void Awake()
        {
            I = this;
            sfx = gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false;
            glide = gameObject.AddComponent<AudioSource>(); glide.loop = true; glide.volume = 0; glide.playOnAwake = false;
        }

        AudioClip Get(string id, System.Func<float[]> make)
        {
            if (clips.TryGetValue(id, out var c)) return c;
            var data = make();
            c = AudioClip.Create(id, data.Length, 1, SR, false);
            c.SetData(data, 0);
            clips[id] = c;
            return c;
        }

        public void Play(string id, float vol = 1f, float pitchJitter = 0.06f)
        {
            // صوت حقيقي إذا موجود بـ Resources/SFX/<id> (أو <id>_1.._4 للتنويع)، وإلا الصوت المولّد
            AudioClip c = Real(id);
            if (c == null) switch (id)
            {
                case "doublejump": c = Get(id, () => Mix(Whoosh(0.32f, 900, 2600), Arp(new[] { Bayati[4], Bayati[7], Bayati[4] * 2f }, 0.045f), 0.7f)); break;
                case "jump": c = Get(id, () => Whoosh(0.22f, 700, 1600)); break;
                case "land": c = Get(id, () => Thump(0.16f)); break;
                case "seed": c = Get(id, () => Pluck(Bayati[4], 0.9f, 0.996f)); break;
                case "sprout": c = Get(id, () => Arp(new[] { Bayati[0], Bayati[2], Bayati[4], Bayati[7] }, 0.09f)); break;
                case "gate": c = Get(id, () => Creak(1.1f)); break;
                case "splash": c = Get(id, () => Whoosh(0.5f, 2600, 300)); break;
                case "respawn": c = Get(id, () => Arp(new[] { Bayati[7], Bayati[4], Bayati[2] }, 0.07f)); break;
                case "lantern": c = Get(id, () => Bell(Bayati[0] * 2f, 1.8f)); break;
                case "portal": c = Get(id, () => Arp(new[] { Bayati[0], Bayati[1], Bayati[2], Bayati[3], Bayati[4], Bayati[5], Bayati[6], Bayati[7] }, 0.11f)); break;
                case "memory": c = Get(id, () => Bell(Bayati[4], 3.5f)); break;
                case "light": c = Get(id, () => Arp(new[] { Bayati[4], Bayati[7], Bayati[4] * 2f }, 0.05f)); break;
                case "poof": c = Get(id, () => Whoosh(0.35f, 400, 2400)); break;
                case "butterfly": c = Get(id, () => Arp(new[] { Bayati[7] * 2f, Bayati[5] * 2f, Bayati[7] * 2f }, 0.06f)); break;
                case "bonk": c = Get(id, () => Thump(0.22f)); break;
                case "throw": c = Get(id, () => Whoosh(0.4f, 300, 900)); break;
                case "rumble": c = Get(id, () => Creak(1.6f)); break;
                case "bloom": c = Get(id, () => Arp(new[] { Bayati[0], Bayati[2], Bayati[4], Bayati[5], Bayati[7], Bayati[4] * 2f, Bayati[7] * 2f }, 0.13f)); break;
                case "prompt": c = Get(id, () => Pluck(Bayati[7] * 2f, 0.3f, 0.99f)); break;
            }
            if (c == null) return;
            sfx.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            sfx.PlayOneShot(c, vol * sfxVolume);
        }

        /// <summary>حبات المشمش: كل وحدة بنوتة أعلى بالمقام إذا لقطتهن ورا بعض (متل سلسلة نغم).</summary>
        public void PlaySpark()
        {
            if (Time.time - lastSparkTime > 2.5f) sparkStep = 0;
            lastSparkTime = Time.time;
            int i = Mathf.Min(sparkStep++, Bayati.Length - 1);
            var c = Get("spark" + i, () => Pluck(Bayati[i] * 2f, 0.7f, 0.997f));
            sfx.pitch = 1f;
            sfx.PlayOneShot(c, 0.7f * sfxVolume);
        }

        readonly Dictionary<string, AudioClip[]> real = new Dictionary<string, AudioClip[]>();
        AudioClip Real(string id)
        {
            if (!real.TryGetValue(id, out var arr))
            {
                var list = new List<AudioClip>();
                var one = Resources.Load<AudioClip>("SFX/" + id); if (one) list.Add(one);
                for (int i = 1; i <= 4; i++) { var v = Resources.Load<AudioClip>("SFX/" + id + "_" + i); if (v) list.Add(v); }
                real[id] = arr = list.ToArray();
            }
            return arr.Length == 0 ? null : arr[Random.Range(0, arr.Length)];
        }

        static float[] Mix(float[] a, float[] b, float bGain)
        {
            var o = new float[Mathf.Max(a.Length, b.Length)];
            for (int i = 0; i < o.Length; i++) o[i] = (i < a.Length ? a[i] : 0) + (i < b.Length ? b[i] * bGain : 0);
            return o;
        }

        public void SetGlide(float amount) { glide.volume = Mathf.Lerp(glide.volume, amount * 0.35f * sfxVolume, Time.deltaTime * 8f); }

        // ── خلفيات ثلاثية الأبعاد ──
        public static AudioSource Bed(Transform parent, Vector3 pos, string kind, float volume, float range)
        {
            var g = new GameObject("AmbientBed_" + kind);
            g.transform.SetParent(parent, false); g.transform.position = pos;
            var s = g.AddComponent<AudioSource>();
            s.loop = true; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 1f; s.maxDistance = range; s.volume = volume;
            var data = kind == "water" ? Trickle(4f) : Noise(4f, 0.03f, true);
            var c = AudioClip.Create(kind, data.Length, 1, SR, false); c.SetData(data, 0);
            s.clip = c; s.time = Random.Range(0f, 3f); s.Play();
            return s;
        }

        // ───────────── مولّدات ─────────────
        static float[] Pluck(float freq, float dur, float decay)
        {
            int n = (int)(SR * dur); var o = new float[n];
            int p = Mathf.Max(2, (int)(SR / freq)); var buf = new float[p];
            var r = new System.Random((int)freq);
            for (int i = 0; i < p; i++) buf[i] = (float)(r.NextDouble() * 2 - 1);
            for (int i = 0; i < n; i++)
            {
                int k = i % p, k2 = (i + 1) % p;
                float v = buf[k];
                buf[k] = decay * 0.5f * (buf[k] + buf[k2]);
                o[i] = v * 0.5f * Env(i, n, 0.002f);
            }
            return o;
        }

        static float[] Arp(float[] notes, float step)
        {
            float dur = step * notes.Length + 0.8f; int n = (int)(SR * dur); var o = new float[n];
            for (int j = 0; j < notes.Length; j++)
            {
                var p = Pluck(notes[j] * 2f, 0.8f, 0.996f); int off = (int)(j * step * SR);
                for (int i = 0; i < p.Length && off + i < n; i++) o[off + i] += p[i] * 0.6f;
            }
            return o;
        }

        static float[] Bell(float f, float dur)
        {
            int n = (int)(SR * dur); var o = new float[n];
            float[] parts = { 1f, 2.0f, 2.76f, 4.1f }; float[] amp = { 0.5f, 0.25f, 0.15f, 0.08f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR, v = 0;
                for (int k = 0; k < parts.Length; k++) v += amp[k] * Mathf.Sin(2 * Mathf.PI * f * parts[k] * t) * Mathf.Exp(-t * (1.2f + k * 1.4f));
                o[i] = v * 0.6f * Mathf.Min(1, t * 200f);
            }
            return o;
        }

        static float[] Whoosh(float dur, float f0, float f1)
        {
            int n = (int)(SR * dur); var o = new float[n]; var r = new System.Random(3);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n; float f = Mathf.Lerp(f0, f1, t);
                float a = Mathf.Clamp01(2 * Mathf.PI * f / SR);
                lp += a * ((float)(r.NextDouble() * 2 - 1) - lp);
                o[i] = lp * Mathf.Sin(Mathf.PI * t) * 0.9f;
            }
            return o;
        }

        static float[] Thump(float dur)
        {
            int n = (int)(SR * dur); var o = new float[n]; var r = new System.Random(5); float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                lp += 0.05f * ((float)(r.NextDouble() * 2 - 1) - lp);
                o[i] = (Mathf.Sin(2 * Mathf.PI * 95f * t) * 0.6f + lp * 1.5f) * Mathf.Exp(-t * 28f);
            }
            return o;
        }

        static float[] Creak(float dur)
        {
            int n = (int)(SR * dur); var o = new float[n]; var r = new System.Random(9); float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float f = 70f + 25f * Mathf.Sin(t * 9f);
                float pulse = Mathf.Pow(Mathf.Max(0, Mathf.Sin(2 * Mathf.PI * f * t)), 12f);
                lp += 0.2f * ((float)(r.NextDouble() * 2 - 1) - lp);
                float water = lp * Mathf.Clamp01((t - 0.4f) * 2f) * 0.8f;
                o[i] = (pulse * 0.5f * Mathf.Clamp01(1 - t / 0.7f) + water) * Env(i, n, 0.01f);
            }
            return o;
        }

        static float[] Noise(float dur, float cutoff, bool loopable)
        {
            int n = (int)(SR * dur); var o = new float[n]; var r = new System.Random(11); float lp = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float c = cutoff * (0.7f + 0.3f * Mathf.Sin(2 * Mathf.PI * t / dur * 2));
                lp += c * ((float)(r.NextDouble() * 2 - 1) - lp); lp2 += c * (lp - lp2);
                o[i] = lp2 * 3f;
            }
            if (loopable) CrossfadeLoop(o);
            return o;
        }

        static float[] Trickle(float dur)
        {
            int n = (int)(SR * dur); var o = new float[n]; var r = new System.Random(13); float bp = 0, lp = 0;
            for (int i = 0; i < n; i++)
            {
                float x = (float)(r.NextDouble() * 2 - 1);
                lp += 0.25f * (x - lp); bp = x - lp;
                o[i] = bp * 0.12f;
            }
            // فقاعات زغيرة
            for (int b = 0; b < (int)(dur * 14); b++)
            {
                int s = r.Next(n - 4000); float f = 600 + (float)r.NextDouble() * 900;
                for (int i = 0; i < 3000; i++) { float t = (float)i / SR; o[s + i] += Mathf.Sin(2 * Mathf.PI * f * (1 + t * 6) * t) * Mathf.Exp(-t * 60) * 0.18f; }
            }
            CrossfadeLoop(o);
            return o;
        }

        static void CrossfadeLoop(float[] o)
        {
            int f = Mathf.Min(SR / 2, o.Length / 4);
            for (int i = 0; i < f; i++) { float a = (float)i / f; o[i] = o[i] * a + o[o.Length - f + i] * (1 - a); }
            System.Array.Resize(ref o, o.Length); // keep length; tail duplicates are fine
        }

        static float Env(int i, int n, float attack)
        {
            float t = (float)i / SR, a = Mathf.Clamp01(t / attack);
            float rel = Mathf.Clamp01((n - i) / (SR * 0.03f));
            return a * rel;
        }
    }
}
