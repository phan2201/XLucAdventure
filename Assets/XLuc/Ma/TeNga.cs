using UnityEngine;
namespace XLuc
{
    /// Một mạng: dính một cú là văng. Sau đó điều khiển người: nhặt ba lô, dựng xe, dắt vô lề, leo lên chạy tiếp.
    public partial class TroChoi
    {
        public enum BuocNga { Bay, Nam, Di }
        private BuocNga buocNga;
        private Vector3 nguoi, vNguoi;
        private float nguoiCao, nguoiVy, henNam, matNgang, matDoc, lanNguoi, nhipChan, buocDi, henTranh, cuiNhat;
        private bool coBalo = true; private string loiCuoi = "";
        private Transform balo;                          // mẫu ba lô rơi
        private Vector3 pBalo, vBalo; private float baloCao, baloVy, baloLan;
        private Vector3 pXe, vXe; private float xeCao, xeVy, xeHuong, xeLat, xeXoay, xeBen = 1f; private bool dangDat;
        private float giu;                                // đang giữ E được bao lâu
        private string viecGiu;
        private bool bamF;                               // một lần bấm F chỉ tính một lần, dù khung hình dài bị chia nhiều bước nhỏ
        private float henXeSau;
        public string NhacNga { get; private set; }
        public float TienGiu { get; private set; }
        private bool DangBo => CheDoHienTai == CheDo.Nga;

        /// day: hướng lực đẩy vào người chơi; luc: tốc độ tương đối lúc va.
        private void NgaXe(string loi, Vector3 day, float luc, bool kimLoai)
        {
            if (CheDoHienTai != CheDo.Chay) return;
            GhiViec("te"); GhiViec("vi: " + loi); SoNga++; loiCuoi = loi; CheDoHienTai = CheDo.Nga; buocNga = BuocNga.Bay;
            manHinh.Bao(loi, vang: true); manHinh.Chop(); amThanh.Keu("tong");
            day.y = 0f; if (day.sqrMagnitude < 0.01f) day = -Toi; day.Normalize();
            // luôn văng ngược ra sau, pha thêm hướng bị đẩy
            Vector3 sau = (-Toi * 1.2f + day * 0.8f).normalized;
            float manh = Mathf.Clamp(2.6f + luc * 0.2f, 2.8f, 8f);
            nguoi = viTri - Toi * 0.2f; nguoiCao = 0.9f + cao; vNguoi = sau * manh; nguoiVy = 3.2f + luc * 0.06f;
            matNgang = huongXe; matDoc = 0f; lanNguoi = 0f;
            coBalo = false; pBalo = nguoi - Toi * 0.3f; baloCao = 1.1f; vBalo = Quaternion.Euler(0f, Random.Range(-55f, 55f), 0f) * sau * manh * 1.15f; baloVy = 3.8f; baloLan = 0f;
            pXe = viTri; xeCao = cao; xeHuong = huongXe; xeLat = 0f; xeBen = Random.value < 0.5f ? 1f : -1f; xeVy = 1f + luc * 0.05f; xeXoay = Random.Range(-90f, 90f);
            vXe = Toi * V * 0.35f + day * (1f + luc * 0.06f); dangDat = false;
            huongDi = huongXe; dangDrift = thangTay = false; tgDrift = 0f;
            V = Ga = Phanh = vLui = 0f; cao = vCao = nghieng = laiMuot = phuCat = truot = gioConLai = tangToc = 0f; rung = 1.2f; hopSo.DatLai();
            giu = 0f; henTranh = 0f; henXeSau = 1.2f;
            if (kimLoai) hieuUng.TiaLua(viTri + Vector3.up * 0.5f, vXe, 40);
            hieuUng.Bui(viTri + Vector3.up * 0.2f, vNguoi * 0.5f, 18, new Color(0.55f, 0.45f, 0.36f, 0.5f));
        }

