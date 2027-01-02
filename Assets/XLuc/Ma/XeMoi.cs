using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace XLuc
{

    /// Thay thân các xe trên đường bằng model thật (Objaverse, CC-BY, xem GHI-CONG-MODEL.md).
    /// Giữ nguyên đối tượng gốc (bóng chân, tên loại, luật chạy), chỉ tắt lưới cũ và gắn lưới mới.
    public partial class CanhThem
    {
        private static readonly (string loai, string[] mau, float nuaRong, float dai)[] BangXe =
        {
            ("oc", new[] { "xecon1", "xecon1", "xecon2", "xecon3", "xecon4", "xecon5", "bantai1", "bantai2" }, 0.9f, 4.5f),
            ("xc", new[] { "xecon1", "xecon2", "xecon3", "xecon1", "xecon4", "bantai1", "bantai2", "xecon5" }, 0.9f, 4.5f),
            ("xt", new[] { "xetai1", "xetai2" }, 1.05f, 6.3f),
            ("xv", new[] { "xebuyt" }, 0.92f, 7.6f),
        };
        public static readonly string[] MauTaiThem = BangXe.SelectMany(b => b.mau).Distinct().Concat(new[] { "xetayga", "vespa", "vespado", "xedap", "banhmi", "quanviet", "nhacho", "dua", "chuoi", "tre" }).ToArray();
        private static void QuayDau(Transform m) => m.localRotation = Quaternion.Euler(0f, 180f, 0f) * m.localRotation;
        /// Thêm xe tải (tn) và xe khách (vn) chạy ngược chiều, lấy từ xe cùng chiều quay đầu lại, đèn pha mượn của ô tô.
        public TroChoi.LoaiXe[] ThemXeNguoc(TroChoi.LoaiXe[] ds)
        {
            var kq = new List<TroChoi.LoaiXe>(ds); var con = ds.FirstOrDefault(x => x.ten == "xc");
            foreach (var (ten, goc_, toc) in new[] { ("tn", "xt", -12f), ("vn", "xv", -14f) })
            {
                var l = ds.FirstOrDefault(x => x.ten == goc_); if (l == null || l.mauKhac == null || l.mauKhac.Length == 0 || kq.Any(x => x.ten == ten)) continue;
                var moi = new List<GameObject>();
                foreach (var m in l.mauKhac)
                {
                    var g = UnityEngine.Object.Instantiate(m, khoMau); g.name = ten + "_" + m.name;
                    foreach (Transform c in g.transform) if (c.gameObject.activeSelf && mau.ContainsKey(c.name)) QuayDau(c);
                    if (con != null && con.mau) foreach (Transform c in con.mau.transform) if (c.name == "Den") { var e = UnityEngine.Object.Instantiate(c, g.transform, false); e.name = "Den"; var p = e.localPosition; e.localPosition = new Vector3(p.x * l.nuaRong / con.nuaRong, .78f, -.02f); }
                    moi.Add(g);
                }
                kq.Add(new TroChoi.LoaiXe { ten = ten, mau = moi[0], mauKhac = moi.ToArray(), nuaRong = l.nuaRong, dai = l.dai, tocDo = toc });
            }
            return kq.ToArray();
        }
        public void ThayXe(TroChoi.LoaiXe[] ds)
        {
            foreach (var l in ds)
            {
                if (l == null || !l.mau) continue;
                foreach (var b in BangXe)
                {
                    if (b.loai != l.ten) continue;
                    var moi = new List<GameObject>();
                    foreach (string t in b.mau)
                    {
                        if (!mau.ContainsKey(t)) continue;
                        var g = UnityEngine.Object.Instantiate(l.mau, khoMau); g.name = l.ten + "_" + t;
                        float tl = b.dai / l.dai;                       // gốc của xe là đuôi xe, thân nằm từ 0 đến dai
                        foreach (Transform c in g.transform)
                        {
                            if (c.name == "Than") { c.gameObject.SetActive(false); continue; }
                            var p = c.localPosition; c.localPosition = new Vector3(p.x, p.y, p.z * tl);
                            if (c.name == "BongChan") { var k = c.localScale; c.localScale = new Vector3(k.x, k.y, k.z * tl); }
                        }
                        var m = Dung(t, g.transform); m.localPosition = new Vector3(0f, 0f, b.dai * 0.5f); moi.Add(g);
                        if (l.ten == "xc") QuayDau(m);                  // model nào đầu cũng hướng +z, xe ngược chiều thì gốc là mũi xe nên phải quay lại
                    }
                    if (moi.Count == 0) continue;
                    l.mau = moi[0]; l.mauKhac = moi.ToArray(); l.nuaRong = b.nuaRong; l.dai = b.dai;
                }
            }
        }
    }
}
