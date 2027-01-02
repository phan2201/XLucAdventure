using UnityEngine;
using UnityEngine.UIElements;

namespace XLuc
{
    /// <summary>Đồng hồ, thanh đường, màn mở đầu, tạm dừng và kết quả.</summary>
    [RequireComponent(typeof(UIDocument))]
    public partial class ManHinh : MonoBehaviour
    {
        public TroChoi troChoi;
        VisualElement hud, moDau, tamDung, ketQua, cham, vach;
        VisualElement[] suc;
        Label gio, toc, bao, tieuDe, loiKe, quangDuong, nhanhNhat, satRat, caPhe, soNga;
        VisualElement kim, denTua, oSo;
        Label so, cheDoSo;
        Button nutHopSo, nutMuc, nutTroi;
        Label kyLuc, kyLucMoi, fps;
        Button nutCapNhat;
        CapNhatGame capNhat;
        bool choCai;
        VisualElement chop;
        float baoDen, goc, chopCon, fpsHen;
        bool hienFps;
        readonly float[] khung = new float[240];
        int soKhung;

        void OnEnable()
        {
            VisualElement g = GetComponent<UIDocument>().rootVisualElement;
            hud = g.Q("hud"); moDau = g.Q("moDau"); tamDung = g.Q("tamDung"); ketQua = g.Q("ketQua");
            cham = g.Q("cham"); vach = g.Q("vachDi");
            gio = g.Q<Label>("gio"); toc = g.Q<Label>("toc"); bao = g.Q<Label>("bao");
            tieuDe = g.Q<Label>("tieuDe"); loiKe = g.Q<Label>("loiKe");
            quangDuong = g.Q<Label>("quangDuong"); nhanhNhat = g.Q<Label>("nhanhNhat"); satRat = g.Q<Label>("satRat"); caPhe = g.Q<Label>("caPhe"); soNga = g.Q<Label>("soNga");
            kim = g.Q("kim"); denTua = g.Q("denTua"); oSo = g.Q("dongHoXe"); so = g.Q<Label>("so"); cheDoSo = g.Q<Label>("cheDoSo");
            nutHopSo = g.Q<Button>("nutHopSo");
            nutHopSo.clicked += () => troChoi.DoiHopSo();
            nutMuc = g.Q<Button>("nutMuc"); nutTroi = g.Q<Button>("nutTroi");
            nutMuc.clicked += () => troChoi.DoiDoKho();
            nutTroi.clicked += () => troChoi.DoiTroi();
            kyLuc = g.Q<Label>("kyLuc"); kyLucMoi = g.Q<Label>("kyLucMoi"); fps = g.Q<Label>("fps"); chop = g.Q("chop");
            suc = g.Query(className: "suc").ToList().ToArray();
            g.Q<Button>("nutVao").clicked += () => troChoi.BatDau();
            g.Q<Button>("nutLai").clicked += () => { if (troChoi.Chung) troChoi.VanMoi(); else troChoi.BatDau(); };
            GanPhong(g);
            g.Q<Button>("nutTiep").clicked += () => troChoi.ChayTiep();
            g.Q<Button>("nutLai2").clicked += () => troChoi.BatDau();
            nutCapNhat = g.Q<Button>("nutCapNhat");
            nutCapNhat.clicked += BamCapNhat;
            g.Q<Label>("phienBan").text = "Phiên bản " + Application.version;
            if (capNhat == null) { capNhat = new CapNhatGame(); capNhat.Hoi(); }
            foreach (string t in new[] { "nutVeDau", "nutVeDau2" }) g.Q<Button>(t).clicked += () => { if (troChoi.CoPhong) { troChoi.RoiPhong(); VeTimPhong(""); } else troChoi.VeDau(); };
            foreach (string t in new[] { "nutThoat", "nutThoat2", "nutThoat3" }) g.Q<Button>(t).clicked += Application.Quit;
            Button tieng = g.Q<Button>("nutTieng");
            tieng.clicked += () =>
            {
                troChoi.amThanh.TatTieng = !troChoi.amThanh.TatTieng;
                tieng.text = troChoi.amThanh.TatTieng ? "Bật tiếng" : "Tắt tiếng";
            };
        }

        void BamCapNhat()
        {
            if (capNhat.TT == CapNhatGame.TrangThai.SanSang) capNhat.Cai();
            else { choCai = true; capNhat.Tai(); }
        }