        private void VangNguoi(Vector3 v, string loi)
        {
            GhiViec("van-nguoi"); buocNga = BuocNga.Bay; vNguoi = v; nguoiVy = 4.4f; nguoiCao = Mathf.Max(nguoiCao, 0.25f); giu = 0f; cuiNhat = 0f;
            if (dangDat) { dangDat = false; }
            if (coBalo) { coBalo = false; pBalo = nguoi; baloCao = 1.1f; vBalo = Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f) * v * 0.9f; baloVy = 3.6f; }
            rung = 1.2f; manHinh.Bao(loi, vang: true); manHinh.Chop(); amThanh.Keu("tong");
        }

        private void VangXe(Vector3 v)
        {
            GhiViec("van-xe"); dangDat = false; vXe = v; xeVy = 3.1f; xeCao = Mathf.Max(xeCao, 0.05f); xeXoay = Random.Range(-260f, 260f); if (xeLat < 20f) xeBen = Random.value < 0.5f ? 1f : -1f;
            hieuUng.TiaLua(pXe + Vector3.up * 0.4f, v, 36); amThanh.Keu("tong");
        }

        /// Trượt một vật trên mặt đất, chặn lại ở tường và mép nước.
        private bool Truot(ref Vector3 p, ref Vector3 v, float dt, bool xeCo)
        {
            Vector3 m = p + v * dt; TrongMep(p, ref m, ref v); int k = dat.Loai(m);
            if (!(xeCo ? MatDat.ChanXe(k) : MatDat.ChanNguoi(k))) { p = m; return true; }
            Vector3 n = dat.HuongTrong(m, xeCo);
            if (n == Vector3.zero) { v *= -0.3f; return false; }
            v = (v - n * Vector3.Dot(v, n)) * 0.6f + n * 0.8f;
            m = p + v * dt; TrongMep(p, ref m, ref v); k = dat.Loai(m);
            if (!(xeCo ? MatDat.ChanXe(k) : MatDat.ChanNguoi(k))) p = m;
            return false;
        }

        /// Té thì người, xe, ba lô văng trong lòng đường thôi, tới mép là dừng. Đã đứng ngoài mép sẵn (dắt xe vô lề) thì không kéo vô, chỉ không cho văng xa thêm.
        private void TrongMep(Vector3 cu, ref Vector3 m, ref Vector3 v)
        {
            if (buocNga == BuocNga.Di && !dangDat && cu == nguoi) return;      // tự đi bộ thì đi đâu cũng được
            d.Chieu(m, S, out float s, out float l); float r = d.Rong(s) - 0.45f, t = MepTrong(s);
            if (t > 0f && Mathf.Abs(l) < t + 0.2f)
            {   // cũng không cho văng lên dải phân cách hay qua bên kia
                d.Chieu(cu, S, out _, out float c0); t = Mathf.Min(t + 0.2f, Mathf.Abs(c0));
                if (Mathf.Abs(l) < t || l * c0 < 0f) { float b = Mathf.Sign(c0); Vector3 g = d.Diem(s, b * t), vo = d.PhaiDuong(s) * -b; m.x = g.x; m.z = g.z; v = (v - vo * Mathf.Max(0f, Vector3.Dot(v, vo))) * 0.7f; }
                return;
            }
            if (Mathf.Abs(l) <= r) return;
            d.Chieu(cu, S, out _, out float l0); r = Mathf.Max(r, Mathf.Abs(l0)); if (Mathf.Abs(l) <= r) return;
            Vector3 q = d.Diem(s, Mathf.Sign(l) * r), ra = d.PhaiDuong(s) * Mathf.Sign(l); m.x = q.x; m.z = q.z;
            v = (v - ra * Mathf.Max(0f, Vector3.Dot(v, ra))) * 0.7f;
        }

