using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace XLuc
{
    /// <summary>
    /// Đồ lề đường bằng model Poly Haven (CC0): bụi dương xỉ ven đường quê, ghế nhựa, lốp xe, bình ga, chậu cây trước nhà,
    /// thùng rác, tủ điện, trụ biến áp, dải chắn bê tông ở cua gắt, đèn cổ trong phố. Xếp lúc mở game, cùng hạt giống nên lúc nào cũng y chỗ cũ.
    /// Không món nào nằm trong lòng đường.
    /// </summary>
    public class DoLe
    {
        readonly Duong d; readonly MatDat dat; readonly int ngaCu;
        readonly System.Random r = new System.Random(4102);
        readonly Dictionary<string, List<(float s, Vector3 p, Quaternion q)>> ds = new();
        readonly Dictionary<(int, int), List<Vector3>> luoi = new();
        /// <summary>Chỗ treo bóng của đèn cổ, để ban đêm thắp (DemPho.cs).</summary>
        public readonly List<(float s, Vector3 p)> DenCo = new();
        public string Ke => string.Join(" ", ds.Select(x => x.Key + ":" + x.Value.Count + "(" + string.Join(",", x.Value.Where((_, i) => i % Mathf.Max(1, x.Value.Count / 5) == 0).Select(k => { d.Chieu(k.p, k.s, out float s, out float o); return s.ToString("0") + (o > 0 ? "P" : "T"); })) + ")"));

        static readonly Color Do = new(.86f, .10f, .08f), Xanh = new(.10f, .30f, .78f), Vang = new(.95f, .68f, .12f), La = new(.10f, .52f, .28f);

        public DoLe(Duong d, MatDat dat, int ngaCu, CanhThem canh, VatPho vatPho)
        {
            this.d = d; this.dat = dat; this.ngaCu = ngaCu;
            foreach (Vector3 p in vatPho.MoiCho) Nho(p);
            CuaGat(canh.Cua); DauCau(); DenDuong(); TruDien(); TruocNha(); VenDuong();
            foreach (var x in ds)
            {
                string[] k = x.Key.Split('#'); string ten = "ph_" + k[0];
                Color m = k.Length < 2 ? Color.white : k[1] == "do" ? Do : k[1] == "xanh" ? Xanh : k[1] == "vang" ? Vang : La;
                float co = ten.StartsWith("ph_duongxi") ? 1.7f : ten.StartsWith("ph_laoc") ? 1.5f : ten.StartsWith("ph_pachira") ? 1.45f : ten.StartsWith("ph_bui") ? 1.15f : ten == "ph_tramdien" ? 1.14f : 1f;
                float xa = ten is "ph_tramdien" or "ph_den" ? 320f : ten.StartsWith("ph_duongxi") || ten.StartsWith("ph_laoc") ? 75f : ten.StartsWith("ph_bui") || ten.StartsWith("ph_pachira") ? 100f : 130f;
                vatPho.Them(canh.LuoiCua(ten), x.Value, xa, co, m);
            }
            luoi.Clear();
        }

        float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
        bool May(float x) => r.NextDouble() < x;
        T Chon<T>(params T[] a) => a[r.Next(a.Length)];
        static (int, int) O(Vector3 p) => (Mathf.FloorToInt(p.x / 4f), Mathf.FloorToInt(p.z / 4f));
        void Nho(Vector3 p) { var k = O(p); if (!luoi.TryGetValue(k, out var l)) luoi[k] = l = new(); l.Add(p); }
        bool Dung(Vector3 p, float bk)
        {
            var (a, b) = O(p);
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (luoi.TryGetValue((a + i, b + j), out var l)) foreach (Vector3 q in l) if ((q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z) < bk * bk) return true;
            return false;
        }
        bool GanNga(float s, float x) { for (int i = 0; i < d.Nga.Length; i++) if (Mathf.Abs(s - d.Nga[i]) < x) return true; return false; }
        /// <summary>Đặt được không: phải là đất hoặc vỉa hè trống, ngoài mép đường, không trên cầu.</summary>
        bool Cho(float s, float o, float bk, out Vector3 p)
        {
            p = d.Diem(s, o);
            if (Mathf.Abs(o) < d.Rong(s) + .45f + bk || d.TrenCau(s, 6f) || Dung(p, bk + .45f)) return false;
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; if (dat.Loai(p.x + Mathf.Cos(a) * bk, p.z + Mathf.Sin(a) * bk) != MatDat.Dat) return false; }
            // chỗ đường uốn sát nhau thì điểm này có thể rơi vô lòng đường khúc khác
            d.Chieu(p, s, out float s1, out float o1); if (Mathf.Abs(o1) < d.Rong(s1) + .4f) return false;
            p.y = dat.Cao(p.x, p.z, p.y); return true;
        }
        void Dat(string ten, float s, Vector3 p, Quaternion q, bool nho = true) { if (!ds.TryGetValue(ten, out var l)) ds[ten] = l = new(); l.Add((s, p, q)); if (nho) Nho(p); }
        /// <summary>Quay mặt ra đường.</summary>
        Quaternion RaDuong(float s, float o, float lech = 0f) => Quaternion.LookRotation(d.PhaiDuong(s) * -Mathf.Sign(o)) * Quaternion.Euler(0f, lech, 0f);

        void CuaGat(float[] cua)
        {
            for (int i = 0; i + 1 < cua.Length; i += 2)
            {
                float c = cua[i]; if (c > 16000f || Mathf.Abs(cua[i + 1]) < 35f) continue; int ngoai = cua[i + 1] > 0f ? -1 : 1;
                for (float s = c - 10f; s < c + 44f; s += 1.9f)
                {
                    for (float x = 1.1f; x < 4.2f; x += .5f) { float o = ngoai * (d.Rong(s) + x); if (!Cho(s, o, .45f, out Vector3 p)) continue; Dat("chan", s, p - Vector3.up * .05f, RaDuong(s, o, R(-5f, 5f))); break; }
                }
            }
        }
        /// <summary>Dải bê tông chắn hai bên đường dẫn lên cầu, kẻo lọt xuống mương.</summary>
        void DauCau()
        {
            for (float s = 30f; s < 25500f; s += 1.9f)
            {
                if (d.TrenCau(s, 7f) || !d.TrenCau(s, 17f) || GanNga(s, 10f)) continue;
                foreach (int h in new[] { -1, 1 }) for (float x = 1f; x < 2.6f; x += .5f) { float o = h * (d.Rong(s) + x); if (!Cho(s, o, .45f, out Vector3 p)) continue; Dat("chan", s, p - Vector3.up * .05f, RaDuong(s, o, R(-4f, 4f))); break; }
            }
        }
        void DenDuong()
        {
            foreach (var (a, b) in new[] { (22440f, 23640f), (23760f, 24000f), (24080f, 24940f), (25110f, 25500f) })
                for (float s = a; s < b; s += 28f)
                    foreach (int h in new[] { -1, 1 })
                    {
                        float x = s + (h > 0 ? 14f : 0f), o = h * (d.Rong(x) + 1.15f); if (GanNga(x, 12f) || !Cho(x, o, .3f, out Vector3 p)) continue;
                        Dat("den", x, p, RaDuong(x, o)); DenCo.Add((x, p + Vector3.up * 3.35f));
                    }
        }
        void TruDien()
        {
            for (float s = 180f; s < 22000f; s += 340f)
                for (int i = 0; i < 6; i++)
                {
                    float x = s + i * 7f, o = d.Rong(x) + (x > 16400f ? .95f : 1.9f);
                    if (GanNga(x, 14f) || !Cho(x, o, .3f, out Vector3 p)) continue;
                    Dat("tramdien", x, p - Vector3.up * .25f, RaDuong(x, o, 90f)); break;
                }
            for (float s = 16500f; s < 25400f; s += 165f) { int h = May(.5f) ? 1 : -1; float o = h * (d.Rong(s) + 1.5f); if (!GanNga(s, 12f) && Cho(s, o, .45f, out Vector3 p)) Dat("tudien", s, p, RaDuong(s, o)); }
        }
        /// <summary>Từ mép đường đi ra, gặp tường ở đâu (mét lệch ngang), không có thì trả về 0.</summary>
        float Tuong(float s, int h) { for (float x = d.Rong(s) + 1.5f; x < d.Rong(s) + 14f; x += .4f) if (dat.Loai(d.Diem(s, h * x)) == MatDat.VatCan) return x; return 0f; }

        void TruocNha()
        {
            for (float s0 = 90f; s0 < 25500f; s0 += s0 > 16400f ? 17f : 24f)
                foreach (int h in new[] { -1, 1 })
                {
                    float s = s0 + R(-4f, 4f), t = Tuong(s, h); if (t <= 0f || GanNga(s, 11f) || May(.28f)) continue;
                    float o = h * Mathf.Max(d.Rong(s) + 1f, t - .75f);          // sát chân tường
                    void Mot(string ten, float ds_, float lui, float goc, float bk) { float x = s + ds_, y = o - h * lui; if (Cho(x, y, bk, out Vector3 p)) Dat(ten, x, p, RaDuong(x, y, goc)); }
                    switch (r.Next(7))
                    {
                        case 0: case 1:     // ghế nhựa trước nhà
                            string mau = Chon("", "#do", "#xanh", "#do"); int n = r.Next(2, 5);
                            for (int i = 0; i < n; i++) Mot("ghe" + mau, (i - n * .5f) * .95f, R(0f, .9f), R(-50f, 50f), .28f);
                            if (May(.5f)) Mot("ket" + Chon("#do", "#vang", "#xanh"), n * .5f + .6f, 0f, R(-15f, 15f), .25f); break;
                        case 2:             // tiệm vá xe: lốp chồng đống, lốp dựng
                            if (Cho(s, o, .32f, out Vector3 c)) { for (int i = 0; i < 4; i++) Lop(s, c + Vector3.up * (.09f + i * .17f) + new Vector3(R(-.04f, .04f), 0, R(-.04f, .04f)), Quaternion.Euler(90f, R(0, 360), 0), i == 0); }
                            Mot("lop", .8f, .05f, R(-12f, 12f), .25f); Mot("lop", 1.25f, .1f, R(-12f, 12f), .25f); Mot("ket#xanh", -.9f, .1f, R(-10f, 10f), .25f); break;
                        case 3: for (int i = 0; i < 4; i++) Mot("gas", i * .5f, i == 3 ? .5f : 0f, R(0f, 360f), .18f); break;
                        case 4: for (int i = 0; i < 3; i++) Mot("chau", (i - 1) * 1.3f, 0f, R(0f, 360f), .3f); break;
                        case 5:             // bồn gỗ trồng lá
                            foreach (float x in new[] { -.9f, .9f })
                                if (Cho(s + x, o, .5f, out Vector3 b)) { Quaternion q = RaDuong(s + x, o); Dat("bon", s + x, b, q); for (int i = -1; i <= 1; i++) Dat(Chon("duongxi_a", "duongxi_d", "laoc_b", "laoc_c"), s + x, b + Vector3.up * .33f + q * Vector3.right * (i * .36f), Quaternion.Euler(0, R(0, 360), 0), false); }
                            break;
                        default:            // rác để ngoài lề chờ xe gom
                            for (float x = 1f; x < 3.2f; x += .4f) { o = h * (d.Rong(s) + x); if (Cho(s, o, .4f, out _)) break; }
                            Mot(Chon("thungrac", "thungri"), 0f, 0f, R(-25f, 25f), .4f); for (int i = 0, k = r.Next(1, 4); i < k; i++) Mot("tuirac", .9f + i * .55f, R(-.3f, .1f), R(0, 360), .22f); break;
                    }
                }
        }
        void Lop(float s, Vector3 tam, Quaternion q, bool nho) => Dat("lop", s, tam - q * (Vector3.up * .3f), q, nho);

        void VenDuong()
        {
            for (float s0 = 20f; s0 < 21000f; s0 += s0 < 16400f ? 4.2f : 9f)
                foreach (int h in new[] { -1, 1 })
                {
                    // mọc từng vạt, xen quãng trống
                    if (Mathf.PerlinNoise(s0 / 38f, h * 13.7f + 40f) < .42f) continue;
                    for (int i = 0, n = r.Next(1, 4); i < n; i++)
                    {
                        float s = s0 + R(-2f, 2f), o = h * (d.Rong(s) + R(1.1f, 4.8f)), k = R(0f, 1f);
                        string ten = k < .50f ? "duongxi_" + Chon("a", "b", "b", "c", "d") : k < .66f ? "laoc_" + Chon("a", "b", "c", "d", "e") : k < .90f ? "bui_" + Chon("a", "b", "c", "d") : "pachira_" + Chon("a", "b", "c", "d");
                        float bk = ten[0] == 'b' || ten[0] == 'p' ? .7f : .35f; if (Cho(s, o, bk, out Vector3 p)) Dat(ten, s, p - Vector3.up * .03f, Quaternion.Euler(0, R(0, 360), 0));
                    }
                }
        }
    }
}