using System.Collections.Generic;
using System.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace XLuc
{
    /// <summary>Màn hình chơi chung: tìm phòng, phòng chờ, tên trên đầu bạn chơi, bảng xếp hạng lúc chạy và lúc xong.</summary>
    public partial class ManHinh
    {
        VisualElement timPhong, phongCho, dsPhong, dsNguoi, bangDiem, bangChung, hangNguoi;
        TextField oTen, oDiaChi;
        Label loiPhong, diaChiPhong, nhacPhong;
        Button nutMoPhong, nutVaoPhong, nutChay, nutMucP, nutTroiP, nutLai2_, nutLai_;
        readonly Label[] tenBan = new Label[Mang.ToiDa], dongHang = new Label[Mang.ToiDa];
        readonly VisualElement[] chamBan = new VisualElement[Mang.ToiDa];
        string dauPhong = "";
        float henHang;
        /// <summary>0 không mở, 1 đang tìm phòng, 2 phòng chờ.</summary>
        int oPhong;

        void GanPhong(VisualElement g)
        {
            timPhong = g.Q("timPhong"); phongCho = g.Q("phongCho"); dsPhong = g.Q("dsPhong"); dsNguoi = g.Q("dsNguoi"); bangDiem = g.Q("bangDiem"); bangChung = g.Q("bangChung");
            oTen = g.Q<TextField>("oTen"); oDiaChi = g.Q<TextField>("oDiaChi"); loiPhong = g.Q<Label>("loiPhong"); diaChiPhong = g.Q<Label>("diaChiPhong"); nhacPhong = g.Q<Label>("nhacPhong");
            nutMoPhong = g.Q<Button>("nutMoPhong"); nutVaoPhong = g.Q<Button>("nutVaoPhong"); nutChay = g.Q<Button>("nutChay"); nutMucP = g.Q<Button>("nutMucP"); nutTroiP = g.Q<Button>("nutTroiP"); nutLai2_ = g.Q<Button>("nutLai2"); nutLai_ = g.Q<Button>("nutLai");
            g.Q<Button>("nutChung").clicked += () => VeTimPhong("");
            nutMoPhong.clicked += () => { LuuTen(); troChoi.MoPhong(); };
            nutVaoPhong.clicked += () =>
            {
                LuuTen(); string loi = troChoi.VaoPhong(oDiaChi.value); if (loi != null) { LoiPhong(loi); return; }
                PlayerPrefs.SetString("diaChiPhong", oDiaChi.value.Trim());
            };
            g.Q<Button>("nutQuayLai").clicked += () => { LuuTen(); troChoi.RoiPhong(); DongPhong(); MoManHinh(CheDo.MoDau); };
            g.Q<Button>("nutRoi").clicked += () => { troChoi.RoiPhong(); VeTimPhong(""); };
            nutChay.clicked += () => troChoi.BatDauChung();
            nutMucP.clicked += () => troChoi.DoiDoKho();
            nutTroiP.clicked += () => troChoi.DoiTroi();
        }
        void LuuTen() => TroChoi.TenLuu = oTen.value;

        /// <summary>Mở màn tìm phòng, kèm lời nhắn nếu vừa rớt khỏi phòng.</summary>
        public void VeTimPhong(string loi)
        {
            oPhong = 1; Phim.Khoa = true; dauPhong = "?"; oTen.SetValueWithoutNotify(TroChoi.TenLuu);
            if (oDiaChi.value.Length == 0) oDiaChi.SetValueWithoutNotify(PlayerPrefs.GetString("diaChiPhong", ""));
            LoiPhong(loi); troChoi.BatTim(); MoManHinh(CheDo.MoDau); BatNut(true); VeDsPhong();
        }
        public void MoDangVao() { LoiPhong("Đang vào phòng..."); BatNut(false); }
        void BatNut(bool co) { nutMoPhong.SetEnabled(co); nutVaoPhong.SetEnabled(co); dsPhong.SetEnabled(co); }
        public string LoiCuoi => loiPhong.text;
        public void LoiPhong(string s) { loiPhong.text = s ?? ""; Hien(loiPhong, !string.IsNullOrEmpty(s)); BatNut(true); if (oPhong == 1) troChoi.BatTim(); }
        public void MoPhongCho() { oPhong = 2; Phim.Khoa = true; troChoi.NgungTim(); MoManHinh(CheDo.MoDau); VePhong(); }
        public void DongPhong() { oPhong = 0; Phim.Khoa = false; troChoi.NgungTim(); }
        void XepPhong(bool oDau) { Hien(timPhong, oDau && oPhong == 1); Hien(phongCho, oDau && oPhong == 2); }

        void VeDsPhong()
        {
            IReadOnlyList<Mang.TimPhong.Phong> ds = troChoi.PhongThay; string dau = "";
            if (ds != null) foreach (Mang.TimPhong.Phong p in ds) dau += $"{p.ep}|{p.ten}|{p.so}|{p.dangChay}|{p.ban};";
            if (dau == dauPhong) return;
            dauPhong = dau; dsPhong.Clear();
            if (ds == null || ds.Count == 0) { dsPhong.Add(Dong("Chưa thấy phòng nào. Đang tìm trong mạng chung...")); return; }
            foreach (Mang.TimPhong.Phong p in ds)
            {
                string phu = p.ban != Application.version ? $"bản {p.ban}, khác máy này" : p.dangChay ? "đang chạy dở" : p.so >= Mang.ToiDa ? "đủ người" : $"{p.so}/{Mang.ToiDa} người"; IPEndPoint ep = p.ep;
                Button b = new Button(() => { LuuTen(); troChoi.VaoPhong(ep); }) { text = $"Vào phòng {p.ten}, {phu}" }; b.AddToClassList("nut"); b.AddToClassList("phu"); b.AddToClassList("to"); b.enableRichText = false;
                b.SetEnabled(p.ban == Application.version && !p.dangChay && p.so < Mang.ToiDa); dsPhong.Add(b);
            }
        }
        static Label Dong(string s) { Label l = new Label(s) { enableRichText = false }; l.AddToClassList("dongPhong"); return l; }

        public void VePhong()
        {
            if (oPhong != 2) return;
            bool chu = troChoi.LaChuPhong; dsNguoi.Clear();
            foreach (TroChoi.NguoiChoi p in troChoi.phong)
            {
                Label l = Dong(p.ten + (p.id == troChoi.ToiLa ? " (bạn)" : "") + (p.id == 0 ? ", chủ phòng" : p.tre > 0 ? $", trễ {p.tre * 1000f:0} ms" : "")); l.AddToClassList("nguoi"); l.style.color = TroChoi.MauBan[p.id % 4]; dsNguoi.Add(l);
            }
            for (int i = troChoi.phong.Count; i < Mang.ToiDa; i++) { Label l = Dong("còn trống"); l.AddToClassList("nguoi"); l.style.opacity = .4f; dsNguoi.Add(l); }
            nutMucP.text = "Độ khó: " + troChoi.TenDoKho.ToLower(); nutTroiP.text = "Trời: " + troChoi.TenTroi; nutMucP.SetEnabled(chu); nutTroiP.SetEnabled(chu);
            Hien(nutChay, chu); nutChay.SetEnabled(troChoi.phong.Count > 1); Hien(diaChiPhong, chu);
            if (chu)
            {
                string a = ""; bool rad = false; int n = 0;
                foreach (var (ip, _) in Mang.DiaChi) { bool r = ip.GetAddressBytes()[0] == 26; if (rad && !r || n >= 3) continue; rad |= r; a += (a == "" ? "" : "  hoặc  ") + ip; n++; }
                diaChiPhong.text = a == "" ? "Chưa thấy địa chỉ mạng nào" : "Địa chỉ phòng: " + a;
                nhacPhong.text = (rad ? "" : "Chưa thấy Radmin VPN đang bật, nên chỉ máy chung wifi vào được. ") + "Bạn bè bấm Chơi chung là thấy phòng, không thấy thì gõ địa chỉ trên. Windows có hỏi tường lửa thì bấm cho phép.";
            }
            else nhacPhong.text = "Đợi chủ phòng bấm Bắt đầu chạy.";
        }

        // ---------- lúc đang chạy ----------
        void TaoHudChung()
        {
            hangNguoi = new VisualElement { pickingMode = PickingMode.Ignore }; hangNguoi.style.position = Position.Absolute; hangNguoi.style.left = 36; hangNguoi.style.top = 168; hangNguoi.style.backgroundColor = new Color(.05f, .06f, .08f, .62f); NenChu(hangNguoi, 8, 14, 8); hudThem.Add(hangNguoi);
            VisualElement duong = hud.Q("khungDuong");
            for (int i = 0; i < Mang.ToiDa; i++)
            {
                dongHang[i] = Chu(hangNguoi, 32, TextAnchor.MiddleLeft); dongHang[i].RemoveFromClassList("bong"); dongHang[i].enableRichText = false;
                Label l = tenBan[i] = Chu(hudThem, 30); l.RemoveFromClassList("bong"); l.style.backgroundColor = new Color(.05f, .06f, .08f, .6f); NenChu(l, 6, 10, 2); l.enableRichText = false; l.style.position = Position.Absolute; l.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100)); l.style.color = Color.Lerp(TroChoi.MauBan[i], Color.white, .3f);
                VisualElement c = chamBan[i] = O(duong, 18, 18, TroChoi.MauBan[i], 9); c.style.top = -5; c.style.marginLeft = -9; Vien(c, 2, Color.white); Hien(c, false);
            }
            cham.BringToFront();
        }

        static void NenChu(VisualElement e, float bo, float ngang, float doc)
        {
            IStyle s = e.style; s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = bo; s.paddingLeft = s.paddingRight = ngang; s.paddingTop = s.paddingBottom = doc;
        }

        void CapNhatChung()
        {
            if (oPhong == 1) VeDsPhong();
            if (hangNguoi == null) return;
            bool co = troChoi.Chung && troChoi.CheDoHienTai is CheDo.Chay or CheDo.Nga && troChoi.Chung;
            Hien(hangNguoi, co);
            for (int i = 0; i < Mang.ToiDa; i++) { Hien(tenBan[i], false); if (!co) Hien(chamBan[i], false); }
            if (!troChoi.Chung) return;
            if (!co) { if (troChoi.CheDoHienTai == CheDo.Het && Time.unscaledTime > henHang) { henHang = Time.unscaledTime + 1f; HienKetQuaChung(troChoi); } return; }
            Camera m = troChoi.MayNhin;
            foreach (var (p, cho, hien, _, s) in troChoi.BanBe())
            {
                Label l = tenBan[p.id]; Vector3 v = m.WorldToViewportPoint(cho + Vector3.up * .55f); float xa = (cho - troChoi.ChoDung).magnitude;
                bool h = hien && v.z > .4f && v.x > -.05f && v.x < 1.05f && v.y > 0 && v.y < 1.1f; Hien(l, h);
                if (h) { l.text = xa > 25f ? $"{p.ten}  {xa:0} m" : p.ten; l.style.fontSize = Mathf.Round(Mathf.Lerp(34f, 25f, xa / 120f)); l.style.left = Length.Percent(v.x * 100f); l.style.top = Length.Percent(Mathf.Clamp(1f - v.y, .03f, 1f) * 100f); }
                Hien(chamBan[p.id], p.kq != TroChoi.RoiKQ); chamBan[p.id].style.left = Length.Percent(Mathf.Clamp01(s / troChoi.DaiDuong) * 100f);
            }
            if (Time.unscaledTime < henHang) return;
            henHang = Time.unscaledTime + .25f;
            List<(TroChoi.NguoiChoi p, float s)> ds = Hang();
            for (int i = 0; i < Mang.ToiDa; i++)
            {
                Hien(dongHang[i], i < ds.Count); if (i >= ds.Count) continue;
                var (p, s) = ds[i]; float c = s - troChoi.S; bool toi = p.id == troChoi.ToiLa;
                dongHang[i].style.color = toi ? Color.white : Color.Lerp(TroChoi.MauBan[p.id % 4], Color.white, .3f);
                dongHang[i].text = $"{i + 1}. {p.ten}" + (p.kq != 0 ? ", " + TenKQ(p.kq) : toi ? "" : (c >= 0 ? "  trước " : "  sau ") + Met(Mathf.Abs(c)));
            }
        }
        static string Met(float m) => m < 1000f ? $"{m:0} m" : $"{m / 1000f:0.0} km".Replace((char)46, (char)44);
        static string TenKQ(int k) => k == TroChoi.ToiNoi ? "tới nơi" : k == TroChoi.BiTomKQ ? "bị tóm" : k == TroChoi.TreGio ? "trễ giờ" : "rời phòng";

        /// <summary>Ai tới trước đứng trước, rồi tới người đang chạy, rồi người đã thua.</summary>
        List<(TroChoi.NguoiChoi p, float s)> Hang()
        {
            var ds = new List<(TroChoi.NguoiChoi p, float s)>(); foreach (TroChoi.NguoiChoi p in troChoi.phong) if (p.id == troChoi.ToiLa) ds.Add((p, troChoi.S));
            foreach (var (p, _, _, _, s) in troChoi.BanBe()) ds.Add((p, s));
            int Nhom(int kq) => kq == TroChoi.ToiNoi ? 0 : kq == 0 ? 1 : 2;
            ds.Sort((a, b) => { int x = Nhom(a.p.kq).CompareTo(Nhom(b.p.kq)); return x != 0 ? x : a.p.kq == TroChoi.ToiNoi ? a.p.gio.CompareTo(b.p.gio) : a.p.kq == 0 ? b.s.CompareTo(a.s) : b.p.gio.CompareTo(a.p.gio); });
            return ds;
        }

        public void HienKetQuaChung(TroChoi t)
        {
            TroChoi.NguoiChoi m = t.phong.Find(p => p.id == t.ToiLa); if (m == null) return;
            int h = t.HangToi();
            tieuDe.text = m.kq == TroChoi.ToiNoi ? h == 1 ? "Thắng rồi!" : $"Về thứ {h}" : m.kq == TroChoi.BiTomKQ ? "Bị tóm rồi" : "Trễ mất rồi";
            loiKe.text = t.VanHet ? t.LaChuPhong ? "Cả phòng xong hết rồi. Bấm Ván mới để về phòng chờ." : "Cả phòng xong hết rồi. Đợi chủ phòng mở ván mới." : t.LaChuPhong ? "Còn người đang chạy, ngồi coi nha. M thoát là phòng đóng luôn đó." : "Còn người đang chạy, ngồi coi nha.";
            Hien(kyLucMoi, false); Hien(bangDiem, false); Hien(bangChung, true); bangChung.Clear();
            int i = 0;
            foreach (var (p, s) in Hang())
            {
                VisualElement d = new VisualElement(); d.AddToClassList("dong");
                Label a = new Label($"{++i}. {p.ten}") { enableRichText = false }, b = new Label(p.kq == 0 ? "còn " + Met(Mathf.Max(0, t.DaiDuong - s)) : p.kq == TroChoi.ToiNoi ? $"tới nơi sau {(int)p.gio / 60}:{(int)p.gio % 60:00},{(int)(p.gio * 10f) % 10}, té {p.nga} lần" : TenKQ(p.kq));
                a.style.color = TroChoi.MauBan[p.id % 4]; d.Add(a); d.Add(b); bangChung.Add(d);
            }
            Hien(nutLai_, t.LaChuPhong && t.VanHet); nutLai_.text = "Ván mới"; SuaNutVe(true);
        }

        void SuaNutVe(bool chung)
        {
            foreach (string n in new[] { "nutVeDau", "nutVeDau2" }) hud.parent.Q<Button>(n).text = chung ? "Rời phòng" : "Về màn đầu";
            tamDung.Q<Label>(className: "tieu-de").text = chung ? "Bạn bè vẫn đang chạy" : "Tạm dừng"; Hien(nutLai2_, !chung);
        }

        /// <summary>Chơi chung bấm Esc: hiện bảng nút nhưng ván vẫn chạy.</summary>
        public void HienBang(bool co) { SuaNutVe(true); Hien(tamDung, co); }
    }
}