        private void KeoRa(ref Vector3 p, float dt, bool xeCo)
        {
            d.Chieu(p, S, out float s, out float l); float r = d.Rong(s) - 0.4f; if (Mathf.Abs(l) <= r) return;
            Vector3 dich = d.Diem(s, Mathf.Sign(l) * r); Vector3 v = dich - p; v.y = 0f; float xa = v.magnitude; v /= Mathf.Max(xa, 0.01f);
            for (float x = 0f; x < xa; x += 0.4f)
            {
                int k = dat.Loai(p + v * x); if (!(xeCo ? MatDat.ChanXe(k) : MatDat.ChanNguoi(k))) continue;
                p += v * Mathf.Min(xa, dt * 6f); return;
            }
        }

        private void BuocBo(float dt)
        {
            T += dt;
            rung = Mathf.Max(0f, rung - dt * 1.6f); henTranh -= dt;
            // ba lô bay, lăn rồi nằm yên
            if (!coBalo)
            {
                if (baloCao > 0f || baloVy > 0f)
                {
                    baloVy -= 13f * dt; baloCao += baloVy * dt; baloLan += 380f * dt;
                    if (baloCao <= 0f) { baloCao = 0f; baloVy = baloVy < -2.5f ? -baloVy * 0.3f : 0f; vBalo *= 0.5f; }
                }
                else vBalo = Vector3.MoveTowards(vBalo, Vector3.zero, dt * 8f);
                Truot(ref pBalo, ref vBalo, dt, false);
            }
            if (!dangDat)
            {
                if (xeCao > 0f || xeVy > 0f) { xeVy -= 14f * dt; xeCao += xeVy * dt; if (xeCao <= 0f) { xeCao = 0f; xeVy = xeVy < -3f ? -xeVy * 0.25f : 0f; } }
                bool dong = vXe.sqrMagnitude > 0.04f || xeCao > 0f;
                if (dong)
                {
                    xeLat = Mathf.MoveTowards(xeLat, 82f, dt * 260f); xeHuong += xeXoay * dt; xeXoay = Mathf.MoveTowards(xeXoay, 0f, dt * 120f);
                    vXe = Vector3.MoveTowards(vXe, Vector3.zero, dt * (xeCao > 0f ? 0.5f : 7f));
                    Truot(ref pXe, ref vXe, dt, true);
                    if (xeCao <= 0f && vXe.magnitude > 2f) hieuUng.TiaLua(pXe + Vector3.up * 0.1f, vXe * 0.7f, 1);
                }
            }
            // đồ văng vô sân nhà, sau hàng rào thì lăn ngược ra lề cho lấy được
            if (!coBalo && baloCao <= 0f && vBalo.sqrMagnitude < 0.01f) KeoRa(ref pBalo, dt, false);
            if (!dangDat && xeCao <= 0f && vXe.sqrMagnitude < 0.05f) KeoRa(ref pXe, dt, true);
            // xe nằm kẹt trong chỗ bị chặn (dải phân cách, chân tường) thì trườn về lòng đường cho dựng lên được
            if (!dangDat && xeCao <= 0f && MatDat.ChanXe(dat.Loai(pXe)))
            {
                d.Chieu(pXe, S, out float sk, out float lk); float mk = Mathf.Lerp(MepTrong(sk), d.Rong(sk), 0.5f);
                Vector3 ve = d.Diem(sk, (lk < 0f ? -1f : 1f) * mk) - pXe; ve.y = 0f; pXe += Vector3.ClampMagnitude(ve, dt * 2.5f); vXe = Vector3.zero;
            }
            if (buocNga != BuocNga.Bay) KeoRa(ref nguoi, dt, false);
            if (buocNga == BuocNga.Bay)
            {
                nguoiVy -= 12f * dt; nguoiCao += nguoiVy * dt; lanNguoi += 300f * dt;
                Truot(ref nguoi, ref vNguoi, dt, false);
                if (nguoiCao <= 0f)
                {
                    nguoiCao = 0f;
                    if (nguoiVy < -3.5f) { nguoiVy = -nguoiVy * 0.28f; vNguoi *= 0.55f; rung = 0.8f; hieuUng.Bui(nguoi, vNguoi * 0.5f, 8, new Color(0.55f, 0.46f, 0.37f, 0.45f)); }
                    else { buocNga = BuocNga.Nam; henNam = 1.3f; }
                }
            }
            else if (buocNga == BuocNga.Nam)
            {
                vNguoi = Vector3.MoveTowards(vNguoi, Vector3.zero, dt * 9f); Truot(ref nguoi, ref vNguoi, dt, false);
                lanNguoi = Mathf.MoveTowardsAngle(lanNguoi, 0f, dt * 420f);
                if ((henNam -= dt) <= 0f) { buocNga = BuocNga.Di; henTranh = 2f; lanNguoi = 0f; }
            }
            else DiBo(dt);
            d.Chieu(nguoi, S, out float s2, out float o2); S = s2; o = oMuon = o2; V = 0f; viTri = nguoi; nguoi.y = CaoDat(nguoi);
            if (Ca != CaVu.KiemTra) XeTongNguoi();      // đang bị công an giữ thì xe cộ chừa ra
            ChayXeCo(dt); XeDenSau(dt);
        }

