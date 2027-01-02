using System.Collections.Generic;
using UnityEngine;
namespace XLuc
{
    /// Công an: chốt bắn tốc độ và chốt đèn đỏ. Vi phạm -> thổi còi bắt tấp vô -> dừng thì kiểm tra, mất giờ;
    /// chạy luôn thì bị rượt; bị tóm là thua; cắt đuôi hoặc đủ lâu thì thôi.
    /// Chơi chung thì khác: tấp vào kiểm tra bị giữ 5 giây, bị tóm thì giam 15 giây, hết giờ giam chạy tiếp, đồng hồ không bị trừ thêm.
    public partial class TroChoi
    {
        public enum CaVu { Khong, Goi, KiemTra, Ruot, Tom }      // Tom: chơi chung vừa bị tóm, đang bị ép dừng
        private class Chot { public float s, o; public int den = -1; public bool xong; public Transform nguoi, xe; }
        private class XeCA { public Transform t; public Vector3 p; public float v, huong, moc, nghieng, cho, lech, s = -999f, o; public Renderer[] chop; }
        private readonly List<Chot> chot = new List<Chot>();
        private readonly List<XeCA> doi = new List<XeCA>();
        private readonly List<Vector3> vet = new List<Vector3>();      // vết bánh xe mình, công an chạy theo đúng vết này
        public CaVu Ca { get; private set; }
        public float TienTom { get; private set; }
        public float GanCA { get; private set; } = 999f;
        private float henCa, tgRuot, tgXa, nguoiCa, sGoi, sTruoc; private int phatPhut; private string toiGi; private Chot chotGoi; private bool biTom; private float henCoi;
        public int SoPhat { get; private set; }
        [Header("Công an")]
        public static float quaCho = 5f;            // được lố bao nhiêu km/h mới bị thổi
        public static float hanTap = 11f;           // giây để tấp vô
        public static float ruotToiDa = 38f;        // rượt lâu nhất bao nhiêu giây
        public const float giayKiem = 5f, giayGiam = 15f;      // chơi chung: giữ bao nhiêu giây khi tự tấp vào, khi bị tóm
        private bool giam; private float thaLuc;
        /// Chơi chung: đang bị giam vì bị tóm.
        public bool BiGiam => Ca == CaVu.Tom || giam && Ca == CaVu.KiemTra;
        /// Chơi chung: còn bị giữ mấy giây.
        public float GiamCon => Chung && Ca == CaVu.KiemTra ? Mathf.Max(0f, thaLuc - GioVan) : 0f;
        public static float xaCatDuoi = 150f;       // bỏ xa bấy nhiêu mét trong 4 giây là thoát

        private void XoaCongAn()
        {
            foreach (var c in chot) { if (c.nguoi) Destroy(c.nguoi.gameObject); if (c.xe) Destroy(c.xe.gameObject); }
            foreach (var c in doi) if (c.t) Destroy(c.t.gameObject);
            chot.Clear(); doi.Clear(); vet.Clear(); Ca = CaVu.Khong; TienTom = 0f; GanCA = 999f; biTom = giam = false; nguoiCa = 0f; sTruoc = S;
        }

        private void RaiChot()
        {
            XoaCongAn(); SoPhat = 0;
            for (int i = 0; i < d.Nga.Length; i++) ThemChot(d.Nga[i] + 13f, i);
            // chốt tốc độ: chia đều theo đoạn, mỗi ván một chỗ khác
            int n = DoKho == MucDo.De ? 8 : DoKho == MucDo.Thuong ? 11 : 14; float buoc = (d.Dich - 1800f) / n;
            for (int i = 0; i < n; i++)
                for (int lan = 0; lan < 12; lan++)
                {
                    float s = 900f + buoc * i + Random.Range(0.1f, 0.9f) * buoc;
                    if (d.TrenCau(s, 60f) || GanNgaTu(s, 140f) || Mathf.Abs(Duong.LechGoc(d.Huong(s - 90f), d.Huong(s + 10f))) > 14f) continue;
                    if (dat.Loai(d.Diem(s, d.Rong(s) + 1.3f)) is MatDat.VatCan or MatDat.Nuoc or MatDat.Het) continue;
                    ThemChot(s, -1); break;
                }
        }
        private void ThemChot(float s, int den) => chot.Add(new Chot { s = s, o = d.Rong(s) + 0.9f, den = den });

        public float GioiHanTocDo => canh.GioiHan(S);

