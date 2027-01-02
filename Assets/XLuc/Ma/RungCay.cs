using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace XLuc
{
    /// <summary>
    /// Rừng cây hai bên đường. Lúc mở game thì dò bản đồ mặt đất, đoạn nào đất trống dài thì trồng kín cây,
    /// chừa ra lòng đường, đường nhánh, nhà và ao. Cùng một hạt giống nên lần nào chơi rừng cũng nằm y chỗ cũ.
    /// </summary>
    public class RungCay
    {
        const float Khuc = 80f, Buoc = 20f, Sau = 56f;        // mỗi khúc dựng một lưới; rừng ăn sâu vô bao nhiêu mét
        const int Bang = 0, Dua = 1, Phuong = 2, Chuoi = 3, Bui = 4, Ca = 5;      // Ca: cây cổ thụ tán xoè, hình chụp từ model Poly Haven
        const int VatLieuDau = 14;                            // bàng, dừa, phượng, chuối, bụi nằm liền nhau trong NapKhuc.vatLieu (xem DungPho)

        struct Cay { public Vector3 p; public float rong, cao, goc, pha; public int loai; public Color32 mau; }

        readonly Duong d;
        readonly MatDat dat;
        readonly Material[] vl = new Material[6];
        readonly Transform cha;
        readonly Dictionary<int, List<Cay>> kho = new Dictionary<int, List<Cay>>();
        readonly Dictionary<int, GameObject> dang = new Dictionary<int, GameObject>();
        readonly List<int> bo = new List<int>();
        readonly System.Random r = new System.Random(2027);
        float sCu = -1e9f;

        public int SoCay { get; private set; }
        public readonly List<Vector3> Doan = new List<Vector3>();      // từ mét nào, tới mét nào, bên nào

        public RungCay(Duong d, MatDat dat, Material[] vatLieu, Texture2D coThu)
        {
            this.d = d; this.dat = dat;
            cha = new GameObject("RungCay").transform;
            if (vatLieu.Length < VatLieuDau + 5) return;
            System.Array.Copy(vatLieu, VatLieuDau, vl, 0, 5);
            if (coThu) { vl[Ca] = new Material(vl[Phuong]) { name = "coThu" }; vl[Ca].SetTexture("_BaseMap", coThu); vl[Ca].SetColor("_BaseColor", Color.white); }
            foreach (int ben in new[] { 1, -1 })
            {
                float dau = -1f;
                for (float s = 60f; s < 21000f; s += Buoc)          // vô tới phố thì thôi
                {
                    bool trong = DatTrong(s, ben);
                    if (trong && dau < 0f) dau = s;
                    if (trong || dau < 0f) continue;
                    if (s - dau >= 100f) { Doan.Add(new Vector3(dau, s, ben)); for (float x = dau; x < s; x += Buoc) Trong(x, ben, Mathf.Min(x - dau, s - Buoc - x)); }
                    dau = -1f;
                }
            }
        }

        float R(float a, float b) => a + (float)r.NextDouble() * (b - a);

        /// <summary>Khúc này hai chục mét có phải đất trống không. Chừa lại từng quãng cho còn thấy đồng.</summary>
        bool DatTrong(float s, int ben)
        {
            if (Mathf.PerlinNoise(s / 420f + 7.3f, ben * 31.7f + 50f) < 0.44f || d.TrenCau(s, 40f) || d.Tach(s) > 0.1f) return false;
            if (Mathf.Abs(Duong.LechGoc(d.Huong(s - 25f), d.Huong(s + 45f))) > 35f) return false;      // ngã rẽ thì để thoáng cho thấy đường
            int co = 0, tong = 0;
            for (float x = s; x < s + Buoc; x += 5f)
                for (float o = d.Rong(s) + 6f; o < d.Rong(s) + 50f; o += 4f) { tong++; if (dat.Loai(d.Diem(x, ben * o)) == MatDat.Dat) co++; }
            return co >= tong * 0.88f;
        }

        bool Trong1(Vector3 p, float bk)
        {
            if (dat.Loai(p) != MatDat.Dat) return false;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                for (float x = bk; x > 0.4f; x -= 1.2f) if (dat.Loai(p.x + Mathf.Cos(a) * x, p.z + Mathf.Sin(a) * x) != MatDat.Dat) return false;
            }
            return true;
        }

        void Trong(float s0, int ben, float bia)
        {
            float mep = d.Rong(s0);
            // bìa rừng: bụi rậm thấp cho kín chân
            for (float s = s0; s < s0 + Buoc; s += 2.6f) Them(Bui, s + R(-1f, 1f), ben * (mep + R(3.6f, 7f)), R(3f, 4.4f), R(1.3f, 2.5f));
            float sau = Mathf.Min(Sau, 26f + bia * 0.6f);              // hai đầu rừng mỏng dần
            for (float o = 6.4f; o < sau; o += 4.2f + o * 0.025f)
                for (float s = s0; s < s0 + Buoc; s += 4.4f + o * 0.02f)
                {
                    float x = s + R(-1.7f, 1.7f), y = ben * (mep + o + R(-0.9f, 1.7f)), k = R(0f, 1f);
                    if (o < 12f && k < 0.2f) Them(Chuoi, x, y, 3.6f, R(3f, 4.4f));
                    else if (k < 0.3f) Them(Dua, x, y, 5f, R(8f, 12f));
                    else if (k < 0.62f) Them(Bang, x, y, R(6.4f, 8f), R(6f, 9f));
                    else if (k < 0.84f && vl[Ca]) { float c = R(8f, 12f); Them(Ca, x, y, c * 1.2f, c); }
                    else Them(Phuong, x, y, R(8f, 10f), R(8f, 12.5f));
                    if (o < 30f && k > 0.55f) Them(Bui, x + 2f, y + ben * 1.5f, 4f, R(1.6f, 3f));
                }
        }

        void Them(int loai, float s, float o, float rong, float cao)
        {
            Vector3 p = d.Diem(s, o);
            if (!Trong1(p, rong * 0.5f + 0.5f)) return;                // tán không được chạm lòng đường hay nhà
            p.y = dat.Cao(p.x, p.z, p.y) - 0.05f;
            float m = R(0.84f, 1f); byte B(float x) => (byte)(Mathf.Clamp01(x) * 255f);
            int k = Mathf.FloorToInt(s / Khuc);
            if (!kho.TryGetValue(k, out List<Cay> l)) kho[k] = l = new List<Cay>();
            l.Add(new Cay { p = p, rong = rong, cao = cao, goc = R(0f, Mathf.PI), pha = R(-6f, 6f), loai = loai, mau = new Color32(B(m * R(0.9f, 1f)), B(m), B(m * R(0.82f, 0.96f)), 255) });
            SoCay++;
        }

        /// <summary>Gọi mỗi khung: dựng rừng sắp tới, bỏ rừng đã qua. Mỗi khung chỉ dựng một khúc cho khỏi khựng.</summary>
        public void Ve(float S)
        {
            bool nhay = Mathf.Abs(S - sCu) > 100f; sCu = S;
            int a = Mathf.FloorToInt((S - 160f) / Khuc), b = Mathf.FloorToInt((S + 900f) / Khuc);
            bo.Clear();
            foreach (KeyValuePair<int, GameObject> q in dang) if (q.Key < a - 1 || q.Key > b + 1) bo.Add(q.Key);
            foreach (int k in bo) { Object.Destroy(dang[k].GetComponent<MeshFilter>().sharedMesh); Object.Destroy(dang[k]); dang.Remove(k); }
            for (int k = a; k <= b; k++)
                if (!dang.ContainsKey(k) && kho.TryGetValue(k, out List<Cay> l)) { dang[k] = Dung(k, l); if (!nhay) return; }
        }

        GameObject Dung(int so, List<Cay> l)
        {
            Vector3 goc = l[0].p;
            List<Vector3> v = new List<Vector3>(l.Count * 8), n = new List<Vector3>(l.Count * 8);
            List<Color32> c = new List<Color32>(l.Count * 8);
            List<Vector2> u = new List<Vector2>(l.Count * 8), u1 = new List<Vector2>(l.Count * 8);
            List<int>[] t = new List<int>[6]; for (int i = 0; i < 6; i++) t[i] = new List<int>();
            foreach (Cay q in l)
                for (int i = 0; i < 2; i++)                            // mỗi cây là hai miếng chữ thập như cây dựng sẵn
                {
                    float g = q.goc + i * Mathf.PI / 2f;
                    Vector3 p = q.p - goc, h = new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)) * (q.rong * 0.5f), ph = Vector3.Cross(Vector3.up, h).normalized, len = Vector3.up * q.cao;
                    int k = v.Count;
                    v.Add(p - h + len); v.Add(p + h + len); v.Add(p - h); v.Add(p + h);
                    u.Add(new Vector2(0, 1)); u.Add(new Vector2(1, 1)); u.Add(new Vector2(0, 0)); u.Add(new Vector2(1, 0));
                    for (int j = 0; j < 4; j++) { n.Add(ph); c.Add(q.mau); u1.Add(new Vector2(j < 2 ? 0.99f : -0.03f, q.pha)); }
                    List<int> x = t[q.loai]; x.Add(k); x.Add(k + 1); x.Add(k + 2); x.Add(k + 2); x.Add(k + 1); x.Add(k + 3);
                }
            Mesh m = new Mesh { name = "rung" + so, indexFormat = v.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, u); m.SetUVs(1, u1);
            List<Material> mt = new List<Material>();
            for (int i = 0; i < 6; i++) if (t[i].Count > 0) mt.Add(vl[i]);
            m.subMeshCount = mt.Count;
            for (int i = 0, k = 0; i < 6; i++) if (t[i].Count > 0) m.SetTriangles(t[i], k++);
            m.RecalculateBounds(); m.UploadMeshData(true);
            GameObject o = new GameObject("Rung" + so); o.transform.SetParent(cha, false); o.transform.position = goc;
            o.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = mt.ToArray(); r.lightProbeUsage = LightProbeUsage.Off;
            return o;
        }
    }
}