        void Update()
        {
            CapNhatGame.TrangThai t = capNhat.TT;
            bool oDau = troChoi.CheDoHienTai == CheDo.MoDau;
#if XLUC_THU
            if (t == CapNhatGame.TrangThai.CoMoi && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-tucapnhat") >= 0) BamCapNhat();
#endif
            if (!oDau) { choCai = false; return; }          // đang chạy xe thì để yên, về màn đầu bấm cài sau
            Hien(nutCapNhat, t != CapNhatGame.TrangThai.Khong);
            switch (t)
            {
                case CapNhatGame.TrangThai.CoMoi: nutCapNhat.text = $"Có bản mới {capNhat.BanMoi}, bấm để cập nhật ({Mathf.Max(.1f, capNhat.MB).ToString("0.#").Replace((char)46, (char)44)} MB)"; break;
                case CapNhatGame.TrangThai.DangTai: nutCapNhat.text = $"Đang tải bản mới, {capNhat.TienDo * 100f:0}%"; break;
                case CapNhatGame.TrangThai.SanSang:
                    nutCapNhat.text = "Đã tải xong, bấm để cài và mở lại game";
                    if (choCai) { choCai = false; capNhat.Cai(); }
                    break;
                case CapNhatGame.TrangThai.Loi: nutCapNhat.text = "Cập nhật chưa được, bấm thử lại"; nutCapNhat.tooltip = capNhat.Loi; break;
            }
        }

        static void Hien(VisualElement e, bool co) => e.style.display = co ? DisplayStyle.Flex : DisplayStyle.None;

        public void MoManHinh(CheDo c)
        {
            Hien(moDau, c == CheDo.MoDau && oPhong == 0); XepPhong(c == CheDo.MoDau);
            if (!troChoi.Chung && nutLai_ != null) { SuaNutVe(false); nutLai_.text = "Chạy lại"; Hien(nutLai_, true); Hien(bangDiem, true); Hien(bangChung, false); }
            Hien(tamDung, c == CheDo.Dung);
            Hien(ketQua, c == CheDo.Het);
            Hien(hud, c == CheDo.Chay);
            if (c != CheDo.Chay) { bao.RemoveFromClassList("hien"); baoDen = 0; }
            for (int i = 0; i < suc.Length; i++) Hien(suc[i], i < troChoi.SucToiDa);
        }

        public void HienCaiDat(TroChoi t)
        {
            VePhong();
            nutMuc.text = "Độ khó: " + t.TenDoKho.ToLower();
            nutTroi.text = "Trời: " + t.TenTroi;
            HienHopSo(t.hopSo.TuDong);
            kyLuc.text = t.KyLuc == null ? "Chưa có kỷ lục mức " + t.TenDoKho.ToLower() : $"Kỷ lục mức {t.TenDoKho.ToLower()}: tới chỗ làm lúc {t.KyLuc}";
        }

        /// <summary>Viền đỏ loé lên khi bị tông.</summary>
        public void Chop() => chopCon = 1f;

        void DemKhung()
        {
            khung[soKhung++ % khung.Length] = Time.unscaledDeltaTime;
            if (Input.GetKeyDown(KeyCode.F3)) { hienFps = !hienFps; Hien(fps, hienFps); }
            if (!hienFps || Time.unscaledTime < fpsHen) return;
            fpsHen = Time.unscaledTime + .4f;
            int n = Mathf.Min(soKhung, khung.Length);
            float tong = 0, xau = 0;
            for (int i = 0; i < n; i++) { tong += khung[i]; xau = Mathf.Max(xau, khung[i]); }
            fps.text = $"{n / Mathf.Max(tong, 1e-4f):0} FPS, chậm nhất {1f / Mathf.Max(xau, 1e-4f):0}";
        }

        public void HienHopSo(bool tuDong)
        {
            nutHopSo.text = tuDong ? "Hộp số: tự động" : "Hộp số: số tay";
            cheDoSo.text = tuDong ? "TỰ ĐỘNG" : "SỐ TAY";
        }

        public void Bao(string chu, bool vang)
        {
            bao.text = chu;
            bao.EnableInClassList("vang", vang);
            bao.AddToClassList("hien");
            baoDen = Time.time + .9f;
        }

        public void CapNhat(TroChoi t, string dongHo, bool gap)
        {
            DemKhung();
            if (chopCon > 0 || chop.resolvedStyle.opacity > 0) { chopCon = Mathf.Max(0, chopCon - Time.deltaTime * 2.4f); chop.style.opacity = chopCon * .55f; }
            if (baoDen > 0 && Time.time > baoDen) { bao.RemoveFromClassList("hien"); baoDen = 0; }
            if (t.CheDoHienTai != CheDo.Chay && t.CheDoHienTai != CheDo.Nga) return;      // đi bộ thì đồng hồ vẫn chạy
            gio.text = dongHo;
            gio.EnableInClassList("gap", gap);
            // kim quay từ -130 độ (0 vòng) tới +130 độ (10 nghìn vòng)
            goc = Mathf.Lerp(goc, -130f + t.hopSo.Tua / 10000f * 260f, 1 - Mathf.Exp(-Time.deltaTime * 22f));
            kim.style.rotate = new Rotate(new Angle(goc, AngleUnit.Degree));
            so.text = t.DemNguoc > 0 ? "N" : t.hopSo.So.ToString();
            bool can = t.hopSo.Tua > HopSo.TuaDo - 300f;
            denTua.EnableInClassList("sang", can && (Time.time * 9f) % 1f < .6f);
            oSo.EnableInClassList("do", can);
            toc.text = ((int)(t.V * 3f)).ToString();
            cham.style.left = Length.Percent(t.TienDo * 100f);
            vach.style.width = Length.Percent(t.TienDo * 100f);
            for (int i = 0; i < suc.Length; i++) suc[i].EnableInClassList("mat", i >= t.Suc);
        }

        public void HienKetQua(bool toi, bool kip, string luc, float met, float kmh, int sat, int cf, int ngaXe, bool moi, string kl, string muc)
        {
            MoManHinh(CheDo.Het);
            tieuDe.text = kip ? "Kịp giờ" : "Trễ mất rồi";
            loiKe.text = kip ? (ngaXe == 0 ? $"Tới chỗ làm lúc {luc}, áo quần thẳng thớm, dư sức ghé mua bánh mì." : $"Tới chỗ làm lúc {luc}, hơi trầy trụa nhưng chưa ai hỏi.")
                : $"Tới chỗ làm lúc {luc}. Sếp vừa gọi hai cuộc nhỡ.";
            Hien(kyLucMoi, moi);
            kyLucMoi.text = $"Kỷ lục mới mức {muc.ToLower()}!";
            quangDuong.text = $"{met / 1000f:0.0} km".Replace((char)46, (char)44);
            soNga.text = ngaXe.ToString();
            nhanhNhat.text = $"{(int)kmh} km/h";
            satRat.text = sat.ToString();
            caPhe.text = cf.ToString();
        }
    }
}