        private void XetCongAn(float dt)
        {
            // vết bánh xe
            if (vet.Count == 0 || (viTri - vet[vet.Count - 1]).sqrMagnitude > 2.25f) { vet.Add(viTri); if (vet.Count > 600 && doi.Count == 0) vet.RemoveRange(0, 300); }
            foreach (var c in chot)
            {
                bool gan = Mathf.Abs(c.s - S) < 330f;
                if (gan && !c.nguoi)
                {
                    float h = d.Huong(c.s);
                    c.nguoi = canh.Dung("canhsat", kho); c.nguoi.SetPositionAndRotation(DatDung(c.s, c.o), Quaternion.Euler(0f, h + 180f, 0f));
                    c.xe = canh.Dung("ruot", kho); if (c.xe) c.xe.SetPositionAndRotation(DatDung(c.s + 3.2f, c.o + 0.6f), Quaternion.Euler(0f, h - 20f, 0f));
                }
                else if (!gan && c.nguoi) { Destroy(c.nguoi.gameObject); if (c.xe) Destroy(c.xe.gameObject); c.nguoi = c.xe = null; }
                if (c.nguoi) c.nguoi.gameObject.SetActive(!(c == chotGoi && Ca != CaVu.Khong && doi.Count > 0));
            }
            nguoiCa -= dt;
            switch (Ca)
            {
                case CaVu.Khong: if (CheDoHienTai == CheDo.Chay && nguoiCa <= 0f) TimLoi(); break;
                case CaVu.Goi: DangGoi(dt); break;
                case CaVu.KiemTra: DangKiem(dt); break;
                case CaVu.Ruot: DangRuot(dt); break;
                case CaVu.Tom: DangTom(dt); break;
            }
            sTruoc = S;
        }
        private Vector3 DatDung(float s, float lech) { Vector3 p = d.Diem(s, lech); d.Chieu(p, s, out _, out _); p.y = dat.Cao(p.x, p.z, p.y); return p; }

