using System;
using UnityEngine;
namespace XLuc
{
    /// Lái tự do kiểu GTA: xe có vị trí và hướng thật, không còn bị ghim theo tuyến.
    /// S và o chỉ là hình chiếu của xe lên tuyến, để xe cộ, đèn, ổ gà, nạp cảnh chạy như cũ.
    public partial class TroChoi
    {
        private MatDat dat;
        private Vector3 viTri;                 // điểm giữa hai bánh, sát mặt đường
        private float huongXe, laiMuot, vLui, doCao, rocXe;
        private float nhinNgang, nhinDoc, henNhin;
        private bool troLai = true;            // phím H: giữ thẳng lái khi buông phím trên đường thẳng, không dính gì tới khúc cua
        private Vector3 Toi => new Vector3(Mathf.Sin(huongXe * Mathf.Deg2Rad), 0f, Mathf.Cos(huongXe * Mathf.Deg2Rad));
        private Vector3 Phai => new Vector3(Mathf.Cos(huongXe * Mathf.Deg2Rad), 0f, -Mathf.Sin(huongXe * Mathf.Deg2Rad));

        private void DatXe(float s, float lech)
        {
            S = s; o = oMuon = lech;
            viTri = d.Diem(s, lech); huongXe = huongDi = d.Huong(s, lech); tgDrift = chamMep = 0f; dangDrift = thangTay = false;
            laiMuot = vLui = nghieng = rocXe = 0f; doCao = CaoDat(viTri); viTri.y = doCao;
            nhinNgang = nhinDoc = 0f;
        }

        private float CaoDat(Vector3 p)
        {
            d.Chieu(p, S, out float s, out float lech);
            float y = d.Diem(s, lech).y;
            float ngoai = Mathf.Abs(lech) - d.Rong(s);
            float trong_ = y + Duong.Khum(lech);
            if (ngoai <= 0f) return trong_ + CaoCat(s, lech) * 0.7f;
            return Mathf.Lerp(trong_, dat.Cao(p.x, p.z, y), Mathf.Clamp01(ngoai / 1.2f));
        }

        // ---------- mép đường ----------
        private float huongDi;                 // hướng xe đang trôi thật, lúc drift thì lệch với hướng đầu xe
        private float tgDrift, chamMep, henRit;
        private bool thangTay;                 // đang giữ phím cách
        private bool dangDrift;
        private float LechDuoi => Duong.LechGoc(huongDi, huongXe);

        /// Xe chỉ được chạy trong khoảng này: ngoài là vạch trắng sát mép, trong là dải phân cách hoặc đảo vòng xoay.
        private float MepNgoai(float s) => d.Rong(s) - 0.25f;
        private float MepTrong(float s) { float g = d.Giua(s); return d.Tach(s) > 0.2f ? Mathf.Max(0.95f, g + 0.4f) : g > 0.05f ? g + 0.4f : 0f; }

