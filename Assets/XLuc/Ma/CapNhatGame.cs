using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace XLuc
{
    /// <summary>
    /// Tự cập nhật từ trang phát hành trên GitHub. Hỏi phienban.json, so mã SHA-256 từng tệp với bản đang có,
    /// chỉ tải đúng những tệp khác (cắt từng đoạn trong gói zip), kiểm lại mã rồi nhờ CapNhat.exe thay tệp sau khi game tắt.
    /// Không có mạng hay có lỗi thì game vẫn chơi bình thường.
    /// </summary>
    public class CapNhatGame
    {
        public const string Kho = "phan2201/XLucAdventure";                     // chủ/tên kho trên GitHub
        public const string TenGoi = "XLuc-Adventure.zip";
        const string ThuMucTam = ".capnhat", TrinhThay = "CapNhat.exe";

        public enum TrangThai { Khong, CoMoi, DangTai, SanSang, Loi }

        [Serializable] class Tep { public string ten, sha; public long dai, vt, nen; public int kieu; }
        [Serializable] class PhienBan { public string ban, mota; public Tep[] tep; }

        volatile TrangThai tt = TrangThai.Khong;
        volatile string loi;
        PhienBan moi;
        List<Tep> can;
        long tongTai, daTai;
        readonly string goc, tam, diaChi;

        public TrangThai TT => tt;
        public string BanMoi => moi?.ban;
        public string Loi => loi;
        public float MB => tongTai / 1048576f;
        public float TienDo => tongTai > 0 ? Mathf.Clamp01(Interlocked.Read(ref daTai) / (float)tongTai) : 0;

        public CapNhatGame()
        {
            goc = Path.GetDirectoryName(Path.GetFullPath(Application.dataPath));
            tam = Path.Combine(goc, ThuMucTam);
            diaChi = "https://github.com/" + Kho + "/releases";
#if XLUC_THU
            string thu = Environment.GetEnvironmentVariable("XLUC_KHO");
            if (!string.IsNullOrEmpty(thu)) diaChi = thu;
#endif
        }

        static bool ChayDuoc => !Application.isEditor && Application.platform == RuntimePlatform.WindowsPlayer && !Application.isBatchMode;

        /// <summary>Gọi một lần lúc mở game.</summary>
        public void Hoi()
        {
            if (!ChayDuoc || !File.Exists(Path.Combine(goc, TrinhThay))) return;
            // lần trước đang thay tệp dở dang (cúp điện...) thì làm cho xong
            if (File.Exists(Path.Combine(tam, "san-sang"))) { tt = TrangThai.SanSang; return; }
            string dangCo = Application.version;
            Task.Run(() =>
            {
                try
                {
                    Don();
                    PhienBan p = JsonUtility.FromJson<PhienBan>(System.Text.Encoding.UTF8.GetString(Lay(diaChi + "/latest/download/phienban.json", 0, -1, 4 << 20)));
                    if (p?.tep == null || !Version.TryParse(p.ban, out Version vm) || !Version.TryParse(dangCo, out Version vc) || vm <= vc) return;
                    List<Tep> c = new List<Tep>();
                    long t = 0;
                    foreach (Tep f in p.tep)
                    {
                        string dich = DuongDan(goc, f.ten);
                        if (File.Exists(dich) && new FileInfo(dich).Length == f.dai && Ma(dich) == f.sha) continue;
                        c.Add(f); t += f.nen;
                    }
                    if (c.Count == 0) return;
                    moi = p; can = c; tongTai = t;
                    tt = TrangThai.CoMoi;
                }
                catch (Exception e) { loi = e.Message; }          // không mạng, GitHub nghẽn: im lặng, lần sau hỏi lại
            });
        }

        /// <summary>Người chơi bấm nút thì mới tải.</summary>
        public void Tai()
        {
            if (tt != TrangThai.CoMoi && tt != TrangThai.Loi || can == null) return;
            tt = TrangThai.DangTai;
            Interlocked.Exchange(ref daTai, 0);
            Task.Run(() =>
            {
                try
                {
                    string kho = Path.Combine(tam, "moi");
                    if (Directory.Exists(tam)) Directory.Delete(tam, true);
                    Directory.CreateDirectory(kho);
                    string goi = diaChi + "/download/v" + moi.ban + "/" + TenGoi;
                    can.Sort((a, b) => a.vt.CompareTo(b.vt));
                    for (int i = 0; i < can.Count;)
                    {
                        // gom các tệp nằm sát nhau trong gói để đỡ phải hỏi nhiều lần
                        int j = i + 1;
                        long dau = can[i].vt, cuoi = dau + can[i].nen;
                        while (j < can.Count && can[j].vt - cuoi < 65536 && can[j].vt + can[j].nen - dau < 16 << 20) { cuoi = can[j].vt + can[j].nen; j++; }
                        byte[] b = LayBen(goi, dau, cuoi - dau);
                        for (; i < j; i++) Bung(b, can[i].vt - dau, can[i], DuongDan(kho, can[i].ten));
                    }
                    File.WriteAllText(Path.Combine(tam, "san-sang"), moi.ban);
                    tt = TrangThai.SanSang;
                }
                catch (Exception e)
                {
                    loi = e is UnauthorizedAccessException ? "Không ghi được vào thư mục game" : e.Message;
                    tt = TrangThai.Loi;
                }
            });
        }

        /// <summary>Giao cho CapNhat.exe chờ game tắt, thay tệp rồi mở lại game.</summary>
        public void Cai()
        {
            if (tt != TrangThai.SanSang) return;
            try
            {
                string moiHon = Path.Combine(tam, "moi", TrinhThay), chay = Path.Combine(tam, TrinhThay);
                if (!File.Exists(chay)) File.Copy(File.Exists(moiHon) ? moiHon : Path.Combine(goc, TrinhThay), chay, true);
                Process toi = Process.GetCurrentProcess();
                Process.Start(new ProcessStartInfo(chay, $"{toi.Id} \"{goc}\" \"{Path.GetFileName(toi.MainModule.FileName)}\"") { UseShellExecute = false, WorkingDirectory = goc });
                Application.Quit();
            }
            catch (Exception e) { loi = e.Message; tt = TrangThai.Loi; }
        }

        void Don()
        {
            for (int i = 0; i < 5 && Directory.Exists(tam); i++)
                try { Directory.Delete(tam, true); } catch { Thread.Sleep(700); }      // CapNhat.exe vừa mở mình có khi chưa kịp tắt
        }

        static string DuongDan(string thuMuc, string ten)
        {
            if (string.IsNullOrEmpty(ten) || ten.Contains("..") || ten.Contains(":") || ten.Contains("\\") || ten.StartsWith("/") || ten.StartsWith(ThuMucTam)) throw new InvalidDataException("Tên tệp lạ: " + ten);
            return Path.Combine(thuMuc, ten.Replace('/', Path.DirectorySeparatorChar));
        }

        static string Hex(byte[] h) => BitConverter.ToString(h).Replace("-", "").ToLowerInvariant();

        static string Ma(string f)
        {
            using (SHA256 m = SHA256.Create())
            using (FileStream s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) return Hex(m.ComputeHash(s));
        }

        static void Bung(byte[] b, long vt, Tep f, string ra)
        {
            byte[] d = new byte[f.dai];
            using (MemoryStream m = new MemoryStream(b, (int)vt, (int)f.nen, false))
            using (Stream z = f.kieu == 8 ? new DeflateStream(m, CompressionMode.Decompress) : (Stream)m)
            {
                int n = 0, k;
                while (n < d.Length && (k = z.Read(d, n, d.Length - n)) > 0) n += k;
                if (n != d.Length) throw new InvalidDataException("Thiếu dữ liệu: " + f.ten);
            }
            using (SHA256 h = SHA256.Create()) if (Hex(h.ComputeHash(d)) != f.sha) throw new InvalidDataException("Sai mã kiểm: " + f.ten);
            Directory.CreateDirectory(Path.GetDirectoryName(ra));
            File.WriteAllBytes(ra, d);
        }

        byte[] LayBen(string url, long tu, long dai)
        {
            for (int lan = 0; ; lan++)
            {
                long truoc = Interlocked.Read(ref daTai);
                try { return Lay(url, tu, dai, dai); }
                catch (Exception) when (lan < 3) { Interlocked.Exchange(ref daTai, truoc); Thread.Sleep(1500 << lan); }
            }
        }

        /// <summary>Tải một đoạn; dai = -1 là cả tệp.</summary>
        byte[] Lay(string url, long tu, long dai, long toiDa)
        {
            HttpWebRequest r = (HttpWebRequest)WebRequest.Create(url);
            r.UserAgent = "XLucAdventure";
            r.Timeout = 15000; r.ReadWriteTimeout = 20000;
            if (dai > 0) r.AddRange(tu, tu + dai - 1);
            using (HttpWebResponse p = (HttpWebResponse)r.GetResponse())
            using (Stream s = p.GetResponseStream())
            {
                byte[] d = new byte[65536];
                int k;
                if (dai > 0 && p.StatusCode != HttpStatusCode.PartialContent)
                    for (long bo = tu; bo > 0; bo -= k) if ((k = s.Read(d, 0, (int)Math.Min(d.Length, bo))) <= 0) throw new EndOfStreamException();
                using (MemoryStream m = new MemoryStream(dai > 0 ? (int)dai : 65536))
                {
                    while ((dai < 0 || m.Length < dai) && (k = s.Read(d, 0, dai < 0 ? d.Length : (int)Math.Min(d.Length, dai - m.Length))) > 0)
                    {
                        m.Write(d, 0, k);
                        if (m.Length > toiDa) throw new InvalidDataException("Tệp quá lớn");
                        if (dai > 0) Interlocked.Add(ref daTai, k);
                    }
                    if (dai > 0 && m.Length != dai) throw new EndOfStreamException("Đứt mạng giữa chừng");
                    return m.ToArray();
                }
            }
        }
    }
}