        private void TimLoi()
        {
            float kmh = V * 3f, han = canh.GioiHan(S);
            foreach (var c in chot)
            {
                if (c.xong) continue; float x = c.s - S;
                if (c.den >= 0)
                {
                    float vach = d.Nga[c.den] - 9f;
                    if (sTruoc < vach && S >= vach && S - sTruoc < 8f && Mathf.Abs(o) < d.Rong(S) + 3f && MauDen(c.den) == 2) { Thoi(c, "Vượt đèn đỏ!", 3); return; }
                }
                if (x < 62f && x > -3f && Mathf.Abs(o) < d.Rong(S) + 8f && kmh > han + quaCho)
                {
                    float lo = kmh - han; Thoi(c, $"Chạy {kmh:0} trong đường {han:0}!", lo > 20f ? 3 : lo > 10f ? 2 : 1); return;
                }
            }
        }
        private void Thoi(Chot c, string toi, int phut)
        {
            GhiViec("thoi"); GhiViec("vi: " + toi); c.xong = true; chotGoi = c; toiGi = toi; phatPhut = phut; Ca = CaVu.Goi; henCa = hanTap; sGoi = S;
            manHinh.Bao(toi, vang: true); amThanh.Keu("coica");
        }
        private void DangGoi(float dt)
        {
            if (CheDoHienTai == CheDo.Nga) { henCa = Mathf.Max(henCa, 7f); sGoi = S; return; }   // té lúc đang bị gọi: chờ leo lên xe rồi tính tiếp
            henCa -= dt; if ((henCoi -= dt) <= 0f) { henCoi = 2.2f; amThanh.Keu("coica"); }
            if (V < 0.7f) { BatDauKiem(); return; }
            if (henCa <= 0f || S - sGoi > 210f || (S - chotGoi.s > 25f && V * 3f > canh.GioiHan(S) * 0.75f && henCa < hanTap - 4.5f)) BatDauRuot();
        }
        private void BatDauKiem()
        {
            GhiViec(giam ? "giam" : "kiem-tra"); Ca = CaVu.KiemTra; henCa = 5.5f; V = 0f; thaLuc = GioVan + (giam ? giayGiam : giayKiem);
            foreach (var c in doi) if (c.t) Destroy(c.t.gameObject); doi.Clear();
            var x = canh.Dung("canhsat", kho); var p = DangBo ? nguoi + Quaternion.Euler(0f, matNgang, 0f) * new Vector3(-0.5f, 0f, 1.9f) : viTri - Phai * 0.95f + Toi * 2.5f; p.y = CaoDat(p);
            x.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.Scale(viTri - p, new Vector3(1f, 0f, 1f)))); doi.Add(new XeCA { t = x, p = p });
            manHinh.Bao(giam ? $"Bị tóm! Giam {giayGiam:0} giây" : "Mời anh xuất trình giấy tờ", vang: giam);
        }
        private void DangKiem(float dt)
        {
            V = 0f;
            if (Chung)
            {   // đếm theo giờ chung nên máy nhanh máy chậm gì cũng bị giữ bằng nhau
                TienTom = GiamCon / (giam ? giayGiam : giayKiem); if (GiamCon > 0f) return;
                GhiViec(giam ? "tha" : "kiem-xong"); SoPhat++; Ca = CaVu.Khong; TienTom = 0f; nguoiCa = giam ? 14f : 6f; dau = Mathf.Max(dau, 1.2f); henTranh = Mathf.Max(henTranh, 2f);
                foreach (var c in doi) if (c.t) Destroy(c.t.gameObject); doi.Clear();
                manHinh.Bao(giam ? "Hết giờ giam, chạy tiếp!" : "Xong rồi, đi đi!", vang: giam); amThanh.Keu("xuatphat"); giam = false; return;
            }
            henCa -= dt; T += HanGio * 60f / GiayDongHo * phatPhut * dt / 5.5f;   // đồng hồ trôi nhanh trong lúc lập biên bản
            if (henCa > 0f) return;
            SoPhat++; Ca = CaVu.Khong; nguoiCa = 6f; foreach (var c in doi) if (c.t) Destroy(c.t.gameObject); doi.Clear();
            manHinh.Bao($"Phạt xong, mất {phatPhut} phút. Đi đi!", vang: false); amThanh.Keu("xuatphat");
        }
        private void BatDauRuot()
        {
            GhiViec("ruot"); Ca = CaVu.Ruot; tgRuot = tgXa = 0f; TienTom = 0f; doi.Clear();
            manHinh.Bao("Bỏ chạy hả? Công an rượt!", vang: true); amThanh.Keu("huco");
            ThemXeCA(0f); ThemXeCA(2.2f);
        }
        private void ThemXeCA(float tre)
        {
            Vector3 p = DatDung(chotGoi.s, d.Rong(chotGoi.s) - 0.8f);
            int moc = 0; float gan = 1e9f;                    // vào vết ở chỗ gần chốt nhất
            for (int i = 0; i < vet.Count; i++) { float k = (vet[i] - p).sqrMagnitude; if (k <= gan) { gan = k; moc = i; } }
            var xeT = canh.Dung("ruot", kho);
            doi.Add(new XeCA { t = xeT, chop = canh.GanDenChop(xeT), p = p, v = 9f, huong = d.Huong(chotGoi.s), moc = moc, cho = tre, lech = doi.Count == 0 ? -0.5f : 0.7f });
        }
        private void DangRuot(float dt)
        {
            tgRuot += dt; if ((henCoi -= dt) <= 0f) { henCoi = 1.6f; amThanh.Keu("huco"); }
            float ganNhat = 999f; bool ngaRoi = CheDoHienTai == CheDo.Nga;
            foreach (var c in doi)
            {
                if ((c.cho -= dt) > 0f) { c.t.gameObject.SetActive(false); continue; }
                c.t.gameObject.SetActive(true); bool nhay = Mathf.Repeat(Time.time * 5f, 1f) < 0.5f; c.chop[0].enabled = nhay; c.chop[1].enabled = !nhay;
                float xa = (viTri - c.p).magnitude; ganNhat = Mathf.Min(ganNhat, xa);
                // nhanh hơn mình một chút khi ở gần, có trần; đường trống bung hết ga thì bỏ được
                float muon = xa < 3.2f ? Mathf.Max(0f, V - 0.5f) : Mathf.Clamp(V + Mathf.Lerp(1f, 5.5f, xa / 60f), 9f, DoKho == MucDo.Kho ? 30f : DoKho == MucDo.De ? 24f : 27f);
                c.v = Mathf.MoveTowards(c.v, muon, dt * (muon > c.v ? 8f : 16f));
                float di = c.v * dt;
                while (di > 0f && c.moc < vet.Count - 1)
                {
                    Vector3 dich = vet[Mathf.Min((int)c.moc + 1, vet.Count - 1)]; Vector3 h = dich - c.p; h.y = 0f; float l = h.magnitude;
                    if (l < 0.05f) { c.moc++; continue; }
                    float b = Mathf.Min(l, di); c.p += h / l * b; di -= b; if (b >= l) c.moc++;
                }
                if (c.moc >= vet.Count - 1 && di > 0f) { Vector3 h = viTri - c.p; h.y = 0f; if (h.magnitude > 1.8f) c.p += h.normalized * Mathf.Min(di, h.magnitude - 1.8f); }
                Vector3 nhin = vet[Mathf.Min((int)c.moc + 5, vet.Count - 1)] - c.p; nhin.y = 0f;
                if (nhin.sqrMagnitude > 1f) { float m = Mathf.Atan2(nhin.x, nhin.z) * Mathf.Rad2Deg, l = Duong.LechGoc(c.huong, m); c.huong += l * (1f - Mathf.Exp(-dt * 6f)); c.nghieng = Mathf.Lerp(c.nghieng, Mathf.Clamp(l * 0.9f, -32f, 32f), dt * 6f); }
                // né xe cộ trước mặt
                d.Chieu(c.p, S + (c.moc < vet.Count - 8 ? -(viTri - c.p).magnitude : 0f), out float cs, out float co); c.s = cs; c.o = co; float ne = 0f;
                foreach (var q in xe) if (!q.bo && q.vai == Vai.Xe && q.s + q.k.dai > cs - 1f && q.s < cs + 9f && Mathf.Abs(q.o - co) < q.k.nuaRong + 0.8f) { ne = (co >= q.o ? 1f : -1f) * (q.k.nuaRong + 1f - Mathf.Abs(co - q.o)); break; }
                c.lech = Mathf.Lerp(c.lech, ne != 0f ? ne : Mathf.Sign(c.lech) * 0.55f, dt * 4f);
                Vector3 pp = c.p + new Vector3(Mathf.Cos(c.huong * Mathf.Deg2Rad), 0f, -Mathf.Sin(c.huong * Mathf.Deg2Rad)) * c.lech; pp.y = dat.Cao(pp.x, pp.z, viTri.y);
                if (Mathf.Abs(co) < d.Rong(cs)) pp.y = d.Diem(cs, co).y + Duong.Khum(co);
                c.t.SetPositionAndRotation(pp, Quaternion.Euler(0f, c.huong, -c.nghieng));
            }
            GanCA = ganNhat;
            // kè sát mà mình không nhanh hơn: tóm. Đang té mà công an tới nơi: tóm ngay.
            bool ke = ganNhat < (ngaRoi ? 3.4f : 3.9f) && (ngaRoi || V < 24f);
            TienTom = Mathf.Clamp01(TienTom + (ke ? dt / (ngaRoi ? 0.8f : V < 4f ? 0.9f : 2.2f) : -dt * 0.6f));
            if (TienTom >= 1f) { BiTom(); return; }
            tgXa = ganNhat > xaCatDuoi ? tgXa + dt : 0f;
            if (tgXa > 4f || (tgRuot > ruotToiDa && ganNhat > 12f) || tgRuot > ruotToiDa * 1.6f)
            {
                GhiViec("cat-duoi"); Ca = CaVu.Khong; GanCA = 999f; TienTom = 0f; nguoiCa = 14f; foreach (var c in doi) if (c.t) Destroy(c.t.gameObject); doi.Clear();
                manHinh.Bao("Cắt đuôi được rồi!", vang: true); amThanh.Keu("ca");
            }
        }
        private void BiTom()
        {
            if (Chung) { GhiViec("bi-tom"); giam = true; Ca = CaVu.Tom; TienTom = 0f; GanCA = 999f; amThanh.Keu("thua"); return; }
            biTom = true; Ca = CaVu.Khong; V = 0f; CheDoHienTai = CheDo.Het; amThanh.Keu("thua");
            manHinh.HienBiTom(toiGi, DongHo(T, HanGio), Mathf.Min(S, d.Dich), VMax * 3f, SoSat, SoCaPhe, SoNga); GhiViec("bi-tom"); GhiViec("ket-qua");
        }
        /// Chơi chung, vừa bị tóm: ép xe dừng hẳn, đang văng thì đợi đứng dậy, rồi mới tính giờ giam.
        private void DangTom(float dt)
        {
            V = Mathf.MoveTowards(V, 0f, dt * 16f);
            if (DangBo ? buocNga == BuocNga.Di : V < 0.7f) BatDauKiem();
        }
    }
}
