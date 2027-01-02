using UnityEngine;
using UnityEngine.UIElements;
namespace XLuc
{
    /// Phần màn hình thêm: biển giới hạn tốc độ, bản đồ nhỏ, mũi tên rẽ, báo công an, lời nhắc phím lúc đi bộ.
    public partial class ManHinh
    {
        private VisualElement hudThem, oBien, banDo, oCa, thanhTom, oNhac, thanhGiu, oRe, muiTen;
        private Label chuBien, chuCa, chuNhac, chuRe; private TroChoi tc; private float gocRe;
        private Label chuBalo, chuXe;
        private VisualElement oDrift, thanhGoc; private Label chuDiem, chuGoc; private float henDrift, diemHien;
        private void Cham(Label l, Vector3 w, string ten, bool hien)
        {
            var m = tc.MayNhin; Vector3 v = m.WorldToViewportPoint(w + Vector3.up * 0.75f); bool h = hien && v.z > 0.3f; Hien(l, h); if (!h) return;
            float xa = (w - tc.ChoDung).magnitude; l.text = xa < 2.2f ? ten : $"{ten}  {xa:0} m"; l.style.left = Length.Percent(Mathf.Clamp(v.x, 0.08f, 0.92f) * 100f); l.style.top = Length.Percent(Mathf.Clamp(1f - v.y, 0.12f, 0.8f) * 100f);
        }
        private float tgNhac;
        private static readonly string[] nhacDau = { "W ga   ·   S phanh   ·   A D bẻ lái   ·   chuột ngó quanh", "Chuột trái bóp còi   ·   Space phanh gấp, bẻ lái thì drift", "Q E sang số   ·   T đổi số tay, tự động   ·   H giữ thẳng lái", "C đổi màu phim   ·   G gương nước   ·   X ngoái lại sau", "F11 toàn màn hình, cửa sổ   ·   Esc tạm dừng" };
        private static Label Chu(VisualElement cha, int co, TextAnchor neo = TextAnchor.MiddleCenter)
        {
            var l = new Label { pickingMode = PickingMode.Ignore }; l.AddToClassList("to"); l.AddToClassList("bong"); l.style.fontSize = co; l.style.unityTextAlign = neo; l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0; l.style.paddingTop = l.style.paddingBottom = 0; cha.Add(l); return l;
        }
        private static VisualElement O(VisualElement cha, float w, float h, Color nen, float bo = 0f)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore }; var s = e.style; s.position = Position.Absolute; s.width = w; s.height = h; s.backgroundColor = nen;
            s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = bo; cha.Add(e); return e;
        }
        private static void Vien(VisualElement e, float day, Color m) { var s = e.style; s.borderLeftWidth = s.borderRightWidth = s.borderTopWidth = s.borderBottomWidth = day; s.borderLeftColor = s.borderRightColor = s.borderTopColor = s.borderBottomColor = m; }

        public void TaoHudThem(TroChoi t)
        {
            tc = t; hudThem = new VisualElement { pickingMode = PickingMode.Ignore }; hudThem.style.position = Position.Absolute; hudThem.style.left = hudThem.style.right = hudThem.style.top = hudThem.style.bottom = 0; hud.Add(hudThem);
            var trong = new Color(0.05f, 0.06f, 0.08f, 0.62f);
            oBien = O(hudThem, 104, 104, Color.white, 52); oBien.style.right = 372; oBien.style.bottom = 44; Vien(oBien, 13, new Color(0.8f, 0.07f, 0.09f)); oBien.style.justifyContent = Justify.Center;
            chuBien = Chu(oBien, 50); chuBien.style.color = new Color(0.07f, 0.07f, 0.08f); chuBien.RemoveFromClassList("bong");
            banDo = O(hudThem, 232, 232, trong, 116); banDo.style.left = 34; banDo.style.bottom = 34; banDo.style.overflow = Overflow.Hidden; Vien(banDo, 4, new Color(1f, 1f, 1f, 0.85f)); banDo.generateVisualContent += VeBanDo;
            oRe = O(hudThem, 250, 84, trong, 10); oRe.style.left = 34; oRe.style.bottom = 282; oRe.style.flexDirection = FlexDirection.Row; oRe.style.alignItems = Align.Center;
            muiTen = new VisualElement { pickingMode = PickingMode.Ignore }; muiTen.style.width = 76; muiTen.style.height = 76; muiTen.generateVisualContent += VeMuiTen; oRe.Add(muiTen); chuRe = Chu(oRe, 38, TextAnchor.MiddleLeft);
            oCa = O(hudThem, 620, 74, new Color(0.72f, 0.05f, 0.08f, 0.88f), 8); oCa.style.left = Length.Percent(50); oCa.style.marginLeft = -310; oCa.style.top = 128; oCa.style.justifyContent = Justify.Center;
            chuCa = Chu(oCa, 36); thanhTom = O(oCa, 0, 8, new Color(1f, 0.82f, 0.25f), 0); thanhTom.style.left = 0; thanhTom.style.bottom = 0;
            // bảng drift: điểm cam to, thang góc trượt với kim chạy
            oDrift = O(hudThem, 360, 152, new Color(0.05f, 0.06f, 0.08f, 0.72f), 8); oDrift.style.left = Length.Percent(50); oDrift.style.marginLeft = -180; oDrift.style.top = 128; oDrift.style.paddingLeft = oDrift.style.paddingRight = 24; oDrift.style.paddingTop = 4;
            chuDiem = Chu(oDrift, 74); chuDiem.style.color = new Color(1f, 0.55f, 0.12f); thanhGoc = new VisualElement { pickingMode = PickingMode.Ignore }; thanhGoc.style.height = 22; thanhGoc.generateVisualContent += VeGoc; oDrift.Add(thanhGoc); chuGoc = Chu(oDrift, 28);
            oNhac = O(hudThem, 760, 70, trong, 8); oNhac.style.left = Length.Percent(50); oNhac.style.marginLeft = -380; oNhac.style.bottom = 70; oNhac.style.justifyContent = Justify.Center;
            foreach (bool b in new[] { true, false }) { var l = Chu(hudThem, 30); l.style.position = Position.Absolute; l.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50)); l.style.color = b ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.45f, 0.38f); if (b) chuBalo = l; else chuXe = l; }
            chuNhac = Chu(oNhac, 32); thanhGiu = O(oNhac, 0, 8, new Color(1f, 0.82f, 0.25f), 0); thanhGiu.style.left = 0; thanhGiu.style.bottom = 0;
            TaoHudChung();
        }
        public void CapNhatThem()
        {
            if (hudThem == null) return; CapNhatChung(); var t = tc; bool co = t.CheDoHienTai is CheDo.Chay or CheDo.Nga;
            Hien(hudThem, co); if (!co) return;
            foreach (var e in suc) Hien(e, false);          // một mạng nên bỏ vạch sức
            int han = (int)t.GioiHanTocDo; chuBien.text = han.ToString(); bool lo = t.V * 3f > han + TroChoi.quaCho;
            oBien.style.scale = new Scale(Vector3.one * (lo ? 1.08f + 0.06f * Mathf.Sin(Time.time * 12f) : 1f)); oBien.style.backgroundColor = lo ? new Color(1f, 0.86f, 0.4f) : Color.white;
            henDrift = t.DangDrift ? 1.5f : henDrift - Time.deltaTime; bool dr = henDrift > 0f && t.CheDoHienTai == CheDo.Chay; Hien(oDrift, dr);
            if (dr) { diemHien = Mathf.Lerp(diemHien, t.DiemDrift, 1f - Mathf.Exp(-Time.deltaTime * 14f)); chuDiem.text = Mathf.RoundToInt(diemHien).ToString("#,0").Replace((char)44, (char)46); oDrift.style.top = t.Ca == TroChoi.CaVu.Khong ? 128 : 214; chuGoc.text = $"GÓC TRƯỢT {Mathf.Abs(t.GocTruot):0}°"; oDrift.style.opacity = Mathf.Clamp01(henDrift * 2f); thanhGoc.MarkDirtyRepaint(); } else { diemHien = 0f; t.DiemDrift = 0f; }
            banDo.MarkDirtyRepaint(); tc.ChoDo(out var pb, out bool hb, out var px, out bool hx); Cham(chuBalo, pb, "Ba lô", hb); Cham(chuXe, px, "Xe", hx);
            t.ReSapToi(out float xa, out gocRe); bool re = xa < 400f && t.CheDoHienTai == CheDo.Chay; Hien(oRe, re);
            if (re) { muiTen.MarkDirtyRepaint(); chuRe.text = xa < 25f ? (gocRe > 0f ? "Rẽ phải" : "Rẽ trái") : $"{Mathf.Ceil(xa / 10f) * 10f:0} m"; }
            string ca = t.Ca switch { TroChoi.CaVu.Goi => "CÔNG AN THỔI: TẤP VÔ LỀ, DỪNG XE", TroChoi.CaVu.KiemTra => !t.Chung ? "ĐANG KIỂM TRA GIẤY TỜ" : (t.BiGiam ? "BỊ TÓM, GIAM CÒN " : "KIỂM TRA GIẤY TỜ, CÒN ") + Mathf.CeilToInt(t.GiamCon) + " GIÂY", TroChoi.CaVu.Tom => "BỊ TÓM RỒI", TroChoi.CaVu.Ruot => $"CÔNG AN ĐANG RƯỢT   {Mathf.Min(t.GanCA, 999f):0} m", _ => null };
            Hien(oCa, ca != null); if (ca != null) { chuCa.text = ca; oCa.style.backgroundColor = t.Ca == TroChoi.CaVu.Ruot && Time.time * 3f % 1f < 0.5f ? new Color(0.05f, 0.16f, 0.62f, 0.9f) : new Color(0.72f, 0.05f, 0.08f, 0.9f); thanhTom.style.width = Length.Percent(t.TienTom * 100f); }
            tgNhac = t.S < 30f && t.V < 1f && t.CheDoHienTai == CheDo.Chay ? Mathf.Min(tgNhac, 0.5f) : tgNhac + Time.deltaTime;
            string nh = t.CheDoHienTai == CheDo.Nga ? t.NhacNga : t.Ca == TroChoi.CaVu.Khong && tgNhac < nhacDau.Length * 4.5f ? nhacDau[(int)(tgNhac / 4.5f)] : null; Hien(oNhac, nh != null); if (nh != null) { chuNhac.text = nh; thanhGiu.style.width = Length.Percent(t.CheDoHienTai == CheDo.Nga ? Mathf.Clamp01(t.TienGiu) * 100f : 0f); }
        }
        private void VeBanDo(MeshGenerationContext c)
        {
            if (!tc || banDo.contentRect.width < 10f) return; var p = c.painter2D; Vector2 g = banDo.contentRect.center; const float tl = 0.62f;
            p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; float h = tc.HuongNhin * Mathf.Deg2Rad; Vector3 o = tc.ChoDung;
            Vector2 D(Vector3 w) { float x = w.x - o.x, z = w.z - o.z; return g + new Vector2(x * Mathf.Cos(h) - z * Mathf.Sin(h), -(x * Mathf.Sin(h) + z * Mathf.Cos(h))) * tl; }
            for (int lop = 0; lop < 2; lop++)
            {
                p.BeginPath(); bool dau = true;
                for (float s = tc.S - 200f; s <= tc.S + 320f; s += 10f) { if (s < -30f) continue; Vector2 v = D(tc.TuyenTai(s)); if (dau) { p.MoveTo(v); dau = false; } else p.LineTo(v); }
                p.lineWidth = lop == 0 ? 15f : 7f; p.strokeColor = lop == 0 ? new Color(0.35f, 0.37f, 0.4f) : new Color(1f, 0.8f, 0.22f); p.Stroke();
            }
            foreach (var (w, loai) in tc.ChamBanDo()) { Vector2 v = D(w); if ((v - g).magnitude > 108f) { if (loai < 2) continue; v = g + (v - g).normalized * 106f; } p.BeginPath(); p.Arc(v, loai == 2 ? 8f : 6f, 0f, 360f); p.fillColor = loai >= 10 ? TroChoi.MauBan[loai - 10] : loai == 2 ? new Color(0.25f, 0.5f, 1f) : loai == 1 ? new Color(1f, 0.25f, 0.2f) : new Color(0.95f, 0.95f, 0.95f); p.Fill(); }
            p.BeginPath(); p.MoveTo(g + new Vector2(0, -13)); p.LineTo(g + new Vector2(9, 10)); p.LineTo(g + new Vector2(0, 5)); p.LineTo(g + new Vector2(-9, 10)); p.ClosePath(); p.fillColor = Color.white; p.Fill();
        }
        private void VeGoc(MeshGenerationContext c)
        {
            var p = c.painter2D; float w = thanhGoc.contentRect.width, x = w * (0.5f + Mathf.Clamp(tc.GocTruot / 45f, -1f, 1f) * 0.5f); if (w < 10f) return;
            for (int i = 0; i <= 18; i++) { float u = i / 18f; bool qua = Mathf.Abs(u - 0.5f) <= Mathf.Abs(x / w - 0.5f) + 0.01f && (u - 0.5f) * (x / w - 0.5f) >= 0f; p.BeginPath(); p.MoveTo(new Vector2(u * w, i % 3 == 0 ? 2f : 7f)); p.LineTo(new Vector2(u * w, 18f)); p.lineWidth = 3f; p.strokeColor = qua ? new Color(1f, 0.55f, 0.12f) : new Color(1f, 1f, 1f, 0.55f); p.Stroke(); }
            p.BeginPath(); p.MoveTo(new Vector2(x, 0f)); p.LineTo(new Vector2(x, 21f)); p.lineWidth = 5f; p.strokeColor = new Color(1f, 0.84f, 0.3f); p.Stroke();
        }
        private void VeMuiTen(MeshGenerationContext c)
        {
            var p = c.painter2D; float x = Mathf.Sign(gocRe); Vector2 G(float a, float b) => new Vector2(38 + a * x, b);
            p.strokeColor = new Color(1f, 0.8f, 0.22f); p.fillColor = p.strokeColor; p.lineWidth = 10; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(G(-12, 62)); p.LineTo(G(-12, 34)); p.LineTo(G(8, 34)); p.Stroke();
            p.BeginPath(); p.MoveTo(G(6, 17)); p.LineTo(G(27, 34)); p.LineTo(G(6, 51)); p.ClosePath(); p.Fill();
        }
        public void HienBiTom(string toi, string luc, float met, float kmh, int sat, int cf, int ngaXe)
        {
            HienKetQua(false, false, luc, met, kmh, sat, cf, ngaXe, false, null, ""); tieuDe.text = "Bị tóm rồi"; loiKe.text = toi + " Rồi còn bỏ chạy. Xe về phường, người đi bộ.";
        }
    }
    public partial class TroChoi
    {
        public float DaiDuong => d.Dich;
        public Camera MayNhin => mayQuay;
        public bool DangDrift => dangDrift && Mathf.Abs(LechDuoi) > 6f;
        public float GocTruot => LechDuoi;
        public float DiemDrift { get; set; }
        public void ChoDo(out Vector3 b, out bool hb, out Vector3 x, out bool hx) { bool di = DangBo && buocNga == BuocNga.Di; b = pBalo; b.y = CaoDat(pBalo) - 0.15f; hb = di && !coBalo; x = pXe; x.y = CaoDat(pXe); hx = di && !dangDat; }
        public float HuongNhin => DangBo ? matNgang : huongXe;
        public Vector3 ChoDung => DangBo ? nguoi : viTri;
        public Vector3 TuyenTai(float s) => d.Diem(Mathf.Min(s, d.Cuoi - 5f));
        public void ReSapToi(out float xa, out float goc) { xa = 9999f; goc = 0f; var c = canh.Cua; for (int i = 0; i + 1 < c.Length; i += 2) { float x = c[i] - S; if (x > -4f) { xa = Mathf.Max(0f, x); goc = c[i + 1]; return; } } }
        public System.Collections.Generic.IEnumerable<(Vector3, int)> ChamBanDo()
        {
            for (int i = 0; i < d.Nga.Length; i++) if (Mathf.Abs(d.Nga[i] - S) < 260f) yield return (d.Diem(d.Nga[i]), MauDen(i) == 2 ? 1 : 0);
            foreach (var c in doi) if (c.cho <= 0f) yield return (c.p, 2);
            if (Chung) foreach (var (p, cho, _, _, _) in BanBe()) if (p.kq == DangChayKQ) yield return (cho, 10 + p.id % 4);
            if (DangBo) { if (!coBalo) yield return (pBalo, 0); yield return (pXe, 1); }
        }
    }
}
