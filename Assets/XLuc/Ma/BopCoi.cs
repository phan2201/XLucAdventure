using UnityEngine;
using Random = UnityEngine.Random;

namespace XLuc
{
    /// <summary>Còi xe mình (chuột trái): xe đang chắn đường nghe thì tấp qua cho mình đi, có xe lì không né.</summary>
    public partial class TroChoi
    {
        float henBip, henLi;                    // henLi: lâu lâu xe lì mới bóp còi cự lại một lần

        void BopCoi()
        {
            henBip -= Time.deltaTime; henLi -= Time.deltaTime;
            if (henBip > 0 || DemNguoc > 0 || Ca == CaVu.KiemTra) return;
            if (!Phim.Giu(KeyCode.Mouse0) && !Phim.Giu(KeyCode.JoystickButton3)) return;
            henBip = .42f;
            amThanh.Keu("bim");
            if (Chung) BaoCoi();
            if (!LaKhach) NgheCoi();
        }

        /// <summary>Xe với chó quanh (S, o) nghe còi thì làm gì.</summary>
        void NgheCoi()
        {
            Vat liGan = null;
            foreach (Vat f in xe)
            {
                if (f.bo) continue;
                float x = f.s - S, ngang = Mathf.Abs(f.o - o);
                if (f.vai == Vai.Cho)
                {
                    // chó đang ngồi lề nghe còi thì phần lớn hết dám lao ra, đang đứng ngó giữa đường thì giật mình chạy tiếp
                    if (x < 0 || x > 50f) continue;
                    if (f.tt > 0) f.hen = 0; else if (f.nghe == 0) { f.nghe = Random.value < .65f ? 1 : 2; if (f.nghe == 1) { f.tt = 3; GhiViec("cho-so"); } }
                    continue;
                }
                if (f.vai != Vai.Xe || f.k.ten == "xv" && f.kieu == 2) continue;
                bool cung = f.v0 > 0;
                if (x < -f.k.dai - .5f || x > (cung ? 48f : 70f) || ngang > f.k.nuaRong + (cung ? 1.5f : 1.9f)) continue;
                if (f.nghe == 0) f.nghe = Random.value < (f.k.ten is "xm" or "xn" or "xg" ? .82f : f.k.ten is "xt" or "xv" or "tn" or "vn" ? .55f : .72f) ? 1 : 2;
                if (f.nghe == 2) { if (x > 0 && (liGan == null || x < liGan.s - S)) liGan = f; continue; }
                if (f.tgNe <= 0) { f.treNe = Random.Range(.12f, .5f); GhiViec($"ne {f.k.ten} x={x:0} o={f.o:0.0}"); }
                f.tgNe = 3f;
                f.dichNe = ChoNe(f, cung);
            }
            if (liGan == null || liGan.s - S > 26f || henLi > 0) return;
            henLi = 7f;
            GhiViec("li " + liGan.k.ten);
            if (Random.value < .5f) KeuO("coi");
        }

        /// <summary>Né về đâu: cùng chiều thì nép vô lề phải, mình đang lách bên phải nó thì nó dạt ra giữa; ngược chiều thì nép lề bên kia.</summary>
        float ChoNe(Vat f, bool cung)
        {
            float le = d.Rong(f.s) - f.k.nuaRong - .3f, tim = d.Giua(f.s) + f.k.nuaRong + .3f;
            if (!cung) return -Mathf.Max(le, Mathf.Abs(f.o0));
            if (o > f.o0 + .3f && f.o0 - 1.2f > tim - .4f) return Mathf.Max(tim, f.o0 - 1.4f);
            return Mathf.Max(f.o0, Mathf.Min(le, Mathf.Max(f.o0 + 1.1f, o + f.k.nuaRong + 1.15f)));
        }

        /// <summary>Một bước né. Trả về false khi còn chưa kịp phản ứng hoặc đang vướng xe khác.</summary>
        bool NeCoi(Vat f, float dt)
        {
            f.tgNe -= dt;
            if ((f.treNe -= dt) > 0 || Mathf.Abs(f.that) < 1.5f) return false;
            float ben = Mathf.Sign(f.dichNe - f.o0), moi = Mathf.MoveTowards(f.o0, f.dichNe, dt * (f.k.nuaRong < .6f ? 2.5f : f.k.nuaRong < 1.05f ? 1.9f : 1.4f));
            foreach (Vat g in xe)
                if (g != f && !g.bo && g.vai == Vai.Xe && (g.o - f.o) * ben > 0 && g.s < f.s + f.k.dai + 1.5f && g.s + g.k.dai > f.s - 1.5f && Mathf.Abs(g.o - moi) < g.k.nuaRong + f.k.nuaRong + .15f) { f.dichNe = f.o0; return false; }
            // mình đang kè ngay bên đó thì đứng yên, khỏi ép mình
            if ((o - f.o) * ben > 0 && S < f.s + f.k.dai + 1.5f && S > f.s - 1.5f && Mathf.Abs(o - moi) < f.k.nuaRong + .6f) return false;
            f.o += moi - f.o0; f.o0 = moi;
            return true;
        }
    }
}