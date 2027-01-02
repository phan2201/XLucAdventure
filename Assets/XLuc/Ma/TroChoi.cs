using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace XLuc
{
    public enum CheDo { MoDau, Chay, Dung, Nga, Het }
    public enum MucDo { De, Thuong, Kho }

    /// <summary>
    /// Luật chơi chính: bắt đầu, dừng, kết thúc, vòng lặp. Lái và va chạm ở LaiTuDo.cs, té và đi bộ ở TeNga.cs, công an ở CongAn.cs,
    /// máy quay ở CamNhat.cs, xe cộ và các pha bất ngờ ở TuongTac.cs.
    /// </summary>
    public partial class TroChoi : MonoBehaviour
    {
        [Serializable]
        public class LoaiXe
        {
            public string ten;
            public GameObject mau;
            public GameObject[] mauKhac;         // vài màu xe khác nhau, bỏ trống thì dùng mau
            public float nuaRong = .4f, dai = 1.8f, tocDo = 8f;
        }

        /// <summary>Thông số riêng của từng mức độ khó.</summary>
        class Muc
        {
            public string ten;
            public int suc, baoThu, choBay;
            public float gio, thua, cho, lang;   // gio: hệ số giờ, thua: giãn cách vật cản, cho: độ lanh của chó, lang: bề rộng lạng lách
        }
        static readonly Muc[] CacMuc =
        {
            new Muc { ten = "Dễ", suc = 5, baoThu = 2, choBay = 1, gio = 1.18f, thua = 1.5f, cho = .78f, lang = 1.5f },
            new Muc { ten = "Thường", suc = 3, baoThu = 3, choBay = 2, gio = 1f, thua = 1.28f, cho = 1f, lang = 1.95f },
            new Muc { ten = "Khó", suc = 3, baoThu = 4, choBay = 3, gio = .95f, thua = 1.08f, cho = 1.14f, lang = 2.35f }
        };

        [Header("Dữ liệu")]
        public TextAsset duongJson;
        public LoaiXe[] loaiXe;              // xm xe máy và oc ô tô cùng chiều, xt tải, xv khách, xg chở rau, xn xe máy ngược chiều, xc ô tô ngược chiều, bt báo thủ, ch chó, tx thùng xốp
        public GameObject mauOGa, mauCaPhe;
        public Material vatLieuCat;
        /// <summary>Trụ đèn ở một ngã tư.</summary>
        [Serializable]
        public class DenDuong { public float s; public GameObject goc; public Renderer[] doDen, vangDen, xanhDen; }
        [Header("Trong cảnh")]
        public NapKhuc nap;
        public DenDuong[] denDuong;
        public Transform xeMinh;             // gốc đặt trên mặt đường
        public Transform thanXe;             // phần nghiêng khi lách
        public Camera mayQuay;
        public Transform nuoc;
        public Transform vanh;               // dải cây mờ ở chân trời, luôn đi theo máy quay
        public Light nang;
        public ManHinh manHinh;
        public AmThanh amThanh;
        public ThoiTiet thoiTiet;
        public HieuUng hieuUng;
        [Header("Chỉnh độ khó")]
        public float gioiHan = 1750f;        // số giây thật ứng với 6:10 → 7:00 ở mức Thường; chạy đúng tốc độ cho phép mất khoảng 1350
        public const float GiayDongHo = 3000f;
        public HopSo hopSo = new HopSo();

        CanhThem canh;
        int soNgaCu;                         // mấy ngã tư đầu có sẵn trong duong.json, số sau là thêm từ them.json
        CheDo truocDung = CheDo.Chay;

        static readonly int IdMatTroi = Shader.PropertyToID("_XLucMatTroi"), IdToc = Shader.PropertyToID("_XLucToc"), IdVPCu = Shader.PropertyToID("_XLucVPCu"), IdNhoe = Shader.PropertyToID("_XLucNhoe");
        Matrix4x4 vpCu; CheDo boNhoe;
        static readonly int IdHuongTroi = Shader.PropertyToID("_XLucHuongTroi");

        Duong d;
        Transform kho;
        public CheDo CheDoHienTai { get; private set; } = CheDo.MoDau;
        public float S { get; private set; }
        public float V { get; private set; }
        public float T { get; private set; }
        public int Suc { get; private set; }
        public int SoSat { get; private set; }
        public int SoCaPhe { get; private set; }
        public int SoNga { get; private set; }
        public float VMax { get; private set; }
        public float TienDo => d == null ? 0 : Mathf.Clamp01(S / d.Dich);
        public float DemNguoc { get; private set; }
        public float Ga { get; private set; }
        public float Phanh { get; private set; }
        public MucDo DoKho { get; private set; } = MucDo.Thuong;
        public KieuTroi Troi { get; private set; } = KieuTroi.NgauNhien;
        public int SucToiDa => muc.suc;
        /// <summary>Số giây thật được phép; trời mưa phải chạy chậm nên nới ra một chút.</summary>
        public float HanGio { get; private set; } = 1380f;

        Muc muc = CacMuc[1];
        float o, oMuon, cao, vCao, nghieng, tangToc, dau, rung, gioConLai, huongGio, fov = 52f;
        float chui, chamLai, truot, phuCat, loang, sup, henDoiTroi = -1;
        int mocTen;
        static readonly (float s, string ten)[] TenDuong = { (2560f, "Phú Đa"), (10440f, "Cầu Phú Thứ"), (16290f, "Ra Quốc lộ 1, coi chừng đông xe!"), (22420f, "Đường An Dương Vương"), (23690f, "Đường Hùng Vương"), (24030f, "Cầu An Cựu"), (24940f, "Vòng xoay"), (25400f, "Sắp tới rồi!") };
        bool daBaoGio;

        void Awake()
        {
            d = new Duong(duongJson.text);
            kho = new GameObject("XeCo").transform;
            gioiHan = Mathf.Max(gioiHan, 1750f);          // cảnh dựng từ trước còn lưu 1200
            dat = new MatDat(System.IO.Path.Combine(Application.streamingAssetsPath, "them", "matdat.bin"));
            soNgaCu = d.Nga.Length;
            canh = new CanhThem(d, thanXe.GetComponentInChildren<MeshRenderer>(true), nap.vatLieu.First(m => m.name == "Pho_son"), nap.vatLieu.First(m => m.name == "Pho_caotang"),
                new[] { denDuong[0].doDen[0].sharedMaterial, denDuong[0].vangDen[0].sharedMaterial, denDuong[0].xanhDen[0].sharedMaterial });
            canh.DatCaoRao(dat);
            canh.ThayXe(loaiXe); loaiXe = canh.ThemXeNguoc(loaiXe);
            balo = canh.Dung("balo", transform); ta = new XeTa(canh, transform);
            balo.gameObject.SetActive(false); foreach (var r in thanXe.GetComponentsInChildren<Renderer>(true)) r.enabled = false;      // xe và người cũ nằm sẵn trong cảnh
            TaoHinhAnh();
            DatXe(6f, 2.2f);
            DoKho = (MucDo)Mathf.Clamp(PlayerPrefs.GetInt("doKho", 1), 0, 2);
            Troi = (KieuTroi)Mathf.Clamp(PlayerPrefs.GetInt("troi", 0), 0, 4);
            hopSo.TuDong = PlayerPrefs.GetInt("hopSo", 0) == 1;
            if (!Application.isEditor && !DangThu && PlayerPrefs.GetInt("cuaSo", 0) == 0 && !Screen.fullScreen) DoiToanManHinh();      // mở game là toàn màn hình, trừ khi lần trước bấm F11 ra cửa sổ
            muc = CacMuc[(int)DoKho];
        }

        void Start()
        {
            DynamicGI.UpdateEnvironment();
            thoiTiet.Dat(Troi == KieuTroi.NgauNhien ? KieuTroi.Nang : Troi, true);
            manHinh.TaoHudThem(this);
            manHinh.MoManHinh(CheDo.MoDau);
            manHinh.HienCaiDat(this);
            XepCanh(true);
            StartCoroutine(NapSan());
        }

        /// <summary>Vẽ trước mỗi thứ một lần, nhỏ xíu, ngay lúc mở game để vô đường không bị khựng.</summary>
        System.Collections.IEnumerator NapSan()
        {
            Transform k = new GameObject("NapSan").transform;
            Transform c = mayQuay.transform;
            void Dat(GameObject m)
            {
                if (!m) return;
                Transform t = Instantiate(m, k).transform;
                t.position = c.position + c.forward * 9f; t.localScale = Vector3.one * .01f;
            }
            foreach (LoaiXe x in loaiXe) if (x.mauKhac != null && x.mauKhac.Length > 0) foreach (GameObject m in x.mauKhac) Dat(m); else Dat(x.mau);
            Dat(mauOGa); Dat(mauCaPhe);
            ThemCat(S + 25f);
            cat[0].g.transform.SetParent(k, true);
            thoiTiet.mua.enabled = true;
            Vector3 xa = c.position + c.forward * 60f;
            hieuUng.TiaLua(xa, Vector3.zero, 1); hieuUng.Bui(xa, Vector3.zero, 1, new Color(1, 1, 1, .01f)); hieuUng.Nuoc(xa, Vector3.zero, 1); hieuUng.Khoi(xa, Vector3.zero, 1, 0);
            for (int i = 0; i < 4; i++) { if (i > 0) thoiTiet.mua.enabled = true; yield return null; }
            thoiTiet.mua.enabled = thoiTiet.Mua > .01f;
            cat.RemoveAll(b => b.g.transform.parent == k);
            Destroy(k.gameObject);
        }

        LoaiXe Loai(string t) => Array.Find(loaiXe, x => x.ten == t);

        public static string DongHo(float t, float han)
        {
            int q = (int)(6 * 3600 + 600 + t / han * GiayDongHo);
            return $"{q / 3600}:{q / 60 % 60:00}:{q % 60:00}";
        }

        // ---------- cài đặt ----------
        public string TenDoKho => muc.ten;
        public string TenTroi => Troi == KieuTroi.Nang ? "nắng sớm" : Troi == KieuTroi.Suong ? "sương mù" : Troi == KieuTroi.Mua ? "mưa" : Troi == KieuTroi.Dem ? "ban đêm" : "ngẫu nhiên";

        public void DoiDoKho()
        {
            DoKho = (MucDo)(((int)DoKho + 1) % 3);
            muc = CacMuc[(int)DoKho];
            PlayerPrefs.SetInt("doKho", (int)DoKho);
            manHinh.HienCaiDat(this);
        }

        public void DoiTroi()
        {
            Troi = (KieuTroi)(((int)Troi + 1) % 5);
            PlayerPrefs.SetInt("troi", (int)Troi);
            thoiTiet.Dat(Troi == KieuTroi.NgauNhien ? KieuTroi.Nang : Troi, false);
            manHinh.HienCaiDat(this);
        }

        /// <summary>Kỷ lục lưu theo phần giờ đã dùng, nên trời mưa được nới giờ vẫn so được với trời nắng. Luật mới (có công an, một mạng) nên tính lại từ đầu.</summary>
        string KhoaKyLuc => "kyLucHue2_" + (int)DoKho;
        public string KyLuc => PlayerPrefs.HasKey(KhoaKyLuc) ? DongHo(PlayerPrefs.GetFloat(KhoaKyLuc), 1f) : null;

        // ---------- bắt đầu, dừng, kết thúc ----------
        public void BatDau() { if (mang == null) BatDauVan(); }
        void BatDauVan()
        {
            XoaDuong();
            S = 0; o = oMuon = 2.2f; V = 0; chui = Ga = Phanh = 0; DemNguoc = 3f; hopSo.DatLai();
            cao = vCao = nghieng = tangToc = dau = rung = gioConLai = T = chamLai = truot = phuCat = loang = sup = 0;
            Suc = muc.suc; SoSat = SoCaPhe = SoNga = 0; VMax = 0; daBaoGio = false; mocTen = 0;

            KieuTroi k = Chung ? troiVan : Troi;
            if (k == KieuTroi.NgauNhien) { float r = Random.value; k = r < .42f ? KieuTroi.Nang : r < .66f ? KieuTroi.Suong : KieuTroi.Mua; }
            thoiTiet.Dat(k, true);
            // trời ngẫu nhiên thì dọc đường còn đổi vài lần
            henDoiTroi = !Chung && Troi == KieuTroi.NgauNhien ? Random.Range(3200f, 7000f) : -1;
            HanGio = Chung ? hanVan : gioiHan * muc.gio * (Troi == KieuTroi.Mua ? 1.05f : 1f);

            // chơi chung thì đứng dàn hàng ngang ở vạch xuất phát
            if (Chung) { DatXe(tuVan, Mathf.Lerp(d.Giua(tuVan) + .7f, d.Rong(tuVan) - .6f, ToiLa / 3f)); DemNguoc = Mathf.Max(.01f, -GioVan); nap.CapNhat(S, tuVan > 0); while (mocTen < TenDuong.Length && TenDuong[mocTen].s < S) mocTen++; }
            else DatXe(0, 2.2f);
            coBalo = true; dangDat = false;
            RaiDuong();
            var giuHat = Random.state; if (Chung) Random.InitState(hatVan ^ 7919);
            RaiChot();
            if (Chung) Random.state = giuHat;
            CheDoHienTai = CheDo.Chay; biTom = false;
            manHinh.MoManHinh(CheDo.Chay);
            manHinh.Bao(Chung ? "Chuẩn bị" : "3", false);
            amThanh.Keu("dem");
        }

        public void TamDung()
        {
            if (CheDoHienTai != CheDo.Chay && CheDoHienTai != CheDo.Nga) return;
            if (Chung) { moBang = true; khungMo = Time.frameCount; Phim.Khoa = true; manHinh.HienBang(true); return; }      // bạn bè vẫn chạy nên không dừng giờ
            truocDung = CheDoHienTai;
            CheDoHienTai = CheDo.Dung;
            manHinh.MoManHinh(CheDo.Dung);
        }

        public void ChayTiep()
        {
            if (Chung) { moBang = false; Phim.Khoa = false; manHinh.HienBang(false); return; }
            if (CheDoHienTai != CheDo.Dung) return;
            CheDoHienTai = truocDung;
            manHinh.MoManHinh(CheDo.Chay);
        }

        public void VeDau()
        {
            XoaDuong();
            S = 6f; o = oMuon = 2.2f; V = cao = vCao = nghieng = dau = rung = chui = loang = sup = 0;
            XoaCongAn(); DatXe(6f, 2.2f); coBalo = true; dangDat = false;
            CheDoHienTai = CheDo.MoDau;
            thoiTiet.Dat(Troi == KieuTroi.NgauNhien ? KieuTroi.Nang : Troi, true);
            manHinh.MoManHinh(CheDo.MoDau);
            manHinh.HienCaiDat(this);
            XepCanh(true);
        }

        /// <summary>Tới chỗ làm. Thua vì bị công an tóm thì qua BiTom trong CongAn.cs.</summary>
        void KetThuc()
        {
            if (Chung) { XongChung(ToiNoi); return; }
            bool kip = T <= HanGio, moi = false;
            if (kip)
            {
                float phan = T / HanGio;
                moi = phan < PlayerPrefs.GetFloat(KhoaKyLuc, 9f);
                if (moi && !DangThu) { PlayerPrefs.SetFloat(KhoaKyLuc, phan); PlayerPrefs.Save(); }
            }
            HienKetQua(true, kip, moi);
        }

        void HienKetQua(bool toi, bool kip, bool moi)
        {
            CheDoHienTai = CheDo.Het;
            manHinh.HienKetQua(toi, kip, DongHo(T, HanGio), Mathf.Min(S, d.Dich), VMax * 3f, SoSat, SoCaPhe, SoNga, moi, KyLuc, muc.ten);
            amThanh.Keu(kip ? "thang" : "thua");
            GhiViec("ket-qua");
        }

        Vector3 HuongChay() => Toi;
        Vector3 ViTriXe(float len) => viTri + Toi * .6f + Vector3.up * (cao + len);

        // ---------- vòng lặp ----------
        void Update()
        {
            ChungTruoc();
            if (CheDoHienTai == CheDo.Chay)
            {
                float lai = Phim.Ngang();
                bool ga = Phim.Giu(KeyCode.UpArrow) || Phim.Giu(KeyCode.W) || Phim.Giu(KeyCode.JoystickButton0);
                bool thang = Phim.Giu(KeyCode.DownArrow) || Phim.Giu(KeyCode.S) || Phim.Giu(KeyCode.JoystickButton1);
                thangTay = Phim.Giu(KeyCode.Space) || Phim.Giu(KeyCode.JoystickButton2);
                if (Ca == CaVu.Tom) { ga = thangTay = false; thang = true; }
                Ga = Mathf.MoveTowards(Ga, ga && !thang ? 1 : 0, Time.deltaTime * (ga ? 5f : 9f));
                // phím cách: chạy thẳng thì phanh gấp, đang bẻ lái thì nhả bớt cho đuôi văng
                Phanh = Mathf.MoveTowards(Phanh, thang ? 1 : thangTay ? (dangDrift ? .2f : .75f) : 0, Time.deltaTime * (thang || thangTay ? 6f : 12f));
                BopCoi();
                if (Phim.Bam(KeyCode.E) || Phim.Bam(KeyCode.LeftShift) || Phim.Bam(KeyCode.JoystickButton5)) LenSo();
                if (Phim.Bam(KeyCode.Q) || Phim.Bam(KeyCode.LeftControl) || Phim.Bam(KeyCode.JoystickButton4)) XuongSo();
                // pha gay cấn thì thời gian chậm lại một nhịp
                chamLai = Mathf.Max(0, chamLai - Time.deltaTime);
                float dt = Mathf.Min(Time.deltaTime, .05f) * (chamLai > 0 ? .5f : 1f);
                for (float r = dt; r > 0 && CheDoHienTai == CheDo.Chay; r -= .0125f)
                    Buoc(Mathf.Min(r, .0125f), lai);
                if (Phim.Bam(KeyCode.Escape) || Phim.Bam(KeyCode.JoystickButton7)) TamDung();
            }
            else if (CheDoHienTai == CheDo.Nga)
            {
                bamF = Phim.Bam(KeyCode.F);
                for (float r = Mathf.Min(Time.deltaTime, .05f); r > 0 && CheDoHienTai == CheDo.Nga; r -= .0125f)
                {
                    BuocBo(Mathf.Min(r, .0125f));
                    XetCongAn(Mathf.Min(r, .0125f));
                }
                if (Phim.Bam(KeyCode.Escape)) TamDung();
            }
            else if (CheDoHienTai == CheDo.Dung) { if (Phim.Bam(KeyCode.Escape)) ChayTiep(); }
            else if (Phim.Bam(KeyCode.Return) || Phim.Bam(KeyCode.JoystickButton0)) BatDau();

            if (Phim.Bam(KeyCode.T)) DoiHopSo();
            if (Phim.Bam(KeyCode.H)) { troLai = !troLai; manHinh.Bao(troLai ? "Giữ thẳng lái: bật" : "Giữ thẳng lái: tắt", false); }
            if (Input.GetKeyDown(KeyCode.F11)) DoiToanManHinh();
            GiuCoMan();
            bool dong = CheDoHienTai != CheDo.Dung;
            if (dong) thoiTiet.CapNhat(Time.deltaTime, HuongChay() * (CheDoHienTai == CheDo.Het ? 0 : V), amThanh);
            ChungSau();
            XepCanh(false);
            BanHat();
            manHinh.CapNhatThem();
            manHinh.CapNhat(this, DongHo(T, HanGio), T > HanGio * .78f);
            bool nghe = CheDoHienTai == CheDo.Chay;
            amThanh.CapNhat(hopSo.Tua, Ga, V, nghe, gioConLai > 0);
            amThanh.CapNhatNen(dong ? thoiTiet.Mua : 0, nghe ? baoThuGan : 0, baoThuCao);
        }

        float henCoMan; int lanCoMan;
        /// <summary>Toàn màn hình mà vẽ nhỏ hơn màn hình thì Unity phóng hình lên và làm sai bước chỉnh sáng, cả game tối sầm.
        /// Vào toàn màn hình bằng đường nào (Alt+Enter, cài đặt cũ lưu trong máy) cũng kéo về đúng cỡ màn hình.</summary>
        void GiuCoMan()
        {
            if (!Screen.fullScreen || Application.isEditor) { lanCoMan = 0; return; }
            int w = Display.main.systemWidth, h = Display.main.systemHeight;
            if (Screen.width == w && Screen.height == h || lanCoMan >= 5 || Time.unscaledTime < henCoMan) return;
            henCoMan = Time.unscaledTime + .5f; lanCoMan++; Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
        }

        /// <summary>F11: toàn màn hình đúng cỡ màn hình, hoặc cửa sổ nhỏ hơn màn hình một chút.</summary>
        void DoiToanManHinh()
        {
            int w = Display.main.systemWidth, h = Display.main.systemHeight; PlayerPrefs.SetInt("cuaSo", Screen.fullScreen ? 1 : 0);
            if (!Screen.fullScreen) { Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow); return; }
            float c = Mathf.Min(w * .8f / 16f, h * .8f / 9f); Screen.SetResolution(Mathf.RoundToInt(c * 16f), Mathf.RoundToInt(c * 9f), FullScreenMode.Windowed);
        }

        void LenSo()
        {
            if (hopSo.TuDong || DemNguoc > 0) return;
            int k = hopSo.Len(V);
            if (k == 0) return;
            amThanh.Keu("so");
            if (k == 2 && Ga > .5f) { V += .5f; manHinh.Bao("Sang số ngọt!", false); }
        }

        void XuongSo()
        {
            if (hopSo.TuDong || DemNguoc > 0) return;
            if (hopSo.Xuong(V)) amThanh.Keu("so");
        }

        public void DoiHopSo()
        {
            hopSo.TuDong = !hopSo.TuDong;
            PlayerPrefs.SetInt("hopSo", hopSo.TuDong ? 1 : 0);
            manHinh.HienHopSo(hopSo.TuDong);
            if (CheDoHienTai == CheDo.Chay) manHinh.Bao(hopSo.TuDong ? "Số tự động" : "Số tay", false);
        }

        float lucMat = -1;
        /// <summary>Bấm qua chỗ khác thì game tự đứng (runInBackground tắt), quay lại thì thấy bảng tạm dừng. Mất focus chưa tới một giây là do đổi toàn màn hình, không tính.</summary>
        void OnApplicationFocus(bool co)
        {
            GhiViec("focus " + co);
            if (Application.isEditor || DangThu && !ThuMan || Chung) return;
            if (!co) lucMat = Time.realtimeSinceStartup;
            else if (lucMat >= 0) { if (Time.realtimeSinceStartup - lucMat > 1f) TamDung(); lucMat = -1; }
        }

        void Buoc(float dt, float lai)
        {
            if (DemNguoc > 0)
            {
                int cu0 = Mathf.CeilToInt(DemNguoc);
                DemNguoc = Chung ? -GioVan : DemNguoc - dt;
                hopSo.NoMay(dt, Ga);
                int moi = Mathf.CeilToInt(DemNguoc);
                if (moi != cu0) { manHinh.Bao(moi > 0 ? moi.ToString() : "Trễ rồi, chạy!", moi <= 0); amThanh.Keu(moi > 0 ? "dem" : "xuatphat"); }
                return;
            }
            T += dt;
            int soCu = hopSo.So;
            float uot = thoiTiet.Uot;
            if (Ca == CaVu.KiemTra) { DangKiem(dt); ChayXeCo(dt); XeDenSau(dt); return; }      // đứng cho công an coi giấy tờ
            V = hopSo.Buoc(dt, V, Ga, cao > 0 ? 0 : Phanh * Mathf.Lerp(1f, .66f, uot) * (1f - .35f * phuCat), tangToc > 0 ? 1.75f : 1f);
            if (hopSo.TuDong && hopSo.So != soCu) amThanh.Keu("so");
            chui += (Mathf.Clamp(hopSo.GiaToc, -15f, 9f) - chui) * (1 - Mathf.Exp(-dt * 7f));
            VMax = Mathf.Max(VMax, V);
            tangToc -= dt; dau -= dt;
            rung = Mathf.Max(0, rung - dt * 2.2f);
            loang = Mathf.Max(0, loang - dt * 1.15f);
            sup = Mathf.Max(0, sup - dt * 3.2f);

            if (henDoiTroi > 0 && S > henDoiTroi)
            {
                henDoiTroi = S + Random.Range(4200f, 8000f);
                bool mua = thoiTiet.Mua < .3f && Random.value < .55f;
                thoiTiet.Dat(mua ? KieuTroi.Mua : Random.value < .75f ? KieuTroi.Nang : KieuTroi.Suong, false);
            }
            if (mocTen < TenDuong.Length && S > TenDuong[mocTen].s) manHinh.Bao(TenDuong[mocTen++].ten, false);

            if (conGio.Count > 0 && S > conGio.Peek() - 50 && !daBaoGio)
            {
                daBaoGio = true;
                huongGio = Random.value < .5f ? -1 : 1;
            }
            if (conGio.Count > 0 && S > conGio.Peek()) { conGio.Dequeue(); daBaoGio = false; gioConLai = 1.7f; }

            ChayTrenCat(dt, lai);
            if (CheDoHienTai != CheDo.Chay || !BuocLai(dt, lai, uot)) return;
            if (vCao != 0 || cao > 0)
            {
                vCao -= 17f * dt; cao += vCao * dt;
                if (cao <= 0) { cao = 0; vCao = 0; rung = Mathf.Max(rung, .25f); hieuUng.Bui(ViTriXe(0), HuongChay() * V * .5f, 6, new Color(.5f, .42f, .34f, .35f)); }
            }

            ChayXeCo(dt);
            if (V < 6f) XeDenSau(dt);
            XetVaCham();
            if (CheDoHienTai == CheDo.Chay) XetCongAn(dt);
            if (CheDoHienTai != CheDo.Chay) return;

            foreach (OGa p in oga)
                if (!p.dinh && V > 1f && Mathf.Abs(p.s - S) < .9f && Mathf.Abs(p.o - o) < .6f)
                {
                    p.dinh = true; sup = 1f;
                    // rà phanh bò qua thì chỉ xóc, không té
                    if (V < 7.5f) { V *= .7f; rung = Mathf.Max(rung, .5f); amThanh.Keu("so"); continue; }
                    NgaXe("Sụp ổ gà!", -Toi, V, false);
                    if (CheDoHienTai != CheDo.Chay) return;
                }
            foreach (CaPhe i in caphe)
                if (!i.an && Mathf.Abs(i.s - S) < 1.4f && Mathf.Abs(i.o - o) < .95f)
                {
                    i.an = true; i.t.gameObject.SetActive(false);
                    SoCaPhe++; tangToc = 3.2f;
                    manHinh.Bao("Cà phê muối!", true);
                    amThanh.Keu("ca");
                }
            if (S >= d.Dich) KetThuc();
        }

        /// <summary>Nước bắn, cát bay, bụi theo bánh sau.</summary>
        void BanHat()
        {
            if (CheDoHienTai != CheDo.Chay || cao > 0 || V < 5f) return;
            Vector3 sau = viTri - Toi * .55f + Vector3.up * .08f, h = HuongChay();
            if (dangDrift && Mathf.Abs(LechDuoi) > 6f)
            {
                // khói cuộn theo đuôi xe, một phần tạt ra phía đuôi văng nên ngồi trên xe vẫn thấy
                float dam = Mathf.InverseLerp(6f, 30f, Mathf.Abs(LechDuoi)) * Mathf.Clamp01(V / 11f) * (1f - .35f * thoiTiet.Uot);
                Vector3 tat = Phai * -Mathf.Sign(LechDuoi);
                hieuUng.TheoNhip(2, 70f, n => hieuUng.Khoi(sau, h * V * Random.Range(.15f, .8f) + tat * Random.Range(.5f, 3.2f), n, dam));
            }
            if (phuCat > .15f) hieuUng.TheoNhip(0, 90f * phuCat, n => hieuUng.Bui(sau, h * V * .45f + Vector3.up * 1.2f, n, new Color(.72f, .56f, .38f, .55f)));
            if (thoiTiet.Uot > .25f) hieuUng.TheoNhip(1, V * 2.4f * thoiTiet.Uot, n => hieuUng.Nuoc(sau, h * V * .55f, n));
        }

        void XepCanh(bool ngay)
        {
            nap.CapNhat(S, ngay);
            bool chay = CheDoHienTai == CheDo.Chay || CheDoHienTai == CheDo.Dung;
            xeMinh.SetPositionAndRotation(viTri + Vector3.up * cao, Quaternion.Euler(0, huongXe, 0));
            // bị tông thì loạng choạng rồi mới lấy lại thăng bằng
            float lac = Mathf.Sin(Time.time * 17f) * .34f * loang * loang + Mathf.Sin(Time.time * 23f) * .05f * phuCat;
            float lun = Mathf.Sin(sup * Mathf.PI) * .17f;
            thanXe.localRotation = Quaternion.Euler(-vCao * 2.2f - chui * .28f + Mathf.Sin(sup * Mathf.PI * 2f) * 9f, nghieng * 14f + lac * 16f, -(nghieng * .92f + lac) * Mathf.Rad2Deg);
            thanXe.localPosition = new Vector3(0, (chay && cao <= 0 ? Mathf.Sin(Time.time * 31f) * (.006f + .014f * phuCat) : 0) - lun, 0);

            XepXeCo();
            XepNguoiBo();
            XepDen();
            HienNga();
            CamNhat(ngay);
            canh.CapNhat(S, MauDen);
            Transform c = mayQuay.transform;
            nuoc.position = new Vector3(c.position.x, nuoc.position.y, c.position.z);

            if (vanh) vanh.position = new Vector3(c.position.x, 0, c.position.z);

            // tia nắng và nhoè tốc độ cho lớp hậu kỳ
            Vector3 mt = mayQuay.WorldToViewportPoint(c.position - TroiHuong() * 900f);
            float manh = mt.z > 0 ? Mathf.Clamp01(1.6f - 2f * new Vector2(mt.x - .5f, mt.y - .5f).magnitude) : 0;
            Shader.SetGlobalVector(IdMatTroi, new Vector4(mt.x, mt.y, manh * (1f - thoiTiet.May) * (1f - thoiTiet.Dem) * phoiMau.Tia, mayQuay.aspect));
            Shader.SetGlobalFloat(IdToc, CheDoHienTai == CheDo.Chay ? Mathf.Clamp((V - 14f) / 16f, 0, 1.4f) : 0);
            // nhoè chuyển động: nhớ máy quay khung trước, độ nhoè tính theo cửa trập nên máy nhanh chậm gì cũng như nhau
            Matrix4x4 vp = mayQuay.projectionMatrix * mayQuay.worldToCameraMatrix;
            if (ngay || boNhoe != CheDoHienTai) { vpCu = vp; boNhoe = CheDoHienTai; }
            Shader.SetGlobalMatrix(IdVPCu, vpCu); vpCu = vp;
            Shader.SetGlobalFloat(IdNhoe, CheDoHienTai is CheDo.Chay or CheDo.Nga ? Mathf.Min(.011f / Mathf.Max(Time.deltaTime, .001f), 2.5f) : 0);
            CapNhatHinhAnh();
        }

        static Vector3 TroiHuong()
        {
            // mặt trời trong ảnh trời thấp hơn nguồn sáng một chút để bóng không dài quá
            Vector3 v = new Vector3(Mathf.Sin(-.31f), .082f, Mathf.Cos(-.31f)).normalized;
            Shader.SetGlobalVector(IdHuongTroi, v);
            return -v;
        }

        // ---------- chỗ cắm cho máy lái thử (MayLai.cs), bản chơi thật thì bỏ trống; phím giả đi qua Phim.cs ----------
        partial void GhiViec(string viec);
        partial void GhiChung();
        partial void SuaHan(ref float han);
#if !(UNITY_EDITOR || XLUC_THU)
        const bool DangThu = false; bool LanCu => false; bool ThuMan => false;
#endif
    }
}
