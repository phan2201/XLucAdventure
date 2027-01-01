#if UNITY_EDITOR || XLUC_THU
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace XLuc
{
    /// <summary>
    /// Máy lái thử: tự chạy nhiều lượt, chụp hình, đo khung hình. Chỉ có trong Editor và bản xuất thử, bản chơi thật không có.
    /// Kịch bản để ở Temp/xluc-thu.json (Editor) hoặc tham số -xlucthu đường-dẫn.
    /// </summary>
    public partial class TroChoi
    {
        [Serializable]
        class KichBan
        {
            public int muc = 1, troi = 1, luot = 1, gocLai = 0, hat = 0, duLuot = 1;
            public float tre = .22f, nhanh = 1f, toi = 99999f, tu = 0f;
            public bool batTu = false, tatSauKhiXong = true;
            public string ra = "Temp/thu";
            public float[] chup = new float[0];      // mét nào thì chụp
            public string[] viec = new string[0];    // việc gì thì chụp: bao-thu, cho-bay, cat, tong...
            public float treChup = .7f, nhipLoat = .16f;
            public int loat = 1;                     // mỗi việc chụp liền mấy tấm
            public float thua = 0, cho = 0, trai = .3f, dungO = 0;          // thử thông số khác với bảng mức, 0 là giữ nguyên
            public string ep = "";                   // dựng riêng từng pha trên đường trống: cat, oga, cho, bao-thu, cho-bay, xe-tai, xe-khach
        }

        static KichBan kb;
        bool DangThu => kb != null;
        float laiCu, henNghi, dichO = 2.2f, henChup = -1, giay, henBatDau = 1.5f;
        bool gaCu, phanhCu, nhayCu;
        string tenChup;
        int soLuot, soHinh, conLoat;
        float xauNhat, xauO;
        readonly List<float> khungHinh = new List<float>();
        readonly HashSet<int> daChup = new HashSet<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void DocKichBan()
        {
            kb = null;
            string f = "Temp/xluc-thu.json";
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-xlucthu");
            if (i >= 0 && i + 1 < a.Length) f = a[i + 1];
            if (!File.Exists(f)) return;
            kb = JsonUtility.FromJson<KichBan>(File.ReadAllText(f));
            Directory.CreateDirectory(kb.ra);
            Application.runInBackground = true;
            if (Application.isBatchMode) Time.captureFramerate = 60;      // không vẽ hình thì chạy nhanh hết cỡ, mỗi khung vẫn là 1/60 giây
            if (kb.hat != 0) UnityEngine.Random.InitState(kb.hat);
        }

        static void GhiSo(string s) => File.AppendAllText(Path.Combine(kb.ra, "ket-qua.txt"), s + "\n");

        void LateUpdate()
        {
            if (kb == null) return;
            if (henChup > 0 && (henChup -= Time.unscaledDeltaTime) <= 0)
            {
                ChupHinh(tenChup);
                if (--conLoat > 0) henChup = kb.nhipLoat;
            }
            if (CheDoHienTai == CheDo.MoDau || CheDoHienTai == CheDo.Het)
            {
                float cu = henBatDau;
                henBatDau -= Time.deltaTime;
                if (soLuot == 0 && cu >= .5f && henBatDau < .5f && Array.IndexOf(kb.viec, "menu") >= 0) ChupHinh("menu");
                if (henBatDau > 0) return;
                if (soLuot >= kb.luot)
                {
                    GhiSo("XONG");
                    kb = null;
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                    return;
                }
                soLuot++;
                DoKho = (MucDo)kb.muc; muc = CacMuc[kb.muc]; if (kb.thua > 0) muc.thua = kb.thua; if (kb.cho > 0) muc.cho = kb.cho; Troi = (KieuTroi)kb.troi; hopSo.TuDong = true; gocLai = kb.gocLai == 1;
                daChup.Clear(); khungHinh.Clear(); dichO = 2.2f;
                BatDau();
                if (kb.tu > 0) { XoaDuong(); S = kb.tu; DemNguoc = .01f; V = 20f; if (d.Giua(S) > 0) o = oMuon = dichO = Mathf.Lerp(d.Giua(S), d.Rong(S), .6f); RaiDuong(); while (mocTen < TenDuong.Length && TenDuong[mocTen].s < S) mocTen++; nap.CapNhat(S, true); }
                if (kb.ep != "") DungPha();
                xauNhat = 0;
                Time.timeScale = kb.nhanh;
                return;
            }
            if (CheDoHienTai == CheDo.Dung && (henBatDau -= Time.unscaledDeltaTime) < 0) ChayTiep();
            if (CheDoHienTai != CheDo.Chay) return;
            if (kb.dungO > 0 && S > kb.dungO) { kb.dungO = 0; TamDung(); henBatDau = 1.2f; tenChup = "tam-dung"; henChup = .6f; return; }
            if (T > 2f) khungHinh.Add(Time.unscaledDeltaTime);
            if (T > 2f && Time.unscaledDeltaTime > xauNhat) { xauNhat = Time.unscaledDeltaTime; xauO = S; }
            if (kb.batTu) Suc = muc.suc;
            for (int i = 0; i < kb.chup.Length; i++) if (S >= kb.chup[i] && S < kb.chup[i] + 60 && daChup.Add(i)) ChupHinh("met" + (int)kb.chup[i]);
            if (S > kb.toi) { S = d.Dich; }
        }

        void XoaCatCuoi() { if (cat.Count > 0) { Destroy(cat[cat.Count - 1].g); cat.RemoveAt(cat.Count - 1); } }

        void DungPha()
        {
            XoaDuong();
            float s = S + 70f;
            foreach (string p in kb.ep.Split(new[] { (char)44 }))
            {
                if (p == "cat") { do { XoaCatCuoi(); ThemCat(s); } while (cat[cat.Count - 1].ben < 0); s += 60; }
                else if (p == "oga") { ThemOGa(s, 2.0f); ThemOGa(s + 14, 3.4f); ThemOGa(s + 30, 1.2f); s += 60; }
                else if (p == "cho") { ThemCho(s); s += 60; }
                else if (p == "bao-thu") { henBaoThuToi = s - 65; s += 150; }
                else if (p == "cho-bay") { henCho.Add(new HenCho { s = s - 65 }); s += 190; }
                else if (p == "xe-tai") { ThemXe("xt", s, 2.2f).kieu = 1; s += 90; }
                else if (p == "xe-khach") { ThemXe("xv", s, 1.5f).kieu = 1; s += 90; }
                else if (p == "nguoc") { for (int i = 0; i < 6; i++) ThemXe(i % 2 == 0 ? "xc" : "xn", s + 60 + i * 30, i % 2 == 0 ? -.95f : -.5f); s += 90; }
            }
        }

        void ChupHinh(string ten)
        {
            henChup = -1;
            StartCoroutine(LuuHinh(Path.Combine(kb.ra, $"{soLuot}-{++soHinh:00}-{ten}.jpg")));
        }

        static System.Collections.IEnumerator LuuHinh(string f)
        {
            yield return new WaitForEndOfFrame();
            Texture2D a = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            a.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            a.Apply();
            File.WriteAllBytes(f, a.EncodeToJPG(92));
            Destroy(a);
        }

        partial void GhiViec(string viec)
        {
            if (kb == null) return;
            GhiSo($"luot {soLuot} s={S:0} t={T:0.0} v={V * 3f:0} suc={Suc} {viec}");
            if (viec == "ket-qua")
            {
                henBatDau = 1.2f;
                khungHinh.Sort();
                float tong = 0;
                foreach (float k in khungHinh) tong += k;
                int n = khungHinh.Count;
                if (n > 20) GhiSo($"KETQUA luot {soLuot} muc={DoKho} toi={(S >= d.Dich)} met={S:0} gio={DongHo(T, HanGio)} kip={T <= HanGio && S >= d.Dich} nga={SoNga} sat={SoSat} fpsTB={n / tong:0} fps1%={1f / khungHinh[(int)(n * .99f)]:0} xauNhat={xauNhat * 1000:0}ms o met {xauO:0}");
                if (Array.IndexOf(kb.viec, viec) >= 0) { tenChup = viec; henChup = .6f; }
                return;
            }
            if (Array.IndexOf(kb.viec, viec) >= 0 && henChup < 0) { tenChup = viec; henChup = kb.treChup; conLoat = kb.loat; }
        }

        partial void LaiHo(ref float lai, ref bool ga, ref bool thang, ref bool nhay)
        {
            if (kb == null) return;
            // phản xạ có độ trễ cho giống người: cứ tre giây mới nghĩ lại một lần
            giay += Time.deltaTime;
            nhay = false;
            if (giay >= henNghi)
            {
                henNghi = giay + kb.tre;
                float tot = 1e9f, totO = dichO;
                float gd = d.Giua(S + V * .6f), rd = d.Rong(S + V * .6f);
                for (float u = gd > 0 ? gd + .75f : kb.trai; u <= rd - .38f; u += .2f)
                {
                    float c = Mathf.Abs(u - dichO) * .25f + Mathf.Abs(u - (gd > 0 ? Mathf.Lerp(gd, rd, .6f) : 2.7f)) * .10f + Mathf.Max(0, .5f - u) * 1.2f + NguyHiem(u);
                    if (c < tot) { tot = c; totO = u; }
                }
                dichO = totO;
                float truoc = NguyHiem(Mathf.Lerp(o, dichO, .5f));
                bool catTruoc = false;
                foreach (BaiCat b in cat) if (b.s - S < 30f && S - b.s < b.dai && dichO * b.ben > b.mep - .5f) catTruoc = true;
                phanhCu = truoc > 14f && V > 11f || catTruoc && V * 3f > 62f;
                // kẹt sau xe chậm thì rà thắng theo nó như người ta vẫn chạy
                foreach (Vat f in xe)
                {
                    float x = f.s - S, hon = V - Mathf.Max(0, f.that);
                    if (f.bo || f.v0 < 0 || f.vai == Vai.Ngang || x < 0 || hon <= 0 || Mathf.Abs(f.o - o) > f.k.nuaRong + .5f) continue;
                    float canNe = Mathf.Max(0, f.k.nuaRong + .45f - Mathf.Abs(f.o - o)) / 2.5f + kb.tre;
                    if (x < hon * hon / 11f + 3f && x / hon < canNe + .5f) phanhCu = true;
                }
                // đèn đỏ thì dừng trước vạch như người đàng hoàng
                for (int i = 0; i < d.Nga.Length; i++) { float x = d.Nga[i] - 15f - S; if (x > -1f && x < V * V / 12f + 6f && MauDen(i) != 0) { phanhCu = true; if (V < 2.5f && x > 6f) phanhCu = false; } }
                // xe băng ngang phía trước
                foreach (Vat f in xe) if (!f.bo && f.vai == Vai.Ngang) { float x = f.s - S; if (x > 0 && x < V * V / 13f + 5f) { float tg = x / Mathf.Max(V, 3f), oo = f.o + f.vNgang * tg; if (Mathf.Abs(oo - o) < f.k.dai * .5f + 1.4f) phanhCu = true; } }
                gaCu = !phanhCu && !(catTruoc && V * 3f > 54f);
                nhayCu = false;
                foreach (OGa p in oga) if (!p.dinh && p.s - S > 2f && p.s - S < V * .30f && Mathf.Abs(p.o - o) < .8f) nhayCu = true;
                nhay = nhayCu;
            }
            laiCu = Mathf.Abs(dichO - oMuon) < .12f ? 0 : Mathf.Sign(dichO - oMuon);
            lai = laiCu; ga = gaCu; thang = phanhCu;
        }

        float NguyHiem(float u)
        {
            float c = 0;
            foreach (Vat f in xe)
            {
                if (f.bo || f.vai == Vai.Ngang) continue;
                float x = f.s - S;
                if (x < -f.k.dai - 1f || x > 75f) continue;
                float tg = Mathf.Max(0, x) / Mathf.Max(2f, V - (f.vai == Vai.Xe ? f.that : f.v));
                if (f.v0 > 0 && x < 9f) tg = Mathf.Min(tg, 1f);
                if (tg > 2.1f) continue;
                float oo = f.o + (f.vai == Vai.ChoBay && f.tt == 0 ? f.vNgang * tg : f.vai == Vai.Cho && f.tt == 1 ? (f.o0 > 0 ? -1 : 1) * f.vNgang * tg : 0);
                float ho = Mathf.Abs(oo - u) - f.k.nuaRong - .34f;
                if (f.vai == Vai.BaoThu) ho -= .55f;
                c += ho < .12f ? 30f / (1 + tg * 1.5f) : ho < .5f ? 3f * (.5f - ho) : 0;
            }
            foreach (OGa p in oga)
            {
                float x = p.s - S;
                if (!p.dinh && x > -1f && x < V * 1.7f) c += Mathf.Abs(p.o - u) < 1.0f ? 13f : 0;
            }
            foreach (BaiCat b in cat)
                if (b.s - S < 45f && S - b.s < b.dai) c += PhuCat(b, b.s + b.dai * .5f, u) * 5f;
            return c;
        }
    }
}
#endif
