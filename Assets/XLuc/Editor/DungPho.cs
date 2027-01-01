using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace XLuc.CaiDat
{
    /// <summary>
    /// Đoạn Phú Đa lên trung tâm Huế, tỷ lệ 1:1. Tim đường, đường nhánh, sông ruộng và vị trí từng căn nhà lấy từ
    /// OpenStreetMap và Overture (tệp DuLieu/hue.bytes); mặt tiền, số tầng và bảng hiệu là dựng phỏng, không phải nhà thật nào.
    /// Kết quả cắt thành khúc 200 m ghi vào StreamingAssets/khuc, lúc chơi NapKhuc nạp dần.
    /// </summary>
    public static partial class DungCanh
    {
        const float DauNoi = NapKhuc.Dau;
        static float DauTT, CuoiTT;
        const string ThuMucKhuc = "Assets/StreamingAssets/khuc";

        // ---------- dữ liệu bản đồ ----------
        class NhaThat { public Vector3 p, u, m; public float hx, hz, s, d; public int kieu; }
        class Nhanh { public float nua; public bool cau, mot; public Vector3[] p; }
        static NhaThat[] nhaThat;
        static Nhanh[] nhanh;
        static int nx, nz;
        static float gx, gz, oc;
        static byte[] nuocO, datO, nhaO;
        static float[] nuocMem;
        static bool[] chan;            // ô có nhà hay có đường, khỏi trồng cây lên

        class Gop
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>(), u1 = new List<Vector2>();
            public readonly List<Color> c = new List<Color>();
            public readonly List<int> t = new List<int>();
        }
        class VlPho { public Material m; public bool bong; public int so; }
        static Dictionary<(string, int), Gop> gop;
        static Dictionary<string, VlPho> vlPho;
        static List<Material> dsVl;
        static int khuc;
        static bool chiTiet;           // đồ nhỏ, ở xa thì khỏi vẽ
        static Duong du;
        static System.Random rd;

        static float R(float a, float b) => a + (b - a) * (float)rd.NextDouble();
        static bool May(float p) => rd.NextDouble() < p;
        static int SoKhuc => Mathf.CeilToInt((CuoiTT + 60 - DauNoi) / NapKhuc.Dai);
        static void Khuc(float s) => khuc = Mathf.Clamp(Mathf.FloorToInt((s - DauNoi) / NapKhuc.Dai), 0, SoKhuc - 1);
        static Gop G(string vl)
        {
            (string, int) k = (chiTiet && khuc >= 0 ? vl + "|" : vl, khuc);
            if (!gop.TryGetValue(k, out Gop g)) gop[k] = g = new Gop();
            return g;
        }

        /// <summary>Tứ giác nhìn từ mặt trước: a trái dưới, b phải dưới, c phải trên, d trái trên.</summary>
        static void Tu(string vl, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color mau, Rect uv)
        {
            Gop g = G(vl);
            Vector3 n = Vector3.Cross(d - a, b - a).normalized;
            int k = g.v.Count;
            g.v.Add(a); g.v.Add(b); g.v.Add(c); g.v.Add(d);
            for (int i = 0; i < 4; i++) { g.n.Add(n); g.c.Add(mau); g.u1.Add(Vector2.zero); }
            g.uv.Add(new Vector2(uv.xMin, uv.yMin)); g.uv.Add(new Vector2(uv.xMax, uv.yMin)); g.uv.Add(new Vector2(uv.xMax, uv.yMax)); g.uv.Add(new Vector2(uv.xMin, uv.yMax));
            g.t.Add(k); g.t.Add(k + 3); g.t.Add(k + 2); g.t.Add(k); g.t.Add(k + 2); g.t.Add(k + 1);
        }
        static readonly Rect Mot = new Rect(0, 0, 1, 1);

        /// <summary>Hộp: góc trái trước dưới p (nhìn từ trước), phải r, sâu z, lên y.</summary>
        static void Hop(string vl, Vector3 p, Vector3 r, Vector3 y, Vector3 z, Color m, bool truoc = true, bool noc = true, float lap = 0)
        {
            Rect U(Vector3 a, Vector3 b) => lap > 0 ? new Rect(0, 0, a.magnitude / lap, b.magnitude / lap) : Mot;
            if (truoc) Tu(vl, p, p + r, p + r + y, p + y, m, U(r, y));
            Tu(vl, p + r, p + r + z, p + r + z + y, p + r + y, m, U(z, y));
            Tu(vl, p + z, p, p + y, p + z + y, m, U(z, y));
            Tu(vl, p + r + z, p + z, p + z + y, p + r + z + y, m, U(r, y));
            if (noc) Tu(vl, p + y, p + y + r, p + y + r + z, p + y + z, m, U(r, z));
        }

        /// <summary>Thanh vuông nối hai điểm.</summary>
        static void Thanh(string vl, Vector3 a, Vector3 b, float day, Color m, float cao = 0)
        {
            Vector3 f = b - a, r = Vector3.Cross(Vector3.up, f);
            if (r.sqrMagnitude < 1e-4f) r = Vector3.right;
            r = r.normalized * day;
            Vector3 u = Vector3.Cross(f, r).normalized * (cao > 0 ? cao : day);
            Hop(vl, a - r * .5f - u * .5f, r, u, f, m);
            Tu(vl, a + r * .5f - u * .5f, a - r * .5f - u * .5f, a - r * .5f + u * .5f, a + r * .5f + u * .5f, m, Mot);
        }

        static void Cay(string vl, Vector3 p, float rong, float cao, Color m, bool co = false)
        {
            Gop g = G(vl);
            float a = R(0, Mathf.PI), pha = R(-6f, 6f);
            for (int i = 0; i < 2; i++)
            {
                Vector3 r = new Vector3(Mathf.Cos(a + i * Mathf.PI / 2), 0, Mathf.Sin(a + i * Mathf.PI / 2)) * rong * .5f, n = Vector3.Cross(Vector3.up, r).normalized;
                int k = g.v.Count;
                g.v.Add(p - r + Vector3.up * cao); g.v.Add(p + r + Vector3.up * cao); g.v.Add(p - r); g.v.Add(p + r);
                g.uv.Add(new Vector2(0, 1)); g.uv.Add(new Vector2(1, 1)); g.uv.Add(new Vector2(0, 0)); g.uv.Add(new Vector2(1, 0));
                for (int j = 0; j < 4; j++) { g.n.Add(n); g.c.Add(m); g.u1.Add(new Vector2(j < 2 ? (co ? .58f : .99f) : -.03f, pha)); }
                foreach (int q in new[] { 0, 1, 2, 2, 1, 3 }) g.t.Add(k + q);
            }
        }

        // ---------- hệ toạ độ dọc đường ----------
        static float Mep(float s) => s > DauTT - 30 ? Mathf.Lerp(du.Rong(s) + .95f, 5.5f, Mathf.InverseLerp(DauTT - 30, DauTT, s)) : du.Rong(s) + .95f;
        static Vector3 D(float s, float o, float cao = 0) => du.Diem(s, o, cao);
        static Vector3 MatDuong(float s, float o) => du.Diem(s, o, Duong.Khum(o));
        static Vector3 Toi(float s) { float h = du.Huong(s) * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(h), 0, Mathf.Cos(h)); }
        static Vector3 Phai(float s) { Vector3 f = Toi(s); return new Vector3(f.z, 0, -f.x); }
        static Vector3 Dat(Vector3 p, float y) { p.y = y; return p; }
        static bool GanNga(float s, float them) { foreach (float j in du.Nga) if (Mathf.Abs(s - j) < them) return true; return false; }
        static bool Pho(float s) => du.Rong(s) > 6.4f || s > 24900;
        static float Dam(Vector3 p) => O(nhaO, p);                 // số nhà trong vòng 50 m
        static float O(byte[] a, Vector3 p) { int i = Mathf.FloorToInt((p.x - gx) / oc), j = Mathf.FloorToInt((p.z - gz) / oc); return i < 0 || j < 0 || i >= nx || j >= nz ? 0 : a[j * nx + i]; }
        static float Nuoc(Vector3 p)
        {
            float x = (p.x - gx) / oc - .5f, z = (p.z - gz) / oc - .5f;
            int i = Mathf.Clamp((int)x, 0, nx - 2), j = Mathf.Clamp((int)z, 0, nz - 2);
            float u = Mathf.Clamp01(x - i), v = Mathf.Clamp01(z - j);
            return Mathf.Lerp(Mathf.Lerp(nuocMem[j * nx + i], nuocMem[j * nx + i + 1], u), Mathf.Lerp(nuocMem[(j + 1) * nx + i], nuocMem[(j + 1) * nx + i + 1], u), v);
        }
        const float ChanO = 4f;
        static int cnx;
        static void Chan(Vector3 p, float r)
        {
            int k = Mathf.CeilToInt(r / ChanO), ci = (int)((p.x - gx) / ChanO), cj = (int)((p.z - gz) / ChanO);
            for (int j = -k; j <= k; j++) for (int i = -k; i <= k; i++) { int q = (cj + j) * cnx + ci + i; if (q >= 0 && q < chan.Length && i * i + j * j <= (r / ChanO + .7f) * (r / ChanO + .7f)) chan[q] = true; }
        }
        static bool BiChan(Vector3 p) { int q = (int)((p.z - gz) / ChanO) * cnx + (int)((p.x - gx) / ChanO); return q < 0 || q >= chan.Length || chan[q]; }

        static void DocHue()
        {
            using (BinaryReader r = new BinaryReader(File.OpenRead(Goc + "/DuLieu/hue.bytes")))
            {
                if (r.ReadInt32() != 0x48554532) throw new Exception("Tệp hue.bytes hỏng");
                Vector3 doi = du.Doi;
                nhanh = new Nhanh[r.ReadInt32()];
                for (int i = 0; i < nhanh.Length; i++)
                {
                    Nhanh a = nhanh[i] = new Nhanh { nua = r.ReadSingle() };
                    int co = r.ReadInt32(); a.cau = (co & 1) != 0; a.mot = (co & 2) != 0;
                    a.p = new Vector3[r.ReadInt32()];
                    for (int k = 0; k < a.p.Length; k++) a.p[k] = new Vector3(r.ReadSingle(), 0, r.ReadSingle()) + doi;
                }
                nx = r.ReadInt32(); nz = r.ReadInt32(); gx = r.ReadSingle() + doi.x; gz = r.ReadSingle() + doi.z; oc = r.ReadSingle();
                nuocO = r.ReadBytes(nx * nz); datO = r.ReadBytes(nx * nz); nhaO = r.ReadBytes(nx * nz);
                nhaThat = new NhaThat[r.ReadInt32()];
                for (int i = 0; i < nhaThat.Length; i++)
                {
                    NhaThat a = nhaThat[i] = new NhaThat { p = new Vector3(r.ReadSingle(), 0, r.ReadSingle()) + doi, u = new Vector3(r.ReadSingle(), 0, r.ReadSingle()), hx = r.ReadSingle(), hz = r.ReadSingle(), s = r.ReadSingle(), d = r.ReadSingle(), m = new Vector3(r.ReadSingle(), 0, r.ReadSingle()) };
                    a.kieu = r.ReadInt32();
                }
            }
            // đường đắp qua mương, qua ruộng nước: dưới chân đường là đất chứ không phải nước, trừ chỗ có cầu
            void Lap(Vector3 p, float q) { int k = Mathf.CeilToInt(q / oc), ci = (int)((p.x - gx) / oc), cj = (int)((p.z - gz) / oc); for (int j = -k; j <= k; j++) for (int i = -k; i <= k; i++) { int a = ci + i, b = cj + j; if (a >= 0 && b >= 0 && a < nx && b < nz) nuocO[b * nx + a] = 0; } }
            for (float s = DauNoi - 40; s < CuoiTT + 60; s += 4) if (!TrenCauLon(s)) Lap(D(s, 0), Mep(s) + du.Tach(s) + 6);
            foreach (Nhanh a in nhanh) if (!a.cau) for (int i = 1; i < a.p.Length; i++) { float l = (a.p[i] - a.p[i - 1]).magnitude; for (float u = 0; u <= l; u += 5) Lap(Vector3.Lerp(a.p[i - 1], a.p[i], u / l), a.nua + 1); }
            nuocMem = new float[nx * nz];
            for (int j = 1; j < nz - 1; j++) for (int i = 1; i < nx - 1; i++) { int t = 0; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) t += nuocO[(j + b) * nx + i + a] * (a == 0 && b == 0 ? 3 : 1); nuocMem[j * nx + i] = t / 11f; }
            cnx = Mathf.CeilToInt(nx * oc / ChanO);
            chan = new bool[cnx * Mathf.CeilToInt(nz * oc / ChanO)];
            for (float s = DauNoi - 40; s < CuoiTT + 60; s += 3) Chan(D(s, 0), Mep(s) + du.Tach(s) + 1);
            foreach (Nhanh a in nhanh) for (int i = 1; i < a.p.Length; i++) { float l = (a.p[i] - a.p[i - 1]).magnitude; for (float u = 0; u <= l; u += 4) Chan(Vector3.Lerp(a.p[i - 1], a.p[i], u / l), a.nua + 1); }
            foreach (NhaThat a in nhaThat) { Vector3 w = new Vector3(-a.u.z, 0, a.u.x); for (float i = -a.hx; i <= a.hx; i += 3) for (float j = -a.hz; j <= a.hz; j += 3) Chan(a.p + a.u * i + w * j, 1.5f); }
        }
        static bool TrenCauLon(float s) { float[] c = du.Cau2; for (int i = 0; i + 1 < c.Length; i += 2) if (c[i + 1] - c[i] > 7 && s > c[i] - 1 && s < c[i + 1] + 1) return true; return false; }

        // ---------- cả tuyến ----------
        static void DungPho(VatLieu[] vl, Material[] mats, TroChoi tc, NapKhuc nap)
        {
            du = new Duong(tc.duongJson.text);
            rd = new System.Random(2027);
            float[] c2 = du.Cau2;
            DauTT = c2[c2.Length - 2]; CuoiTT = c2[c2.Length - 1];
            gop = new Dictionary<(string, int), Gop>();
            vlPho = new Dictionary<string, VlPho>();
            dsVl = new List<Material>();
            chiTiet = false;
            void Nhan(string ten, Material m, bool bong) { vlPho[ten] = new VlPho { m = m, bong = bong, so = dsVl.Count }; dsVl.Add(m); }
            Material Co(string anh, string loai = null) => mats[Array.FindIndex(vl, v => v.anh == anh && (loai == null || v.loai == loai))];
            Nhan("nhua", mats[0], false); Nhan("vach", mats[1], false); Nhan("vang", Co("ve2"), false);
            foreach (string m in new[] { "m1", "m2", "m3", "m4", "m5", "m6", "m7", "m8" }) Nhan(m, Co(m), true);
            Nhan("ton", Co("ve27"), true); Nhan("ngoi", Co("ve29"), true); Nhan("betong", Co("ve3"), true);
            Nhan("bang", Co("cb", "la"), true); Nhan("dua", Co("ck", "la"), true); Nhan("phuong", Co("c3", "la"), true);
            Nhan("chuoi", Co("c2", "la"), true); Nhan("bui", Co("ve22", "la"), true); Nhan("co", Co("ve81", "la"), false);
            Nhan("co_do", Co("ve36", "co"), true);
            void Moi(string ten, VatLieu v, bool bong = true, float sang = 0)
            {
                v.r = v.g = v.b = 1;
                Material m = TaoVatLieu(v, "Pho_" + ten);
                if (sang > 0) m.SetFloat("_Sang", sang);
                Luu(m, "Pho_" + ten + ".mat");
                Nhan(ten, m, bong);
            }
            Moi("bienhieu", new VatLieu { loai = "thuong", anh = "bienhieu", nham = .55f, hai = true }, true, .10f);
            Moi("bienduong", new VatLieu { loai = "thuong", anh = "bienduong", nham = .5f, hai = true }, true, .08f);
            Moi("caotang", new VatLieu { loai = "thuong", anh = "caotang", nham = .55f });
            Moi("tuong", new VatLieu { loai = "thuong", nham = .88f });
            Moi("son", new VatLieu { loai = "thuong", nham = .45f });
            Moi("vanha", new VatLieu { loai = "thuong", nham = .8f }, false);
            Moi("nen", new VatLieu { loai = "dat", nham = 1f, hai = true }, false);
            DocHue();

            MatDat();
            MatNhua();
            DuongNhanh();
            NhaCua();
            CayCoi();
            CotDien();
            DenDuongPho();
            foreach (float j in du.Nga) NgaTu(j, tc);
            for (int i = 0; i + 3 < c2.Length; i += 2) CauNho(c2[i], c2[i + 1]);
            VongXoay(du.VongXoay);
            CauTruongTien();
            Bien();
            GhiKhuc();
            nap.soKhuc = SoKhuc;
            nap.vatLieu = dsVl.ToArray();
        }

        static void GhiKhuc()
        {
            if (Directory.Exists(ThuMucKhuc)) Directory.Delete(ThuMucKhuc, true);
            Directory.CreateDirectory(ThuMucKhuc);
            long dinh = 0, byt = 0; int nhieuNhat = 0;
            foreach (IGrouping<int, KeyValuePair<(string, int), Gop>> nhom in gop.Where(k => k.Value.t.Count > 0).GroupBy(k => k.Key.Item2))
            {
                Vector3 goc = nhom.Key < 0 ? Vector3.zero : Dat(D(DauNoi + (nhom.Key + .5f) * NapKhuc.Dai, 0), 0);
                string f = $"{ThuMucKhuc}/{(nhom.Key < 0 ? "nen" : $"k{nhom.Key:000}")}.bin";
                int cong = 0;
                using (DeflateStream z = new DeflateStream(File.Create(f), System.IO.Compression.CompressionLevel.Optimal))
                using (BinaryWriter w = new BinaryWriter(new BufferedStream(z, 1 << 16)))
                {
                    w.Write(goc.x); w.Write(goc.z);
                    w.Write(nhom.Count());
                    // mặt đường, đất nạp trước, đồ nhỏ nạp sau
                    foreach (KeyValuePair<(string, int), Gop> k in nhom.OrderBy(k => k.Key.Item1.EndsWith("|") ? 99 : k.Key.Item1 == "nen" ? 0 : k.Key.Item1 == "nhua" ? 1 : 5))
                    {
                        Gop g = k.Value;
                        string ten = k.Key.Item1.TrimEnd('|');
                        bool ct = k.Key.Item1.EndsWith("|");
                        w.Write((byte)vlPho[ten].so); w.Write((byte)((vlPho[ten].bong ? 1 : 0) | (ct ? 2 : 0)));
                        w.Write(g.v.Count); w.Write(g.t.Count);
                        Vector3 a = g.v[0], b = a;
                        foreach (Vector3 p in g.v) { a = Vector3.Min(a, p); b = Vector3.Max(b, p); }
                        Vector3 tam = (a + b) / 2 - goc, co = b - a + Vector3.one * .6f;
                        w.Write(tam.x); w.Write(tam.y); w.Write(tam.z); w.Write(co.x); w.Write(co.y); w.Write(co.z);
                        for (int i = 0; i < g.v.Count; i++)
                        {
                            Vector3 p = g.v[i] - goc, n = g.n[i];
                            w.Write(p.x); w.Write(p.y); w.Write(p.z);
                            w.Write((sbyte)Mathf.RoundToInt(n.x * 127)); w.Write((sbyte)Mathf.RoundToInt(n.y * 127)); w.Write((sbyte)Mathf.RoundToInt(n.z * 127)); w.Write((sbyte)0);
                            Color32 c = g.c[i];
                            w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a);
                            w.Write(g.uv[i].x); w.Write(g.uv[i].y);
                            w.Write(Mathf.FloatToHalf(g.u1[i].x)); w.Write(Mathf.FloatToHalf(g.u1[i].y));
                        }
                        if (g.v.Count > 65535) foreach (int i in g.t) w.Write(i); else foreach (int i in g.t) w.Write((ushort)i);
                        cong += g.v.Count;
                    }
                }
                dinh += cong; byt += new FileInfo(f).Length; nhieuNhat = Mathf.Max(nhieuNhat, cong);
            }
            Debug.Log($"XLuc: ghi {SoKhuc} khúc đường, {dinh / 1000} nghìn đỉnh, khúc nặng nhất {nhieuNhat / 1000} nghìn, {byt / 1048576} MB");
            gop = null;
        }

        // ---------- đất ----------
        static Color MauDat(Vector3 p, float d)
        {
            float n1 = Mathf.PerlinNoise(p.x * .013f + 90, p.z * .013f + 70), dam = Dam(p), loai = O(datO, p);
            Color co = Color.Lerp(new Color(.52f, .60f, .27f), new Color(.66f, .65f, .36f), n1), cat = new Color(.82f, .74f, .58f), pho = new Color(.62f, .57f, .50f);
            Color c = co;
            if (loai == 2) c = Color.Lerp(co, new Color(.34f, .46f, .22f), .6f);
            else if (loai == 6) c = Color.Lerp(co, cat, .55f);
            else if (dam < 4)
            {
                // ruộng: từng thửa một màu, đầu năm thửa xanh mạ, thửa đổ nước, thửa còn gốc rạ
                float a = p.x * .94f + p.z * .34f, b = -p.x * .34f + p.z * .94f;
                float h = Mathf.Repeat(Mathf.Sin(Mathf.Floor(a / 74f) * 12.99f + Mathf.Floor(b / 38f) * 78.2f) * 43758.5f, 1f);
                Color r = h < .5f ? new Color(.44f, .66f, .22f) : h < .72f ? new Color(.58f, .70f, .27f) : h < .9f ? new Color(.74f, .68f, .38f) : new Color(.48f, .42f, .31f);
                c = Color.Lerp(r, co, n1 * .35f);
            }
            c = Color.Lerp(c, Color.Lerp(cat, pho, Mathf.Clamp01(dam / 40f)), Mathf.Clamp01((dam - 4) / 22f) * .8f);
            if (d < 15) c = Color.Lerp(new Color(.80f, .71f, .55f), c, Mathf.Clamp01((d - 9f) / 6f));
            c.a = 1;
            return c;
        }

        static void MatDat()
        {
            // khoảng cách tới tim đường và khúc nào, tính sẵn cho từng ô 40 m rồi tính kỹ ở ô gần
            Vector3 old0 = new Vector3(-424, 0, -298) + du.Doi, old1 = new Vector3(760, 0, 3078) + du.Doi;
            bool Cu(Vector3 p) => p.x > old0.x && p.x < old1.x && p.z > old0.z && p.z < old1.z;
            int nc = Mathf.FloorToInt((CuoiTT + 60 - DauNoi) / 8f);
            Vector3[] tim = new Vector3[nc];
            for (int i = 0; i < nc; i++) tim[i] = Dat(D(DauNoi + i * 8, 0), 0);
            void Luoi(float o, float trong, float ngoai, float y, float yNuoc, bool xa)
            {
                // ô nào gần đường thì nhận, nhớ luôn khúc gần nhất
                Dictionary<(int, int), (float, int)> ds = new Dictionary<(int, int), (float, int)>();
                int k = Mathf.CeilToInt(ngoai / o), nhay = Mathf.Max(1, (int)(o / 10f));
                for (int q = 0; q < nc; q += nhay)
                {
                    int ci = Mathf.FloorToInt(tim[q].x / o), cj = Mathf.FloorToInt(tim[q].z / o);
                    for (int j = -k; j <= k; j++)
                        for (int i = -k; i <= k; i++)
                        {
                            float dx = (ci + i + .5f) * o - tim[q].x, dz = (cj + j + .5f) * o - tim[q].z, e = dx * dx + dz * dz;
                            if (e > ngoai * ngoai) continue;
                            (int, int) key = (ci + i, cj + j);
                            if (!ds.TryGetValue(key, out (float, int) v) || e < v.Item1) ds[key] = (e, q);
                        }
                }
                float Cao(Vector3 p) { float w = Nuoc(p); return Mathf.Lerp(y + (Mathf.PerlinNoise(p.x * .021f + 99, p.z * .021f + 94) - .5f) * .16f, yNuoc, Mathf.SmoothStep(0, 1, w * 1.15f)); }
                foreach (KeyValuePair<(int, int), (float, int)> c in ds)
                {
                    float d = Mathf.Sqrt(c.Value.Item1);
                    Vector3 a = new Vector3(c.Key.Item1 * o, 0, c.Key.Item2 * o);
                    if (d < trong || Cu(a + new Vector3(o / 2, 0, o / 2))) continue;
                    if (xa) khuc = -1; else Khuc(DauNoi + c.Value.Item2 * 8);
                    Gop g = G("nen");
                    int i0 = g.v.Count;
                    for (int q = 0; q < 4; q++)
                    {
                        Vector3 p = a + new Vector3(q == 1 || q == 2 ? o : 0, 0, q >= 2 ? o : 0);
                        p.y = Cao(p);
                        float ex = Mathf.Min(o, 8f);
                        Vector3 n = new Vector3(Cao(p - Vector3.right * ex) - Cao(p + Vector3.right * ex), 2 * ex, Cao(p - Vector3.forward * ex) - Cao(p + Vector3.forward * ex)).normalized;
                        g.v.Add(p); g.n.Add(n); g.uv.Add(Vector2.one * .5f); g.u1.Add(Vector2.zero);
                        g.c.Add(Nuoc(p) > .5f ? new Color(.42f, .36f, .27f) : MauDat(p, d));
                    }
                    foreach (int q in new[] { 0, 3, 2, 0, 2, 1 }) g.t.Add(i0 + q);
                }
            }
            Luoi(10, 0, 130, 1.36f, -1.6f, false);
            Luoi(30, 112, 640, 1.22f, -1.8f, false);
            Luoi(120, 560, 2600, .75f, -2.2f, true);
        }

        // ---------- mặt đường, vạch, lề ----------
        static bool[][] hoLe;            // chỗ đường nhánh đâm ra thì vỉa hè phải hở
        static bool Ho(float s, int h) { int i = Mathf.Clamp(Mathf.RoundToInt((s - DauNoi) / 4f), 0, hoLe[0].Length - 1); return hoLe[h > 0 ? 0 : 1][i]; }

        static void TimHoLe()
        {
            int n = Mathf.CeilToInt((CuoiTT + 80 - DauNoi) / 4f);
            hoLe = new[] { new bool[n], new bool[n] };
            Dictionary<(int, int), List<int>> o = new Dictionary<(int, int), List<int>>();
            for (int i = 0; i < n; i++) for (int h = 0; h < 2; h++)
            {
                float s = DauNoi + i * 4 + 2;
                Vector3 p = D(s, (h == 0 ? 1 : -1) * (Mep(s) + 2.5f));
                (int, int) k = ((int)Mathf.Floor(p.x / 20), (int)Mathf.Floor(p.z / 20));
                if (!o.TryGetValue(k, out List<int> l)) o[k] = l = new List<int>();
                l.Add(i * 2 + h);
            }
            foreach (Nhanh a in nhanh)
                for (int i = 1; i < a.p.Length; i++)
                {
                    Vector3 f = a.p[i] - a.p[i - 1]; float l = f.magnitude; if (l < .1f) continue; f /= l;
                    for (float u = 0; u <= l; u += 1.5f)
                    {
                        Vector3 p = a.p[i - 1] + f * u;
                        int ci = (int)Mathf.Floor(p.x / 20), cj = (int)Mathf.Floor(p.z / 20);
                        for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) if (o.TryGetValue((ci + x, cj + y), out List<int> ds)) foreach (int k in ds)
                        {
                            float s = DauNoi + k / 2 * 4 + 2;
                            if (Mathf.Abs(Vector3.Dot(f, Toi(s))) > .9f) continue;
                            Vector3 q = D(s, (k % 2 == 0 ? 1 : -1) * (Mep(s) + 2.5f)) - p; q.y = 0;
                            if (q.sqrMagnitude < (a.nua + 1.6f) * (a.nua + 1.6f)) hoLe[k % 2][k / 2] = true;
                        }
                    }
                }
        }

        static void MatNhua()
        {
            TimHoLe();
            float[] cat = { -1, -.84f, -.42f, -.08f, .08f, .42f, .84f, 1 };
            for (float s = DauNoi; s < CuoiTT + 56; s += 4)
            {
                Khuc(s);
                float a = Mep(s), b = Mep(s + 4);
                bool pho = Pho(s) && s < DauTT - 16;
                Gop g = G("nhua");
                int k = g.v.Count;
                for (int i = 0; i < 2; i++)
                    foreach (float u in cat)
                    {
                        float q = s + i * 4, e = i == 0 ? a : b;
                        g.v.Add(MatDuong(q, u * e)); g.n.Add(Vector3.up); g.uv.Add(new Vector2(1 + u, (q % 5260f) / 5.26f)); g.u1.Add(Vector2.zero);
                        g.c.Add(new Color(1, 1, 1, Mathf.Lerp(1, .22f, Mathf.Clamp01(e - 5.6f))));
                    }
                if (s % 5260f > 5255.9f) for (int i = cat.Length; i < cat.Length * 2; i++) g.uv[k + i] += new Vector2(0, 1000);
                for (int i = 0; i < cat.Length - 1; i++)
                    foreach (int q in new[] { i, i + cat.Length, i + 1, i + 1, i + cat.Length, i + cat.Length + 1 }) g.t.Add(k + q);

                float cao = Mathf.Max(D(s, 0).y, D(s + 4, 0).y);
                foreach (int h in new[] { -1, 1 })
                {
                    Vector3 p0 = MatDuong(s, h * a), p1 = MatDuong(s + 4, h * b);
                    if (h < 0) { Vector3 t = p0; p0 = p1; p1 = t; }              // p0 → p1 luôn để mặt ngửa lên
                    if (TrenCauLon(s + 2)) continue;
                    if (cao > 2.3f)
                    {
                        // thành dốc lên cầu: tường bê tông xuống tận đất
                        Color m = new Color(.8f, .77f, .72f);
                        Tu("betong", Dat(p0, .9f), Dat(p1, .9f), p1, p0, m, new Rect(0, 0, 1, (p0.y - .9f) / 3f));
                        LanCan(s, 4, h, .9f, m, "tuong");
                        continue;
                    }
                    Vector3 L(float them, float y) => Dat(D(h > 0 ? s : s + 4, h * ((h > 0 ? a : b) + them)), y);
                    Vector3 P(float them, float y) => Dat(D(h > 0 ? s + 4 : s, h * ((h > 0 ? b : a) + them)), y);
                    bool ho = Ho(s, h > 0 ? 1 : -1);
                    if (pho && !ho)
                    {
                        // bó vỉa và vỉa hè lát gạch
                        float y0 = p0.y + .15f, y1 = p1.y + .15f;
                        Color bo = new Color(.86f, .84f, .80f), via = new Color(.78f, .68f, .60f) * (1 + (Mathf.FloorToInt(s / 4) % 2) * .05f); via.a = 1;
                        Tu("tuong", p1, p0, Dat(p0, y0), Dat(p1, y1), bo, Mot);
                        Tu("tuong", Dat(p1, y1), Dat(p0, y0), L(.22f, y0), P(.22f, y1), bo, Mot);
                        Tu("betong", P(.22f, y1), L(.22f, y0), L(4.6f, y0 + .02f), P(4.6f, y1 + .02f), via, new Rect(0, 0, 2, 2.5f));
                        Tu("tuong", P(4.6f, y1 + .02f), L(4.6f, y0 + .02f), L(5.2f, 1.1f), P(5.2f, 1.1f), bo, Mot);
                    }
                    else
                    {
                        Color m = ho ? new Color(.70f, .63f, .52f) : new Color(.86f, .78f, .62f);
                        Tu("nen", p1, p0, L(3.2f, 1.2f), P(3.2f, 1.2f), m, new Rect(.5f, .5f, 0, 0));
                    }
                }
                if (GanNga(s + 2, 13f)) continue;
                // vạch kẻ
                chiTiet = true;
                void Vach(string m, float oa, float ob, float rong, float dai)
                {
                    Vector3 L(float q, float o) => D(q, o, Duong.Khum(o) + .014f);
                    Tu(m, L(s, oa - rong), L(s, oa + rong), L(s + dai, ob + rong), L(s + dai, ob - rong), Color.white, new Rect(0, 0, 1, dai / 8f));
                }
                Vach("vach", a - .62f, b - .62f, .07f, 4); Vach("vach", -a + .62f, -b + .62f, .07f, 4);
                float ga = du.Giua(s), gb = du.Giua(s + 4);
                bool dut = Mathf.FloorToInt(s / 4) % 2 == 0;
                if (ga <= 0 || gb <= 0) { if (du.Tach(s + 2) > .2f) { } else if (a < 6.1f) { if (dut) Vach("vang", 0, 0, .075f, 3.4f); } else { Vach("vang", -.14f, -.14f, .06f, 4); Vach("vang", .14f, .14f, .06f, 4); if (dut) { Vach("vach", a * .5f, b * .5f, .06f, 2.6f); Vach("vach", -a * .5f, -b * .5f, .06f, 2.6f); } } }
                else if (dut)
                {
                    int lan = a - ga > 9f ? 3 : 2;
                    for (int i = 1; i < lan; i++) foreach (int h in new[] { -1, 1 }) Vach("vach", h * Mathf.Lerp(ga + .3f, a - .9f, i / (float)lan), h * Mathf.Lerp(gb + .3f, b - .9f, i / (float)lan), .06f, 2.6f);
                }
                chiTiet = false;
                if (ga > 0 && gb > 0 && !(Ho(s, 1) && Ho(s, -1))) DaiPhanCach(s, ga, gb);
            }
        }

        static void DaiPhanCach(float s, float ga, float gb)
        {
            Color bo = Mathf.FloorToInt(s / 4) % 2 == 0 ? new Color(.95f, .93f, .88f) : new Color(.86f, .30f, .22f), co = new Color(.44f, .56f, .24f);
            float y = .30f;
            bool dao = du.Tach(s + 2) > .3f;
            foreach (int h in new[] { -1, 1 })
            {
                Vector3 a = MatDuong(s, h * ga), b = MatDuong(s + 4, h * gb), u = Vector3.up * y;
                if (h > 0) { Vector3 t = a; a = b; b = t; }
                Tu("tuong", b, a, a + u, b + u, bo, Mot);
            }
            Vector3 p0 = MatDuong(s, -ga) + Vector3.up * y, p1 = MatDuong(s, ga) + Vector3.up * y, q0 = MatDuong(s + 4, -gb) + Vector3.up * y, q1 = MatDuong(s + 4, gb) + Vector3.up * y;
            Tu("nen", p0, p1, q1, q0, co, new Rect(.5f, .5f, 0, 0));
            if (dao) return;
            chiTiet = true;
            for (float u = .6f; u < 4; u += 1.3f) { Vector3 p = MatDuong(s + u, R(-.25f, .25f)) + Vector3.up * y; if (ga > .7f && May(.6f)) Cay("bui", p, R(1.0f, 1.5f), R(.8f, 1.15f), Mau()); else if (May(.5f)) Cay("co", p, R(.8f, 1.2f), R(.4f, .7f), Color.white); }
            chiTiet = false;
        }

        static void DuongNhanh()
        {
            foreach (Nhanh a in nhanh)
            {
                // chia đều 7 m rồi trải nhựa, chỗ nhập vào đường chính thì nâng cho bằng mép
                List<Vector3> p = new List<Vector3> { a.p[0] };
                for (int i = 1; i < a.p.Length; i++) { float l = (a.p[i] - a.p[i - 1]).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(l / 7f)); for (int k = 1; k <= n; k++) p.Add(Vector3.Lerp(a.p[i - 1], a.p[i], k / (float)n)); }
                if (p.Count < 2) continue;
                float[] sg = new float[p.Count], og = new float[p.Count];
                float gan = 0;
                for (int i = 0; i < p.Count; i++)
                {
                    GanDuong(p[i], out sg[i], out og[i], ref gan);
                    float y = 1.47f, o = Mathf.Abs(og[i]), mep = Mep(sg[i]) + du.Tach(sg[i]), yd = D(sg[i], 0).y;
                    if (o < mep + 28f && yd < 2.6f) y = Mathf.Lerp(yd - .09f, y, Mathf.Clamp01((o - mep) / 26f));
                    if (a.cau && Nuoc(p[i]) > .2f || Nuoc(p[i]) > .6f) y = Mathf.Max(y, 2.3f);
                    p[i] = Dat(p[i], y);
                }
                Vector3 N(int i) { Vector3 f = p[Mathf.Min(i + 1, p.Count - 1)] - p[Mathf.Max(0, i - 1)]; f.y = 0; f.Normalize(); return new Vector3(f.z, 0, -f.x) * a.nua; }
                float doc = 0;
                for (int i = 1; i < p.Count; i++)
                {
                    Vector3 f = p[i] - p[i - 1]; float l = f.magnitude; doc += l;
                    float sm = (sg[i] + sg[i - 1]) * .5f, om = Mathf.Min(Mathf.Abs(og[i]), Mathf.Abs(og[i - 1]));
                    if (sm < DauNoi + 1 && p[i].x < 760 + du.Doi.x) continue;
                    if (om < Mep(sm) + du.Tach(sm) + 1.2f && (Mathf.Abs(Vector3.Dot(f / Mathf.Max(l, .01f), Toi(sm))) > .8f || Mathf.Abs(og[i]) < Mep(sm) - 1 && Mathf.Abs(og[i - 1]) < Mep(sm) - 1)) continue;
                    if (om > 400) continue;
                    Khuc(sm);
                    Gop g = G("nhua"); int k = g.v.Count;
                    for (int q = i - 1; q <= i; q++) { Vector3 n = N(q); for (int c = -1; c <= 1; c++) { g.v.Add(p[q] + n * c + Vector3.up * (c == 0 ? .03f : 0)); g.n.Add(Vector3.up); g.uv.Add(new Vector2(1 + c * .7f, (doc - (q < i ? l : 0)) / 5.26f % 900)); g.u1.Add(Vector2.zero); g.c.Add(a.nua < 2.7f ? new Color(1.0f, .97f, .92f, 0) : new Color(.95f, .95f, .95f, .05f)); } }
                    foreach (int q in new[] { 0, 3, 1, 1, 3, 4, 1, 4, 2, 2, 4, 5 }) g.t.Add(k + q);
                    if (p[i].y > 2.2f) foreach (int c in new[] { -1, 1 }) { Thanh("tuong", p[i - 1] + N(i - 1) * c + Vector3.up * .8f, p[i] + N(i) * c + Vector3.up * .8f, .15f, new Color(.85f, .83f, .78f)); Thanh("betong", p[i - 1] + N(i - 1) * c - Vector3.up * .3f, p[i] + N(i) * c - Vector3.up * .3f, .5f, new Color(.7f, .68f, .64f)); }
                }
            }
        }

        // tìm mét đường gần nhất: lưới 100 m
        static Dictionary<(int, int), List<int>> luoiTim;
        static void GanDuong(Vector3 p, out float s, out float o, ref float nho)
        {
            if (luoiTim == null)
            {
                luoiTim = new Dictionary<(int, int), List<int>>();
                for (int i = (int)(DauNoi / 4) - 30; i * 4 < CuoiTT + 56; i++) { Vector3 q = D(i * 4, 0); (int, int) k = (Mathf.FloorToInt(q.x / 100), Mathf.FloorToInt(q.z / 100)); if (!luoiTim.TryGetValue(k, out List<int> l)) luoiTim[k] = l = new List<int>(); l.Add(i); }
            }
            float m = 1e18f; int b = -1, ci = Mathf.FloorToInt(p.x / 100), cj = Mathf.FloorToInt(p.z / 100);
            for (int r = 1; r <= 6 && b < 0; r += 2)
                for (int x = -r; x <= r; x++) for (int y = -r; y <= r; y++) if (luoiTim.TryGetValue((ci + x, cj + y), out List<int> l)) foreach (int i in l) { Vector3 q = D(i * 4, 0) - p; float e = q.x * q.x + q.z * q.z; if (e < m) { m = e; b = i; } }
            if (b < 0) { s = nho; o = 9999; return; }
            s = b * 4; Vector3 c = p - D(s, 0);
            s += Vector3.Dot(c, Toi(s)); o = Mathf.Sqrt(m) * (Vector3.Dot(c, Phai(b * 4)) > 0 ? 1 : -1); nho = s;
        }

        // ---------- nhà ----------
        static readonly Color[] Son = { new Color(1, .96f, .88f), new Color(.96f, .86f, .66f), new Color(.80f, .90f, .82f), new Color(.78f, .87f, .95f), new Color(.97f, .80f, .74f), new Color(.93f, .93f, .93f), new Color(.90f, .84f, .74f), new Color(.86f, .80f, .92f) };

        static void BangHieu(Vector3 p, Vector3 r, float rong, Vector3 ra)
        {
            int k = rd.Next(64);
            Rect uv = new Rect(k % 4 / 4f + .002f, 1 - (k / 4 + 1) / 16f + .001f, .246f, .0605f);
            Vector3 y = Vector3.up * rong / 4f;
            p += ra * .16f;
            Tu("bienhieu", p, p + r * rong, p + r * rong + y, p + y, Color.white, uv);
            Color vien = new Color(.35f, .33f, .32f);
            Tu("tuong", p - ra * .16f + y, p + y, p + r * rong + y, p - ra * .16f + r * rong + y, vien, Mot);
            Tu("tuong", p - ra * .16f, p, p + y, p - ra * .16f + y, vien, Mot);
            Tu("tuong", p + r * rong, p + r * rong - ra * .16f, p + r * rong - ra * .16f + y, p + r * rong + y, vien, Mot);
        }

        /// <summary>Nhà ống: p góc trái trước, r phải, z vào sâu (đều dài 1).</summary>
        static void NhaOng(Vector3 p, Vector3 r, Vector3 z, float w, float sau, int tang)
        {
            Color son = Son[rd.Next(Son.Length)] * R(.86f, 1.04f); son.a = 1;
            Color hong = Color.Lerp(son, new Color(.72f, .68f, .62f), .45f);
            Vector3 ra = -z, len = Vector3.up;
            int kieu = rd.Next(5);
            float h0 = kieu < 2 ? Mathf.Min(4.3f, w * .84f) : kieu == 2 ? Mathf.Min(5f, w) : Mathf.Min(3.9f, w * .8f), ht = 3.35f;
            Vector3 W = r * w;
            void Mat(string m, float y0, float y1, float v0, float v1, Color c) => Tu(m, p + len * y0, p + W + len * y0, p + W + len * y1, p + len * y1, c, new Rect(0, v0, 1, v1 - v0));
            if (kieu < 2) { Mat("m1", 0, h0, 0, .80f, Color.white); BangHieu(p + r * w * .1f + len * (h0 * .76f), r, w * .8f, ra); }
            else if (kieu == 2) { string m = May(.5f) ? "m8" : "m5"; Mat(m, 0, h0, 0, 1, Color.white); BangHieu(p + r * w * .07f + len * (h0 * (m == "m8" ? .745f : .70f)), r, w * .86f, ra); }
            else { Mat(kieu == 3 ? "m4" : "m6", 0, h0, 0, .42f, son); if (May(.6f)) BangHieu(p + r * w * .15f + len * (h0 - .1f), r, w * .7f, ra); }
            string tren = new[] { "m2", "m4", "m6" }[rd.Next(3)];
            float va = .43f, vb = tren == "m2" ? .79f : .83f, y = h0;
            for (int i = 1; i < tang; i++, y += ht)
            {
                Mat(tren, y, y + ht, va, vb, son);
                // gờ sàn nhô ra, tầng nào cũng có bóng
                Hop("tuong", p + len * (y - .09f) + ra * .22f, W, len * .18f, z * .22f, son);
                if (tren != "m4" && May(.55f))
                {
                    Hop("tuong", p + len * (y - .09f) + ra * .95f + r * .25f, r * (w - .5f), len * .16f, z * .95f, son);
                    Color lc = May(.5f) ? new Color(.25f, .24f, .24f) : new Color(.85f, .85f, .82f);
                    Hop("son", p + len * (y + .92f) + ra * .95f + r * .25f, r * (w - .5f), len * .06f, z * .06f, lc);
                    for (float u = .25f; u <= w - .25f; u += .32f) Hop("son", p + len * (y + .07f) + ra * .94f + r * u, r * .035f, len * .86f, z * .035f, lc, true, false);
                }
            }
            Hop("tuong", p, W, len * y, z * sau, hong, false, false);
            Tu("betong", p + len * y, p + W + len * y, p + W + len * y + z * sau, p + len * y + z * sau, new Color(.8f, .78f, .74f), new Rect(0, 0, 2, 4));
            if (tang == 1 && kieu != 2 || May(.22f))
            {
                // mái tôn dốc về trước
                Vector3 a = p + len * (y + .05f) + ra * .7f - r * .1f, b = a + r * (w + .2f), c = b + z * (sau + .7f) + len * 1.5f, d = a + z * (sau + .7f) + len * 1.5f;
                Tu("ton", a, b, c, d, May(.3f) ? new Color(.62f, .74f, .95f) : new Color(.86f, .88f, .9f), new Rect(0, 0, w / 1.6f, sau / 1.6f));
            }
            else
            {
                Hop("tuong", p + len * y - r * .05f + ra * .08f, r * (w + .1f), len * R(.5f, 1.1f), z * .2f, son);
                if (May(.45f)) Hop("tuong", p + len * y + z * (sau * .45f) + r * .2f, r * w * .55f, len * 2.5f, z * 3.2f, son);
                if (May(.5f)) BonNuoc(p + len * (y + .1f) + z * R(3, sau * .6f) + r * w * R(.3f, .75f), r, z);
            }
            // bảng dọc nhô ra vỉa hè
            if (tang >= 2 && May(.34f))
            {
                int k = rd.Next(64);
                Rect uv = new Rect(k % 4 / 4f + .002f, 1 - (k / 4 + 1) / 16f + .001f, .246f, .0605f);
                float cao = Mathf.Min(3.2f, (tang - 1) * ht * .8f), rong = cao / 4f;
                foreach (bool lat in new[] { false, true })
                {
                    Vector3 a = p + r * (w * .92f + (lat ? -.05f : .05f)) + len * (h0 + .5f) + ra * (rong + .1f), q = a - ra * rong;
                    // chữ xoay dọc: trục ngang của ảnh chạy từ trên xuống
                    Gop g = G("bienhieu"); int i0 = g.v.Count; Vector3 n = lat ? -r : r;
                    g.v.Add(a + len * cao); g.v.Add(a); g.v.Add(q); g.v.Add(q + len * cao);
                    Vector2[] u = lat ? new[] { new Vector2(uv.xMin, uv.yMax), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMax, uv.yMin), new Vector2(uv.xMin, uv.yMin) }
                                      : new[] { new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMax, uv.yMin), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMin, uv.yMax) };
                    for (int i = 0; i < 4; i++) { g.n.Add(n); g.c.Add(Color.white); g.u1.Add(Vector2.zero); g.uv.Add(u[i]); }
                    foreach (int i in lat ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }) g.t.Add(i0 + i);
                }
            }
        }

        static void BonNuoc(Vector3 p, Vector3 r, Vector3 z)
        {
            Color inox = new Color(.82f, .84f, .86f);
            Hop("son", p - r * .5f - z * .4f, r, Vector3.up * .8f, z * .8f, new Color(.4f, .4f, .42f), true, false);
            const int n = 8;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n;
                Vector3 c = p + Vector3.up * 1.35f - r * .9f, u = (z * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * .55f, w = (z * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b)) * .55f;
                Tu("son", c + u, c + w, c + w + r * 1.8f, c + u + r * 1.8f, inox, Mot);
                Tu("son", c, c + w, c + u, c, inox, Mot); Tu("son", c + r * 1.8f, c + u + r * 1.8f, c + w + r * 1.8f, c + r * 1.8f, inox, Mot);
            }
        }

        static void CaoTang(Vector3 p, Vector3 r, Vector3 z, float w, float sau, int tang)
        {
            Color m = new[] { new Color(1, .97f, .90f), new Color(.92f, .96f, 1f), new Color(1, .88f, .76f), new Color(.9f, .9f, .9f) }[rd.Next(4)];
            float h = tang * 3.5f;
            Vector3 len = Vector3.up, sanh = -z * 3.5f;
            void Mat(Vector3 a, Vector3 x, float d) => Tu("caotang", a + len * 5, a + x * d + len * 5, a + x * d + len * (5 + h), a + len * (5 + h), m, new Rect(0, 0, Mathf.Round(d / 3.5f) / 4f, tang / 4f));
            Mat(p, r, w); Mat(p + r * w, z, sau); Mat(p + z * sau, -z, sau); Mat(p + r * w + z * sau, -r, w);
            Color kinh = new Color(.16f, .22f, .26f);
            Hop("son", p, r * w, len * 5, z * sau, kinh, true, false);
            for (float u = 0; u <= w; u += w / 6f) Hop("tuong", p + r * (u - .3f) - z * .25f, r * .6f, len * 5, z * .5f, m);
            Hop("tuong", p + sanh + r * w * .3f + len * 4.3f, r * w * .4f, len * .55f, z * 3.6f, m);
            foreach (float u in new[] { .32f, .66f }) Hop("tuong", p + sanh + r * w * u + z * .2f, r * .4f, len * 4.3f, z * .4f, m);
            Hop("tuong", p + len * (5 + h) - r * .3f - z * .3f, r * (w + .6f), len * 1.2f, z * (sau + .6f), m);
            Hop("tuong", p + len * (6.2f + h) + r * w * .3f + z * sau * .3f, r * w * .35f, len * 3.2f, z * sau * .35f, m);
            BangHieu(p + r * (w * .5f - 4.5f) + len * (5.4f + h), r, 9f, -z * 2.2f);
        }

        /// <summary>Nhà thường phía trong: tường một màu có cửa, mái ngói, mái tôn hoặc mái bằng.</summary>
        static void NhaThuong(Vector3 p, Vector3 r, Vector3 z, float w, float sau, int tang, bool matTien, float dam)
        {
            Color son = Son[rd.Next(Son.Length)] * R(.82f, 1f); son.a = 1;
            Vector3 len = Vector3.up, W = r * w;
            float cao = 3.5f + (tang - 1) * 3.3f;
            if (matTien)
            {
                int lan = Mathf.Max(1, Mathf.RoundToInt(w / 6.5f));
                string m = tang == 1 ? new[] { "m3", "m3", "m3", "m1", "m8", "m5" }[rd.Next(6)] : new[] { "m2", "m4", "m6" }[rd.Next(3)];
                for (int i = 0; i < lan; i++)
                {
                    Vector3 a = p + W * (i / (float)lan), b = p + W * ((i + 1f) / lan);
                    Tu(m, a, b, b + len * cao, a + len * cao, Color.Lerp(Color.white, son, .6f), new Rect(0, 0, 1, tang == 1 ? (m == "m3" ? .8f : .96f) : .84f));
                }
                Hop("tuong", p, W, len * cao, z * sau, son, false, false);
            }
            else if (tang >= 2)
            {
                Rect U(float d) => new Rect(rd.Next(4) / 4f, 0, Mathf.Max(1, Mathf.Round(d / 3.3f)) / 4f, tang / 4f);
                void Mat(Vector3 a, Vector3 x, float d) => Tu("caotang", a, a + x * d, a + x * d + len * cao, a + len * cao, son, U(d));
                Mat(p, r, w); Mat(p + W, z, sau); Mat(p + z * sau, -z, sau); Mat(p + W + z * sau, -r, w);
            }
            else Hop("m7", p, W, len * cao, z * sau, Color.Lerp(son, new Color(.82f, .74f, .6f), .4f), true, false, 4.2f);

            if (tang == 1 || May(dam > 45 ? .25f : .6f))
            {
                string mai = May(dam > 45 ? .25f : .55f) ? "ngoi" : "ton";
                Color mc = mai == "ngoi" ? new Color(1, .97f, .94f) * R(.78f, 1f) : new[] { new Color(.86f, .88f, .9f), new Color(.60f, .72f, .92f), new Color(.80f, .50f, .42f), new Color(.72f, .78f, .74f) }[rd.Next(4)]; mc.a = 1;
                // nóc chạy theo cạnh dài
                bool ngang = w >= sau;
                Vector3 doc = ngang ? r : z, ng = ngang ? z : r;
                float ld = ngang ? w : sau, ln = ngang ? sau : w, no = Mathf.Min(ln * .26f, 2.6f);
                Vector3 g = p - doc * .45f - ng * .5f + len * (cao - .12f), a = g, b = g + doc * (ld + .9f), e = a + ng * (ln + 1f), f = b + ng * (ln + 1f), n0 = a + ng * (ln / 2 + .5f) + len * no, n1 = b + ng * (ln / 2 + .5f) + len * no;
                Rect um = new Rect(0, 0, ld / 2.2f, ln / 4.4f);
                if (ngang) { Tu(mai, a, b, n1, n0, mc, um); Tu(mai, f, e, n0, n1, mc, um); }
                else { Tu(mai, b, a, n0, n1, mc, um); Tu(mai, e, f, n1, n0, mc, um); }
                Vector3 t0 = p + len * cao, t1 = t0 + ng * ln, u0 = t0 + doc * ld, u1 = t1 + doc * ld, d0 = (t0 + t1) / 2 + len * (no - .15f), d1 = (u0 + u1) / 2 + len * (no - .15f);
                if (ngang) { Tu("tuong", t1, t0, d0, d0, son, Mot); Tu("tuong", u0, u1, d1, d1, son, Mot); }
                else { Tu("tuong", t0, t1, d0, d0, son, Mot); Tu("tuong", u1, u0, d1, d1, son, Mot); }
            }
            else
            {
                Hop("tuong", p + len * cao - r * .1f - z * .1f, r * (w + .2f), len * .55f, z * (sau + .2f), son, true, false);
                Tu("betong", p + len * (cao + .1f), p + W + len * (cao + .1f), p + W + len * (cao + .1f) + z * sau, p + len * (cao + .1f) + z * sau, new Color(.8f, .78f, .74f), new Rect(0, 0, 2, 3));
                if (May(.5f)) { chiTiet = true; BonNuoc(p + len * (cao + .1f) + z * sau * R(.3f, .7f) + W * R(.35f, .7f), r, z); chiTiet = false; }
            }
        }

        static void NhaCua()
        {
            int caoTang = 0, bu = 0; float sauCao = 0;
            int nn = Mathf.CeilToInt((CuoiTT - DauNoi) / 2f);
            bool[][] co = { new bool[nn], new bool[nn] };            // chỗ nào trên mặt đường đã có nhà
            foreach (NhaThat a in nhaThat.OrderBy(q => q.s))
            {
                if (Nuoc(a.p) > .55f) continue;
                Khuc(a.s);
                float ds = Mathf.Abs(Vector3.Dot(a.u, Toi(Mathf.Clamp(a.s, DauNoi, CuoiTT)))), nua = a.hx * ds + a.hz * Mathf.Sqrt(Mathf.Max(0, 1 - ds * ds)), rs = Mathf.Abs(a.d) - a.hx * Mathf.Sqrt(Mathf.Max(0, 1 - ds * ds)) - a.hz * ds;
                if (rs < Mep(Mathf.Clamp(a.s, DauNoi, CuoiTT)) + 20) for (float q = a.s - nua - .5f; q <= a.s + nua + .5f; q += 1) { int i = (int)((q - DauNoi) / 2); if (i >= 0 && i < nn) co[a.d > 0 ? 0 : 1][i] = true; }
                float dam = Dam(a.p), kc = Mathf.Abs(a.d);
                Vector3 m = a.m.sqrMagnitude > .1f ? a.m.normalized : (Vector3)(Phai(Mathf.Clamp(a.s, DauNoi, CuoiTT)) * (a.d > 0 ? -1 : 1));
                // quay nhà theo trục gần với hướng mặt tiền nhất
                Vector3 v = new Vector3(-a.u.z, 0, a.u.x);
                bool doc = Mathf.Abs(Vector3.Dot(a.u, m)) > Mathf.Abs(Vector3.Dot(v, m));
                Vector3 tr = doc ? a.u : v; if (Vector3.Dot(tr, m) < 0) tr = -tr;
                float w = (doc ? a.hz : a.hx) * 2, sau = (doc ? a.hx : a.hz) * 2;
                Vector3 z = -tr, r = Vector3.Cross(Vector3.up, z);
                bool pho = Pho(Mathf.Clamp(a.s, DauNoi, CuoiTT));
                float y = pho && kc < Mep(Mathf.Min(a.s, CuoiTT)) + 26 ? 1.72f : 1.38f;
                Vector3 p = Dat(a.p, y) - z * sau * .5f - r * w * .5f;
                bool trungTam = a.s > 22300;
                if (a.kieu == 0 && (pho || dam > 20))
                {
                    if (pho && w > 15 && sau > 10 && a.s > sauCao && (trungTam ? May(.75f) : May(.25f)))
                    {
                        CaoTang(p + z * 3.6f, r, z, Mathf.Min(w, 34), Mathf.Max(9, sau - 3.6f), trungTam ? rd.Next(6, 13) : rd.Next(3, 6));
                        sauCao = a.s + 30; caoTang++;
                        continue;
                    }
                    int n = Mathf.Max(1, Mathf.RoundToInt(w / 5.4f));
                    for (int i = 0; i < n; i++)
                    {
                        int tang = !pho ? (May(.72f) ? 1 : 2) : trungTam ? rd.Next(2, 6) : May(.3f) ? 1 : rd.Next(2, 4);
                        NhaOng(p + r * (w * i / n), r, z, w / n - .02f, sau, tang);
                    }
                }
                else
                {
                    int tang = dam > 70 ? (May(.3f) ? 1 : May(.75f) ? 2 : rd.Next(3, 6)) : dam > 35 ? (May(.6f) ? 1 : 2) : May(.9f) ? 1 : 2;
                    if (w * sau > 320 && dam > 35 && trungTam && May(.5f)) tang = rd.Next(3, 8);
                    NhaThuong(p, r, z, w, sau, tang, a.kieu < 2, dam);
                }
            }
            // giữa phố mà dữ liệu thiếu nhà thì bù thêm nhà ống cho liền mặt phố
            foreach (int h in new[] { 1, -1 })
                for (float s = 16440; s < DauTT - 46;)
                {
                    int i = (int)((s - DauNoi) / 2); float w = R(4.5f, 6.4f), g = s + w / 2;
                    bool trong = true;
                    for (int k = i; k <= (int)((s + w - DauNoi) / 2); k++) if (co[h > 0 ? 0 : 1][k]) trong = false;
                    for (float q = s - 3; q <= s + w + 3; q += 2) if (Ho(q, h)) trong = false;
                    Vector3 m = D(g, h * (Mep(g) + 4.7f)), z = Phai(g) * h, r = Vector3.Cross(Vector3.up, z);
                    float dam = Dam(m + z * 12);
                    if (!trong || !Pho(s) || GanNga(g, 16) || Mathf.Abs(g - du.VongXoay) < 46 || D(g, 0).y > 2.1f || Nuoc(m + z * 8) > .2f || dam < (s > 22300 ? 3 : 16)) { s += 2; continue; }
                    Khuc(g);
                    float sau = 4;
                    while (sau < 14 && !BiChan(m + z * (sau + 2)) && Nuoc(m + z * (sau + 2)) < .2f) sau += 2;
                    if (sau < 6 || May(.07f)) { s += 4; continue; }
                    NhaOng(Dat(m, 1.72f) - r * w / 2, r, z, w, sau, s > 23600 ? rd.Next(2, 6) : s > 22300 ? rd.Next(2, 5) : rd.Next(1, 4));
                    for (float q = 1; q < sau; q += 3) Chan(m + z * q, 3);
                    bu++; s += w + .04f;
                }
            Debug.Log($"XLuc: {nhaThat.Length} căn nhà, {caoTang} toà cao tầng, bù {bu} nhà mặt phố");
        }

        static Color Mau() { float k = R(.76f, .95f); return new Color(k, k * R(.96f, 1.02f), k * .9f, 1); }

        // ---------- cây ----------
        static void CayCoi()
        {
            for (float s = DauNoi + 20; s < DauTT - 10; s += 1.6f)
            {
                if (Pho(s) || D(s, 0).y > 2) continue;
                Khuc(s);
                chiTiet = true;
                foreach (int h in new[] { -1, 1 })
                {
                    if (!May(.7f)) continue;
                    Vector3 p = Dat(D(s, h * (Mep(s) + R(1.1f, 5.5f))), 1.25f);
                    if (Ho(s, h) || Nuoc(p) > .3f) continue;
                    Cay("co", p, R(1.3f, 2.2f), R(.5f, .95f), Color.white * R(.8f, 1f));
                }
                chiTiet = false;
            }
            int cong = 0;
            for (float s = DauNoi + 10; s < DauTT; s += 2f)
            {
                Khuc(s);
                for (int i = 0; i < 2; i++)
                {
                    float kc = Mep(s) + du.Tach(s) + (i == 0 ? R(4, 50) : R(20, 330));
                    Vector3 p = Dat(D(s, kc * (May(.5f) ? 1 : -1)), 1.32f);
                    if (BiChan(p) || Nuoc(p) > .25f) continue;
                    float dam = Dam(p), loai = O(datO, p), mat = loai == 2 ? 1f : loai == 3 ? .5f : dam > 3 ? .85f : .035f;      // giữa ruộng thì ít cây, quanh nhà thì nhiều
                    if (!May(mat)) continue;
                    float k = R(0, 1);
                    if (dam > 45) Cay(k < .6f ? "bang" : "phuong", p, R(5, 7), R(5.5f, 8f), Mau());
                    else if (k < .20f) Cay("dua", p, 5f, R(7f, 11f), Mau());
                    else if (k < .42f) Cay("chuoi", p, 3.6f, R(3f, 4f), Mau());
                    else if (k < .66f) Cay("bang", p, 7.2f, R(5.5f, 8), Mau());
                    else if (k < .84f) Cay("phuong", p, 9.5f, R(7.5f, 11), Mau());
                    else Cay("bui", p, 4.4f, R(2.2f, 3.3f), Mau());
                    Chan(p, 2f);
                    cong++;
                }
            }
            // rặng cây xa ở chân trời
            khuc = -1;
            for (float s = DauNoi; s < CuoiTT; s += 5f)
                for (int i = 0; i < 2; i++)
                {
                    Vector3 p = Dat(D(s, (i == 0 ? 1 : -1) * R(345, 1150)), .8f);
                    float loai = O(datO, p);
                    if (Nuoc(p) > .05f || !(loai == 2 || loai == 5 && May(.7f) || Mathf.PerlinNoise(p.x * .0042f + 50, p.z * .0042f + 50) > .56f)) continue;
                    float k = R(.55f, .75f);
                    for (int q = rd.Next(2, 4); q > 0; q--) Cay(May(.5f) ? "bang" : "phuong", p + new Vector3(R(-11, 11), 0, R(-11, 11)), R(10, 15), R(7.5f, 12), new Color(k, k, k * .9f));
                }
            BoRuong();
            // cây vỉa hè trong phố
            foreach (int h in new[] { -1, 1 })
                for (float s = 16420; s < DauTT - 20; s += R(13, 19))
                {
                    if (!Pho(s) || GanNga(s, 17) || Ho(s, h) || D(s, 0).y > 2.2f || Mathf.Abs(s - du.VongXoay) < 60) continue;
                    Khuc(s);
                    if (May(s > 23600 ? .9f : .55f)) Cay(May(.55f) ? "bang" : "phuong", D(s, h * (Mep(s) + 1.5f), .12f), R(5.2f, 6.8f), R(6.2f, 8f), Mau());
                }
            Debug.Log($"XLuc: {cong} cây");
        }

        /// <summary>Bờ ruộng: viền từng thửa, trùng với màu thửa trong MauDat.</summary>
        static void BoRuong()
        {
            chiTiet = true;
            HashSet<(int, int, int)> xong = new HashSet<(int, int, int)>();
            Vector3 ta = new Vector3(.94f, 0, .34f), tb = new Vector3(-.34f, 0, .94f);
            float ck = ta.sqrMagnitude;
            for (float s = DauNoi + 30; s < DauTT; s += 9)
                for (float o = -150; o <= 150; o += 9)
                {
                    if (Mathf.Abs(o) < Mep(s) + 9) continue;
                    Vector3 p = D(s, o); p.y = 0;
                    if (Dam(p) >= 4) continue;
                    float a = Vector3.Dot(p, ta), b = Vector3.Dot(p, tb);
                    for (int k = 0; k < 2; k++)
                    {
                        // k = 0: đoạn bờ dọc theo b tại a tròn thửa, k = 1: ngược lại
                        float bu = k == 0 ? 74 : 38; int nu = Mathf.RoundToInt((k == 0 ? a : b) / bu), nv = Mathf.FloorToInt((k == 0 ? b : a) / 10f);
                        if (Mathf.Abs((k == 0 ? a : b) - nu * bu) > 9 || !xong.Add((k, nu, nv))) continue;
                        Vector3 T(float u, float v) => (k == 0 ? ta * u + tb * v : tb * u + ta * v) / ck;
                        Vector3 q0 = T(nu * bu, nv * 10), q1 = T(nu * bu, nv * 10 + 10);
                        if (BiChan(q0) || BiChan(q1) || BiChan((q0 + q1) / 2) || Nuoc(q0) > .1f || Nuoc(q1) > .1f || Dam(q0) >= 4) continue;
                        Khuc(s);
                        Vector3 n = (k == 0 ? ta : tb).normalized, u = Vector3.up * 1.62f; Color m = new Color(.50f, .50f, .26f);
                        if (Vector3.Cross(q1 - q0, n).y < 0) n = -n;
                        Tu("nen", q0 - n * .9f + Vector3.up * 1.2f, q1 - n * .9f + Vector3.up * 1.2f, q1 + u, q0 + u, m, new Rect(.5f, .5f, 0, 0));
                        Tu("nen", q0 + u, q1 + u, q1 + n * .9f + Vector3.up * 1.2f, q0 + n * .9f + Vector3.up * 1.2f, m, new Rect(.5f, .5f, 0, 0));
                        if (May(.16f)) Cay("co", q0 + Vector3.up * 1.5f, R(1.2f, 2f), R(.5f, .9f), Color.white * .9f);
                    }
                }
            chiTiet = false;
        }

        static void CotDien()
        {
            Vector3? truoc = null; Vector3 rt = Vector3.zero;
            Color go = new Color(.62f, .6f, .57f), day = new Color(.05f, .05f, .05f);
            for (float s = DauNoi + 60; s < DauTT - 60; s += 40)
            {
                if (GanNga(s, 14) || Ho(s, 1)) s += 8;
                Khuc(s);
                float cao = Pho(s) ? 8.2f : 7.6f;
                Vector3 p = D(s, Mep(s) + (Pho(s) ? .9f : 1.9f), 0), r = Phai(s);
                if (Nuoc(p) > .3f || TrenCauLon(s) || Mathf.Abs(s - du.VongXoay) < 60) { truoc = null; continue; }
                if (!Pho(s)) p.y = Mathf.Min(p.y, 1.6f);
                Hop("betong", p - r * .14f - Toi(s) * .14f - Vector3.up * .6f, r * .28f, Vector3.up * (cao + .6f), Toi(s) * .28f, go, true, true);
                chiTiet = true;
                Thanh("betong", p + Vector3.up * (cao - .4f) - r * 1.0f, p + Vector3.up * (cao - .4f) + r * 1.0f, .1f, go);
                if (truoc is Vector3 t && (t - p).magnitude < 75)
                    foreach (float x in new[] { -.95f, -.35f, .35f, .95f })
                    {
                        Vector3 a = t + Vector3.up * (cao - .3f) + rt * x, b = p + Vector3.up * (cao - .3f) + r * x;
                        for (int i = 0; i < 6; i++)
                        {
                            float u = i / 6f, w = (i + 1) / 6f, ch = 4 * (.7f + .2f * Mathf.Abs(x));
                            Vector3 c = Vector3.Lerp(a, b, u) - Vector3.up * (u * (1 - u) * ch), d = Vector3.Lerp(a, b, w) - Vector3.up * (w * (1 - w) * ch), e = Vector3.up * .016f, f = r * .016f;
                            Tu("vanha", c - e, d - e, d + e, c + e, day, Mot); Tu("vanha", c - f, d - f, d + f, c + f, day, Mot);
                        }
                    }
                chiTiet = false;
                truoc = p; rt = r;
            }
        }

        static void DenDuongPho()
        {
            Color m = new Color(.55f, .58f, .6f);
            for (float s = 16440; s < DauTT - 30; s += 36)
            {
                if (GanNga(s, 15) || Mathf.Abs(s - du.VongXoay) < 40 || D(s, 0).y > 2.2f) continue;
                Khuc(s);
                bool giua = du.Giua(s) > .4f;
                foreach (int h in new[] { -1, 1 })
                {
                    if (giua && h > 0) continue;
                    Vector3 p = giua ? D(s, 0, .3f) : D(s, h * (Mep(s) + .7f), .1f), ra = Phai(s) * (giua ? 1 : -h);
                    Hop("son", p - ra * .08f - Toi(s) * .08f, ra * .16f, Vector3.up * 8.4f, Toi(s) * .16f, m);
                    foreach (int k in giua ? new[] { -1, 1 } : new[] { 1 })
                    {
                        Thanh("son", p + Vector3.up * 8.3f, p + Vector3.up * 9f + ra * 2.6f * k, .1f, m);
                        Thanh("son", p + Vector3.up * 9f + ra * 2.3f * k, p + Vector3.up * 9.05f + ra * 3.2f * k, .3f, new Color(.8f, .8f, .8f), .12f);
                    }
                }
            }
        }

        static Mesh den4;
        static void NgaTu(float j, TroChoi tc)
        {
            Khuc(j);
            float e = Mep(j), ga = Mathf.Max(.25f, du.Giua(j));
            foreach (int h in new[] { -1, 1 })
            {
                float sv = j - h * 11.5f, sd = j - h * 14.5f;
                Vector3 L(float q, float o) => D(q, o, Duong.Khum(o) + .016f);
                for (float o = -e + .5f; o < e - .6f; o += .95f) if (Mathf.Abs(o + .24f) > du.Giua(sv) + .3f) Tu("vach", L(sv - 1.5f, o), L(sv - 1.5f, o + .48f), L(sv + 1.5f, o + .48f), L(sv + 1.5f, o), Color.white, new Rect(0, 0, 3, .4f));
                float oa = h > 0 ? ga + .2f : -e + .6f, ob = h > 0 ? e - .6f : -ga - .2f;
                Tu("vach", L(sd - .2f, oa), L(sd - .2f, ob), L(sd + .2f, ob), L(sd + .2f, oa), Color.white, new Rect(0, 0, 12, .1f));
            }
            if (!den4)
            {
                GameObject t = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                den4 = UnityEngine.Object.Instantiate(t.GetComponent<MeshFilter>().sharedMesh); UnityEngine.Object.DestroyImmediate(t);
                den4.name = "BongDen"; Luu(den4, "BongDen.asset");
            }
            TroChoi.DenDuong den = new TroChoi.DenDuong { s = j };
            List<Renderer>[] ds = { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
            Transform cha = new GameObject("DenDuong").transform;
            Color tru = new Color(.32f, .34f, .36f), hopDen = new Color(.06f, .06f, .065f);
            foreach (int h in new[] { -1, 1 })
            {
                float st = j + h * 12.5f;      // đứng bên kia ngã tư để khỏi bị khuất
                Vector3 p = D(st, h * (e + .6f), .1f), ra = -Phai(st) * h, t = -Toi(st) * h;
                Hop("son", p - ra * .1f - t * .1f, ra * .2f, Vector3.up * 6.2f, t * .2f, tru);
                Hop("son", p - t * .1f - ra * .1f, -ra * -.2f, Vector3.up * .01f, t * .2f, tru);
                Thanh("son", p + Vector3.up * 6f, p + Vector3.up * 6.2f + ra * 5.6f, .13f, tru);
                foreach (Vector3 q in new[] { p + ra * 5.2f + Vector3.up * 5.1f, p + Vector3.up * 2.7f + ra * .28f })
                {
                    Vector3 rx = Vector3.Cross(Vector3.up, -t);
                    Hop("son", q - rx * .24f + t * .14f, rx * .48f, Vector3.up * 1.36f, -t * .26f, hopDen);
                    for (int i = 0; i < 3; i++)
                    {
                        GameObject b = TaoVat("Den" + i, den4, DenMau(i), cha, false, false);
                        b.transform.position = q + Vector3.up * (1.14f - i * .44f) + t * .16f;
                        b.transform.localScale = new Vector3(.34f, .34f, .34f);
                        ds[i].Add(b.GetComponent<Renderer>());
                    }
                }
            }
            den.goc = cha.gameObject;
            den.doDen = ds[0].ToArray(); den.vangDen = ds[1].ToArray(); den.xanhDen = ds[2].ToArray();
            tc.denDuong = (tc.denDuong ?? new TroChoi.DenDuong[0]).Append(den).ToArray();
        }
        static readonly Material[] denMau = new Material[3];
        static Material DenMau(int i)
        {
            if (denMau[i]) return denMau[i];
            Material m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", i == 0 ? new Color(6f, .35f, .2f) : i == 1 ? new Color(5f, 3.2f, .3f) : new Color(.3f, 4.6f, 1.6f));
            Luu(m, $"DenDuong{i}.mat");
            return denMau[i] = m;
        }

        // ---------- cầu ----------
        static void LanCan(float s, float dai, float h, float cao, Color m, string vl)
        {
            Vector3 a = MatDuong(s, h * (Mep(s) - .05f)), b = MatDuong(s + dai, h * (Mep(s + dai) - .05f)), u = Vector3.up;
            Thanh(vl, a + u * cao, b + u * cao, .16f, m); Thanh(vl, a + u * cao * .55f, b + u * cao * .55f, .08f, m); Thanh(vl, a + u * .14f, b + u * .14f, .22f, m, .28f);
            Hop(vl, a - Toi(s) * .1f - Phai(s) * .1f, Phai(s) * .2f, u * (cao + .12f), Toi(s) * .2f, m);
        }

        static void CauNho(float tu, float den)
        {
            float dai = den - tu, them = dai > 30 ? 20 : 6;
            bool lon = dai > 100, pho = Pho(tu);
            Color m = pho ? new Color(.9f, .86f, .78f) : new Color(.82f, .8f, .76f);
            for (float s = Mathf.Floor(tu / 4) * 4 - them; s < den + them; s += 4)
            {
                Khuc(s);
                foreach (int h in new[] { -1, 1 })
                {
                    LanCan(s, 4, h, 1.05f, m, "tuong");
                    if (s < tu - 5 || s > den + 1) continue;
                    Vector3 a = MatDuong(s, h * Mep(s)), b = MatDuong(s + 4, h * Mep(s + 4)), x = Vector3.up * (lon ? 1.3f : .8f);
                    if (h > 0) Tu("betong", a - x, b - x, b, a, m, Mot); else Tu("betong", b - x, a - x, a, b, m, Mot);
                }
                if (dai > 24 && s > tu && s < den && Mathf.FloorToInt((s - tu) / 4) % (lon ? 7 : 4) == 2)
                    foreach (float o in new[] { -.7f, 0, .7f }) { Vector3 p = Dat(D(s, o * Mep(s)), -2.5f); Hop("betong", p - Phai(s) * .5f - Toi(s) * .5f, Phai(s), Vector3.up * (D(s, 0).y + 1.9f), Toi(s), m); }
            }
        }

        static void VongXoay(float s0)
        {
            if (s0 < 0) return;
            Khuc(s0);
            Vector3 c = D(s0, 0);
            // đài giữa vòng xoay: ba bậc tròn, hoa và cây
            void Tron(string vl, float r0, float r1, float y0, float y1, Color m) { const int n = 28; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; Vector3 A = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), B = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)); Tu(vl, c + A * r0 + Vector3.up * y0, c + B * r0 + Vector3.up * y0, c + B * r1 + Vector3.up * y1, c + A * r1 + Vector3.up * y1, m, vl == "nen" ? new Rect(.5f, .5f, 0, 0) : Mot); } }
            Color da = new Color(.88f, .85f, .78f);
            Tron("tuong", 9f, 9f, .2f, .75f, da); Tron("nen", 9f, 5.6f, .75f, .85f, new Color(.46f, .62f, .26f));
            Tron("tuong", 5.6f, 5.6f, .8f, 1.5f, da); Tron("nen", 5.6f, 0f, 1.5f, 1.55f, new Color(.5f, .64f, .28f));
            for (int i = 0; i < 26; i++) { float a = i * Mathf.PI * 2 / 26; Cay("bui", c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 7.4f + Vector3.up * .8f, 1.9f, 1.3f, i % 2 == 0 ? new Color(1f, .62f, .42f) : new Color(1f, .9f, .4f)); }
            for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 2 / 5; Cay("dua", c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 3.2f + Vector3.up * 1.5f, 4.6f, 7.5f, Mau()); }
        }
        static void CauTruongTien()
        {
            // sáu vài mười hai nhịp, sơn bạc
            Color bac = new Color(.74f, .78f, .80f);
            // dựng đủ sáu cặp vòm
            const int nhip = 6, doan = 10;
            float dai = (CuoiTT - DauTT) / nhip;
            for (float s = DauTT; s < CuoiTT; s += 4) { Khuc(s); foreach (int h in new[] { -1, 1 }) { LanCan(s, 4, h, 1.1f, bac, "son"); Vector3 a = MatDuong(s, h * 5.5f), b = MatDuong(s + 4, h * 5.5f), x = Vector3.up * 1.1f; if (h > 0) Tu("son", a - x, b - x, b, a, bac, Mot); else Tu("son", b - x, a - x, a, b, bac, Mot); } }
            for (int n = 0; n < nhip; n++)
            {
                float s0 = DauTT + n * dai;
                Khuc(s0 + dai / 2);
                Vector3 P(int i, int h, bool cao) { float u = i / (float)doan, s = s0 + u * dai; return D(s, h * 5.9f, cao ? .3f + 8.6f * (1 - Mathf.Pow(2 * u - 1, 2)) : .2f); }
                foreach (int h in new[] { -1, 1 })
                    for (int i = 0; i < doan; i++)
                    {
                        Thanh("son", P(i, h, true), P(i + 1, h, true), .42f, bac);
                        Thanh("son", P(i, h, false), P(i + 1, h, false), .3f, bac);
                        if (i > 0) Thanh("son", P(i, h, false), P(i, h, true), .2f, bac);
                        if (i > 0 && i < doan - 1) { Thanh("son", P(i, h, i < doan / 2), P(i + 1, h, i >= doan / 2), .13f, bac); }
                    }
                for (int i = 3; i <= doan - 3; i++) Thanh("son", P(i, -1, true), P(i, 1, true), .18f, bac);
                if (n == 0) continue;
                Vector3 t = Dat(D(s0, 0), -2.5f);
                Hop("betong", t - Phai(s0) * 6.4f - Toi(s0) * 1.3f, Phai(s0) * 12.8f, Vector3.up * (D(s0, 0).y + 1.3f), Toi(s0) * 2.6f, new Color(.8f, .77f, .7f));
            }
            // Kỳ Đài bên kia sông
            float sk = CuoiTT + 50;
            Khuc(sk);
            Vector3 c = Dat(D(CuoiTT - 20, -260), 1.3f), r = Phai(CuoiTT - 60), f = Toi(CuoiTT - 60);
            float y = 0;
            foreach ((float w, float cao) in new[] { (46f, 5.5f), (34f, 5.5f), (22f, 6f) }) { Hop("betong", c - r * w * .5f - f * w * .5f + Vector3.up * y, r * w, Vector3.up * cao, f * w, new Color(.62f, .5f, .42f), true, true, 6); y += cao; }
            Hop("son", c + Vector3.up * y - r * .35f, r * .7f, Vector3.up * 26, f * .7f, new Color(.85f, .84f, .8f));
            Vector3 k0 = c + Vector3.up * (y + 18) + r * .4f;
            Tu("co_do", k0, k0 + r * 12, k0 + r * 12 + Vector3.up * 8, k0 + Vector3.up * 8, Color.white, Mot);
            // hàng cây bờ bắc
            for (float q = -420; q < 420; q += 9) { if (Mathf.Abs(q) < 10) continue; Cay(May(.6f) ? "bang" : "phuong", Dat(D(CuoiTT + 22, 0) + r * q + f * R(0, 14), 1.2f), 11, R(8, 12), Mau()); }
        }

        // ---------- biển chỉ đường ----------
        static void Bien()
        {
            (float s, int o)[] ds = { (du.Dich - 12000, 0), (10410, 1), (16270, 2), (16470, 3), (22450, 4), (23720, 5), (24010, 6), (25610, 7) };
            foreach ((float s0, int o) in ds)
            {
                float s = s0;
                while (Ho(s, 1)) s += 4;
                Khuc(s);
                Vector3 r = Phai(s), f = Toi(s), p = D(s, Mep(s) + .9f, 0);
                Color tru = new Color(.6f, .62f, .64f);
                Hop("son", p - r * .09f, r * .18f, Vector3.up * 5.9f, f * .18f, tru);
                const float w = 6.4f;
                Vector3 a = p + Vector3.up * 5.0f - r * (w - .6f) - f * .06f;
                Thanh("son", a + Vector3.up * .4f + f * .12f, a + r * w + Vector3.up * .4f + f * .12f, .1f, tru);
                Tu("bienduong", a, a + r * w, a + r * w + Vector3.up * .8f, a + Vector3.up * .8f, Color.white, new Rect(.002f, 1 - (o + 1) / 8f + .002f, .996f, .121f));
            }
        }
    }
}