        private void DiBo(float dt)
        {
            float ngang = Phim.Ngang(), toi = Phim.Doc(); bool chay = Phim.Giu(KeyCode.LeftShift) && !dangDat;
            float h = matNgang * Mathf.Deg2Rad; var t = new Vector3(Mathf.Sin(h), 0f, Mathf.Cos(h)); var p = new Vector3(Mathf.Cos(h), 0f, -Mathf.Sin(h));
            Vector3 muon = Vector3.ClampMagnitude(t * toi + p * ngang, 1f) * (giu > 0f ? 0f : dangDat ? 1.9f : chay ? 5.2f : 2.9f);
            vNguoi = Vector3.MoveTowards(vNguoi, muon, dt * 16f);
            if (Ca == CaVu.KiemTra)
            {   // đang bị giam: đứng yên, khỏi nhặt khỏi dắt
                vNguoi = Vector3.zero; giu = TienGiu = 0f; viecGiu = null; NhacNga = null; bamF = false; cuiNhat = Mathf.MoveTowards(cuiNhat, 0f, dt * 3.5f);
                if (!dangDat && xeLat > 20f && xeLat < 82f && xeCao <= 0f) xeLat = Mathf.MoveTowards(xeLat, 82f, dt * 200f);
                return;
            }
            Vector3 truoc = nguoi;
            if (dangDat)
            {
                // dắt xe: xe nằm bên phải, quay theo hướng nhìn
                float hx = Mathf.MoveTowardsAngle(xeHuong, matNgang, dt * 110f);
                // vướng lề thì thử đi mà khỏi xoay, rồi xoay tại chỗ, để xe không bị kẹt cứng ở mép đường
                bool Dat(float h2, Vector3 v2)
                {
                    Vector3 n2 = nguoi + v2 * dt, x2 = n2 + Quaternion.Euler(0f, h2, 0f) * new Vector3(0.62f, 0f, 0.25f);
                    if (MatDat.ChanXe(dat.Loai(x2)) || MatDat.ChanNguoi(dat.Loai(n2))) return false;
                    nguoi = n2; pXe = x2; xeHuong = h2; return true;
                }
                if (!Dat(hx, vNguoi) && !Dat(xeHuong, vNguoi) && !Dat(hx, Vector3.zero))
                {   // xe đang nằm trong chỗ bị chặn: nhích cả người lẫn xe ra phía trống
                    Vector3 ra = dat.HuongTrong(pXe, true); nguoi += ra * (dt * 0.8f); pXe += ra * (dt * 0.8f); vNguoi = Vector3.zero;
                }
                xeLat = Mathf.MoveTowards(xeLat, 4f, dt * 60f);
            }
            else Truot(ref nguoi, ref vNguoi, dt, false);
            float di = (nguoi - truoc).magnitude; buocDi += di;
            if (buocDi > 0.78f) { buocDi = 0f; amThanh.Keu("buoc"); }

            bool canBalo = !coBalo && XaNgang(pBalo, nguoi) < 1.61f && baloCao <= 0f, canXe = !dangDat && XaNgang(pXe, nguoi) < 2.1f && vXe.sqrMagnitude < 0.1f;
            string viec = canBalo ? "balo" : canXe && xeLat > 20f ? "dung" : canXe ? "dat" : dangDat ? "len" : null;
            bool coLe = Mathf.Abs(o) > d.Rong(S) - 0.25f;
            NhacNga = viec switch
            {
                "balo" => "Giữ E nhặt ba lô",
                "dung" => "Giữ E dựng xe",
                "dat" => coBalo ? "Giữ E leo lên xe   ·   F dắt xe" : "F dắt xe   ·   ba lô còn rơi ngoài kia",
                "len" => coBalo ? (coLe ? "Giữ E leo lên xe   ·   F chống xe" : "Dắt vô lề cho chắc   ·   Giữ E leo lên xe") : "F chống xe lại rồi đi nhặt ba lô",
                _ => coBalo ? "Lại chỗ xe" : "Đi nhặt ba lô"
            };
            if ((viec == "dat" || viec == "len") && bamF) { bamF = false; dangDat = !dangDat; if (!dangDat) { xeLat = 11f; xeBen = -1f; vXe = Vector3.zero; } else xeBen = 1f; giu = 0f; amThanh.Keu("so"); return; }
            bool duoc = viec == "balo" || viec == "dung" || (viec != null && coBalo);
            float can = viec == "balo" ? 0.9f : viec == "dung" ? 2.1f : 0.8f;
            if (duoc && Phim.Giu(KeyCode.E)) { if (viecGiu != viec) { viecGiu = viec; giu = 0f; } giu += dt; }
            else { if (giu > 0f && viecGiu == "dung" && xeLat > 20f) vXe = Vector3.zero; giu = 0f; viecGiu = null; }
            TienGiu = giu > 0f ? giu / can : 0f;
            if (giu > 0f && viec is "balo" or "dung")
            {   // mắt tự quay về chỗ đang làm
                Vector3 g = (viec == "balo" ? pBalo : pXe) - nguoi; if (giu > 0f && g.x * g.x + g.z * g.z > 0.09f) matNgang = Mathf.LerpAngle(matNgang, Mathf.Atan2(g.x, g.z) * Mathf.Rad2Deg, dt * 5f); matDoc = Mathf.Lerp(matDoc, viec == "balo" ? 34f : 16f, dt * 4f);
            }
            cuiNhat = Mathf.MoveTowards(cuiNhat, giu > 0f && viec != "dat" && viec != "len" ? 1f : 0f, dt * 3.5f);
            if (viecGiu == "dung" && giu > 0f) xeLat = Mathf.Lerp(82f, 6f, Mathf.SmoothStep(0f, 1f, (giu / can - 0.15f) / 0.85f)); // dựng lên theo tiến độ
            else if (!dangDat && xeLat > 20f && xeLat < 82f && xeCao <= 0f) xeLat = Mathf.MoveTowards(xeLat, 82f, dt * 200f);         // thả tay thì đổ lại
            if (giu < can) return;
            giu = 0f; TienGiu = 0f;
            if (viec == "balo") { coBalo = true; amThanh.Keu("ca"); manHinh.Bao("Lấy lại ba lô rồi", vang: false); }
            else if (viec == "dung") { dangDat = true; xeBen = 1f; xeLat = 5f; amThanh.Keu("so"); }
            else LenXe();
        }