        /// Giữ xe trong lòng đường: đâm xiên vô mép thì xe tự nắn đầu, trượt dọc theo mép và chậm lại chứ không văng ra.
        private void GiuTrongMep(float dt, ref Vector3 moi, bool nguoc)
        {
            chamMep -= dt;
            d.Chieu(moi, S, out float s, out float l);
            // lỡ nằm bên trái dải phân cách mà đầu xe đúng chiều thì cho leo qua lại bên phải, khỏi kẹt ngược chiều cả cây số
            float giua = o < 0f && !nguoc && d.Tach(s) < 0.2f ? 0f : MepTrong(s);
            float a = Mathf.Abs(l), cu = Mathf.Abs(o), ben = Mathf.Abs(o) > 0.01f && giua > 0f ? Mathf.Sign(o) : Mathf.Sign(l);
            if (ben * l < 0f) a = 0f;                                       // vừa lấn qua bên kia dải phân cách
            // leo lên xe lúc đang đứng ngoài mép thì kéo vô từ từ, không giật một phát
            float ngoai = Mathf.Max(MepNgoai(s), cu - 2.5f * dt), trong = Mathf.Min(giua, cu + 2.5f * dt);
            if (a <= ngoai && a >= trong) return;
            float ra = a > ngoai ? 1f : -1f;
            Vector3 p = d.Diem(s, ben * (ra > 0f ? ngoai : trong)); moi.x = p.x; moi.z = p.z;
            if (vLui > 0f) return;
            float doc = d.Huong(s, l) + (nguoc ? 180f : 0f), h = huongDi * Mathf.Deg2Rad;
            float vao = Vector3.Dot(new Vector3(Mathf.Sin(h), 0f, Mathf.Cos(h)), d.PhaiDuong(s)) * ben * ra * V;      // tốc độ đâm vô mép
            if (vao <= 0.02f) return;
            if (chamMep <= 0f && vao > 1.5f)
            {
                V = Mathf.Max(0f, V - vao * 0.5f); rung = Mathf.Max(rung, Mathf.Min(0.45f, vao * 0.07f));
                amThanh.Keu("quet"); hieuUng.Bui(moi + Vector3.up * 0.1f, Toi * V * 0.4f, 5, new Color(0.55f, 0.47f, 0.38f, 0.4f));
                GhiViec($"cham-mep dam={vao:0.0}");
            }
            chamMep = 0.3f;
            if (V > 8f) V -= 4f * dt;
            // đường thẳng thì mép nắn đầu xe lại; khúc cua mà không bẻ lái thì xe cạ mép rồi khựng, chớ không tự quẹo giùm
            float lechMep = Duong.LechGoc(huongDi, doc), cong = Mathf.Abs(Duong.LechGoc(d.Huong(s - 4f), d.Huong(s + 12f)));
            float nan = laiMuot * lechMep > 0.1f * Mathf.Abs(lechMep) ? 170f : cong < 4f ? 120f : 0f;
            if (nan <= 0f) V = Mathf.Max(0f, V - (2f + vao * 2.5f) * dt);
            float xoay = Mathf.Clamp(lechMep, -nan * dt, nan * dt);
            huongDi += xoay; huongXe += xoay;
        }

