using UnityEngine;
using Random = UnityEngine.Random;

namespace XLuc
{
    /// <summary>
    /// Trị tật chạy men vạch tim cho khoẻ: bám lâu thì làn ngược chiều đông lên và chạy ôm tim, lâu lâu có chiếc vượt ẩu lấn hẳn qua làn mình.
    /// Xe chạy trước mặt thì có lúc phanh gấp. Pha nào cũng chừa đường thoát: còn chỗ lách bên phải và còn kịp nhìn thấy.
    /// </summary>
    public partial class TroChoi
    {
        float bamTim, henVuot, henThang;        // bamTim 0..1: bám vạch tim hay lấn trái bao lâu rồi
        Material matThang;

        void DatLaiKho() { bamTim = 0; henVuot = Random.Range(7f, 14f); henThang = Random.Range(8f, 16f); }

        /// <summary>Chỗ chạy của xe ngược chiều trên đường không có dải phân cách. Có cả xe tải, xe khách.</summary>
        float LanNguocO(ref string ten, bool may, float r)
        {
            if (!may && Random.value < .24f) ten = Random.value < .6f ? "tn" : "vn";
            bool sat = Random.value < Mathf.Lerp(.5f, .8f, bamTim);
            if (may) return sat ? -Random.Range(.32f, 1.25f) : -Random.Range(1.3f, r - .7f);
            float n = Loai(ten)?.nuaRong ?? .9f;
            return sat ? -Random.Range(n - .1f, n + .25f) : -Random.Range(n + .3f, Mathf.Max(n + .35f, r - n - .2f));
        }

        void LamKho(float dt)
        {
            if (!(Chung ? tieuChay : CheDoHienTai == CheDo.Chay) || LanCu) return;
            bool tim = d.Giua(S) <= 0 && o < .85f && V > 5f;
            bamTim = Mathf.MoveTowards(bamTim, tim ? 1f : 0f, dt / (tim ? 4f : 6f));
            if ((henVuot -= dt * (1f + 2.5f * bamTim)) < 0) henVuot = TimXeVuot() ? Random.Range(11f, 20f) * muc.thua : .35f;
            if ((henThang -= dt) < 0) henThang = TimXeThang() ? Random.Range(13f, 26f) * muc.thua : .3f;
        }

        // ---------- xe ngược chiều vượt ẩu ----------
        bool TimXeVuot()
        {
            if (V < 7f || d.Giua(S) > 0) return false;
            Vat chon = null; float oDen = 0, gan = 1e9f;
            foreach (Vat f in xe)
            {
                if (f.vai != Vai.Xe || f.bo || f.v0 >= 0 || f.that > -6f || f.vuot > 0 || f.tgNe > 0) continue;
                float x = f.s - S, tg = x / (V - f.that * 1.15f);
                float diem = x - (f.k.nuaRong > .6f ? 60f : 0f); if (tg < 3f || tg > 4.8f || diem >= gan) continue;       // ưu tiên ô tô, xe lớn
                float gap = S + V * tg;                                               // chỗ hai xe gặp nhau
                if (d.Giua(gap) > 0 || GanNgaTu(gap, 35f) || GanNgaTu(f.s, 25f)) continue;
                // khúc cong thì không thấy trước được, tha
                if (Mathf.Abs(Duong.LechGoc(d.Huong(S), d.Huong(f.s))) > 14f || Mathf.Abs(Duong.LechGoc(d.Huong(S), d.Huong((S + f.s) * .5f))) > 10f) continue;
                float n = f.k.nuaRong, den = Mathf.Clamp(o, .3f, .75f), le = d.Rong(gap) - .4f;
                bool duoc = true;
                if (Chung) { foreach (Mon c in mon) if (c.loai == 99 && c.s - 20f < gap && c.s + 39f > gap) duoc = false; }
                else foreach (BaiCat c in cat) if (c.s - 20f < gap && c.s + c.dai + 20f > gap) duoc = false;
                foreach (Vat g in xe)
                {
                    if (!duoc || g == f || g.bo || g.s < S - 15f || g.s > f.s + 5f) continue;
                    if (g.vai != Vai.Xe) { if (g.s > S) duoc = false; continue; }
                    if (g.v0 > 0)
                    {
                        // xe cùng chiều: chiếc vượt ẩu phải lọt qua được, và đừng nằm ngay chỗ mình cần lách
                        den = Mathf.Min(den, g.o - g.k.nuaRong - n - .25f);
                        if (Mathf.Abs(g.s + g.that * tg - gap) < 13f) duoc = false;
                    }
                }
                if (!duoc || den < -.05f || le - (den + n + .4f) < .55f) continue;
                chon = f; oDen = den; gan = diem;
            }
            if (chon == null) return false;
            chon.vuot = 1; chon.oCu = chon.o0; chon.dich = oDen; chon.gio = 0; chon.v = chon.v0 *= 1.15f;
            KeuO("coi");
            GhiViec("vuot-au"); GhiViec($"  {chon.k.ten} x={chon.s - S:0} tu={chon.o0:0.0} den={oDen:0.0}");
            return true;
        }

