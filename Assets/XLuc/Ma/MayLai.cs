#if UNITY_EDITOR || XLUC_THU
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace XLuc
{
    /// <summary>
    /// Máy lái thử: tự chạy nhiều lượt, chụp hình, đo khung hình. Chỉ có trong Editor và bản xuất thử, bản chơi thật không có.
    /// Nó bấm phím giả qua Phim.cs nên đi đúng đường của người chơi: tự bẻ lái, chờ đèn, té thì đi bộ nhặt đồ rồi leo lên chạy tiếp.
    /// Kịch bản để ở Temp/xluc-thu.json (Editor) hoặc tham số -xlucthu đường-dẫn.
    /// </summary>
    public partial class TroChoi
    {
        [Serializable]
        class KichBan
        {
            public int muc = 1, troi = 1, luot = 1, hat = 0;
            public float tre = .22f, nhanh = 1f, toi = 99999f, tu = 0f;
            public bool batTu = false;               // không té vì xe cộ, ổ gà
            public bool boChay = false;              // công an thổi mà chạy luôn
            public bool dat = false;                 // té xong thì dắt xe vô lề rồi mới leo lên
            public float lo = -3f;                   // chạy lố giới hạn bao nhiêu km/h, âm là chạy dưới
            public int guong = -1, mau = -1;         // gương nước 0/1, bộ màu 0..4, -1 là để nguyên
            public int tia = -1;                     // tia nắng khối 0/1
            public int pbr = -1;                     // 0: tắt gạch, gỉ, xước để so trước sau
            public float nhin = 0;                   // ngó ngang bao nhiêu độ
            public float nhinD = 0;                  // nhìn xuống bao nhiêu độ
            public string ra = "Temp/thu";
            public float[] chup = new float[0];      // mét nào thì chụp
            public string[] viec = new string[0];    // việc gì thì chụp: te, len-xe, thoi, kiem-tra, ruot, bao-thu, cat...
            public float treChup = .7f, nhipLoat = .16f;
            public int loat = 1;                     // mỗi việc chụp liền mấy tấm
            public float thua = 0, cho = 0, trai = .3f, dungO = 0;          // thử thông số khác với bảng mức, 0 là giữ nguyên
            public bool phim = false;                // bẻ lái kiểu bấm phím: chỉ có trái hết, phải hết hoặc buông
            public bool thaLai = false;              // buông tay lái, bung ga, coi mép đường có giữ được xe không
            public bool coi = false;                 // gặp xe chắn thì bóp còi
            public bool drift = false;               // vô cua gắt thì giữ phím cách
            public float sat = 99f;                  // bám chết một chỗ ngang này, khỏi né ai: thử trò chạy sát làn ngược chiều
            public bool lanCu = false;               // xe cộ kiểu cũ, để so độ khó
            public float ep_v = 0;                   // ép tốc độ muốn chạy, km/h
            public int so = 0;                       // chơi chung: phòng đủ mấy người thì chạy, 0 là chơi một mình
            public bool mo = false;                  // máy này mở phòng
            public float[] chupGio = new float[0]; public float thoiLuc = 0, ruotLuc = 0, teLuc = 0, lechTu = 0; public int cong = 47720;      // chụp theo giờ chung; té lúc mấy giây; đứng cách vạch xuất phát mấy mét
            public string ten = "Máy"; public float treMang, rungMang, rotMang, tat = 0;      // giả trễ, rung, rớt gói; tat: chạy được mấy giây thì tắt ngang
            public float[] f11 = new float[0]; public float han = 0;      // giây thứ mấy thì bấm F11; han: chơi chung cho mấy giây thì trễ giờ
            public string ep = "";                   // dựng riêng từng pha trên đường trống: cat, oga, cho, bao-thu, cho-bay, xe-tai, xe-khach
        }

        static KichBan kb;
        bool DangThu => kb != null;
        bool LanCu => kb != null && kb.lanCu;
        bool ThuMan => kb != null && kb.f11.Length > 0;
        partial void SuaHan(ref float han) { if (kb != null && kb.han > 0) han = kb.han; }
        float henNghi, dichO = 2.2f, henChup = -1, giay, henBatDau = 1.5f, laiMay, docMay, henKet, henLui, henBoKet, datBo;
        bool phanhCu, catTruoc;
        string tenChup;
        int soLuot, soHinh, conLoat, boKhung;
        float xauNhat, xauO, loMep, loMepXe, loMepO;
        readonly List<float> khungHinh = new List<float>();
        readonly HashSet<int> daChup = new HashSet<int>();
        readonly HashSet<KeyCode> giuPhim = new HashSet<KeyCode>(), bamPhim = new HashSet<KeyCode>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void DocKichBan()
        {
            kb = null;
            Phim.MayLai = null; Phim.MayGiu = Phim.MayBam = null;
            string f = "Temp/xluc-thu.json";
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-xlucthu");
            if (i >= 0 && i + 1 < a.Length) f = a[i + 1];
            if (!File.Exists(f)) return;
            kb = JsonUtility.FromJson<KichBan>(File.ReadAllText(f));
            Directory.CreateDirectory(kb.ra);
            AudioListener.volume = 0;      // người dùng hay ngồi chơi trong lúc thử, đừng phát tiếng
            Application.runInBackground = true; tenThu = kb.ten; Mang.ChiMayNay = kb.so > 0; Mang.Cong = kb.cong; Mang.TreThu = kb.treMang; Mang.RungThu = kb.rungMang; Mang.RotThu = kb.rotMang;
            QualitySettings.vSyncCount = 0;                               // đo sức máy, không đo tần số màn hình
            if (kb.so > 0) Application.targetFrameRate = 60; else if (Application.isBatchMode) Time.captureFramerate = 30;      // không vẽ hình thì chạy nhanh hết cỡ, mỗi khung là 1/30 giây, bên trong vẫn chia bước 1/80
            if (kb.hat != 0) UnityEngine.Random.InitState(kb.hat);
        }

        static void GhiSo(string s) => File.AppendAllText(Path.Combine(kb.ra, "ket-qua.txt"), s + "\n");

        void LateUpdate()
        {
            if (kb == null) return;
            bamPhim.Clear();
            if (henChup > 0 && (henChup -= Time.unscaledDeltaTime) <= 0)
            {
                ChupHinh(tenChup);
                if (--conLoat > 0) henChup = kb.nhipLoat;
            }
            for (int i = 0; i < kb.f11.Length; i++)
            {
                float t = Time.realtimeSinceStartup - kb.f11[i];
                if (t > 0 && daF11.Add(i * 4)) { ChupHinh($"f11-{i}-truoc"); GhiManHinh("truoc"); }
                if (t > .3f && daF11.Add(i * 4 + 1)) DoiToanManHinh();
                if (t > 1.5f && daF11.Add(i * 4 + 2)) { ChupHinh($"f11-{i}-sau"); GhiManHinh("sau"); }
                if (t > 4f && daF11.Add(i * 4 + 3)) { ChupHinh($"f11-{i}-sau4"); GhiManHinh("sau 4 giay"); }
            }
            if (kb.so > 0 && ThuChung()) return;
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
                VaoLuot();
                return;
            }
            if (CheDoHienTai == CheDo.Dung) { if (!ThuMan && (henBatDau -= Time.unscaledDeltaTime) < 0) ChayTiep(); return; }
            if (kb.dungO > 0 && S > kb.dungO) { kb.dungO = 0; TamDung(); henBatDau = 1.2f; tenChup = "tam-dung"; henChup = .6f; return; }
            if (T > 2f && --boKhung < 0)
            {
                khungHinh.Add(Time.unscaledDeltaTime);
                if (Time.unscaledDeltaTime > xauNhat) { xauNhat = Time.unscaledDeltaTime; xauO = S; }
            }
            if (kb.nhinD != 0) { nhinDoc = kb.nhinD; henNhin = 1f; if (DangBo && buocNga == BuocNga.Di) matDoc = kb.nhinD; }
            if (kb.batTu) { dau = 1f; foreach (OGa p in oga) p.dinh = true; }
            for (int i = 0; i < kb.chup.Length; i++) if (S >= kb.chup[i] && S < kb.chup[i] + 60 && daChup.Add(i)) ChupHinh("met" + (int)kb.chup[i]);
            if (S > kb.toi) { KetThuc(); return; }
            giay += Time.deltaTime;
            if (CheDoHienTai == CheDo.Chay && T > 1f) { float lo = Mathf.Abs(o) - d.Rong(S); if (lo > loMep) { loMep = lo; loMepO = S; } }
            if (CheDoHienTai == CheDo.Nga && !dangDat) { d.Chieu(pXe, S, out float sx, out float ox); loMepXe = Mathf.Max(loMepXe, Mathf.Abs(ox) - d.Rong(sx)); }
            giuPhim.Clear(); laiMay = docMay = 0;
            if (CheDoHienTai == CheDo.Chay) NghiLai(); else NghiBo();
        }

        readonly HashSet<int> daF11 = new HashSet<int>();
        void GhiManHinh(string k) => GhiSo($"MANHINH {k}: {Screen.width}x{Screen.height} {Screen.fullScreenMode} man={Display.main.systemWidth}x{Display.main.systemHeight} focus={Application.isFocused} che={CheDoHienTai} vsync={QualitySettings.vSyncCount} chat={QualitySettings.GetQualityLevel()}");

        // ---------- thử chơi chung: mở nhiều game trên một máy ----------
        int buocThu; bool coVan; float henXem, henGhi;
        bool ThuChung()
        {
            bool nghi = CheDoHienTai is CheDo.MoDau or CheDo.Het;
            if (!nghi)
            {
                if (!coVan) { coVan = true; soLuot++; daChup.Clear(); khungHinh.Clear(); henKet = henLui = 0; xauNhat = 0; boKhung = 10; loMep = loMepXe = -99f; dichO = o; if (kb.lechTu != 0) { DatXe(S + kb.lechTu, 2.2f); sTruoc = S; RaiTinh(); nap.CapNhat(S, true); } }
                for (int i = 0; i < kb.chupGio.Length; i++) if (GioVan > kb.chupGio[i] && daChup.Add(1000 + i)) ChupHinh("gio" + kb.chupGio[i].ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
                if (kb.ruotLuc > 0 && GioVan > kb.ruotLuc && daChup.Add(998)) { float xa = 1e9f; foreach (Chot c in chot) if (Mathf.Abs(c.s - S) < xa) { xa = Mathf.Abs(c.s - S); chotGoi = c; } chotGoi.s = S - 14f; toiGi = "Thử rượt."; BatDauRuot(); }
                if (kb.thoiLuc > 0 && GioVan > kb.thoiLuc && daChup.Add(997)) Thoi(new Chot { s = S + 30f, o = d.Rong(S + 30f) + .9f }, "Thử thổi.", 2);
                if (kb.teLuc > 0 && GioVan > kb.teLuc && daChup.Add(999)) NgaXe("Té thử!", -Toi, 12f, true);
                if (kb.tat > 0 && GioVan > kb.tat) { GhiSo("TAT-NGANG"); System.Diagnostics.Process.GetCurrentProcess().Kill(); }
                return false;
            }
            if (coVan)
            {
                if (CheDoHienTai == CheDo.Het)
                {
                    henXem += Time.deltaTime; if (henXem > 6f && henXem - Time.deltaTime <= 6f) ChupHinh("ngoi-xem");
                    if (!vanHet) { henBatDau = 4f; return true; }
                    float cu = henBatDau; henBatDau -= Time.deltaTime; if (cu >= 2.5f && henBatDau < 2.5f) { ChupHinh("xep-hang"); foreach (NguoiChoi p in phong) GhiSo($"HANG {p.ten} kq={p.kq} gio={p.gio:0.00} te={p.nga}"); }
                    if (henBatDau > 0) return true;
                    if (soLuot < kb.luot) { if (LaChuPhong) VanMoi(); return true; }
                }
                else if (soLuot < kb.luot) { coVan = false; henXem = 0; henBatDau = 1f; GhiSo("ve phong cho, nguoi=" + phong.Count); return true; }
                if (CheDoHienTai == CheDo.MoDau || henBatDau < (kb.mo ? -2f : 0f)) { GhiSo("ve man dau: " + manHinh.LoiCuoi); GhiSo("XONG"); kb = null; Application.Quit(); } else henBatDau -= Time.deltaTime;
                return true;
            }
            henBatDau -= Time.deltaTime;
            if (buocThu == 0 && henBatDau < 0)
            {
                Phim.MayGiu = giuPhim.Contains; Phim.MayBam = bamPhim.Contains; Phim.MayLai = () => new Vector2(laiMay, docMay); hopSo.TuDong = true;
                manHinh.VeTimPhong(""); buocThu = 1; henBatDau = kb.mo ? .2f : 2.6f;
                if (kb.mo) { DoKho = (MucDo)kb.muc; muc = CacMuc[kb.muc]; Troi = (KieuTroi)kb.troi; }
            }
            else if (buocThu == 1 && henBatDau < 0)
            {
                if (kb.mo) { MoPhong(); buocThu = 2; henBatDau = 1f; return true; }
                if (PhongThay == null || PhongThay.Count == 0) return true;
                ChupHinh("tim-phong"); GhiSo("thay phong: " + PhongThay[0].ten + " " + PhongThay[0].so); VaoPhong(PhongThay[0].ep); buocThu = 2;
            }
            else if (buocThu == 2 && kb.mo && phong.Count >= kb.so && henBatDau < 0) { buocThu = 3; henBatDau = 1.5f; ChupHinh("phong-cho"); }
            else if (buocThu == 3 && henBatDau < 0) { BatDauChung(kb.tu); }
            return true;
        }
        /// <summary>Ghi chỗ của xe cộ và bạn chơi theo giờ chung để đem so giữa các máy.</summary>
        partial void GhiChung()
        {
            if (kb == null || GioVan < henGhi) { if (GioVan < 0) henGhi = 0; return; }
            henGhi = GioVan + 1f; var b = new System.Text.StringBuilder(); float g = GioVan;
            string F(float x) => x.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
            b.Append($"TOI {F(g)} {ToiLa} {F(S)} {F(o)} {F(V)} {(int)CheDoHienTai} den={(d.Nga.Length > 0 ? F(NhipDen(0)) : "")} xe={xe.Count} tre={F(LaChuPhong ? 0 : mang.ban[0].tre)} ton={F(tonCong / Mathf.Max(1, tonSo) * 1000f)}/{F(tonNhat * 1000f)}ms nhan={mang.Nhan} gui={mang.Gui}\n");
            foreach (var h in hinh) if (h.Value.coTin) { d.Chieu(h.Value.p, h.Value.tt.S, out float bs, out float bo); b.Append($"BAN {F(g)} {h.Key} {F(bs)} {F(bo)} {F(h.Value.tt.V)} {h.Value.tt.kieu}\n"); }
            foreach (Vat f in xe) if (!f.bo && Mathf.Abs(f.s - S) < 125f) b.Append($"XE {F(g)} {f.ma} {f.k.ten} {f.mauSo} {(int)f.vai} {F(f.s)} {F(f.o)} {F(f.vai == Vai.Xe ? f.that : f.v)} {F(f.vai == Vai.Ngang ? f.vNgang : 0)}\n");
            foreach (OGa p in oga) b.Append($"OGA {F(g)} {F(p.s)} {F(p.o)}\n"); foreach (BaiCat p in cat) b.Append($"CAT {F(g)} {F(p.s)} {F(p.dai)}\n"); foreach (Chot p in chot) if (g < 2f) b.Append($"CHOT {F(g)} {F(p.s)} {F(p.o)}\n");
            File.AppendAllText(Path.Combine(kb.ra, "chung.txt"), b.ToString());
        }

        void VaoLuot()
        {
            soLuot++;
            Phim.MayGiu = giuPhim.Contains; Phim.MayBam = bamPhim.Contains; Phim.MayLai = () => new Vector2(laiMay, docMay);
            DoKho = (MucDo)kb.muc; muc = CacMuc[kb.muc]; if (kb.thua > 0) muc.thua = kb.thua; if (kb.cho > 0) muc.cho = kb.cho; Troi = (KieuTroi)kb.troi; hopSo.TuDong = true;
            if (kb.guong >= 0) guong.Bat = kb.guong == 1;
            if (kb.mau >= 0) phoiMau.Chon(kb.mau);
            if (kb.tia >= 0) TiaKhoi.Bat = kb.tia == 1;
            if (kb.pbr == 0) foreach (Material m in Resources.FindObjectsOfTypeAll<Material>()) if (m.HasProperty("_Gach")) { m.SetFloat("_Gach", 0); m.SetFloat("_Gi", 0); m.SetFloat("_Xuoc", 0); }
            daChup.Clear(); khungHinh.Clear(); dichO = 2.2f; henKet = henLui = 0;
            BatDau();
            if (kb.tu > 0)
            {
                XoaDuong(); XoaCongAn(); DemNguoc = .01f; V = 12f;
                dichO = d.Giua(kb.tu) > 0 ? Mathf.Lerp(d.Giua(kb.tu), d.Rong(kb.tu), .6f) : 2.2f;
                DatXe(kb.tu, dichO);
                RaiDuong(); RaiChot(); sTruoc = S;
                while (mocTen < TenDuong.Length && TenDuong[mocTen].s < S) mocTen++;
                nap.CapNhat(S, true);
            }
            if (kb.ep != "") DungPha();
            xauNhat = 0; boKhung = 10; loMep = loMepXe = -99f;
            Time.timeScale = kb.nhanh;
        }

        // ---------- ngồi trên xe ----------
        void NghiLai()
        {
            nhinNgang = kb.nhin != 0 ? kb.nhin : nhinNgang; if (kb.nhin != 0) henNhin = 1f;
            float gioiHanV = (canh.GioiHan(S) + kb.lo) / 3f, vMuon = gioiHanV;
            bool chayTron = kb.boChay && (Ca == CaVu.Goi || Ca == CaVu.Ruot);
            if (chayTron) vMuon = 32f;
            // nhìn trước 90 m: sắp vô vùng chậm hơn, sắp tới cua gắt
            for (float x = 3f; x < 90f; x += 3f)
            {
                float ham = 2f * 3.2f * x;
                if (!chayTron) { float v2 = (canh.GioiHan(S + x) + kb.lo) / 3f; vMuon = Mathf.Min(vMuon, Mathf.Sqrt(v2 * v2 + ham)); }
                float goc = Mathf.Abs(Duong.LechGoc(d.Huong(S + x - 4f, dichO), d.Huong(S + x + 6f, dichO))) * Mathf.Deg2Rad;
                if (goc < .03f) continue;
                float bk = 10f / goc, vc = Mathf.Min(Mathf.Sqrt(6.5f * bk), 1.3f * bk);
                vMuon = Mathf.Min(vMuon, Mathf.Sqrt(Mathf.Max(vc, 3f) * Mathf.Max(vc, 3f) + ham));
            }
            // đèn đỏ thì dừng trước vạch
            if (!chayTron)
                for (int i = 0; i < d.Nga.Length; i++)
                {
                    float x = d.Nga[i] - 12f - S;
                    if (x < -2f || x > 80f || MauDen(i) == 0 || MauDen(i) == 1 && x < V * 1.6f) continue;
                    vMuon = Mathf.Min(vMuon, x < .6f ? 0 : Mathf.Sqrt(2f * 3.4f * x));
                }
            if (giay >= henNghi) { henNghi = giay + kb.tre; ChonLan(); }
            if (Ca == CaVu.Goi && !chayTron) { dichO = d.Rong(S) - .7f; vMuon = Mathf.Min(vMuon, Mathf.Max(0, henCa - 6f) * 2.2f); }
            if (phanhCu) vMuon = Mathf.Min(vMuon, V - 2f);
            if (catTruoc) vMuon = Mathf.Min(vMuon, 17f);
            if (kb.ep_v > 0) vMuon = kb.ep_v / 3f;
            if (kb.thaLai) { giuPhim.Add(KeyCode.W); return; }

            // bẻ lái về một điểm phía trước
            Vector3 dich = d.Diem(S + 4.5f + V * .55f, dichO) - viTri;
            float lech = Duong.LechGoc(huongXe, Mathf.Atan2(dich.x, dich.z) * Mathf.Rad2Deg);
            laiMay = Mathf.Clamp(lech / 9f, -1f, 1f);
            if (kb.phim) laiMay = Mathf.Abs(lech) < 5f ? 0 : Mathf.Sign(lech);
            if (kb.drift && V > 5f && Mathf.Abs(Duong.LechGoc(d.Huong(S - 4f), d.Huong(S + 10f + V * .3f))) > 12f) { laiMay = Mathf.Abs(lech) < 3f ? 0 : Mathf.Sign(lech); giuPhim.Add(KeyCode.Space); }      // giữ phím cách suốt khúc cua như người chơi
            else if (kb.ep_v <= 0 && Mathf.Abs(lech) > 35f) vMuon = Mathf.Min(vMuon, 4.5f);
            if (kb.coi) foreach (Vat f in xe) if (!f.bo && f.vai == Vai.Xe && f.s > S && f.s - S < (f.v0 > 0 ? 34f : 55f) && Mathf.Abs(f.o - o) < f.k.nuaRong + .9f) { giuPhim.Add(KeyCode.Mouse0); break; }
            if (kb.coi) foreach (Vat f in xe) if (f.vai == Vai.Cho && f.tt == 0 && f.nghe == 0 && f.s > S && f.s - S < 45f) { giuPhim.Add(KeyCode.Mouse0); break; }

            // kẹt vô tường hay gốc cây thì lùi ra
            henKet = vMuon > 2f && V < .6f && DemNguoc <= 0 && !phanhCu ? henKet + Time.deltaTime : 0;
            if (henKet > 2.5f) { henKet = 0; henLui = 1.7f; string gq = ""; foreach (Vat f in xe) if (!f.bo && Mathf.Abs(f.s - S) < 9f && Mathf.Abs(f.o - o) < 3f) gq += $" [{f.k.ten} {f.vai} ds={f.s - S:0.0} o={f.o:0.0} that={f.that:0.0} vn={f.vNgang:0.0}]"; GhiViec($"ket-lui muon={vMuon:0.0} ga={Ga:0.0} so={hopSo.So} lech={lech:0} dich={dichO:0.0} rong={d.Rong(S):0.0} mui={dat.Loai(viTri + Toi * .75f)} ca={Ca}{gq}"); }
            if ((henLui -= Time.deltaTime) > 0) { giuPhim.Add(KeyCode.S); laiMay = -Mathf.Sign(lech); return; }
            if (V > vMuon + .8f || vMuon <= 0) giuPhim.Add(KeyCode.S); else if (V < vMuon) giuPhim.Add(KeyCode.W);
        }

        /// <summary>Phản xạ có độ trễ cho giống người: cứ tre giây mới nghĩ lại một lần.</summary>
        void ChonLan()
        {
            if (kb.sat < 90f) { dichO = d.Giua(S) > 0 ? d.Giua(S) + .9f : kb.sat; phanhCu = catTruoc = false; return; }
            float tot = 1e9f, totO = dichO, gd = d.Giua(S + V * .6f), rd = d.Rong(S + V * .6f);
            for (float u = gd > 0 ? gd + .85f : kb.trai; u <= rd - .6f; u += .2f)
            {
                float c = Mathf.Abs(u - dichO) * .25f + Mathf.Abs(u - (gd > 0 ? Mathf.Lerp(gd, rd, .6f) : 2.7f)) * .10f + Mathf.Max(0, .5f - u) * 1.2f + NguyHiem(u);
                if (c < tot) { tot = c; totO = u; }
            }
            dichO = totO;
            float truoc = NguyHiem(Mathf.Lerp(o, dichO, .5f));
            catTruoc = false;
            foreach (BaiCat b in cat) if (b.s - S < 30f && S - b.s < b.dai && dichO * b.ben > b.mep - .5f) catTruoc = true;
            phanhCu = truoc > 14f && V > 9f;
            // kẹt sau xe chậm thì rà thắng theo nó như người ta vẫn chạy
            foreach (Vat f in xe)
            {
                float x = f.s - S, hon = V - Mathf.Max(0, f.that);
                if (f.bo || f.v0 < 0 || f.vai == Vai.Ngang || x < 0 || hon <= 0 || Mathf.Abs(f.o - o) > f.k.nuaRong + .5f) continue;
                float canNe = Mathf.Max(0, f.k.nuaRong + .45f - Mathf.Abs(f.o - o)) / 2.5f + kb.tre;
                if (x < hon * hon / 11f + 3f && x / hon < canNe + .5f) phanhCu = true;
            }
            // xe băng ngang phía trước
            foreach (Vat f in xe)
            {
                if (f.bo || f.vai != Vai.Ngang) continue;
                float x = f.s - S;
                if (x <= 0 || x >= V * V / 11f + 6f) continue;
                float tg = x / Mathf.Max(V, 3f), oo = f.o + f.vNgang * tg;
                if (Mathf.Abs(oo - o) < f.k.dai * .5f + 1.4f) phanhCu = true;
            }
        }

        // ---------- té rồi, đi bộ ----------
        void NghiBo()
        {
            henBoKet += Time.deltaTime;
            if (buocNga != BuocNga.Di) { henBoKet = 0; return; }
            if (henBoKet > 60f) { GhiViec($"KET-DI-BO balo={coBalo} dat={dangDat} giu={giu:0.00}/{viecGiu} xeLat={xeLat:0} vXe={vXe.magnitude:0.000} xeCao={xeCao:0.000} xaXe={XaNgang(pXe, nguoi):0.00} vNguoi={vNguoi.magnitude:0.00} xe={dat.Loai(pXe)} nguoi={dat.Loai(nguoi)} dt={Time.deltaTime:0.0000} xeBen={xeBen}"); henBoKet = 0; coBalo = true; pXe = d.Diem(S, 2.2f); }
            if (dangDat && coBalo)
            {
                // dắt xe quay đầu cho đúng chiều, muốn thì đẩy vô lề, rồi leo lên
                matNgang = Mathf.MoveTowardsAngle(matNgang, d.Huong(S), 160f * Time.deltaTime);
                if (Mathf.Abs(Duong.LechGoc(xeHuong, d.Huong(S))) > 12f) { docMay = .4f; if (henBoKet % 12f > 8f) laiMay = -1f; return; }
                if (kb.dat && o < d.Rong(S) - .25f && (datBo += Time.deltaTime) < 14f) { laiMay = 1f; return; }
                datBo = 0;
                giuPhim.Add(KeyCode.E);
                return;
            }
            Vector3 v = (coBalo ? pXe : pBalo) - nguoi; v.y = 0;
            if (v.magnitude > (coBalo ? 1.5f : 1.1f))
            {
                matNgang = Mathf.MoveTowardsAngle(matNgang, Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, 360f * Time.deltaTime);
                docMay = 1f; if (v.magnitude > 4f) giuPhim.Add(KeyCode.LeftShift);
                if (henBoKet % 9f > 7f) laiMay = Mathf.Sin(henBoKet) > 0 ? 1f : -1f;      // vướng gì đó thì lách sang bên
                return;
            }
            if (coBalo && xeLat <= 20f && !dangDat) bamPhim.Add(KeyCode.F); else giuPhim.Add(KeyCode.E);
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
                else if (p == "nguoc-lon") { string[] k = { "xc", "tn", "xc", "vn", "xc" }; for (int i = 0; i < k.Length; i++) ThemXe(k[i], s + i * 22, -1.5f); s += 120; }
                else if (p == "phanh") { int i = 0; foreach (string k in new[] { "oc", "xm", "xt" }) { Vat q = ThemXe(k, S + 11f + i * 9f, 1.3f + i * 1.2f); q.phanh = 5f; q.vPhanh = q.that = 11f; q.bien = 6f; i++; } s += 60; }
                else if (p == "di-bo") { NguoiBo b = khoBo[0].Count > 0 ? khoBo[0].Pop() : TaoNguoi(0); b.t.gameObject.SetActive(true); b.s = s; b.o = b.oMuon = o; b.toc = b.phanXa = 0; b.chieu = 1; b.hen = 99f; b.nhay = b.nga = 0; b.qua = 0; nguoiBo.Add(b); s += 40; }
                else if (p == "te") NgaXe("Té thử!", -Toi, 12f, true);
            }
        }

        void ChupHinh(string ten)
        {
            henChup = -1; boKhung = 6;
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
            GhiSo($"luot {soLuot} s={S:0} o={o:0.0} t={T:0.0} v={V * 3f:0} {viec}");
            if (viec == "ket-qua")
            {
                henBatDau = 1.2f;
                khungHinh.Sort();
                float tong = 0;
                foreach (float k in khungHinh) tong += k;
                int n = khungHinh.Count;
                if (n > 20) GhiSo($"KETQUA luot {soLuot} muc={DoKho} toi={(S >= d.Dich)} tom={biTom} met={S:0} giay={T:0} gio={DongHo(T, HanGio)} kip={T <= HanGio && S >= d.Dich} nga={SoNga} phat={SoPhat} sat={SoSat} fpsTB={n / tong:0} fps1%={1f / khungHinh[(int)(n * .99f)]:0} xauNhat={xauNhat * 1000:0}ms o met {xauO:0} loMep={loMep:0.00}@{loMepO:0} loMepXe={loMepXe:0.00}");
                if (Array.IndexOf(kb.viec, viec) >= 0) { tenChup = viec; henChup = .6f; }
                return;
            }
            if (Array.IndexOf(kb.viec, viec) >= 0 && henChup < 0) { tenChup = viec; henChup = kb.treChup; conLoat = kb.loat; }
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
                float oo = f.o + (f.vai == Vai.ChoBay && f.tt == 0 ? f.vNgang * tg : f.vai == Vai.Cho && f.tt == 1 ? ((f.o0 > 0) != f.quay ? -1 : 1) * f.vNgang * tg : 0);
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