        /// Một bước lái. lai: -1 trái, +1 phải. Trả về false nếu vừa té.
        private bool BuocLai(float dt, float lai, float uot)
        {
            bool duoiDat = cao <= 0f;
            // tay lái: ấn vào thì nghiêng dần, buông ra tự dựng lại
            float nhanh = Mathf.Abs(lai) > Mathf.Abs(laiMuot) || lai * laiMuot < 0f ? 5.5f : 7.5f;
            laiMuot = Mathf.MoveTowards(laiMuot, lai, dt * nhanh);
            float bam = Mathf.Lerp(1f, 0.8f, uot) * (1f - 0.55f * phuCat);
            float hDuong = d.Huong(S, o);
            bool nguoc = Mathf.Abs(Duong.LechGoc(huongXe, hDuong)) > 90f;
            // phía trước có cua không: cua > 0 là cong qua phải, gat 0..1 là gắt cỡ nào
            float cua = nguoc ? 0f : Duong.LechGoc(d.Huong(S - 4f), d.Huong(S + 10f + V * 0.3f)), gat = Mathf.Clamp01((Mathf.Abs(cua) - 7f) / 13f);

            // giữ phím cách: bánh sau khoá, bẻ lái là văng đuôi; đầu xe xoay nhanh còn thân xe trôi theo sau
            bool driftCu = dangDrift;
            dangDrift = thangTay && duoiDat && V > 5f && (Mathf.Abs(laiMuot) > 0.3f || Mathf.Abs(LechDuoi) > 8f);
            // xoay chậm khi bò, tối đa ở tầm 15-25, càng nhanh vòng càng rộng
            float xoay = laiMuot * Mathf.Min(Mathf.Min(V * 0.5f, 1.75f), (dangDrift ? 21f : 15.5f) * bam / Mathf.Max(V, 1f));
            if (!duoiDat) xoay *= 0.25f;
            if (duoiDat && !nguoc && V > 3f && gat > 0f && laiMuot * cua > 0.3f * Mathf.Abs(cua))
            {
                // cua là người chơi tự bẻ hết, xe không tự rẽ. Chỉ có bẻ gắt lúc lố tốc độ thì bánh ghì bớt lại
                float vVua = Mathf.Sqrt(13f * bam * 17f / Mathf.Max(gat, 0.3f)); if (V > vVua) V -= Mathf.Min(7f, (V - vVua) * 2.5f) * dt;
            }
            huongXe += xoay * Mathf.Rad2Deg * dt;
            float lechDuong = Duong.LechGoc(huongXe, hDuong);
            float mep = d.Rong(S);
            bool trenDuong = Mathf.Abs(o) < mep + 0.3f;
            // trợ lái: dựng thẳng xe trên khúc thẳng
            if (troLai && duoiDat && !dangDrift && Mathf.Abs(lai) < 0.05f && trenDuong && V > 5f)
            {
                float l = nguoc ? Duong.LechGoc(huongXe, hDuong + 180f) : lechDuong;
                float cong = Mathf.Abs(Duong.LechGoc(d.Huong(S - 6f), d.Huong(S + 14f)));
                if (Mathf.Abs(l) < 20f && cong < 2f) huongXe += l * (1f - Mathf.Exp(-dt * 2.2f));
            }
            // thân xe trôi theo đầu xe: bình thường bám ngay, lúc drift thì trễ lại nên đuôi văng
            float duoi = Mathf.Clamp(LechDuoi, -40f, 40f);
            duoi *= Mathf.Exp(-dt * (dangDrift ? Mathf.Lerp(2.5f, 1.8f, uot) : 11f));
            huongDi = !dangDrift && Mathf.Abs(duoi) < 0.5f ? huongXe : huongXe - duoi;
            if (dangDrift)
            {
                V = Mathf.Max(0f, V - Mathf.Abs(duoi) * 0.05f * dt);
                if (Mathf.Abs(duoi) > 12f) tgDrift += dt;
                if (Mathf.Abs(duoi) > 6f) DiemDrift += Mathf.Abs(duoi) * V * dt * 2.5f;
                if ((henRit -= dt) <= 0f && Mathf.Abs(duoi) > 6f) { henRit = 0.11f; amThanh.Keu("rit"); }
            }
            else if (driftCu || tgDrift > 0f)
            {
                if (tgDrift > 0.45f && V > 5f) { V += Mathf.Min(2.4f, tgDrift * 1.6f); manHinh.Bao("Drift ngọt!", vang: true); amThanh.Keu("vut"); GhiViec($"drift {tgDrift:0.0}s"); }
                tgDrift = 0f;
            }
            float nghiengMuon = Mathf.Clamp(Mathf.Atan(xoay * V / 12f), -0.62f, 0.62f);
            nghieng += (nghiengMuon - nghieng) * (1f - Mathf.Exp(-dt * 8f));

            if (gioConLai > 0f)
            {
                gioConLai -= dt;
                viTri += d.PhaiDuong(S) * (huongGio * 1.5f * dt * Mathf.Sin(Mathf.Clamp01(gioConLai / 1.7f) * Mathf.PI));
            }
            // lùi: đứng yên mà giữ phanh thì đẩy lùi
            vLui = Mathf.MoveTowards(vLui, V < 0.2f && Phanh > 0.8f && Ga < 0.1f ? 1.5f : 0f, dt * 3f);
            if (vLui > 0f) { V = 0f; huongXe -= laiMuot * 38f * dt * (vLui / 1.5f); huongDi = huongXe; }

            float hd = huongDi * Mathf.Deg2Rad;
            Vector3 moi = viTri + new Vector3(Mathf.Sin(hd), 0f, Mathf.Cos(hd)) * ((V - vLui) * dt);
            GiuTrongMep(dt, ref moi, nguoc);
            Vector3 mui = moi + Toi * (vLui > 0f ? -0.75f : 0.75f);
            // mũi xe lú qua mép thì khỏi xét, đã có GiuTrongMep lo; chỉ tính vật nằm trong lòng đường
            int Xet(Vector3 p) { d.Chieu(p, S, out float ps, out float pl); pl = Mathf.Abs(pl); return pl > MepNgoai(ps) - 0.15f || pl < MepTrong(ps) + 0.15f ? MatDat.Nhua : dat.Loai(p); }
            int kMui = Xet(mui), kPhai = Xet(moi + Phai * 0.3f + Toi * 0.35f), kTrai = Xet(moi - Phai * 0.3f + Toi * 0.35f);
            int chan = MatDat.ChanXe(kMui) ? kMui : MatDat.ChanXe(kPhai) ? kPhai : MatDat.ChanXe(kTrai) ? kTrai : -1;
            if (chan >= 0 && !(cao > 0.45f && chan == MatDat.PhanCach))
            {
                Vector3 cho = chan == kMui ? mui : chan == kPhai ? moi + Phai * 0.3f : moi - Phai * 0.3f;
                Vector3 n = dat.HuongTrong(cho, true);
                float dam = n == Vector3.zero ? V : Mathf.Max(0f, -Vector3.Dot(Toi, n)) * V;
                if (chan == MatDat.Nuoc && V > 1f)
                {
                    NgaXe("Lọt khỏi đường rồi!", -Toi, V, false);
                    return false;
                }
                if (chan != MatDat.Het && dam > 4.2f)
                {
                    NgaXe(chan == MatDat.PhanCach ? "Tông dải phân cách!" : d.TrenCau(S, 4f) ? "Tông lan can!" : "Tông thẳng vô tường!", n == Vector3.zero ? -Toi : n, V, true);
                    return false;
                }
                // quẹt nhẹ: trượt dọc theo, mất tốc độ
                V = Mathf.Max(0f, V - dam * 1.2f - 6f * dt);
                if (n != Vector3.zero)
                {
                    Vector3 doc = Vector3.Cross(Vector3.up, n); if (Vector3.Dot(doc, Toi) < 0f) doc = -doc;
                    float huongDoc = Mathf.Atan2(doc.x, doc.z) * Mathf.Rad2Deg;
                    if (V > 1f) huongDi = huongXe += Mathf.Clamp(Duong.LechGoc(huongXe, huongDoc), -240f * dt, 240f * dt);
                    moi = viTri + n * (1.2f * dt) + doc * (V * 0.6f * dt);
                    if (V > 4f) { rung = Mathf.Max(rung, 0.25f); hieuUng.TiaLua(cho + Vector3.up * 0.5f, doc * V * 0.5f, 2); }
                    if (MatDat.ChanXe(dat.Loai(moi))) moi = viTri + n * (1.2f * dt);
                }
                else moi = viTri;
            }
            viTri = moi;
            float sCu = S;
            d.Chieu(viTri, S, out float sMoi, out float oMoi);
            S = sMoi; o = oMuon = oMoi;

            // mặt đất: lên vỉa hè, xuống lề đất thì xóc và chậm lại
            float y = CaoDat(viTri);
            if (duoiDat)
            {
                float bac = y - doCao;
                if (Mathf.Abs(bac) > 0.05f && V > 3f) { rung = Mathf.Max(rung, Mathf.Min(0.5f, Mathf.Abs(bac) * 2.5f)); sup = Mathf.Max(sup, Mathf.Min(0.5f, Mathf.Abs(bac) * 2f)); }
                doCao = Mathf.Lerp(doCao, y, 1f - Mathf.Exp(-dt * 20f));
            }
            else doCao = Mathf.Lerp(doCao, y, 1f - Mathf.Exp(-dt * 6f));
            viTri.y = doCao;
            int mat = dat.Loai(viTri);
            if (duoiDat && mat == MatDat.Dat && V > 9f) V -= (V - 9f) * 1.1f * dt;
            rocXe = Mathf.Lerp(rocXe, mat == MatDat.Dat ? Mathf.Clamp01(V / 12f) : 0f, 1f - Mathf.Exp(-dt * 8f));

            return true;
        }

