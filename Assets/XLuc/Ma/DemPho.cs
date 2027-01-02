using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace XLuc
{
    /// <summary>
    /// Ban đêm: thắp đèn đường có sẵn trên phố, dựng trụ đèn dọc đường quê, giăng đèn lồng và cổng đèn neon,
    /// cho biển hiệu hắt màu ra đường, xe cộ có đèn pha đèn hậu. Ban ngày thì cất hết, không tốn gì.
    /// </summary>
    public class DemPho
    {
        const int Nhieu = 40;                 // khớp XLUC_NHIEU_DEN trong XLucDem.hlsl
        const float Xa = 270f, Khuc = 200f;

        struct Den { public float s, tam, quang; public Vector3 p; public Color mau; public bool roi; }
        class Goi { public readonly List<Vector3> v = new(), n = new(); public readonly List<Color> c = new(); public readonly List<int> t = new(); }

        static readonly int IdP = Shader.PropertyToID("_XLucDenP"), IdM = Shader.PropertyToID("_XLucDenM"), IdSo = Shader.PropertyToID("_XLucSoDen"),
            IdPhaP = Shader.PropertyToID("_XLucPhaP"), IdPhaH = Shader.PropertyToID("_XLucPhaH");
        static readonly Color[] MauLong = { new(1f, .22f, .08f), new(1f, .62f, .12f), new(1f, .20f, .45f), new(.15f, .75f, 1f), new(.35f, 1f, .45f), new(.75f, .35f, 1f) };
        static readonly Color[] MauBien = { new(1f, .18f, .55f), new(.12f, .70f, 1f), new(1f, .55f, .16f), new(.62f, .22f, 1f), new(1f, .24f, .10f), new(.15f, 1f, .72f), new(1f, .72f, .38f), new(1f, .72f, .38f) };

        readonly Duong d; readonly MatDat dat; readonly int ngaCu;
        readonly Material matSon, matQuang; Material matNeon;
        readonly Transform cha;
        readonly List<Den> den = new List<Den>();
        readonly Dictionary<int, (Goi son, Goi neon)> goi = new Dictionary<int, (Goi, Goi)>();
        readonly List<(int k, GameObject g)> cum = new List<(int, GameObject)>();
        readonly Vector4[] aP = new Vector4[Nhieu], aM = new Vector4[Nhieu];
        readonly List<(float xa, Den d)> gan = new List<(float, Den)>();
        readonly System.Random r = new System.Random(1975);
        readonly Mesh quang; readonly MeshRenderer hinhQuang;
        readonly List<Vector3> qv = new(); readonly List<Color> qc = new(); readonly List<Vector2> qu = new(); readonly List<int> qt = new();
        readonly List<(float s, Vector3 p)> denCo;      // đèn cổ trên vỉa hè (DoLe.cs)
        bool daDung;

        public DemPho(Duong d, MatDat dat, int ngaCu, Material son, Material hatSang, List<(float s, Vector3 p)> denCo)
        {
            this.d = d; this.dat = dat; this.ngaCu = ngaCu; this.denCo = denCo; matSon = son; matQuang = new Material(hatSang) { name = "QuangSang" }; matQuang.SetFloat("_Mem", 1f);
            cha = new GameObject("DemPho").transform;
            GameObject g = new GameObject("QuangSang"); g.transform.SetParent(cha, false);
            quang = new Mesh { name = "QuangSang" }; quang.MarkDynamic(); g.AddComponent<MeshFilter>().sharedMesh = quang;
            hinhQuang = g.AddComponent<MeshRenderer>(); hinhQuang.sharedMaterial = matQuang; hinhQuang.shadowCastingMode = ShadowCastingMode.Off;
            cha.gameObject.SetActive(false);
            Shader.SetGlobalVectorArray(IdP, aP); Shader.SetGlobalVectorArray(IdM, aM); Shader.SetGlobalFloat(IdSo, 0);
        }

        float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
        bool GanNga(float s, float x) { for (int i = 0; i < ngaCu; i++) if (Mathf.Abs(s - d.Nga[i]) < x) return true; return false; }

        // ---------- dựng một lần, lúc trời tối lần đầu ----------
        void Dung()
        {
            daDung = true;
            matNeon = new Material(matSon) { name = "neon" }; matNeon.SetColor("_BaseColor", Color.white); matNeon.SetFloat("_Sang", 3.2f);
            float cuoi = d.Cau2.Length > 1 ? d.Cau2[d.Cau2.Length - 2] - 30f : d.Dich;
            Color vangDen = new Color(1f, .70f, .40f);

            // đèn đường trên phố: trụ đã có trong cảnh (DungPho.DenDuongPho), ở đây chỉ gắn bóng vô đúng chỗ
            for (float s = 16440f; s < cuoi; s += 36f)
            {
                if (GanNga(s, 15f) || Mathf.Abs(s - d.VongXoay) < 40f || d.Diem(s).y > 2.2f) continue;
                bool giua = d.Giua(s) > .4f;
                foreach (int h in new[] { -1, 1 })
                {
                    float o = h * (giua ? 2.75f : d.Rong(s) - 1.1f);
                    Vector3 p = d.Diem(s, o, (giua ? .3f : .1f) + 8.88f);
                    Hop(Lay(s).neon, p, d.PhaiDuong(s) * .42f, Vector3.up * .04f, d.ToiDuong(s) * .15f, vangDen);
                    den.Add(new Den { s = s, p = p, tam = 27f, mau = vangDen * 9.5f, roi = true, quang = 1.5f });
                }
            }
            // đường quê: trụ đèn nhỏ bên trái, trụ điện có sẵn nằm bên phải
            for (float s = 46f; s < 16380f; s += 42f)
            {
                float x = s + R(-4f, 4f), o = -(d.Rong(x) + 1.55f); Vector3 p = d.Diem(x, o);
                if (dat.Loai(p) != MatDat.Dat || GanNga(x, 14f) || d.TrenCau(x, 10f)) continue;
                p.y = dat.Cao(p.x, p.z, p.y); Vector3 ra = d.PhaiDuong(x), len = Vector3.up;
                Goi k = Lay(x).son; Color tru = new Color(.42f, .43f, .44f);
                Hop(k, p + len * 3.1f, ra * .05f, len * 3.1f, d.ToiDuong(x) * .05f, tru); Hop(k, p + len * 6.2f + ra * .8f, ra * .85f, len * .035f, d.ToiDuong(x) * .035f, tru);
                Vector3 b = p + len * 6.1f + ra * 1.5f; Color m = r.NextDouble() < .3 ? new Color(.78f, .88f, 1f) : vangDen;
                Hop(Lay(x).neon, b, ra * .2f, len * .05f, d.ToiDuong(x) * .1f, m);
                den.Add(new Den { s = x, p = b, tam = 24f, mau = m * 9f, roi = true, quang = 1.1f });
            }
            foreach (var (s, p) in denCo) den.Add(new Den { s = s, p = p, tam = 11f, mau = vangDen * 4.5f, quang = .55f });
            // biển hiệu, tiệm mở cửa hắt màu ra đường
            for (float s = 120f; s < cuoi; s += s > 16400f ? 15f : 22f)
                foreach (int h in new[] { -1, 1 })
                {
                    float x = s + R(-5f, 5f), nha = d.NhaQuanh(x); bool pho = x > 16400f;
                    if (nha < (pho ? 6f : 14f) || r.NextDouble() < (pho ? .25 : .62) || d.TrenCau(x, 12f)) continue;
                    Color m = pho || r.NextDouble() < .3 ? MauBien[r.Next(MauBien.Length)] : vangDen;
                    den.Add(new Den { s = x, p = d.Diem(x, h * (d.Rong(x) + (pho ? 3.6f : 4.6f)), R(2.6f, 3.6f)), tam = pho ? 14f : 12f, mau = m * (pho ? 7f : 4.5f) });
                }
            // đèn lồng giăng ngang đường: Phú Đa, đoạn đầu quốc lộ, rồi từ An Dương Vương vô tới nơi
            foreach (Vector2 q in new[] { new Vector2(2380f, 2600f), new Vector2(2730f, 2860f), new Vector2(16480f, 17000f), new Vector2(21900f, cuoi) })
                for (float s = q.x; s < q.y; s += 42f) if (!GanNga(s, 13f) && Mathf.Abs(s - d.VongXoay) > 48f && !d.TrenCau(s, 6f)) DayLong(s);
            // cổng đèn neon
            foreach (float s in new[] { 2480f, 16560f, 18950f, 22440f, 23080f, 23720f, 24440f, 25330f }) if (s < cuoi && !GanNga(s, 12f) && !d.TrenCau(s, 6f)) Cong(s);

            foreach (var q in goi)
            {
                GameObject g = new GameObject("DenKhuc" + q.Key); g.transform.SetParent(cha, false);
                Luoi(g.transform, q.Value.son, matSon); Luoi(g.transform, q.Value.neon, matNeon);
                cum.Add((q.Key, g));
            }
            goi.Clear();
            den.Sort((a, b) => a.s.CompareTo(b.s));
        }

        (Goi son, Goi neon) Lay(float s) { int k = Mathf.FloorToInt(s / Khuc); if (!goi.TryGetValue(k, out var q)) goi[k] = q = (new Goi(), new Goi()); return q; }

        void DayLong(float s)
        {
            var q = Lay(s); float rg = d.Rong(s) + 1.1f, cao = R(6.4f, 7.2f); int n = Mathf.RoundToInt(rg * 2f / 1.9f), m0 = r.Next(6);
            Vector3 truoc = Vector3.zero; Color tong = Color.black;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, o = Mathf.Lerp(-rg, rg, u); Vector3 p = d.Diem(s, o, cao - 4f * u * (1f - u) * 1.0f);
                if (i > 0) { Vector3 v = p - truoc; Hop(q.son, (p + truoc) * .5f, v * .5f, Vector3.up * .012f, d.ToiDuong(s) * .012f, new Color(.06f, .06f, .06f)); }
                truoc = p; if (i == 0 || i == n) continue;
                Color m = MauLong[(m0 + i) % MauLong.Length]; tong += m;
                Long(q.neon, p - Vector3.up * .36f, .23f, m);
            }
            foreach (int h in new[] { -1, 1 }) Hop(q.son, d.Diem(s, h * rg, cao * .5f), d.PhaiDuong(s) * .05f, Vector3.up * cao * .5f, d.ToiDuong(s) * .05f, new Color(.35f, .2f, .16f));
            tong /= n - 1;
            foreach (int h in new[] { -1, 1 }) den.Add(new Den { s = s, p = d.Diem(s, h * rg * .45f, cao - 1.3f), tam = 15f, mau = (h > 0 ? MauLong[m0] : MauLong[(m0 + 3) % 6]) * 2.2f + tong * 2.2f });
        }

        void Cong(float s)
        {
            var q = Lay(s); float rg = d.Rong(s) + 1.3f; Vector3 t = d.ToiDuong(s);
            Vector3 P(float o, float y) => d.Diem(s, o, y);
            for (int lop = 0; lop < 2; lop++)
            {
                float g = lop * .42f; Color m = lop == 0 ? new Color(.10f, .78f, 1f) : new Color(1f, .16f, .62f);
                Vector3[] v = { P(-rg + g, .1f), P(-rg + g, 5.4f - g), P(-rg + 1.5f + g * .6f, 7f - g), P(rg - 1.5f - g * .6f, 7f - g), P(rg - g, 5.4f - g), P(rg - g, .1f) };
                for (int i = 1; i < v.Length; i++) { Vector3 c = v[i] - v[i - 1], n = Vector3.Cross(t, c).normalized; Hop(q.neon, (v[i] + v[i - 1]) * .5f - t * .12f, c * .5f, n * .045f, t * .045f, m); Hop(q.son, (v[i] + v[i - 1]) * .5f, c * .5f, n * .1f, t * .07f, new Color(.07f, .07f, .09f)); }
                foreach (int h in new[] { -1, 1 }) den.Add(new Den { s = s, p = P(h * (rg - 1f), lop == 0 ? 2.4f : 5.6f) - t * .6f, tam = 15f, mau = m * 5.5f });
            }
        }

        static void Long(Goi g, Vector3 p, float bk, Color m)
        {
            const int n = 8; float[] y = { .30f, .17f, -.17f, -.30f }, x = { .45f, 1f, 1f, .45f }; int k0 = g.v.Count;
            for (int i = 0; i < 4; i++) for (int j = 0; j < n; j++) { float a = j * Mathf.PI * 2f / n; Vector3 h = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); g.v.Add(p + h * (bk * x[i]) + Vector3.up * y[i]); g.n.Add(h); g.c.Add(i is 1 or 2 ? m : m * .55f); }
            for (int i = 0; i < 3; i++) for (int j = 0; j < n; j++) { int a = k0 + i * n + j, b = k0 + i * n + (j + 1) % n; g.t.Add(a); g.t.Add(b); g.t.Add(a + n); g.t.Add(b); g.t.Add(b + n); g.t.Add(a + n); }
        }

        /// <summary>Khối hộp từ tâm và ba nửa cạnh.</summary>
        static void Hop(Goi g, Vector3 p, Vector3 a, Vector3 b, Vector3 c, Color m)
        {
            void Mat(Vector3 n, Vector3 u, Vector3 v)
            {
                if (Vector3.Dot(Vector3.Cross(u, v), n) < 0f) { var x = u; u = v; v = x; }
                int k = g.v.Count; g.v.Add(p + n - u - v); g.v.Add(p + n + u - v); g.v.Add(p + n + u + v); g.v.Add(p + n - u + v);
                for (int i = 0; i < 4; i++) { g.n.Add(n.normalized); g.c.Add(m); }
                g.t.Add(k); g.t.Add(k + 2); g.t.Add(k + 1); g.t.Add(k); g.t.Add(k + 3); g.t.Add(k + 2);
            }
            Mat(a, b, c); Mat(-a, b, c); Mat(b, a, c); Mat(-b, a, c); Mat(c, a, b); Mat(-c, a, b);
        }

        static void Luoi(Transform cha, Goi q, Material mt)
        {
            if (q.v.Count == 0) return;
            Mesh m = new Mesh { name = "den", indexFormat = q.v.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(q.v); m.SetNormals(q.n); m.SetColors(q.c); m.SetUVs(0, new Vector2[q.v.Count]); m.SetTriangles(q.t, 0); m.RecalculateBounds(); m.UploadMeshData(true);
            GameObject g = new GameObject(mt.name); g.transform.SetParent(cha, false); g.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mt; r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---------- mỗi khung ----------
        public void Mo() { gan.Clear(); qv.Clear(); qc.Clear(); qu.Clear(); qt.Clear(); }
        /// <summary>Thêm đèn của xe cộ cho khung này.</summary>
        public void ThemXe(Vector3 p, Color mau, float tam, float quang, Vector3 mat)
        {
            gan.Add(((p - mat).magnitude, new Den { p = p, mau = mau, tam = tam, quang = quang }));
        }
        public void Ve(float S, float dem, Camera cam, Vector3 pha, Vector3 huongPha, bool batPha)
        {
            bool h = dem > .01f; if (cha.gameObject.activeSelf != h) cha.gameObject.SetActive(h);
            if (!h) { Shader.SetGlobalFloat(IdSo, 0); return; }
            if (!daDung) Dung();
            foreach (var (k, g) in cum) { bool b = (k + 1) * Khuc > S - 60f && k * Khuc < S + 900f; if (g.activeSelf != b) g.SetActive(b); }
            Vector3 mat = cam.transform.position, ph = cam.transform.right, len = cam.transform.up;
            int a = TimTu(S - 45f);
            for (int i = a; i < den.Count && den[i].s < S + 800f; i++)
            {
                Den q = den[i];
                if (q.quang > 0f && i - a < 110) Quang(q.p, ph, len, q.quang, q.mau, .05f * dem);
                float x = q.s - S; if (x < Xa) gan.Add((Mathf.Abs(x) < 30f ? Mathf.Abs(x) : x + 20f, q));
            }
            gan.Sort((x, y) => x.xa.CompareTo(y.xa));
            int n = Mathf.Min(Nhieu, gan.Count); float bien = gan.Count > Nhieu ? gan[n - 1].xa : Xa;
            for (int i = 0; i < n; i++)
            {
                Den q = gan[i].d; float mo = dem * Mathf.Clamp01((bien - gan[i].xa) / (bien * .25f));      // ngọn xa nhất mờ dần, khỏi bật tắt cái rụp
                aP[i] = new Vector4(q.p.x, q.p.y, q.p.z, 1f / (q.tam * q.tam)); aM[i] = new Vector4(q.mau.r * mo, q.mau.g * mo, q.mau.b * mo, q.roi ? 1f : 0f);
            }
            foreach (var (_, q) in gan) if (q.s == 0f && q.quang > 0f) Quang(q.p, ph, len, q.quang, q.mau, .05f * dem);
            Shader.SetGlobalVectorArray(IdP, aP); Shader.SetGlobalVectorArray(IdM, aM); Shader.SetGlobalFloat(IdSo, n);
            Shader.SetGlobalVector(IdPhaP, new Vector4(pha.x, pha.y, pha.z, batPha ? 6.5f * dem : 0f)); Shader.SetGlobalVector(IdPhaH, huongPha.normalized);
            quang.Clear(); quang.SetVertices(qv); quang.SetColors(qc); quang.SetUVs(0, qu); quang.SetTriangles(qt, 0); quang.bounds = new Bounds(mat, Vector3.one * 2000f);
        }
        int TimTu(float s) { int a = 0, b = den.Count; while (a < b) { int m = (a + b) / 2; if (den[m].s < s) a = m + 1; else b = m; } return a; }
        void Quang(Vector3 p, Vector3 ph, Vector3 len, float bk, Color m, float a)
        {
            for (int lop = 0; lop < 2; lop++)                      // một quầng rộng mờ, một nhân nhỏ sáng
            {
                float x = lop == 0 ? bk * 1.25f : bk * .4f; int k = qv.Count; float to = Mathf.Max(m.r, Mathf.Max(m.g, m.b)); Color c = m / Mathf.Max(to, .01f); c.a = lop == 0 ? a : a * 4f;
                qv.Add(p - ph * x - len * x); qv.Add(p + ph * x - len * x); qv.Add(p + ph * x + len * x); qv.Add(p - ph * x + len * x);
                qu.Add(new Vector2(0, 0)); qu.Add(new Vector2(1, 0)); qu.Add(new Vector2(1, 1)); qu.Add(new Vector2(0, 1));
                for (int i = 0; i < 4; i++) qc.Add(c);
                qt.Add(k); qt.Add(k + 1); qt.Add(k + 2); qt.Add(k); qt.Add(k + 2); qt.Add(k + 3);
            }
        }
    }

    public partial class TroChoi
    {
        DemPho demPho;
        void CapNhatDem()
        {
            float dem = thoiTiet.Dem; Vector3 mat = mayQuay.transform.position;
            demPho.Mo();
            if (dem > .01f)
                foreach (Vat f in xe)
                {
                    float x = f.s - S;
                    if (f.bo || x < -40f || x > 210f || f.vai is not (Vai.Xe or Vai.BaoThu)) continue;
                    bool nguoc = f.v < 0; Vector3 p = d.Diem(f.s - .25f, f.o, f.k.nuaRong > .6f ? .8f : .95f);
                    if (nguoc) demPho.ThemXe(p, new Color(1f, .90f, .72f) * 5f, 15f, .75f, mat); else demPho.ThemXe(p, new Color(1f, .08f, .04f) * (f.phanh > 0 ? 3.4f : 2.4f), f.phanh > 0 ? 7f : 6f, f.phanh > 0 ? .5f : .34f, mat);
                }
            bool lai = !DangBo; Vector3 truoc = lai ? Toi : xeHuongToi;
            demPho.Ve(S, dem, mayQuay, (lai ? viTri : pXe) + Vector3.up * .95f + truoc * .75f, truoc + Vector3.down * .10f, lai);
        }
        Vector3 xeHuongToi => new Vector3(Mathf.Sin(xeHuong * Mathf.Deg2Rad), 0f, Mathf.Cos(xeHuong * Mathf.Deg2Rad));
    }
}
