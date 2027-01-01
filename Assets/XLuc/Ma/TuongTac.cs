using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace XLuc
{
    /// <summary>Xe cộ, chó, báo thủ, ổ gà, bãi cát và các pha bất ngờ trên đường.</summary>
    public partial class TroChoi
    {
        enum Vai { Xe, BaoThu, Cho, ChoBay, Thung, Ngang }

        class Vat
        {
            public LoaiXe k;
            public Vai vai;
            public float s, o, o0, v, v0, pha;
            public float cao, vCao, lat, lan;        // bay, lật, nghiêng
            public float that;                       // tốc độ đang chạy thật, v là tốc độ muốn chạy
            public float vNgang, dich, hen, bien;    // tốc độ ngang, chỗ nhắm tới, hẹn giờ, bề rộng lạng
            public int tt, kieu;
            public bool gan, bocDau, bo;
            public Transform t, bong;                // bong: vệt tối dưới gầm, luôn nằm phẳng trên đường
        }
        class OGa { public float s, o; public bool dinh; public GameObject g; }
        class CaPhe { public float s, o; public bool an; public Transform t; }
        class BaiCat { public float s, dai, mep; public int ben; public bool bao; public GameObject g; }
        class HenCho { public float s; public Vat xe, cho; public int tt; }

        readonly List<Vat> xe = new List<Vat>(), them = new List<Vat>();
        readonly List<OGa> oga = new List<OGa>();
        readonly List<CaPhe> caphe = new List<CaPhe>();
        readonly List<BaiCat> cat = new List<BaiCat>();
        readonly List<HenCho> henCho = new List<HenCho>();
        readonly Queue<float> conGio = new Queue<float>();
        static readonly float[] Lan = { 1.15f, 2.35f, 3.5f };
        float baoThuGan, baoThuCao = 1f;

        void XoaDuong()
        {
            foreach (BaiCat c in cat) Destroy(c.g.GetComponent<MeshFilter>().sharedMesh);
            foreach (Transform c in kho) Destroy(c.gameObject);
            xe.Clear(); them.Clear(); oga.Clear(); caphe.Clear(); cat.Clear(); henCho.Clear(); conGio.Clear();
            baoThuGan = 0;
        }

        // ---------- rải đường, chạy tới đâu rải tới đó ----------
        const float Xa = 430f;                   // rải trước mũi xe chừng này mét
        float raiToi, catSau, henBay, henBaoThuToi, henCat, henXeCo;
        int lanCu;

        void RaiDuong()
        {
            foreach (float g in new[] { 260f, 540f, 770f }) conGio.Enqueue(d.DauCau + g);
            conGio.Enqueue(10530f);
            raiToi = S + 95f; catSau = S + 260f; lanCu = 1; henCat = S + 300f;
            henBaoThuToi = S + Random.Range(260f, 620f);
            henBay = S + Random.Range(300f, 900f);
            RaiTiep();
            GiuXeCo(true);
        }

        /// <summary>Chỗ đứng trên làn mình: đường quê ba làn tưởng tượng, quốc lộ thì chia đều từ dải phân cách ra lề.</summary>
        float LanO(float s, int i)
        {
            float g = d.Giua(s), r = d.Rong(s);
            if (g <= 0 && r < 5f) return Lan[i];
            float a = g > 0 ? g + .95f : 1.15f;
            return Mathf.Lerp(a, r - 1f, i / 2f);
        }

        void RaiTiep()
        {
            while (raiToi < S + Xa && raiToi < d.Dich - 70f)
            {
                float s = raiToi, u = s / d.Dich, r = Random.value, dong = d.Dong(s);
                int l;
                do l = Random.Range(0, 3); while (l == lanCu && Random.value < .6f);
                lanCu = l;
                bool trenCau = d.TrenCau(s), pho = d.Rong(s) > 6.4f, nga = GanNgaTu(s, 40f);
                float g = d.Giua(s), lech = pho ? LanO(s, Random.Range(0, 2)) : Random.Range(1.05f, 2.6f);
                if (!pho && r < .15f || pho && r < .12f)
                {
                    Vat x = ThemXe("xt", s + 30, pho ? LanO(s, 1) : Random.value < .4f ? Random.Range(1.2f, 1.5f) : 2.6f);     // nép hẳn một bên, chừa khe cho xe máy lách
                    if (x != null && Random.value < .4f) x.kieu = 1;                   // thùng xe cột lỏng, sắp rơi đồ
                    s += 12f;
                }
                else if (r < (pho ? .34f : .28f))
                {
                    Vat x = ThemXe("xv", s + 20, lech);
                    if (x != null && Random.value < .5f && !nga) x.kieu = 1;           // sẽ tạt lề đón khách
                    s += 8f;
                }
                else if (r < .46f) ThemXe("xg", s, LanO(s, l));
                else if (!pho && r < .58f && !trenCau && s > catSau) { ThemCat(s); catSau = s + 260f; s += 14f; }
                else if (r < (pho ? .50f : .73f) && !trenCau && !nga) ThemCho(s);
                else if (!nga && (!pho || r < .72f)) ThemOGa(s, LanO(s, l));
                if (Random.value < .26f) ThemCaPhe(s + Random.Range(12f, 24f), LanO(s, (l + 1 + Random.Range(0, 2)) % 3));
                raiToi = s + Random.Range(30f, 52f) * (1 - .2f * u) * muc.thua * Mathf.Lerp(1f, 1.9f, dong);
            }
            if (S > henBaoThuToi && S < d.Dich - 400f && !GanNgaTu(S + 300f, 60f))
            {
                henBaoThuToi = S + Random.Range(1100f, 2300f) * (DoKho == MucDo.De ? 1.5f : DoKho == MucDo.Kho ? .75f : 1f);
                BayBaoThu();
            }
            if (S > henBay)
            {
                henBay = S + Random.Range(1500f, 3200f) * (DoKho == MucDo.De ? 1.5f : DoKho == MucDo.Kho ? .75f : 1f);
                if (d.Giua(S + 200f) <= 0 && !d.TrenCau(S + 150f, 160f)) henCho.Add(new HenCho { s = S });
            }
            // trong phố: lâu lâu có xe từ hẻm băng ngang
            if (S > henCat)
            {
                float s = S + 20f + V * 2.6f;
                henCat = S + Random.Range(380f, 900f) * muc.thua;
                if (d.NhaQuanh(s) > 14 && !d.TrenCau(s) && !GanNgaTu(s, 50f) && V > 10f && d.Giua(s) < 2.6f)
                {
                    Vat x = XeNgang(s, true);
                    if (x != null) { x.v0 = Mathf.Abs(x.vNgang) * .55f; x.vNgang = Mathf.Sign(x.vNgang) * 4.6f; manHinh.Bao("Xe băng ra đường!", false); amThanh.Keu("coi"); GhiViec("bang-ngang"); }
                }
            }
        }

        /// <summary>Giữ cho quanh mình luôn đủ xe: đồng quê lưa thưa, vào phố thì dày đặc.</summary>
        void GiuXeCo(bool dau)
        {
            if (!dau && (henXeCo -= Time.deltaTime) > 0) return;
            henXeCo = .12f;
            float s1 = S + Xa * .6f, dong = d.Dong(s1), he = muc.thua > 1.4f ? .72f : muc.thua > 1.2f ? .9f : 1f;
            bool doi = d.Giua(s1) > 0;
            int cung = 0, nguoc = 0;
            foreach (Vat f in xe) { if (f.vai != Vai.Xe || f.s < S - 10) continue; if (f.v0 > 0) cung++; else nguoc++; }
            int canCung = Mathf.RoundToInt(Mathf.Lerp(3.5f, doi ? 46f : 30f, dong) * he), canNguoc = Mathf.RoundToInt(Mathf.Lerp(6f, doi ? 34f : 24f, dong) * he);
            for (int lan = 0; lan < (dau ? 60 : 2); lan++)
            {
                bool c = cung < canCung;
                if (!c && nguoc >= canNguoc) break;
                float s = dau ? Random.Range(S + 70f, S + Xa) : S + Random.Range(Xa - 30f, Xa + 15f);
                if (s > d.Cuoi - 20f) break;
                float r = d.Rong(s), g = d.Giua(s), lech;
                bool may = Random.value < Mathf.Lerp(.66f, .80f, dong);
                string ten = c ? (may ? "xm" : "oc") : (may ? "xn" : "xc");
                if (c) lech = g > 0 || r > 5f ? Mathf.Lerp(g + (may ? .7f : 1.2f), r - (may ? .6f : 1.5f), may ? Random.Range(.1f, 1f) : Random.Range(0f, .55f)) : may ? Random.Range(.9f, 3.9f) : Random.Range(1.3f, 2.2f);
                else if (g > 0 || r > 5f) lech = -Mathf.Lerp(g + (may ? .7f : 1.2f), r - 1f, Random.value);
                else lech = Random.value < .45f ? (may ? -Random.Range(.42f, .75f) : -Random.Range(.86f, 1.12f)) : -Random.Range(1.7f, 3f);     // gần một nửa chạy ôm sát vạch tim đường
                LoaiXe k = Loai(ten);
                bool vuong = false;
                foreach (Vat f in xe) if (f.vai == Vai.Xe && Mathf.Abs(f.s - s) < 5.5f + Mathf.Max(f.k.dai, k.dai) && Mathf.Abs(f.o - lech) < f.k.nuaRong + k.nuaRong + .25f) { vuong = true; break; }
                if (vuong) { if (!dau) break; continue; }
                Vat x = ThemXe(ten, s, lech);
                if (x == null) break;
                x.v = x.v0 = k.tocDo * (c ? Random.Range(.78f, 1.28f) : Random.Range(.8f, 1.2f)) * Mathf.Lerp(1f, .86f, dong);
                if (c) cung++; else nguoc++;
            }
        }

        bool GanNgaTu(float s, float them) { foreach (float j in d.Nga) if (Mathf.Abs(s - j) < them) return true; return false; }

        /// <summary>Dọn trống quanh chỗ vừa té để sống lại khỏi bị tông tiếp.</summary>
        void DonQuanh()
        {
            foreach (Vat f in xe) if (f.s > S - 45f && f.s < S + 80f) f.bo = true;
            foreach (OGa p in oga) if (p.s > S - 5f && p.s < S + 60f) p.dinh = true;
            foreach (BaiCat c in cat) if (c.s + c.dai > S - 5f && c.s < S + 50f) { c.mep = 9f; c.bao = true; }
            foreach (BaiCat c in cat) if (c.mep >= 9f && c.g) c.g.SetActive(false);
            foreach (HenCho h in henCho) h.tt = 3;
            raiToi = Mathf.Max(raiToi, S + 90f);
        }

        void DonSau()
        {
            for (int i = xe.Count - 1; i >= 0; i--)
            {
                float x = xe[i].s - S;
                if (!xe[i].bo && x > -62f && x < 760f) continue;
                Destroy(xe[i].t.gameObject);
                xe.RemoveAt(i);
            }
            for (int i = oga.Count - 1; i >= 0; i--) if (oga[i].s < S - 25f) { Destroy(oga[i].g); oga.RemoveAt(i); }
            for (int i = caphe.Count - 1; i >= 0; i--) if (caphe[i].an || caphe[i].s < S - 12f) { Destroy(caphe[i].t.gameObject); caphe.RemoveAt(i); }
            for (int i = cat.Count - 1; i >= 0; i--) if (cat[i].s + cat[i].dai < S - 25f) { Destroy(cat[i].g.GetComponent<MeshFilter>().sharedMesh); Destroy(cat[i].g); cat.RemoveAt(i); }
            henCho.RemoveAll(h => h.tt == 3);
        }

        // ---------- ngã tư có đèn ----------
        const float ChuKy = 32f, Xanh = 17f, Vang = 3f;
        readonly float[] henNgang = new float[24];

        /// <summary>0 xanh, 1 vàng, 2 đỏ cho chiều mình chạy.</summary>
        int MauDen(int i)
        {
            float t = Mathf.Repeat(Time.time + i * 11.3f, ChuKy);
            return t < Xanh ? 0 : t < Xanh + Vang ? 1 : 2;
        }

        void XepDen()
        {
            for (int i = 0; i < denDuong.Length; i++)
            {
                DenDuong e = denDuong[i];
                float x = e.s - S;
                bool gan = x > -40f && x < 620f;
                if (e.goc.activeSelf != gan) e.goc.SetActive(gan);
                if (!gan) continue;
                int m = MauDen(i);
                foreach (Renderer r in e.doDen) r.enabled = m == 2;
                foreach (Renderer r in e.vangDen) r.enabled = m == 1;
                foreach (Renderer r in e.xanhDen) r.enabled = m == 0;
            }
        }

        void XeCatNgang(float dt)
        {
            float[] n = d.Nga;
            for (int i = 0; i < n.Length && i < henNgang.Length; i++)
            {
                float x = n[i] - S;
                if (x < -15f || x > 330f) continue;
                float t = Mathf.Repeat(Time.time + i * 11.3f, ChuKy);
                if (t < Xanh + Vang + .6f || t > ChuKy - 2.6f) continue;      // gần hết đèn đỏ thì ngưng cho kịp trống đường
                if ((henNgang[i] -= dt) > 0) continue;
                henNgang[i] = Random.Range(.45f, 1.25f) * muc.thua;
                XeNgang(n[i], false);
            }
        }

        Vat XeNgang(float j, bool le)
        {
            bool qua = Random.value < .5f, may = le || Random.value < .74f;      // qua: chạy từ trái sang phải
            float mep = d.Rong(j) + (le ? 3.2f : 24f);
            Vat x = ThemXe(may ? "xn" : "xc", j + (le ? 0 : (qua ? -1 : 1) * Random.Range(1.4f, 4.8f)), (qua ? -1 : 1) * mep, false);
            if (x == null) return null;
            x.vai = Vai.Ngang; x.v = 0; x.v0 = 0;
            x.vNgang = (qua ? 1 : -1) * Random.Range(7.5f, 10f);
            return x;
        }

        /// <summary>Xe cộ gặp đèn đỏ thì dừng trước vạch. Trả về tốc độ tối đa còn được chạy.</summary>
        float TocDoToiDen(Vat f, float v)
        {
            float[] n = d.Nga;
            for (int i = 0; i < n.Length; i++)
            {
                float con = f.v0 > 0 ? n[i] - 15f - f.k.dai - f.s : f.s - n[i] - 15f;
                if (con < -2.5f || con > 45f || MauDen(i) == 0) continue;
                if (MauDen(i) == 1 && con < v * 1.1f) continue;              // lỡ tới sát vạch thì chạy luôn
                return Mathf.Min(v, Mathf.Sqrt(Mathf.Max(0, con) * 2f * 4.5f));
            }
            return v;
        }
        Vat ThemXe(string ten, float s, float lech, bool ngay = true)
        {
            LoaiXe k = Loai(ten);
            if (k == null || !k.mau) return null;
            GameObject mau = k.mauKhac != null && k.mauKhac.Length > 0 ? k.mauKhac[Random.Range(0, k.mauKhac.Length)] : k.mau;
            Vat x = new Vat { k = k, s = s, o = lech, o0 = lech, v = k.tocDo, v0 = k.tocDo, that = k.tocDo, pha = Random.Range(0f, 6f), t = Instantiate(mau, kho).transform };
            x.bong = x.t.Find("BongChan");
            (ngay ? xe : them).Add(x);
            return x;
        }

        void ThemCho(float s)
        {
            bool trai = Random.value < .22f;
            Vat x = ThemXe("ch", s, trai && d.Giua(s) <= 0 ? -d.Rong(s) - Random.Range(-.2f, .35f) : d.Rong(s) + Random.Range(-.3f, .35f));
            if (x == null) return;
            x.vai = Vai.Cho;
            x.kieu = Random.value < .32f ? 1 : 0;       // 1: chạy ra giữa đường rồi khựng lại
        }

        void ThemOGa(float s, float lech)
        {
            GameObject g = Instantiate(mauOGa, kho);
            Vector3 a = d.Diem(s - 1.3f, lech), b = d.Diem(s + 1.3f, lech);
            g.transform.SetPositionAndRotation(d.Diem(s, lech, Duong.Khum(lech) + .02f), Quaternion.LookRotation(b - a) * Quaternion.Euler(0, Random.value < .5f ? 180 : 0, 0));
            // bà con hay cắm cành cây buộc vải đỏ vô ổ gà cho người ta thấy
            Transform c = g.transform.Find("CoBao");
            if (c) c.gameObject.SetActive(Random.value < .38f);
            oga.Add(new OGa { s = s, o = lech, g = g });
        }

        void ThemCaPhe(float s, float lech) =>
            caphe.Add(new CaPhe { s = s, o = lech, t = Instantiate(mauCaPhe, kho).transform });

        // ---------- bãi cát ----------
        void ThemCat(float s)
        {
            BaiCat c = new BaiCat { s = s, dai = Random.Range(11f, 19f), mep = Random.Range(1.5f, 2.7f), ben = Random.value < .8f ? 1 : -1 };
            const int nx = 18, nz = 40;
            Vector3[] p = new Vector3[(nx + 1) * (nz + 1)];
            Color[] m = new Color[p.Length];
            int[] t = new int[nx * nz * 6];
            for (int j = 0, k = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++, k++)
                {
                    float sz = s - 2f + (c.dai + 4f) * j / nz, lech = Mathf.Lerp(.6f, 7.6f, i / (float)nx);
                    float phu = PhuCat(c, sz, lech * c.ben), ngoai = Mathf.Clamp01((lech - 5.3f) / 1.4f);
                    // ngoài lề thì đống cát cao hẳn lên rồi vùi dần xuống đất
                    float cz = DoCaoCat(phu) + Mathf.Sin(Mathf.Clamp01((lech - 4.6f) / 3f) * Mathf.PI) * .34f * phu - ngoai * .10f;
                    p[k] = d.Diem(sz, lech * c.ben, Mathf.Max(-.02f, Duong.Khum(Mathf.Min(lech, 5f))) + .012f + cz + (Mathf.PerlinNoise(sz * .7f, lech * .9f) - .5f) * .05f * phu);
                    m[k] = new Color(1, 1, 1, phu * (1 - .9f * Mathf.Clamp01((lech - 6.6f) / 1f)));
                }
            for (int j = 0, q = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + nx + 1;
                    int[] v = c.ben > 0 ? new[] { a, b, a + 1, a + 1, b, b + 1 } : new[] { a, a + 1, b, a + 1, b + 1, b };
                    v.CopyTo(t, q); q += 6;
                }
            Mesh me = new Mesh { name = "BaiCat", vertices = p, colors = m, triangles = t };
            me.RecalculateNormals(); me.RecalculateBounds();
            c.g = new GameObject("BaiCat");
            c.g.transform.SetParent(kho, false);
            c.g.AddComponent<MeshFilter>().sharedMesh = me;
            MeshRenderer r = c.g.AddComponent<MeshRenderer>();
            r.sharedMaterial = vatLieuCat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cat.Add(c);
        }

        static float DoCaoCat(float phu) => .11f * phu * phu;

        /// <summary>Độ phủ cát 0..1: lưỡi cát liếm từ lề ra, giữa bãi thì ra xa nhất.</summary>
        static float PhuCat(BaiCat c, float s, float lech)
        {
            float u = (s - c.s) / c.dai;
            if (u < -.15f || u > 1.15f) return 0;
            float ra = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI)), .6f);
            float mep = Mathf.Lerp(5.6f, c.mep, ra) + (Mathf.PerlinNoise(s * .45f, c.s) - .5f) * 1.1f;
            return Mathf.Clamp01((lech * c.ben - mep) / 1.3f) * Mathf.Clamp01(ra * 3f);
        }

        float PhuCatTai(float s, float lech)
        {
            float m = 0;
            foreach (BaiCat c in cat) m = Mathf.Max(m, PhuCat(c, s, lech));
            return m;
        }

        float CaoCat(float s, float lech) => DoCaoCat(PhuCatTai(s, lech));

        void ChayTrenCat(float dt, float lai)
        {
            foreach (BaiCat c in cat)
                if (!c.bao && c.ben > 0 && c.s - S < 62f && c.s > S) { c.bao = true; manHinh.Bao("Cát tràn đường!", false); GhiViec("cat"); }
            float m = cao > 0 ? 0 : PhuCatTai(S, o);
            phuCat += (m - phuCat) * (1 - Mathf.Exp(-dt * 14f));
            if (phuCat < .05f) { truot = Mathf.Max(0, truot - dt); return; }
            // cát níu bánh, lái lờ đờ; chạy nhanh mà bẻ lái hay bóp phanh là trượt
            if (V > 9f) V -= 5.5f * phuCat * dt;
            oMuon += Mathf.Sin(T * 6.3f) * phuCat * 1.0f * dt;
            bool gap = Mathf.Abs(lai) > .3f || Phanh > .45f;
            truot = gap && V * 3f > 58f && phuCat > .45f ? truot + dt : Mathf.Max(0, truot - dt * .5f);
            if (truot > .34f) { truot = 0; DungCham("Trượt cát!", false); }
        }

        // ---------- mỗi bước thời gian ----------
        void ChayXeCo(float dt)
        {
            if (CheDoHienTai == CheDo.Chay) { GoiChuyen(dt); RaiTiep(); }
            GiuXeCo(false);
            XeCatNgang(dt);
            float gan = 0;
            for (int i = 0; i < xe.Count; i++)
            {
                Vat f = xe[i];
                float x = f.s - S;
                if (f.bo || x > 470f || x < -60f) { if (!f.bo) f.s += f.v * dt; continue; }
                switch (f.vai)
                {
                    case Vai.Cho: ChoBangDuong(f, x, dt); break;
                    case Vai.ChoBay: ChoDangBay(f, dt); break;
                    case Vai.Thung: ThungLan(f, dt); break;
                    case Vai.Ngang: f.o += f.vNgang * dt; if (Mathf.Abs(f.o) > d.Rong(f.s) + 26f) f.bo = true; break;
                    case Vai.BaoThu:
                        LangLach(f, dt);
                        gan = Mathf.Max(gan, Mathf.Clamp01(1f - Mathf.Abs(x + 1f) / 95f));
                        if (x > -40 && x < 60) baoThuCao = Mathf.Lerp(baoThuCao, x > 0 ? 1.18f : .84f, 1 - Mathf.Exp(-dt * 9f));
                        break;
                    default: XeThuong(f, x, dt); break;
                }
            }
            baoThuGan = gan * gan;
            if (them.Count > 0) { xe.AddRange(them); them.Clear(); }
            DonSau();
        }

        void XeThuong(Vat f, float x, float dt)
        {
            f.v = Mathf.MoveTowards(f.v, f.v0, dt * 5f);      // bị húc thì vọt lên rồi về lại tốc độ cũ
            float vf = f.v;
            if (f.v0 > 0)
            {
                // xe phía sau tới gần thì giảm ga theo mình, không húc đuôi
                if (x < 0 && x > -f.k.dai - 14f && Mathf.Abs(f.o - o) < f.k.nuaRong + .6f) vf = Mathf.Min(vf, Mathf.Max(0, V + (-x - f.k.dai - 7f) * .8f));
                if (f.k.ten == "xv" && f.kieu == 1 && x < 46f && x > 8f)
                {
                    f.kieu = 2; f.v0 = 4.5f;
                    manHinh.Bao("Xe khách tạt lề!", false); amThanh.Keu("coi");
                }
                if (f.k.ten == "xv" && f.kieu == 2) { f.v = Mathf.MoveTowards(f.v, f.v0, dt * 6f); float le = d.Rong(f.s) - 1.15f; f.o = Mathf.MoveTowards(f.o, le, dt * 2f); f.lan = Mathf.Lerp(f.lan, f.o < le - .1f ? 9f : 0, dt * 5f); }
                // cùng chiều mà chạy sau xe chậm hơn thì bám theo, khỏi chui vào nhau
                foreach (Vat g in xe)
                    if (g != f && g.vai == Vai.Xe && g.v0 > 0 && g.v < vf && g.s > f.s && g.s - f.s < f.k.dai + 3f && Mathf.Abs(g.o - f.o) < g.k.nuaRong + f.k.nuaRong + .1f) vf = g.v;
                vf = Mathf.Min(vf, TocDoToiDen(f, vf));
                // dừng hẳn sau xe đang đứng
                foreach (Vat g in xe) if (g != f && g.vai == Vai.Xe && g.v0 > 0 && g.s > f.s && g.s - f.s < f.k.dai + 9f && Mathf.Abs(g.o - f.o) < g.k.nuaRong + f.k.nuaRong + .1f) vf = Mathf.Min(vf, Mathf.Max(0, (g.s - f.s - f.k.dai - .9f) * 1.6f) + (g.that > 2f ? g.that : 0));
                if (f.k.ten == "xt" && f.kieu == 1 && x < 40f && x > 20f) { f.kieu = 2; RoiThung(f); }
            }
            else
            {
                // ngược chiều: gặp xe chậm phía trước thì giảm ga, khỏi chui vào nhau
                vf = -TocDoToiDen(f, -vf);
                foreach (Vat g in xe)
                    if (g != f && g.v0 < 0 && g.vai == Vai.Xe && g.s < f.s && f.s - g.s < g.k.dai + 8f && Mathf.Abs(g.o - f.o) < g.k.nuaRong + f.k.nuaRong + .1f) vf = Mathf.Max(vf, Mathf.Min(0, -Mathf.Max(0, f.s - g.s - g.k.dai - .9f) * 1.6f + (g.that < -2f ? g.that : 0)));
            }
            f.that = Mathf.MoveTowards(f.that, vf, dt * 12f);
            if (Mathf.Abs(f.that) > Mathf.Abs(vf)) f.that = Mathf.MoveTowards(f.that, vf, dt * 30f);
            f.s += f.that * dt;
            // đường hẹp lại hay phình ra thì xe dạt theo
            if (Mathf.Abs(f.o0) > d.Rong(f.s) - .8f) f.o0 = f.o = Mathf.MoveTowards(f.o0, Mathf.Sign(f.o0) * (d.Rong(f.s) - 1f), dt * 2.2f);
            else if (d.Giua(f.s) > 0 && Mathf.Abs(f.o0) < d.Giua(f.s) + f.k.nuaRong + .25f) f.o0 = f.o = Mathf.MoveTowards(f.o0, Mathf.Sign(f.o0) * (d.Giua(f.s) + f.k.nuaRong + .4f), dt * 2.2f);
            if (f.k.ten == "xg" || f.k.ten == "xn" || f.k.ten == "xm") f.o = f.o0 + Mathf.Sin(T * .8f + f.pha) * (f.o0 > -1f && f.o0 < 0 ? .12f : .22f);
        }

        // ---------- chó ----------
        void ChoBangDuong(Vat f, float x, float dt)
        {
            if (f.tt == 0)
            {
                // đợi xe mình tới đủ gần rồi mới lao ra, chạy nhanh thì nó canh từ xa hơn
                float tg = 1.5f / muc.cho;
                if (x > Mathf.Max(17f, V * tg) || x < 2f) return;
                f.tt = 1;
                f.dich = Mathf.Clamp(o + Random.Range(-.45f, .45f), d.Giua(f.s) + .7f, d.Rong(f.s) - .55f);
                f.vNgang = Mathf.Clamp(Mathf.Abs(f.dich - f.o) / Mathf.Max(.55f, x / Mathf.Max(V, 9f) - (f.kieu == 1 ? .35f : 0)), 1.9f, 5.2f * muc.cho);
                f.hen = f.kieu == 1 ? Random.Range(.55f, .9f) : 0;
                if (Random.value < .5f) amThanh.Keu("sua");
                GhiViec("cho");
                return;
            }
            float huong = f.o0 > 0 ? -1 : 1;
            bool toiNoi = (f.dich - f.o) * huong <= 0;
            if (f.kieu == 1 && toiNoi && f.hen > 0) { f.hen -= dt; f.tt = 2; return; }      // đứng ngó
            f.tt = 1;
            f.o += huong * f.vNgang * dt;
            if (Mathf.Abs(f.o) > d.Rong(f.s) + 2f || d.Giua(f.s) > 0 && f.o < d.Giua(f.s)) f.bo = true;
        }

        /// <summary>Lo các pha hẹn sẵn: bầy báo thủ, ô tô ngược chiều tông chó văng về phía mình.</summary>
        void GoiChuyen(float dt)
        {
            foreach (HenCho h in henCho)
            {
                if (h.tt == 3 || S < h.s) continue;
                if (h.tt == 0)
                {
                    foreach (Vat f in xe)
                        if (f.k.ten == "xc" && f.v < 0 && f.s - S > 95 && f.s - S < 260 && (h.xe == null || f.s < h.xe.s)) h.xe = f;
                    if (h.xe == null) h.xe = ThemXe("xc", S + 270f, -1.05f, false);
                    if (h.xe == null) { h.tt = 3; continue; }
                    h.tt = 1;
                }
                else if (h.tt == 1)
                {
                    float x = h.xe.s - S;
                    if (x < 20f) { h.tt = 3; continue; }
                    // chó phóng ra trước đầu ô tô chừng một giây
                    if (x > 52f + V * 1.15f) continue;
                    float vx = Mathf.Abs(h.xe.v);
                    h.cho = ThemXe("ch", h.xe.s - vx * 1.0f, -5.4f, false);
                    if (h.cho == null) { h.tt = 3; continue; }
                    h.cho.vai = Vai.Cho; h.cho.tt = 1; h.cho.dich = 9f; h.cho.v = 0;
                    h.cho.vNgang = h.xe.o + 5.4f;
                    h.tt = 2;
                }
                else if (h.cho.s >= h.xe.s - .25f)
                {
                    h.tt = 3;
                    Vat c = h.cho;
                    float x = c.s - S;
                    c.vai = Vai.ChoBay; c.tt = 0;
                    c.v = -11.5f; c.vCao = 6.2f; c.cao = .25f;
                    // nhắm vào chỗ mình đang chạy, lệch chút cho còn đường né
                    float tg = Mathf.Max(.5f, x / (V + 11.5f));
                    c.vNgang = (Mathf.Clamp(o + Random.Range(-.4f, .4f), .7f, 4f) - c.o) / tg;
                    h.xe.v = -6f;
                    chamLai = .55f;
                    amThanh.Keu("vang"); amThanh.Keu("coi");
                    hieuUng.Bui(d.Diem(c.s, c.o, .5f), -HuongChay() * 6f, 12, new Color(.6f, .5f, .4f, .5f));
                    manHinh.Bao("Chó bay!", true);
                    GhiViec("cho-bay");
                }
            }
        }

        void ChoDangBay(Vat f, float dt)
        {
            f.s += f.v * dt;
            if (f.tt == 0)
            {
                f.o += f.vNgang * dt;
                f.vCao -= 12.5f * dt; f.cao += f.vCao * dt; f.lat += 640f * dt;
                if (f.cao > 0) return;
                f.cao = 0; f.vCao = f.vCao < -2.5f ? -f.vCao * .38f : 0; f.v *= .6f; f.vNgang *= .45f;
                hieuUng.Bui(d.Diem(f.s, f.o, .1f), -HuongChay() * 3f, 7, new Color(.55f, .46f, .37f, .45f));
                if (f.vCao == 0) { f.tt = 1; f.hen = 1.1f; }
            }
            else if (f.tt == 1)
            {
                // trượt một đoạn rồi lồm cồm bò dậy
                f.v = Mathf.MoveTowards(f.v, 0, dt * 9f);
                f.lat = Mathf.MoveTowardsAngle(f.lat, 0, dt * 420f);
                if ((f.hen -= dt) <= 0) { f.tt = 2; f.v = 0; f.o0 = -1; amThanh.Keu("sua"); }
            }
            else
            {
                f.lat = 0; f.o += 4.2f * dt;
                if (f.o > 6.5f) f.bo = true;
            }
        }

        // ---------- báo thủ ----------
        void BayBaoThu()
        {
            int n = DoKho == MucDo.De ? 2 : Random.Range(2, 4) + (DoKho == MucDo.Kho ? 1 : 0);
            float s = S + 300f, g = d.Giua(s);
            for (int i = 0; i < n; i++)
            {
                // đường có dải phân cách thì tụi nó chạy ngược chiều ngay bên làn mình
                Vat f = ThemXe("bt", s, g > 0 ? Random.Range(g + 1.6f, d.Rong(s) - 1.6f) : -Random.Range(.5f, 1.3f), false);
                if (f == null) return;
                f.vai = Vai.BaoThu;
                f.v = f.v0 = f.k.tocDo - Random.Range(0f, 4f);
                f.bien = muc.lang * Random.Range(.75f, 1.05f);
                f.pha = Random.Range(0f, 6f);
                f.hen = Random.Range(1.7f, 2.5f);           // nhịp lạng
                f.bocDau = Random.value < .34f;
                s += Random.Range(7f, 13f);
            }
            manHinh.Bao(g > 0 ? "Báo thủ chạy ngược chiều!" : "Báo thủ tới kìa!", true);
            amThanh.Keu("coi");
            GhiViec("bao-thu");
        }

        void LangLach(Vat f, float dt)
        {
            float muon = f.o0 + Mathf.Sin(T * f.hen + f.pha) * f.bien;
            // né xe khác: vượt xe cùng chiều nó thì lấn qua làn mình, gặp xe làn mình thì ép về
            float gd = d.Giua(f.s), tran = gd > 0 ? d.Rong(f.s) - .6f : 9f, san = gd > 0 ? gd + .6f : -4.1f;
            if (gd > 0) muon = Mathf.Clamp(muon, san, tran);
            foreach (Vat g in xe)
            {
                float x = f.s - g.s;
                if (g == f || g.bo || x < -1f || x > 24f) continue;
                if (gd > 0) { if (g.vai == Vai.Xe && Mathf.Abs(g.o - muon) < g.k.nuaRong + .75f && g.o > 0) muon = g.o + (f.o > g.o ? 1 : -1) * (g.k.nuaRong + .8f); }
                else if (g.vai == Vai.Xe && g.v < 0) { if (x < 16f && g.o < 1f) san = Mathf.Max(san, g.o + g.k.nuaRong + .62f); }
                else if (g.vai == Vai.Xe && g.v > 0) tran = Mathf.Min(tran, g.o - g.k.nuaRong - .6f);
                else if (g.vai == Vai.BaoThu && x > 0 && x < 4f && Mathf.Abs(g.o - f.o) < .9f) muon += f.o > g.o ? .9f : -.9f;
            }
            muon = Mathf.Min(Mathf.Max(muon, san), tran);
            float cu = f.o;
            f.o = Mathf.MoveTowards(f.o, Mathf.Lerp(f.o, muon, 1 - Mathf.Exp(-dt * 5.5f)), dt * 6.5f);
            f.lan = Mathf.Lerp(f.lan, Mathf.Clamp((f.o - cu) / dt * 8.5f, -34f, 34f), 1 - Mathf.Exp(-dt * 9f));
            f.lat = Mathf.Lerp(f.lat, f.bocDau && Mathf.Sin(T * .9f + f.pha) > -.2f ? 31f : 0, 1 - Mathf.Exp(-dt * 4f));
            f.s += f.v * dt;
        }

        // ---------- xe tải rơi thùng xốp ----------
        void RoiThung(Vat x)
        {
            Vat t = ThemXe("tx", x.s - .4f, x.o + Random.Range(-.5f, .5f), false);
            if (t == null) return;
            t.vai = Vai.Thung; t.cao = 1.7f; t.vCao = 1.5f; t.v = x.v * .6f; t.vNgang = Random.Range(-.6f, .9f);
            manHinh.Bao("Xe tải rơi thùng!", true);
            GhiViec("thung");
        }

        void ThungLan(Vat f, float dt)
        {
            f.s += f.v * dt; f.o = Mathf.Clamp(f.o + f.vNgang * dt, d.Giua(f.s) + .4f, d.Rong(f.s) - .2f);
            if (f.cao > 0 || f.vCao > 0)
            {
                f.vCao -= 14f * dt; f.cao += f.vCao * dt; f.lat += 300f * dt;
                if (f.cao <= 0) { f.cao = 0; f.vCao = f.vCao < -2f ? -f.vCao * .42f : 0; f.v *= .65f; f.vNgang *= .6f; }
            }
            else { f.v = Mathf.MoveTowards(f.v, 0, dt * 7f); f.vNgang = Mathf.MoveTowards(f.vNgang, 0, dt * 2f); f.lat = Mathf.MoveTowards(f.lat, Mathf.Round(f.lat / 90f) * 90f, dt * 400f); }
        }

        // ---------- va chạm ----------
        void XetVaCham()
        {
            for (int i = 0; i < xe.Count; i++)
            {
                Vat f = xe[i];
                float x = f.s - S;
                if (f.vai == Vai.Ngang)
                {
                    if (f.bo || dau > 0 || cao > 1.1f || Mathf.Abs(x) > f.k.nuaRong + .85f || Mathf.Abs(f.o - o) > f.k.dai * .5f + .25f) continue;
                    GhiViec("dam: cat ngang " + f.k.ten);
                    f.vNgang *= .3f;
                    DungCham("Tông xe băng ngang!");
                    if (CheDoHienTai != CheDo.Chay) return;
                    continue;
                }
                if (f.bo || x >= 1.1f || x <= -f.k.dai) continue;
                float ho = Mathf.Abs(f.o - o) - f.k.nuaRong - .34f;
                bool cho = f.vai == Vai.Cho || f.vai == Vai.ChoBay;
                // cao hơn người ngồi hoặc mình nhảy qua được thì không tính
                bool qua = f.cao > cao + 1.6f || cao > f.cao + (cho ? .5f : f.vai == Vai.Thung ? .42f : 9f);
                if (ho < 0 && !qua)
                {
                    if (f.vai == Vai.Thung)
                    {
                        f.bo = true; V *= .72f; rung = .6f; loang = Mathf.Max(loang, .55f);
                        amThanh.Keu("xop"); manHinh.Bao("Vướng thùng xốp!", false);
                        hieuUng.Bui(ViTriXe(.5f), HuongChay() * V, 26, new Color(.95f, .95f, .93f, .9f), true);
                        continue;
                    }
                    if (f.vai == Vai.Xe && f.v0 > 0 && x > -.8f && V - f.that < 4.5f)
                    {
                        // chạm nhẹ đuôi xe trước thì chỉ bị cản lại, không tính là tông
                        S = Mathf.Min(S, f.s - 1.12f); V = Mathf.Min(V, Mathf.Max(0, f.that));
                        continue;
                    }
                    if (dau > 0) continue;
                    GhiViec($"dam: {f.k.ten} kieu{f.kieu} {(f.v > 0 ? "cung" : f.v < 0 ? "nguoc" : "dung")} {(V > 24 ? "nhanh" : V > 15 ? "vua" : "cham")}");
                    DungCham(f.vai == Vai.ChoBay ? "Chó bay trúng!" : cho ? "Đụng con chó!" : f.vai == Vai.BaoThu ? "Tông báo thủ!" : "Tông xe!", !cho);
                    if (cho) { amThanh.Keu("vang"); if (f.vai == Vai.ChoBay) { f.v = Mathf.Max(f.v, V * .5f); f.vCao = 3f; } }
                    else if (f.v0 > 0 && x > -1.2f) { f.that += 6; f.v += 4; S = Mathf.Min(S, f.s - 1.2f); V = Mathf.Min(V, f.that); }
                    else if (f.v0 > 0) { float ra = o >= f.o ? 1 : -1; o = f.o + ra * (f.k.nuaRong + .36f); oMuon = o + ra * .5f; }      // quẹt hông thì dạt ra
                    else oMuon += (o >= f.o ? 1 : -1) * 1.4f;
                    if (CheDoHienTai != CheDo.Chay) return;
                }
                else if (!f.gan && !cho && f.vai != Vai.Thung && ho < .62f && V - Mathf.Max(f.that, 0) > 11f && dau <= 0)
                {
                    f.gan = true; SoSat++; T = Mathf.Max(0, T - HanGio * 3f / GiayDongHo);      // đúng 3 giây trên đồng hồ
                    manHinh.Bao("Sát rạt! −3 giây", false);
                    amThanh.Keu("vut");
                }
            }
        }

        // ---------- đặt vật lên đường ----------
        void XepXeCo()
        {
            bool chay = CheDoHienTai == CheDo.Chay || CheDoHienTai == CheDo.Nga;
            foreach (Vat f in xe)
            {
                float x = f.s - S;
                // chen ngay giữa máy quay với mình thì ẩn cho khỏi che mắt
                bool che = f.vai != Vai.Cho && x < -1f && x + f.k.dai > -6.5f && x < -2.2f + f.k.dai * .2f && Mathf.Abs(f.o - camO) < f.k.nuaRong + .45f;
                bool thay = !f.bo && !che && x > -14 && x < 450 && f.s > -20 && f.s < d.Cuoi;
                if (f.t.gameObject.activeSelf != thay) f.t.gameObject.SetActive(thay);
                if (!thay) continue;
                float nen = Duong.Khum(f.o) + CaoCat(f.s, f.o), h = d.Huong(f.s, f.o);
                if (f.vai == Vai.Ngang)
                {
                    // ra khỏi mặt đường chính thì đường nhánh thấp hơn chút
                    f.t.SetPositionAndRotation(d.Diem(f.s, f.o + Mathf.Sign(f.vNgang) * f.k.dai * .5f, Mathf.Abs(f.o) > d.Rong(f.s) + 1f ? -.06f : Duong.Khum(f.o)), Quaternion.Euler(0, h + (f.vNgang > 0 ? 270f : 90f), 0));
                    continue;
                }
                if (f.vai == Vai.Cho || f.vai == Vai.ChoBay)
                {
                    bool chayQua = chay && (f.vai == Vai.Cho ? f.tt == 1 : f.tt == 2);
                    float nhun = chayQua ? Mathf.Abs(Mathf.Sin(Time.time * 15f)) * .07f : 0;
                    float mat = f.vai == Vai.ChoBay && f.tt < 2 ? 0 : f.vai == Vai.Cho && f.o0 > 0 ? 78f : -78f;
                    Quaternion q = Quaternion.Euler(chayQua ? Mathf.Sin(Time.time * 15f) * 6f : 0, h + mat, 0);
                    if (f.vai == Vai.ChoBay && f.tt < 2)
                    {
                        // lộn nhào quanh thân chứ không quanh chân
                        Quaternion lon = q * Quaternion.Euler(f.lat, f.lat * .35f, f.tt == 1 ? 80f * Mathf.Clamp01(f.hen * 2f) : f.lat * .2f);
                        Vector3 tam = new Vector3(0, .38f, .42f);
                        f.t.SetPositionAndRotation(d.Diem(f.s, f.o, nen + f.cao + (f.tt == 1 ? -.16f * Mathf.Clamp01(f.hen * 2f) : 0)) + q * tam - lon * tam, lon);
                    }
                    else f.t.SetPositionAndRotation(d.Diem(f.s, f.o, nen + nhun), q);
                }
                else if (f.vai == Vai.Thung)
                    f.t.SetPositionAndRotation(d.Diem(f.s, f.o, nen + f.cao + .24f), Quaternion.Euler(0, h + f.pha * 20f, 0) * Quaternion.Euler(f.lat, 0, 0));
                else if (f.vai == Vai.BaoThu)
                {
                    // đầu xe quay về -z: nghiêng theo hướng lạng, bốc đầu thì xoay quanh bánh sau
                    Quaternion q = Quaternion.Euler(0, h - f.lan * .55f, -f.lan), boc = q * Quaternion.Euler(f.lat, 0, 0);
                    Vector3 banhSau = new Vector3(0, .28f, 1.55f);
                    f.t.SetPositionAndRotation(d.Diem(f.s, f.o, nen) + q * banhSau - boc * banhSau, boc);
                }
                else f.t.SetPositionAndRotation(d.Diem(f.s, f.o, nen), Quaternion.Euler(0, h + f.lan, 0));
                if (f.bong && f.vai != Vai.Xe)
                {
                    f.bong.SetPositionAndRotation(d.Diem(f.s, f.o, nen + .02f), Quaternion.Euler(0, h + (f.vai == Vai.Cho ? (f.o0 > 0 ? 78f : -78f) : 0), 0));
                    f.bong.localScale = Vector3.one * Mathf.Lerp(1f, .55f, f.cao / 2f);
                }
            }
            foreach (CaPhe i in caphe)
            {
                bool thay = !i.an && i.s - S < 260 && i.s - S > -6;
                if (i.t.gameObject.activeSelf != thay) i.t.gameObject.SetActive(thay);
                if (thay) i.t.SetPositionAndRotation(d.Diem(i.s, i.o, .06f + CaoCat(i.s, i.o) + Mathf.Sin(Time.time * 3 + i.s) * .07f), Quaternion.Euler(0, d.Huong(i.s) + Mathf.Sin(Time.time * 2 + i.s) * 20f, 0));
            }
        }
    }
}