        /// Khoảng cách trên mặt bằng: đồ lăn xuống chỗ thấp hơn vẫn với tay lấy được.
        private static float XaNgang(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        private void LenXe()
        {
            GhiViec("len-xe"); viTri = pXe; huongXe = huongDi = xeHuong; dangDrift = false; tgDrift = chamMep = 0f; d.Chieu(viTri, S, out float s, out float lech); S = s; o = oMuon = lech; doCao = CaoDat(viTri); viTri.y = doCao;
            V = 0f; dangDat = false; NhacNga = null; TienGiu = 0f; cuiNhat = 0f; nhinNgang = nhinDoc = 0f; dau = 1.2f; hopSo.DatLai();
            CheDoHienTai = CheDo.Chay; manHinh.Bao("Nổ máy, chạy tiếp!", vang: true); amThanh.Keu("xuatphat");
        }

        private void XeTongNguoi()
        {
            for (int i = 0; i < xe.Count; i++)
            {
                Vat q = xe[i];
                if (q.bo || q.vai == Vai.Cho || q.vai == Vai.ChoBay || q.vai == Vai.Thung || Mathf.Abs(q.s - S) > 30f) continue;
                Vector3 vq = q.vai == Vai.Ngang ? d.PhaiDuong(q.s) * q.vNgang : d.ToiDuong(q.s) * (q.vai == Vai.Xe ? q.that : q.v);
                float nhanh = vq.magnitude; if (!Chung) DeChung(q);
                if (nhanh < 1.5f) continue;
                if (henTranh <= 0f && buocNga != BuocNga.Bay && ChamVat(q, S, o, 0.3f))
                {
                    henTranh = 2.6f; HamXe(q); BaoDung(q, 1);
                    VangNguoi(vq * 0.55f + d.PhaiDuong(q.s) * Mathf.Sign(o - q.o) * 1.6f, "Lại bị tông!");
                }
                d.Chieu(pXe, S, out float sx, out float ox);
                if (xeCao <= 0.02f && vXe.sqrMagnitude < 1f && ChamVat(q, sx, ox, 0.42f))
                {
                    bool cam = dangDat; HamXe(q); BaoDung(q, 1); VangXe(vq * 0.7f + d.PhaiDuong(q.s) * Mathf.Sign(ox - q.o) * 1.2f);
                    if (cam && henTranh <= 0f) { henTranh = 1.5f; VangNguoi(vq * 0.4f, "Xe bị tông văng luôn!"); } else manHinh.Bao("Xe mình bị tông văng rồi!", vang: true);
                }
            }
        }
        private readonly System.Collections.Generic.Dictionary<Vat, (float v, bool mu)> deChung = new();
        /// Tài xế thấy người hay xe nằm giữa đường thì thắng; cứ ba xe có một xe không để ý nên vẫn tông như thường.
        private void DeChung(Vat q)
        {
            if (q.vai != Vai.Ngang && q.vai != Vai.Xe) return;
            if (!deChung.TryGetValue(q, out var c)) { if (deChung.Count > 80) deChung.Clear(); c = (q.vai == Vai.Ngang ? q.vNgang : q.v, Random.value < 0.33f); deChung[q] = c; }
            if (c.mu) return;
            d.Chieu(pXe, S, out float sx, out float ox); float gan = 99f;
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? S : sx, l = k == 0 ? o : ox, x;
                if (q.vai == Vai.Ngang) { if (Mathf.Abs(s - q.s) > q.k.nuaRong + 1f) continue; x = (l - q.o) * Mathf.Sign(c.v) - q.k.dai * 0.5f; }
                else { if (Mathf.Abs(l - q.o) > q.k.nuaRong + 0.7f) continue; x = q.that >= 0f ? s - q.s - q.k.dai : q.s - s; }
                if (x > -0.5f) gan = Mathf.Min(gan, x);
            }
            float duoc = Mathf.Sqrt(Mathf.Max(0f, gan - 1.6f) * 2f * 7f), dt = Time.deltaTime;
            if (q.vai == Vai.Ngang) q.vNgang = Mathf.MoveTowards(q.vNgang, Mathf.Sign(c.v) * Mathf.Min(Mathf.Abs(c.v), duoc), dt * (Mathf.Abs(q.vNgang) > duoc ? 9f : 3f));
            else if (Mathf.Abs(q.that) > duoc) q.that = Mathf.MoveTowards(q.that, Mathf.Sign(q.that) * duoc, dt * 11f);
        }
        private static void HamXe(Vat q) { if (q.vai == Vai.Ngang) q.vNgang *= 0.4f; else if (q.vai == Vai.Xe) q.that *= 0.3f; }
        private static bool ChamVat(Vat q, float s, float lech, float r)
        {
            bool ng = q.vai == Vai.Ngang;
            float s0 = ng ? q.s - q.k.nuaRong : q.s, s1 = ng ? q.s + q.k.nuaRong : q.s + q.k.dai, w = ng ? q.k.dai * 0.5f : q.k.nuaRong;
            return s > s0 - r && s < s1 + r && Mathf.Abs(lech - q.o) < w + r;
        }

