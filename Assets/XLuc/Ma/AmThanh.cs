using UnityEngine;

namespace XLuc
{
    /// <summary>Tiếng máy, tiếng gió và hiệu ứng, tổng hợp bằng mã nên không cần tệp âm thanh.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class AmThanh : MonoBehaviour
    {
        struct Not { public double batDau, dai; public float f0, f1, to; public int kieu; public double pha; }

        readonly Not[] nots = new Not[40];
        readonly object khoa = new object();
        int dauNot;
        double gio, tan = 48000, p1, p2;
        float muaMuon, muaTo, loc3, loc4, thuMuon, thuTo, thuCao = 1, thuCaoMuon = 1, loc5;
        float vMuon, v, tuaMuon = 1400, tua = 1400, gaMuon, ga, toMay, toGio, loc1, loc2, tieng, keu1, keu2, keu3, keu4;
        bool chay, gioGiat;
        uint hat = 2463534242;
        public bool TatTieng { get; set; }

        void Awake()
        {
            tan = AudioSettings.outputSampleRate;
            AudioSource a = GetComponent<AudioSource>();
            a.playOnAwake = true; a.loop = true; a.spatialBlend = 0;
            a.clip = AudioClip.Create("im", 4096, 1, (int)tan, false);
            a.Play();
        }

        public void CapNhat(float vongTua, float tayGa, float vanToc, bool dangChay, bool coGio) { tuaMuon = vongTua; gaMuon = tayGa; vMuon = vanToc; chay = dangChay; gioGiat = coGio; }

        /// <summary>Tiếng nền: mưa rơi, và pô xe báo thủ (gần tới đâu kêu to tới đó, lướt qua thì hạ giọng).</summary>
        public void CapNhatNen(float mua, float baoThu, float cao) { muaMuon = mua; thuMuon = baoThu; thuCaoMuon = cao; }

        void Them(float f0, float dai, float to, int kieu, float tre = 0, float f1 = 0)
        {
            lock (khoa)
            {
                nots[dauNot] = new Not { batDau = gio + tre, dai = dai, f0 = f0, f1 = f1 > 0 ? f1 : f0, to = to * he, kieu = kieu };
                dauNot = (dauNot + 1) % nots.Length;
            }
        }

        float he = 1f;
        /// <summary>Tiếng ở xa vọng lại: to là 0 tới 1.</summary>
        public void Keu(string k, float to) { if (to < .02f) return; he = to; Keu(k); he = 1f; }

        public void Keu(string k)
        {
            float[] n;
            switch (k)
            {
                case "tong": Them(140, .35f, .3f, 1, 0, 40); Them(70, .4f, .3f, 0, 0, 30); break;
                case "coica": for (int i = 0; i < 2; i++) { Them(2350, .3f, .1f, 1, i * .42f, 2520); Them(2480, .3f, .08f, 1, i * .42f, 2380); } break;      // còi công an thổi
                case "huco": Them(640, .75f, .07f, 1, 0, 1240); Them(1240, .75f, .07f, 1, .78f, 640); break;                                             // hú còi rượt theo
                case "buoc": Them(85, .07f, .12f, 1, 0, 45); break;
                case "ca": n = new[] { 660f, 880f, 1175f }; for (int i = 0; i < 3; i++) Them(n[i], .25f, .12f, 2, i * .07f); break;
                case "vut": Them(420, .22f, .08f, 1, 0, 170); break;
                case "so": Them(95, .09f, .26f, 1, 0, 50); Them(1900, .03f, .05f, 1, .015f, 900); break;
                case "coi": for (int i = 0; i < 2; i++) { Them(415, .24f, .07f, 1, i * .28f); Them(523, .24f, .06f, 1, i * .28f); } break;
                case "sua": Them(330, .10f, .20f, 1, 0, 170); Them(350, .12f, .20f, 1, .2f, 160); break;
                case "vang": Them(700, .13f, .20f, 2, .03f, 1700); Them(1500, .30f, .20f, 2, .15f, 620); Them(95, .2f, .34f, 0, 0, 40); Them(900, .1f, .22f, 3, 0, 250); break;
                case "xop": Them(5200, .22f, .26f, 3, 0, 1500); Them(260, .08f, .1f, 1, 0, 120); break;
                case "sam": Them(150, 3.2f, .75f, 3, 0, 45); Them(70, 2.6f, .35f, 3, .25f, 30); break;
                case "dem": Them(440, .16f, .12f, 2); break;
                case "xuatphat": Them(880, .45f, .14f, 2); break;
                case "bim": Them(415, .5f, .12f, 1); Them(523, .5f, .10f, 1); break;                        // còi xe mình
                case "rit": Them(3000, .17f, .17f, 3, 0, 2300); Them(1250, .15f, .035f, 2, 0, 1050); break;  // bánh rít lúc drift
                case "quet": Them(800, .22f, .24f, 3, 0, 260); Them(90, .12f, .14f, 1, 0, 50); break;        // quẹt mép đường
                case "thang": n = new[] { 523f, 659f, 784f, 1046f }; for (int i = 0; i < 4; i++) Them(n[i], .4f, .14f, 2, i * .12f); break;
                case "thua": n = new[] { 392f, 330f, 262f }; for (int i = 0; i < 3; i++) Them(n[i], .5f, .14f, 2, i * .2f); break;
            }
        }

        static float Hat(long n)
        {
            unchecked { ulong h = (ulong)n * 11400714819323198485UL; h ^= h >> 31; h *= 14029467366897019727UL; h ^= h >> 29; return (h & 0xFFFFFF) / 8388608f - 1f; }
        }

        static float Song(int kieu, double p)
        {
            if (kieu == 3)
            {
                // tiếng ồn có cao độ: ù trầm cho sấm, xào xạc cho đồ vỡ
                long n = (long)System.Math.Floor(p);
                float u = (float)(p - n);
                return Mathf.Lerp(Hat(n), Hat(n + 1), u * u * (3 - 2 * u));
            }
            float x = (float)(p - System.Math.Floor(p));
            return kieu == 0 ? Mathf.Sin(x * Mathf.PI * 2) : kieu == 1 ? (x < .5f ? .7f : -.7f) : 4 * Mathf.Abs(x - .5f) - 1;
        }

        void OnAudioFilterRead(float[] data, int kenh)
        {
            double dt = 1.0 / tan;
            lock (khoa)
            {
                for (int i = 0; i < data.Length; i += kenh)
                {
                    v += (vMuon - v) * .0002f;
                    toMay += ((chay && !TatTieng ? .30f + .16f * ga : 0) - toMay) * .0003f;
                    toGio += ((chay && !TatTieng ? v * .006f + (gioGiat ? .2f : 0) : 0) - toGio) * .0002f;
                    tua += (tuaMuon - tua) * .0012f;
                    ga += (gaMuon - ga) * .001f;
                    // máy một xi lanh bốn thì: hai vòng nổ một lần, mỗi lần nổ là một xung tắt dần qua ống xả
                    p1 += tua / 120.0 * dt;
                    hat ^= hat << 13; hat ^= hat >> 17; hat ^= hat << 5;
                    float nhieu = hat / 2147483648f - 1f;
                    float x1 = (float)(p1 - System.Math.Floor(p1)), no = Mathf.Exp(-x1 * 11f);
                    float xung = (no - .09f) * (.55f + .75f * ga) + nhieu * no * (.10f + .22f * ga);
                    // ống xả và vỏ máy vang ở hai dải
                    float w1 = 6.283f * 128f * (float)dt, w2 = 6.283f * 410f * (float)dt;
                    keu1 += w1 * keu2; keu2 += w1 * (xung - keu1 - keu2 * .55f);
                    keu3 += w2 * keu4; keu4 += w2 * (xung - keu3 - keu4 * .8f);
                    float may = keu2 * .9f + keu4 * (.35f + .5f * ga) + xung * .35f;
                    float k = Mathf.Clamp01((700f + tua * .28f + ga * 1500f) * 6.283f * (float)dt);
                    loc1 += (may - loc1) * k; loc2 += (loc1 - loc2) * k;
                    tieng += (nhieu - tieng) * .05f;
                    float ra = loc2 * toMay + tieng * toGio;
                    // mưa: rào rào trên nền ù
                    muaTo += ((TatTieng ? 0 : muaMuon) - muaTo) * .0001f;
                    loc3 += (nhieu - loc3) * .42f; loc4 += (loc3 - loc4) * .06f;
                    ra += ((loc3 - loc4) * .10f + loc4 * .16f) * muaTo;
                    // pô báo thủ hai thì: nẹt gắt, vòng tua lên xuống
                    thuTo += ((TatTieng ? 0 : thuMuon) - thuTo) * .0004f;
                    thuCao += (thuCaoMuon - thuCao) * .0003f;
                    if (thuTo > .002f)
                    {
                        p2 += (118 + 26 * System.Math.Sin(gio * 2.6) + 9 * System.Math.Sin(gio * 11)) * thuCao * dt;
                        float x2 = (float)(p2 - System.Math.Floor(p2));
                        float no2 = Mathf.Exp(-x2 * 5f) - .2f + nhieu * .16f * Mathf.Exp(-x2 * 9f) + (x2 > .5f ? .22f : -.1f);
                        loc5 += (no2 - loc5) * .30f;
                        ra += loc5 * thuTo * .34f;
                    }
                    for (int j = 0; j < nots.Length; j++)
                    {
                        double t = gio - nots[j].batDau;
                        if (nots[j].to <= 0 || t < 0 || t > nots[j].dai) continue;
                        float u = (float)(t / nots[j].dai), fr = nots[j].f0 * Mathf.Pow(nots[j].f1 / nots[j].f0, u);
                        nots[j].pha += fr * dt;
                        if (!TatTieng) ra += Song(nots[j].kieu, nots[j].pha) * nots[j].to * Mathf.Pow(1 - u, 2.2f);
                    }
                    gio += dt;
                    for (int c = 0; c < kenh; c++) data[i + c] = Mathf.Clamp(ra, -1f, 1f);
                }
            }
        }
    }
}