        /// Va chạm với xe cộ theo đúng hình chữ nhật xe và góc xe mình đang quay.
        private void XetVaCham()
        {
            float lech = Duong.LechGoc(d.Huong(S, o), huongXe) * Mathf.Deg2Rad;
            float cs = Mathf.Cos(lech), sn = Mathf.Sin(lech);
            for (int i = 0; i < xe.Count; i++)
            {
                Vat q = xe[i];
                if (q.bo || Mathf.Abs(q.s - S) > 16f) continue;
                bool cho = q.vai == Vai.Cho || q.vai == Vai.ChoBay;
                float s0 = q.s, s1 = q.s + q.k.dai, o0 = q.o - q.k.nuaRong, o1 = q.o + q.k.nuaRong;
                if (q.vai == Vai.Ngang) { s0 = q.s - q.k.nuaRong; s1 = q.s + q.k.nuaRong; o0 = q.o - q.k.dai * 0.5f; o1 = q.o + q.k.dai * 0.5f; }
                float gan = 99f; int diem = 0;
                for (int j = -1; j <= 1; j++)
                {
                    float ps = S + cs * 0.85f * j, po = o + sn * 0.85f * j;
                    float x = Mathf.Max(Mathf.Max(s0 - ps, ps - s1), 0f), y = Mathf.Max(Mathf.Max(o0 - po, po - o1), 0f);
                    float k = Mathf.Sqrt(x * x + y * y) - (j == 0 ? 0.3f : 0.24f);
                    if (k < gan) { gan = k; diem = j; }
                }
                bool quaDau = q.cao > cao + 1.6f || cao > q.cao + (cho ? 0.5f : q.vai == Vai.Thung ? 0.42f : 9f);
                float vq = q.vai == Vai.Ngang ? 0f : q.vai == Vai.Xe ? q.that : q.v;
                if (gan < 0f && !quaDau)
                {
                    if (q.vai == Vai.Thung)
                    {
                        q.bo = true; BaoDung(q, 2); V *= 0.72f; rung = 0.6f; loang = Mathf.Max(loang, 0.55f);
                        amThanh.Keu("xop"); manHinh.Bao("Vướng thùng xốp!", vang: false);
                        hieuUng.Bui(viTri + Vector3.up * 0.5f, Toi * V, 26, new Color(0.95f, 0.95f, 0.93f, 0.9f), vunNho: true);
                        continue;
                    }
                    // chạm nhẹ: kẹt xe, hai xe cùng chiều rề rề chạm nhau thì chỉ khựng lại
                    Vector3 vDuong = d.ToiDuong(q.s), pDuong = d.PhaiDuong(q.s);
                    Vector3 vKia = q.vai == Vai.Ngang ? pDuong * q.vNgang : vDuong * vq;
                    float vTuong = (Toi * V - vKia).magnitude;
                    if (!cho && vTuong < 4.5f)
                    {
                        Vector3 tam = d.Diem((s0 + s1) * 0.5f, q.o);
                        Vector3 day = viTri - tam; day.y = 0f;
                        day = Mathf.Abs(Vector3.Dot(day, vDuong)) / Mathf.Max(0.1f, (s1 - s0) * 0.5f) > Mathf.Abs(Vector3.Dot(day, pDuong)) / Mathf.Max(0.1f, (o1 - o0) * 0.5f)
                            ? vDuong * Mathf.Sign(Vector3.Dot(day, vDuong)) : pDuong * Mathf.Sign(Vector3.Dot(day, pDuong));
                        Vector3 toi = viTri + day * Mathf.Min(0.12f, -gan + 0.02f);
                        d.Chieu(toi, S, out float st, out float ot);
                        if (!MatDat.ChanXe(dat.Loai(toi)) && Mathf.Abs(ot) < Mathf.Max(MepNgoai(st), Mathf.Abs(o)) && Mathf.Abs(ot) >= Mathf.Min(MepTrong(st), Mathf.Abs(o))) viTri = toi;
                        if (diem > 0) V = Mathf.Min(V, Mathf.Max(0f, Vector3.Dot(vKia, Toi)));
                        d.Chieu(viTri, S, out float s2, out float o2); S = s2; o = oMuon = o2;
                        continue;
                    }
                    if (dau > 0f) continue;
                    string loi = q.vai == Vai.ChoBay ? "Chó bay trúng!" : cho ? "Đụng con chó!" : q.vai == Vai.BaoThu ? "Tông báo thủ!" : q.vai == Vai.Ngang ? "Tông xe băng ngang!" : "Tông xe!";
                    if (cho) amThanh.Keu("vang");
                    Vector3 huong = viTri - d.Diem((s0 + s1) * 0.5f, q.o); huong.y = 0f;
                    huong = (huong.normalized + (vKia - Toi * V).normalized * 1.3f).normalized;
                    if (q.vai == Vai.Ngang) q.vNgang *= 0.25f; else if (q.vai == Vai.Xe) q.that *= 0.35f;
                    BaoDung(q, 0);
                    NgaXe(loi, huong, vTuong, !cho);
                    return;
                }
                if (!q.gan && !cho && q.vai != Vai.Thung && gan < 0.62f && V - Mathf.Max(vq, 0f) > 11f && dau <= 0f)
                {
                    q.gan = true; SoSat++;
                    manHinh.Bao("Sát rạt!", vang: false);
                    amThanh.Keu("vut");
                }
            }
        }
    }
    public partial class Duong
    {
        public Vector3 ToiDuong(float s) { float f = Huong(s) * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(f), 0f, Mathf.Cos(f)); }
        public Vector3 PhaiDuong(float s) { float f = Huong(s) * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(f), 0f, -Mathf.Sin(f)); }
    }
}