        /// Lúc mình đứng lại, xe phía sau vẫn phải chạy tới (bản cũ chỉ sinh xe trước mặt).
        private void XeDenSau(float dt) { if (!Chung) SinhXeSau(dt); }
        private void SinhXeSau(float dt)
        {
            if ((henXeSau -= dt) > 0f) return;
            float day = d.Dong(S); henXeSau = Random.Range(2.2f, 5.5f) * Mathf.Lerp(1.5f, 0.7f, day) * muc.thua;
            float s = S - 105f; if (s < -15f || Chung && CoAiThay(s, 400f)) return;
            bool may = Random.value < 0.75f; float g = d.Giua(s), r = d.Rong(s);
            Vat q = ThemXe(may ? "xm" : "oc", s, g > 0f || r > 5f ? Mathf.Lerp(g + 1.1f, r - (may ? 0.8f : 1.6f), Random.value) : may ? Random.Range(0.9f, 3.9f) : Random.Range(1.3f, 2.2f), ngay: false);
            if (q != null) q.v = q.v0 = q.that = q.k.tocDo * Random.Range(0.85f, 1.25f);
        }

        private void HienNga()
        {
            bool bo = DangBo;
            if (xeMinh.gameObject.activeSelf == bo) xeMinh.gameObject.SetActive(!bo);

            if (balo.gameObject.activeSelf != (bo && !coBalo)) balo.gameObject.SetActive(bo && !coBalo);
            if (!bo) { NhacNga = null; return; }
            Vector3 x = pXe; x.y = CaoDat(pXe) + xeCao;
            // ngả quanh mép bánh: nằm xuống thì thân xe vẫn nằm trên mặt đường
            ta.goc.SetPositionAndRotation(x + Vector3.up * (0.16f * Mathf.Sin(xeLat * Mathf.Deg2Rad)), Quaternion.Euler(0f, xeHuong, 0f) * Quaternion.Euler(0f, 0f, -xeLat * xeBen));
            if (!coBalo)
            {
                Vector3 b = pBalo; b.y = CaoDat(pBalo) + baloCao; float keo = viecGiu == "balo" ? Mathf.Clamp01(TienGiu * 1.3f - 0.3f) : 0f;
                if (keo > 0f) b = Vector3.Lerp(b, mayQuay.transform.position - Vector3.up * 0.55f - mayQuay.transform.forward * 0.1f, keo * keo);
                balo.SetPositionAndRotation(b, Quaternion.Euler(baloLan + (baloCao <= 0f ? 78f - Mathf.Repeat(baloLan, 360f) : 0f), matNgang * 0.3f, 0f));
            }
        }
    }
}