        /// <summary>Một bước của chiếc đang lấn làn. Trả về true khi nó tự lo chỗ ngang của mình, khỏi tính né còi nữa.</summary>
        bool VuotAu(Vat f, float x, float dt)
        {
            f.gio += dt;
            bool so = f.tgNe > 0 && f.nghe == 1 && f.treNe <= 0;                      // bóp còi trúng đứa biết sợ thì nó dạt về
            if (f.tgNe > 0) { f.tgNe -= dt; f.treNe -= dt; }
            if (f.vuot == 1 && (so || x < -f.k.dai || f.gio > 7f)) f.vuot = 2;
            float muon = f.vuot == 1 ? f.dich : f.oCu, moi = Mathf.MoveTowards(f.o0, muon, dt * (f.k.nuaRong > 1f ? 1.7f : 2.2f));
            bool vuong = false;
            foreach (Vat g in xe) if (g != f && !g.bo && g.vai == Vai.Xe && (g.o - f.o) * (moi - f.o0) > 0 && g.s < f.s + f.k.dai + 1.5f && g.s + g.k.dai > f.s - 1.5f && Mathf.Abs(g.o - moi) < g.k.nuaRong + f.k.nuaRong + .15f) vuong = true;
            if (vuong) moi = f.o0;
            f.lan = Mathf.Lerp(f.lan, Mathf.Abs(muon - moi) > .08f && !vuong ? -Mathf.Sign(muon - moi) * 6f : 0, 1 - Mathf.Exp(-dt * 5f));
            f.o += moi - f.o0; f.o0 = moi;
            if (f.vuot == 2 && Mathf.Abs(f.o0 - f.oCu) < .02f) { f.vuot = 0; f.v0 /= 1.15f; }
            return true;
        }

        // ---------- xe trước mặt phanh gấp ----------
        bool TimXeThang()
        {
            if (V < 8f) return false;
            Vat chon = null; float gan = 1e9f;
            foreach (Vat f in xe)
            {
                if (f.vai != Vai.Xe || f.bo || f.v0 <= 0 || f.that < 7f || f.k.ten == "xg" || f.phanh > 0 || f.kieu != 0) continue;
                float x = f.s - S;
                // đủ xa để kịp bóp phanh hoặc lách, đủ gần để giật mình
                if (x < 7f + Mathf.Max(0, V - f.that) * 1.5f || x > 34f || x >= gan || Mathf.Abs(f.o - o) > f.k.nuaRong + .9f) continue;
                chon = f; gan = x;
            }
            if (chon == null) return false;
            chon.phanh = Random.Range(1.7f, 3f); chon.vPhanh = chon.that; chon.bien = Random.value < .45f ? 0f : Random.Range(1.5f, 3.5f);
            KeuO("rit");
            GhiViec("phanh-gap"); GhiViec($"  {chon.k.ten} x={gan:0} v={chon.that * 3f:0}");
            return true;
        }

        float ThangGap(Vat f, float vf, float dt)
        {
            bool dang = f.vPhanh > f.bien + .1f;
            f.phanh -= dt; f.vPhanh = Mathf.MoveTowards(f.vPhanh, f.bien, dt * 8.5f);
            if (dang && f.vPhanh > 2.5f && Random.value < dt * 22f) hieuUng.Khoi(d.Diem(f.s + .3f, f.o + (Random.value < .5f ? -1 : 1) * f.k.nuaRong * .6f, .12f), HuongChay() * f.that * .25f, 1, .6f);
            if (!f.denThang) f.denThang = GanDenThang(f);
            f.denThang.SetActive(f.phanh > 0);
            return Mathf.Min(vf, f.vPhanh);
        }

        GameObject GanDenThang(Vat f)
        {
            if (!matThang)
            {
                matThang = new Material(canh.MatSon) { name = "DenThang" };
                matThang.SetColor("_BaseColor", new Color(1f, .02f, .015f)); matThang.SetFloat("_Sang", 1.6f);
            }
            GameObject g = new GameObject("DenThang"); g.transform.SetParent(f.t, false);
            bool may = f.k.nuaRong < .6f;
            for (int i = may ? 0 : -1; i <= (may ? 0 : 1); i += 2)
            {
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(g.transform, false);
                q.transform.localPosition = new Vector3(i * f.k.nuaRong * .74f, may ? .74f : f.k.nuaRong > 1f ? .72f : .86f, -.01f);
                q.transform.localScale = may ? new Vector3(.16f, .10f, .08f) : new Vector3(.30f, .13f, .10f);
                MeshRenderer r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = matThang; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return g;
        }
    }
}