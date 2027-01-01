using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace XLuc
{
    public enum CheDo { MoDau, Chay, Dung, Nga, Het }
    public enum MucDo { De, Thuong, Kho }

    /// <summary>Luật chơi: xe mình, va chạm, điểm, máy quay. Xe cộ và các pha bất ngờ nằm ở TuongTac.cs.</summary>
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
        public float gioiHan = 1200f;        // số giây thật ứng với 6:10 → 7:00 ở mức Thường
        public const float GiayDongHo = 3000f;
        public HopSo hopSo = new HopSo();

        static readonly int IdMatTroi = Shader.PropertyToID("_XLucMatTroi"), IdToc = Shader.PropertyToID("_XLucToc");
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
        float o, oMuon, cao, vCao, nghieng, tangToc, dau, rung, gioConLai, huongGio, camO, fov = 52f;
        float chui, quenSo, chamLai, truot, phuCat, loang, sup, nga, henKetQua, huongNga = 1, henDoiTroi = -1;
        int mocTen;
        static readonly (float s, string ten)[] TenDuong = { (2560f, "Phú Đa"), (10440f, "Cầu Phú Thứ"), (16290f, "Ra Quốc lộ 1, coi chừng đông xe!"), (22420f, "Đường An Dương Vương"), (23690f, "Đường Hùng Vương"), (24030f, "Cầu An Cựu"), (24940f, "Vòng xoay"), (25400f, "Sắp tới rồi!") };
        bool daBaoGio, gocLai;

        void Awake()
        {
            d = new Duong(duongJson.text);
            kho = new GameObject("XeCo").transform;
            o = oMuon = 2.2f;
            S = 6f;
            camO = o * .72f;
            DoKho = (MucDo)Mathf.Clamp(PlayerPrefs.GetInt("doKho", 1), 0, 2);
            Troi = (KieuTroi)Mathf.Clamp(PlayerPrefs.GetInt("troi", 0), 0, 3);
            hopSo.TuDong = PlayerPrefs.GetInt("hopSo", 0) == 1;
            muc = CacMuc[(int)DoKho];
        }

        void Start()
        {
            DynamicGI.UpdateEnvironment();
            thoiTiet.Dat(Troi == KieuTroi.NgauNhien ? KieuTroi.Nang : Troi, true);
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
            hieuUng.TiaLua(xa, Vector3.zero, 1); hieuUng.Bui(xa, Vector3.zero, 1, new Color(1, 1, 1, .01f)); hieuUng.Nuoc(xa, Vector3.zero, 1);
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
        public string TenTroi => Troi == KieuTroi.Nang ? "nắng sớm" : Troi == KieuTroi.Suong ? "sương mù" : Troi == KieuTroi.Mua ? "mưa" : "ngẫu nhiên";

        public void DoiDoKho()
        {
            DoKho = (MucDo)(((int)DoKho + 1) % 3);
            muc = CacMuc[(int)DoKho];
            PlayerPrefs.SetInt("doKho", (int)DoKho);
            manHinh.HienCaiDat(this);
        }

        public void DoiTroi()
        {
            Troi = (KieuTroi)(((int)Troi + 1) % 4);
            PlayerPrefs.SetInt("troi", (int)Troi);
            thoiTiet.Dat(Troi == KieuTroi.NgauNhien ? KieuTroi.Nang : Troi, false);
            manHinh.HienCaiDat(this);
        }

        /// <summary>Kỷ lục lưu theo phần giờ đã dùng, nên trời mưa được nới giờ vẫn so được với trời nắng.</summary>
        string KhoaKyLuc => "kyLucHue" + (int)DoKho;
        public string KyLuc => PlayerPrefs.HasKey(KhoaKyLuc) ? DongHo(PlayerPrefs.GetFloat(KhoaKyLuc), 1f) : null;

        // ---------- bắt đầu, dừng, kết thúc ----------
        public void BatDau()
        {
            XoaDuong();
            S = 0; o = oMuon = 2.2f; V = 0; chui = Ga = Phanh = quenSo = 0; DemNguoc = 3f; hopSo.DatLai();
            cao = vCao = nghieng = tangToc = dau = rung = gioConLai = T = chamLai = truot = phuCat = loang = sup = nga = 0;
            Suc = muc.suc; SoSat = SoCaPhe = SoNga = 0; VMax = 0; daBaoGio = false; mocTen = 0;

            KieuTroi k = Troi;
            if (k == KieuTroi.NgauNhien) { float r = Random.value; k = r < .42f ? KieuTroi.Nang : r < .66f ? KieuTroi.Suong : KieuTroi.Mua; }
            thoiTiet.Dat(k, true);
            // trời ngẫu nhiên thì dọc đường còn đổi vài lần
            henDoiTroi = Troi == KieuTroi.NgauNhien ? Random.Range(3200f, 7000f) : -1;
            HanGio = gioiHan * muc.gio * (Troi == KieuTroi.Mua ? 1.05f : 1f);

            RaiDuong();
            CheDoHienTai = CheDo.Chay;
            manHinh.MoManHinh(CheDo.Chay);
            manHinh.Bao("3", false);
            amThanh.Keu("dem");
        }

        public void TamDung()
        {
            if (CheDoHienTai != CheDo.Chay) return;
            CheDoHienTai = CheDo.Dung;
            manHinh.MoManHinh(CheDo.Dung);
        }

        public void ChayTiep()
        {
            if (CheDoHienTai != CheDo.Dung) return;
            CheDoHienTai = CheDo.Chay;
            manHinh.MoManHinh(CheDo.Chay);
        }

        public void VeDau()
        {
            XoaDuong();
            S = 6f; o = oMuon = 2.2f; V = cao = vCao = nghieng = dau = rung = nga = chui = loang = sup = 0;
            CheDoHienTai = CheDo.MoDau;
            thoiTiet.Dat(Troi == KieuTroi.NgauNhien ? KieuTroi.Nang : Troi, true);
            manHinh.MoManHinh(CheDo.MoDau);
            manHinh.HienCaiDat(this);
            XepCanh(true);
        }

        /// <summary>Té xong thì sống lại ngay gần chỗ đó, tốc độ về 0, xe cộ quanh đó dạt ra; đồng hồ vẫn chạy.</summary>
        void HoiSinh()
        {
            SoNga++;
            V = cao = vCao = nghieng = tangToc = rung = nga = chui = loang = sup = truot = phuCat = Ga = Phanh = gioConLai = 0;
            hopSo.DatLai();
            float g = d.Giua(S);
            o = oMuon = g > 0 ? Mathf.Lerp(g, d.Rong(S), .62f) : 2.2f;
            Suc = muc.suc;
            dau = 2.6f;
            DonQuanh();
            CheDoHienTai = CheDo.Chay;
            manHinh.Bao("Dựng xe dậy, chạy tiếp!", true);
            amThanh.Keu("xuatphat");
            GhiViec("hoi-sinh");
        }

        void KetThuc(bool toi)
        {
            if (!toi)
            {
                // ngã xe rồi mới hiện kết quả
                CheDoHienTai = CheDo.Nga;
                henKetQua = 1.5f;
                huongNga = o > oMuon ? -1 : 1;
                hieuUng.TiaLua(ViTriXe(.3f), HuongChay() * V * .6f, 50);
                return;
            }
            bool kip = T <= HanGio, moi = false;
            if (kip)
            {
                float phan = T / HanGio;
                moi = phan < PlayerPrefs.GetFloat(KhoaKyLuc, 9f);
                if (moi) { PlayerPrefs.SetFloat(KhoaKyLuc, phan); PlayerPrefs.Save(); }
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

        Vector3 HuongChay() => Quaternion.Euler(0, d.Huong(S, o), 0) * Vector3.forward;
        Vector3 ViTriXe(float len) => d.Diem(S + .6f, o, cao + Duong.Khum(o) + len);

        void DungCham(string loi, bool kimLoai = true)
        {
            if (dau > 0) return;
            dau = 1.6f; Suc--; V *= .45f; tangToc = 0; rung = 1.25f; loang = 1f;
            amThanh.Keu("tong");
            manHinh.Bao(loi, true);
            manHinh.Chop();
            if (kimLoai) hieuUng.TiaLua(ViTriXe(.5f), HuongChay() * V, 34);
            hieuUng.Bui(ViTriXe(.1f), HuongChay() * V * .5f, 14, new Color(.55f, .45f, .36f, .5f));
            GhiViec("tong");
            GhiViec("vi: " + loi);
            if (Suc <= 0) KetThuc(false);
        }

        void Nhay()
        {
            if (cao > 0 || vCao != 0 || V < 5f) return;
            vCao = 6.1f;
            amThanh.Keu("nhay");
        }

        // ---------- vòng lặp ----------
        void Update()
        {
            if (CheDoHienTai == CheDo.Chay)
            {
                float lai = Input.GetAxisRaw("Horizontal");
                bool ga = Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.JoystickButton0);
                bool thang = Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.JoystickButton1);
                bool nhay = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton2);
                LaiHo(ref lai, ref ga, ref thang, ref nhay);
                Ga = Mathf.MoveTowards(Ga, ga && !thang ? 1 : 0, Time.deltaTime * (ga ? 5f : 9f));
                Phanh = Mathf.MoveTowards(Phanh, thang ? 1 : 0, Time.deltaTime * (thang ? 6f : 12f));
                if (nhay) Nhay();
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.JoystickButton5)) LenSo();
                if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.JoystickButton4)) XuongSo();
                // pha gay cấn thì thời gian chậm lại một nhịp
                chamLai = Mathf.Max(0, chamLai - Time.deltaTime);
                float dt = Mathf.Min(Time.deltaTime, .05f) * (chamLai > 0 ? .5f : 1f);
                for (float r = dt; r > 0 && CheDoHienTai == CheDo.Chay; r -= .0125f)
                    Buoc(Mathf.Min(r, .0125f), lai);
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7)) TamDung();
            }
            else if (CheDoHienTai == CheDo.Nga)
            {
                float dt = Mathf.Min(Time.deltaTime, .05f);
                nga = Mathf.MoveTowards(nga, 1, dt * 2.8f);
                V = Mathf.Max(0, V - 11f * dt); S += V * dt; rung = Mathf.Max(0, rung - dt * 1.6f);
                if (cao > 0) { vCao -= 17f * dt; cao = Mathf.Max(0, cao + vCao * dt); }
                if (V > 2f) hieuUng.TiaLua(ViTriXe(.12f), HuongChay() * V * .7f, 2);
                ChayXeCo(dt);
                if ((henKetQua -= dt) <= 0) HoiSinh();
            }
            else if (CheDoHienTai == CheDo.Dung) { if (Input.GetKeyDown(KeyCode.Escape)) ChayTiep(); }
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0)) BatDau();

            if (Input.GetKeyDown(KeyCode.T)) DoiHopSo();
            if (Input.GetKeyDown(KeyCode.C)) gocLai = !gocLai;
            if (Input.GetKeyDown(KeyCode.F11)) Screen.fullScreen = !Screen.fullScreen;
            bool dong = CheDoHienTai != CheDo.Dung;
            if (dong) thoiTiet.CapNhat(Time.deltaTime, HuongChay() * (CheDoHienTai == CheDo.Het ? 0 : V), amThanh);
            XepCanh(false);
            BanHat();
            manHinh.CapNhat(this, DongHo(T, HanGio), T > HanGio * .78f);
            bool nghe = CheDoHienTai == CheDo.Chay;
            amThanh.CapNhat(hopSo.Tua, Ga, V, nghe, gioConLai > 0);
            amThanh.CapNhatNen(dong ? thoiTiet.Mua : 0, nghe ? baoThuGan : 0, baoThuCao);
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

        void OnApplicationFocus(bool co) { if (!co && !Application.isEditor && !DangThu) TamDung(); }

        void Buoc(float dt, float lai)
        {
            if (DemNguoc > 0)
            {
                int cu0 = Mathf.CeilToInt(DemNguoc);
                DemNguoc -= dt;
                hopSo.NoMay(dt, Ga);
                int moi = Mathf.CeilToInt(DemNguoc);
                if (moi != cu0) { manHinh.Bao(moi > 0 ? moi.ToString() : "Trễ rồi, chạy!", moi <= 0); amThanh.Keu(moi > 0 ? "dem" : "xuatphat"); }
                return;
            }
            T += dt;
            int soCu = hopSo.So;
            float uot = thoiTiet.Uot;
            V = hopSo.Buoc(dt, V, Ga, cao > 0 ? 0 : Phanh * Mathf.Lerp(1f, .66f, uot) * (1f - .35f * phuCat), tangToc > 0 ? 1.75f : 1f);
            if (hopSo.TuDong && hopSo.So != soCu) amThanh.Keu("so");
            // nhắc khi kịch tua mà chưa lên số, hoặc máy ì mà chưa về số
            if (!hopSo.TuDong && Ga > .5f)
            {
                bool kich = hopSo.Tua > 9000f && hopSo.So < hopSo.kichSo.Length, lim = hopSo.Tua < 2300f && hopSo.So > 1;
                quenSo = kich || lim ? quenSo + dt : 0;
                if (quenSo > 1.1f) { quenSo = -2.5f; manHinh.Bao(kich ? "Bấm E lên số" : "Bấm Q về số", false); }
            }
            chui += (Mathf.Clamp(hopSo.GiaToc, -15f, 9f) - chui) * (1 - Mathf.Exp(-dt * 7f));
            VMax = Mathf.Max(VMax, V);
            tangToc -= dt; dau -= dt;
            rung = Mathf.Max(0, rung - dt * 2.2f);
            loang = Mathf.Max(0, loang - dt * 1.15f);
            sup = Mathf.Max(0, sup - dt * 3.2f);
            S += V * dt;

            if (henDoiTroi > 0 && S > henDoiTroi)
            {
                henDoiTroi = S + Random.Range(4200f, 8000f);
                bool mua = thoiTiet.Mua < .3f && Random.value < .55f;
                thoiTiet.Dat(mua ? KieuTroi.Mua : Random.value < .75f ? KieuTroi.Nang : KieuTroi.Suong, false);
                if (mua) manHinh.Bao("Mưa tới rồi!", false);
            }
            if (mocTen < TenDuong.Length && S > TenDuong[mocTen].s) manHinh.Bao(TenDuong[mocTen++].ten, false);

            if (conGio.Count > 0 && S > conGio.Peek() - 50 && !daBaoGio)
            {
                daBaoGio = true;
                huongGio = Random.value < .5f ? -1 : 1;
                manHinh.Bao(huongGio > 0 ? "Gió tạt qua phải" : "Gió tạt qua trái", false);
            }
            if (conGio.Count > 0 && S > conGio.Peek()) { conGio.Dequeue(); daBaoGio = false; gioConLai = 1.7f; }
            if (gioConLai > 0)
            {
                gioConLai -= dt;
                oMuon += huongGio * 1.875f * dt * Mathf.Sin(Mathf.Clamp01(gioConLai / 1.7f) * Mathf.PI);
            }

            ChayTrenCat(dt, lai);

            // có dải phân cách thì không lấn qua chiều kia được
            float phai = d.Rong(S), g = d.Giua(S), trai = g > 0 ? g + .32f : -phai;
            oMuon = Mathf.Clamp(oMuon + lai * 6.2f * Mathf.Clamp01(V / 8f) * dt, trai - .15f, phai + .15f);
            float cu = o, bam = (cao > 0 ? 3.5f : Mathf.Lerp(9f, 6.2f, uot)) * (1f - .6f * phuCat);
            o += (oMuon - o) * (1 - Mathf.Exp(-dt * bam));
            float vo = (o - cu) / dt;
            nghieng += (Mathf.Clamp(vo * .075f, -.48f, .48f) - nghieng) * (1 - Mathf.Exp(-dt * 11f));
            if ((o > phai || o < trai) && dau <= 0)
            {
                bool ben = o < trai;
                if (ben && g > 0 && d.Giua(S - 40f) <= 0) { oMuon = g + 1.4f; o = Mathf.Max(o, g + .33f); }      // vừa tới đầu dải phân cách thì chỉ bị ép qua
                else DungCham(ben && g > 0 ? "Quẹt dải phân cách!" : d.TrenCau(S, 4f) ? "Quẹt lan can!" : phai > 6.4f ? "Leo vỉa hè!" : "Lọt lề!");
                oMuon = ben ? trai + 1.3f : phai - 1.35f;
                if (CheDoHienTai != CheDo.Chay) return;
            }
            if (vCao != 0 || cao > 0)
            {
                vCao -= 17f * dt; cao += vCao * dt;
                if (cao <= 0) { cao = 0; vCao = 0; rung = Mathf.Max(rung, .25f); hieuUng.Bui(ViTriXe(0), HuongChay() * V * .5f, 6, new Color(.5f, .42f, .34f, .35f)); }
            }

            ChayXeCo(dt);
            XetVaCham();
            if (CheDoHienTai != CheDo.Chay) return;

            foreach (OGa p in oga)
                if (!p.dinh && Mathf.Abs(p.s - S) < .9f && Mathf.Abs(p.o - o) < .85f && cao < .18f)
                {
                    p.dinh = true; sup = 1f;
                    DungCham("Sụp ổ gà!", false);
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
            if (S >= d.Dich) KetThuc(true);
        }

        /// <summary>Nước bắn, cát bay, bụi theo bánh sau.</summary>
        void BanHat()
        {
            if (CheDoHienTai != CheDo.Chay || cao > 0 || V < 5f) return;
            Vector3 sau = d.Diem(S - .55f, o, Duong.Khum(o) + .08f), h = HuongChay();
            if (phuCat > .15f) hieuUng.TheoNhip(0, 90f * phuCat, n => hieuUng.Bui(sau, h * V * .45f + Vector3.up * 1.2f, n, new Color(.72f, .56f, .38f, .55f)));
            if (thoiTiet.Uot > .25f) hieuUng.TheoNhip(1, V * 2.4f * thoiTiet.Uot, n => hieuUng.Nuoc(sau, h * V * .55f, n));
        }

        void XepCanh(bool ngay)
        {
            nap.CapNhat(S, ngay);
            float h = d.Huong(S, o);
            bool chay = CheDoHienTai == CheDo.Chay || CheDoHienTai == CheDo.Dung;
            float nenCat = CaoCat(S, o);
            xeMinh.SetPositionAndRotation(d.Diem(S, o, cao + Duong.Khum(o) + nenCat * .7f), Quaternion.Euler(0, h, 0));
            // bị tông thì loạng choạng rồi mới lấy lại thăng bằng
            float lac = Mathf.Sin(Time.time * 17f) * .34f * loang * loang + Mathf.Sin(Time.time * 23f) * .05f * phuCat;
            float lun = Mathf.Sin(sup * Mathf.PI) * .17f;
            float nam = nga * nga * (3 - 2 * nga) * 74f * huongNga;
            thanXe.localRotation = Quaternion.Euler(-vCao * 2.2f - chui * .28f + Mathf.Sin(sup * Mathf.PI * 2f) * 9f, nghieng * 14f + lac * 16f + nam * .5f, -(nghieng * .92f + lac) * Mathf.Rad2Deg - nam);
            thanXe.localPosition = new Vector3(0, (chay && cao <= 0 ? Mathf.Sin(Time.time * 31f) * (.006f + .014f * phuCat) : 0) - lun + nga * .12f, 0);
            bool nhay = dau > 0 && dau < 2.4f && (int)(dau * 11f) % 2 != 0 && CheDoHienTai == CheDo.Chay;
            if (thanXe.gameObject.activeSelf == nhay) thanXe.gameObject.SetActive(!nhay);

            XepXeCo();
            XepDen();

            // máy quay: C đổi giữa nhìn sau lưng và nhìn từ mắt người lái
            camO = ngay ? o * .72f : Mathf.Lerp(camO, o * .72f, 1 - Mathf.Exp(-Time.deltaTime * 7.5f));
            Vector3 xoc = CheDoHienTai == CheDo.Dung ? Vector3.zero : Random.insideUnitSphere * rung * .16f;
            Transform c = mayQuay.transform;
            if (gocLai && chay)
            {
                c.position = d.Diem(S + .25f, o, 1.58f + cao + nenCat * .7f - lun) + xoc;
                c.rotation = Quaternion.LookRotation(d.Diem(S + 14f, Mathf.Lerp(o, oMuon, .3f), .9f) - c.position) * Quaternion.Euler(0, 0, -(nghieng + lac * .4f) * 26f);
            }
            else
            {
                c.position = d.Diem(S - 4.7f, camO, 2.15f + cao * .35f) + xoc;
                c.rotation = Quaternion.LookRotation(d.Diem(S + 13f, Mathf.Lerp(camO, o, .35f), 1f) - c.position) * Quaternion.Euler(0, 0, -nghieng * 9f);
            }
            float vk = V / 30f, f2 = 50f + (chay ? vk * 7f + (tangToc > 0 ? 7f : 0) : 2f) + (gocLai && chay ? 12f : 0) - (chamLai > 0 ? 6f : 0);
            fov = ngay ? f2 : Mathf.Lerp(fov, f2, 1 - Mathf.Exp(-Time.deltaTime * 4.3f));
            mayQuay.fieldOfView = fov;
            nuoc.position = new Vector3(c.position.x, nuoc.position.y, c.position.z);

            if (vanh) vanh.position = new Vector3(c.position.x, 0, c.position.z);

            // tia nắng và nhoè tốc độ cho lớp hậu kỳ
            Vector3 mt = mayQuay.WorldToViewportPoint(c.position - TroiHuong() * 900f);
            float manh = mt.z > 0 ? Mathf.Clamp01(1.6f - 2f * new Vector2(mt.x - .5f, mt.y - .5f).magnitude) : 0;
            Shader.SetGlobalVector(IdMatTroi, new Vector4(mt.x, mt.y, manh * (1f - thoiTiet.May), mayQuay.aspect));
            Shader.SetGlobalFloat(IdToc, CheDoHienTai == CheDo.Chay ? Mathf.Clamp((V - 14f) / 16f, 0, 1.4f) : 0);
        }

        static Vector3 TroiHuong()
        {
            // mặt trời trong ảnh trời thấp hơn nguồn sáng một chút để bóng không dài quá
            Vector3 v = new Vector3(Mathf.Sin(-.31f), .082f, Mathf.Cos(-.31f)).normalized;
            Shader.SetGlobalVector(IdHuongTroi, v);
            return -v;
        }

        // ---------- chỗ cắm cho máy lái thử (MayLai.cs), bản chơi thật thì bỏ trống ----------
        partial void LaiHo(ref float lai, ref bool ga, ref bool thang, ref bool nhay);
        partial void GhiViec(string viec);
#if !(UNITY_EDITOR || XLUC_THU)
        const bool DangThu = false;
#endif
    }
}
