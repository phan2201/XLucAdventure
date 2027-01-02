using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace XLuc
{
    /// <summary>
    /// Người đi bộ trên vỉa hè: dựng bằng lưới tính ra trong mã (chưa có mẫu người miễn phí hợp), tay chân vung theo bước.
    /// Xe mình lao tới thì nhảy tránh; đèn đỏ thì có người băng qua đường.
    /// </summary>
    public partial class TroChoi
    {
        class NguoiBo
        {
            public Transform t, chanT, chanP, tayT, tayP;
            public float s, o, oMuon, toc, pha, nhay, nga, hen, phanXa = .75f;      // phanXa: thấy xe trước mấy giây thì nhảy né
            public int chieu;          // 1 cùng chiều mình, -1 ngược lại
            public int qua;            // khác 0: đang băng qua đường, dấu là hướng đi
            public float huong;
        }
        readonly List<NguoiBo> nguoiBo = new List<NguoiBo>();
        readonly Stack<NguoiBo>[] khoBo = { new Stack<NguoiBo>(), new Stack<NguoiBo>(), new Stack<NguoiBo>(), new Stack<NguoiBo>() };
        readonly Dictionary<NguoiBo, int> kieuBo = new Dictionary<NguoiBo, int>();
        Transform chaBo;
        Material matBo;
        float henBo;
        static readonly Mesh[] luoiThan = new Mesh[4], luoiTay = new Mesh[4], luoiChan = new Mesh[4];

        void XoaNguoiBo()
        {
            foreach (NguoiBo p in nguoiBo) Cat(p);
            nguoiBo.Clear();
        }
        void Cat(NguoiBo p) { p.t.gameObject.SetActive(false); khoBo[kieuBo[p]].Push(p); }

        void DiBoHe(float dt)
        {
            if ((henBo -= dt) <= 0) { henBo = .25f; ThemNguoiBo(); }
            for (int i = nguoiBo.Count - 1; i >= 0; i--)
            {
                NguoiBo p = nguoiBo[i];
                float x = p.s - S;
                if (x < -45f || x > 190f) { Cat(p); nguoiBo.RemoveAt(i); continue; }
                BuocNguoi(p, x, dt);
            }
        }

        void ThemNguoiBo()
        {
            float dong = d.Dong(S + 60f);
            int can = d.NhaQuanh(S + 60f) < 8 ? 0 : Mathf.RoundToInt(Mathf.Lerp(2f, 24f, Mathf.InverseLerp(.2f, .9f, dong)));
            bool dau = nguoiBo.Count == 0;
            for (int lan = 0; lan < (dau ? 40 : 3) && nguoiBo.Count < can; lan++)
            {
                float s = S + (dau ? Random.Range(15f, 180f) : Random.Range(140f, 185f));
                if (s > d.Dich || d.TrenCau(s, 12f) && d.Rong(s) < 5f) continue;
                int ben = Random.value < .6f ? 1 : -1;
                if (!LoiDi(s, ben, out float lech)) continue;
                int k = Random.Range(0, 4);
                NguoiBo p = khoBo[k].Count > 0 ? khoBo[k].Pop() : TaoNguoi(k);
                p.t.gameObject.SetActive(true);
                p.s = s; p.o = p.oMuon = lech; p.chieu = Random.value < .5f ? 1 : -1; p.toc = Random.Range(1.05f, 1.55f);
                p.pha = Random.Range(0f, 6f); p.nhay = p.nga = p.hen = 0; p.qua = 0; p.huong = d.Huong(s) + (p.chieu > 0 ? 0 : 180f);
                nguoiBo.Add(p);
            }
        }

        /// <summary>Tìm lối còn trống trên vỉa hè: không vướng tường, xe đậu, hàng quán.</summary>
        bool LoiDi(float s, int ben, out float lech)
        {
            float r = d.Rong(s); int dau = Random.Range(0, 5);      // mỗi người một lối, khỏi đi xuyên nhau
            for (int i = 0; i < 5; i++)
            {
                lech = ben * (r + .75f + (i + dau) % 5 * .5f);
                Vector3 p = d.Diem(s, lech);
                if (!MatDat.ChanNguoi(dat.Loai(p)) && !vatPho.Vuong(p, .75f)) return true;
            }
            lech = 0; return false;
        }

        void BuocNguoi(NguoiBo p, float x, float dt)
        {
            if (p.nga > 0) { p.nga -= dt; return; }
            bool chay = CheDoHienTai == CheDo.Chay && V > 3f;
            float di = 0, dO = 0;
            if (p.qua != 0)
            {
                dO = p.qua * 1.9f;
                if (p.o * p.qua > d.Rong(p.s) + .9f) { p.qua = 0; p.oMuon = p.o; p.hen = 0; }
            }
            else
            {
                if ((p.hen -= dt) <= 0)
                {
                    p.hen = .35f;
                    int ben = p.o > 0 ? 1 : -1;
                    Vector3 toi = d.Diem(p.s + p.chieu * 1.3f, p.oMuon);
                    if (MatDat.ChanNguoi(dat.Loai(toi)) || vatPho.Vuong(toi, .6f))
                    {
                        if (LoiDi(p.s + p.chieu * 1.3f, ben, out float l) && Mathf.Abs(l - p.o) < 2.2f) p.oMuon = l;
                        else p.chieu = -p.chieu;
                    }
                    // đèn vừa đỏ thì có người băng qua, đi trước mũi xe đang dừng
                    for (int i = 0; i < d.Nga.Length; i++)
                    {
                        float cho = d.Nga[i] - 7.5f, t = Mathf.Repeat(Time.time + i * 11.3f, ChuKy);
                        if (Mathf.Abs(p.s - cho) < 9f && Mathf.Abs(p.s - cho) > 1f) p.chieu = p.s < cho ? 1 : -1;
                        if (Mathf.Abs(p.s - cho) < 1.2f && d.Rong(cho) < 9f && Ca != CaVu.KiemTra && Mathf.Abs(p.s - S - 1f) > 2.5f && t > Xanh + Vang + .4f && t < Xanh + Vang + 2.5f) p.qua = -ben;
                    }
                }
                di = p.chieu * p.toc;
                dO = Mathf.Clamp((p.oMuon - p.o) * 3f, -1.1f, 1.1f);
            }
            // thấy xe mình lao tới thì nhảy né ra xa
            Vector3 cach = d.Diem(p.s, p.o) - viTri; cach.y = 0;
            float truoc = Vector3.Dot(cach, Toi), ngang = Vector3.Dot(cach, Phai);
            if (chay && truoc > 0 && truoc < V * p.phanXa && Mathf.Abs(ngang) < 1.1f) { p.nhay = .7f; p.huong = huongXe + (ngang >= 0 ? 90f : -90f); }
            if (p.nhay > 0)
            {
                p.nhay -= dt;
                float h = (p.huong - d.Huong(p.s)) * Mathf.Deg2Rad;
                di = Mathf.Cos(h) * 3.1f; dO = Mathf.Sin(h) * 3.1f;
            }
            Vector3 moi = d.Diem(p.s + di * dt, p.o + dO * dt);
            if (p.qua != 0 || !MatDat.ChanNguoi(dat.Loai(moi))) { p.s += di * dt; p.o += dO * dt; } else di = dO = 0;
            if (p.nhay <= 0 && (di != 0 || dO != 0))
                p.huong = Mathf.MoveTowardsAngle(p.huong, d.Huong(p.s) + Mathf.Atan2(dO, di) * Mathf.Rad2Deg, 300f * dt);
            p.pha += Mathf.Sqrt(di * di + dO * dO) * dt * 4.1f;
            if (chay && cach.magnitude < .62f && V > 4f)
            {
                p.nga = 3.5f; amThanh.Keu("vang");
                NgaXe("Đụng người đi bộ!", -Toi, V * .6f, false);
            }
        }

        void XepNguoiBo()
        {
            foreach (NguoiBo p in nguoiBo)
            {
                Vector3 v = d.Diem(p.s, p.o);
                float mep = Mathf.Abs(p.o) - d.Rong(p.s);
                v.y = mep <= 0 ? v.y + Duong.Khum(p.o) : Mathf.Lerp(v.y + Duong.Khum(p.o), dat.Cao(v.x, v.z, v.y), Mathf.Clamp01(mep / .5f));
                float nga = p.nga > 0 ? Mathf.Clamp01(Mathf.Min(3.5f - p.nga, p.nga) * 2.2f) : 0, b = Mathf.Sin(p.pha) * (p.nhay > 0 ? 46f : 27f) * (1 - nga);
                v.y += Mathf.Abs(Mathf.Cos(p.pha)) * .025f + nga * .12f;
                p.t.SetPositionAndRotation(v, Quaternion.Euler(0, p.huong, 0) * Quaternion.Euler(-84f * nga, 0, 0));
                p.chanT.localRotation = Quaternion.Euler(b, 0, 0); p.chanP.localRotation = Quaternion.Euler(-b, 0, 0);
                p.tayT.localRotation = Quaternion.Euler(-b * .75f, 0, -5f); p.tayP.localRotation = Quaternion.Euler(b * .75f, 0, 5f);
            }
        }

        // ---------- dựng hình người ----------
        class Nan
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>();
            /// <summary>Khối tròn xoay quanh trục đứng: mỗi vòng là (cao, bán kính ngang, bán kính dọc, lệch trước).</summary>
            public Nan Tron(Color m, float x, params (float y, float a, float b, float z)[] v4)
            {
                const int q = 12; int k = v.Count;
                for (int i = 0; i < v4.Length; i++)
                    for (int j = 0; j <= q; j++)
                    {
                        float g = j * Mathf.PI * 2 / q, cs = Mathf.Cos(g), sn = Mathf.Sin(g);
                        v.Add(new Vector3(x + cs * v4[i].a, v4[i].y, v4[i].z + sn * v4[i].b));
                        int i0 = Mathf.Max(0, i - 1), i1 = Mathf.Min(v4.Length - 1, i + 1);
                        float dy = v4[i1].y - v4[i0].y, dr = (v4[i1].a + v4[i1].b - v4[i0].a - v4[i0].b) * .5f;
                        n.Add(new Vector3(cs * dy, -dr, sn * dy).normalized * (dy < 0 ? -1 : 1)); c.Add(m);
                    }
                for (int i = 0; i < v4.Length - 1; i++)
                    for (int j = 0; j < q; j++) { int a = k + i * (q + 1) + j, b = a + q + 1; bool x2 = v4[i + 1].y >= v4[i].y; Mat(a, b, a + 1, x2); Mat(a + 1, b, b + 1, x2); }
                return this;
            }
            void Mat(int a, int b, int e, bool x) { t.Add(a); t.Add(x ? b : e); t.Add(x ? e : b); }
            public Nan Cau(Color m, float x, float y, float z, float a, float b, float e)
            {
                var p = new (float, float, float, float)[8];
                for (int i = 0; i < 8; i++) { float g = -Mathf.PI / 2 + i * Mathf.PI / 7, r = Mathf.Max(.02f, Mathf.Cos(g)); p[i] = (y + Mathf.Sin(g) * b, a * r, e * r, z); }
                return Tron(m, x, p);
            }
            public Mesh Xong(string ten) { Mesh m = new Mesh { name = ten }; m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, new Vector2[v.Count]); m.SetUVs(1, new Vector2[v.Count]); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; }
        }

        static readonly Color Da = new Color(.72f, .47f, .33f), Toc = new Color(.035f, .028f, .025f), La = new Color(.80f, .68f, .44f), TrangVai = new Color(.86f, .85f, .82f), Dep = new Color(.10f, .08f, .07f);

        static void DungLuoi(int k)
        {
            if (luoiThan[k]) return;
            // 0: áo dài, nón lá; 1: đàn ông sơ mi, nón kết; 2: gánh hàng, nón lá; 3: học sinh đeo cặp
            Color ao = k == 0 ? TrangVai : k == 1 ? new Color(.28f, .42f, .58f) : k == 2 ? new Color(.44f, .24f, .32f) : TrangVai;
            Color quan = k == 0 ? TrangVai : k == 1 ? new Color(.16f, .16f, .19f) : k == 2 ? new Color(.07f, .07f, .08f) : new Color(.07f, .11f, .26f);
            Nan g = new Nan();
            if (k == 0) g.Tron(ao, 0, (.34f, .17f, .035f, .11f), (.62f, .165f, .045f, .10f), (.90f, .155f, .07f, .05f)).Tron(ao, 0, (.34f, .17f, .035f, -.11f), (.62f, .165f, .045f, -.10f), (.90f, .155f, .07f, -.05f));       // hai tà
            g.Tron(ao, 0, (.80f, .145f, .105f, 0), (.90f, .158f, .115f, 0), (1.05f, k == 0 ? .118f : .145f, .092f, 0), (1.20f, .158f, .112f, .012f), (1.34f, .175f, .10f, .005f), (1.41f, .12f, .075f, 0), (1.45f, .055f, .055f, 0));
            g.Tron(Da, 0, (1.42f, .045f, .048f, 0), (1.52f, .043f, .046f, .006f));
            g.Cau(Da, 0, 1.60f, .012f, .078f, .108f, .092f);
            g.Cau(Da, 0, 1.585f, .105f, .014f, .02f, .016f);
            g.Cau(Toc, 0, 1.635f, -.018f, .088f, .098f, .098f);
            if (k == 0 || k == 2) { g.Tron(Toc, 0, (1.10f, .03f, .018f, -.115f), (1.30f, .055f, .026f, -.115f), (1.55f, .07f, .04f, -.075f)); g.Tron(La, 0, (1.625f, .225f, .225f, 0), (1.635f, .222f, .222f, 0), (1.845f, .006f, .006f, 0)).Tron(La * .7f, 0, (1.625f, .224f, .224f, 0), (1.80f, .01f, .01f, 0)); }
            if (k == 1) g.Cau(new Color(.55f, .12f, .10f), 0, 1.675f, -.005f, .093f, .07f, .104f).Tron(new Color(.55f, .12f, .10f), 0, (1.675f, .07f, .075f, .115f), (1.69f, .06f, .065f, .11f));
            if (k == 3) { g.Cau(new Color(.62f, .10f, .12f), 0, 1.17f, -.175f, .135f, .19f, .085f); foreach (float x in new[] { -.095f, .095f }) g.Tron(new Color(.45f, .07f, .09f), x, (1.06f, .018f, .014f, .108f), (1.20f, .018f, .014f, .128f), (1.36f, .018f, .03f, .07f)); }
            if (k == 2)
                foreach (float z in new[] { -.68f, .68f })
                {
                    g.Tron(new Color(.52f, .36f, .18f), .13f, (.34f, .12f, .12f, z), (.46f, .21f, .21f, z), (.48f, .20f, .20f, z), (.44f, .02f, .02f, z));
                    g.Cau(z > 0 ? new Color(.20f, .42f, .10f) : new Color(.72f, .42f, .08f), .13f, .47f, z, .17f, .09f, .17f);
                    for (int i = 0; i < 2; i++) g.Tron(La * .6f, .13f, (.47f, .006f, .006f, z + (i * 2 - 1) * .19f), (1.38f, .006f, .006f, z));
                }
            if (k == 2) for (int i = -7; i < 8; i++) g.Cau(new Color(.50f, .34f, .16f), .13f, 1.42f - i * i * .0012f, i * .095f, .019f, .019f, .062f);
            luoiThan[k] = g.Xong("nguoi" + k);
            // chân và tay treo ở khớp, gốc toạ độ là khớp
            luoiChan[k] = new Nan().Tron(quan, 0, (.03f, .082f, .09f, 0), (-.20f, .078f, .085f, 0), (-.42f, k == 0 ? .075f : .056f, k == 0 ? .08f : .062f, 0), (-.78f, k == 0 ? .09f : .05f, k == 0 ? .10f : .055f, -.008f))
                .Tron(Da, 0, (-.76f, .034f, .038f, -.01f), (-.83f, .032f, .036f, -.01f)).Cau(Dep, 0, -.838f, .035f, .043f, .03f, .115f).Xong("chan" + k);
            bool dai = k == 0 || k == 2;
            luoiTay[k] = new Nan().Tron(ao, 0, (.045f, .042f, .046f, 0), (-.10f, .05f, .052f, 0), (-.25f, .043f, .045f, 0), (dai ? -.50f : -.27f, .036f, .038f, dai ? .02f : 0))
                .Tron(Da, 0, (-.24f, .033f, .035f, 0), (-.50f, .025f, .028f, .02f)).Cau(Da, 0, -.56f, .03f, .024f, .065f, .038f).Xong("tay" + k);
        }

        NguoiBo TaoNguoi(int k)
        {
            DungLuoi(k);
            if (!chaBo) chaBo = new GameObject("NguoiDiBo").transform;
            if (!matBo)
            {
                matBo = new Material(nap.vatLieu[System.Array.FindIndex(nap.vatLieu, m => m.name == "Pho_son")]) { name = "NguoiDiBo" };
                matBo.SetFloat("_Nham", .85f); matBo.SetFloat("_Cull", 0);
            }
            Transform g = new GameObject("Nguoi").transform;
            g.SetParent(chaBo, false);
            g.localScale = new Vector3(1, k == 1 ? 1.03f : k == 3 ? .94f : .97f, 1);
            Transform Gan(Mesh m, Vector3 p)
            {
                Transform x = new GameObject(m.name).transform; x.SetParent(g, false); x.localPosition = p;
                x.gameObject.AddComponent<MeshFilter>().sharedMesh = m; x.gameObject.AddComponent<MeshRenderer>().sharedMaterial = matBo;
                return x;
            }
            Gan(luoiThan[k], Vector3.zero);
            NguoiBo p = new NguoiBo
            {
                t = g, chanT = Gan(luoiChan[k], new Vector3(-.082f, .875f, 0)), chanP = Gan(luoiChan[k], new Vector3(.082f, .875f, 0)),
                tayT = Gan(luoiTay[k], new Vector3(-.198f, 1.345f, 0)), tayP = Gan(luoiTay[k], new Vector3(.198f, 1.345f, 0))
            };
            kieuBo[p] = k;
            return p;
        }
    }
}
