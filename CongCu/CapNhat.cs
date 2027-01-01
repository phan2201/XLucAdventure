using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;

/// <summary>
/// Chương trình nhỏ đi kèm game: chờ game tắt, đưa các tệp mới trong .capnhat\moi vào chỗ, rồi mở lại game.
/// Hỏng giữa chừng thì trả lại tệp cũ. Dùng: CapNhat.exe [mã tiến trình] [thư mục game] [tên exe]
/// </summary>
static class CapNhat
{
    [STAThread]
    static int Main(string[] a)
    {
        int ma;
        if (a.Length < 3 || !int.TryParse(a[0], out ma)) { MessageBox.Show("Mở XLucAdventure.exe để chơi. Tệp này chỉ dùng khi game tự cập nhật.", "XLuc Adventure"); return 2; }
        string goc = Path.GetFullPath(a[1]), tam = Path.Combine(goc, ".capnhat"), moi = Path.Combine(tam, "moi"), cu = Path.Combine(tam, "cu"), co = Path.Combine(tam, "san-sang");
        string exe = Path.Combine(goc, Path.GetFileName(a[2]));
        List<string> daThay = new List<string>();
        try
        {
            try { if (!Process.GetProcessById(ma).WaitForExit(30000)) throw new IOException("Game chưa tắt hẳn."); } catch (ArgumentException) { }
            if (!File.Exists(co)) throw new IOException("Chưa có bản tải xong.");
            foreach (string f in Directory.GetFiles(moi, "*", SearchOption.AllDirectories))
            {
                string ten = f.Substring(moi.Length + 1), dich = Path.Combine(goc, ten), luu = Path.Combine(cu, ten);
                Directory.CreateDirectory(Path.GetDirectoryName(dich)); Directory.CreateDirectory(Path.GetDirectoryName(luu));
                // lần trước dở dang thì bản lưu đã có sẵn, giữ bản lưu đầu tiên
                if (File.Exists(dich)) { if (File.Exists(luu)) Thu(delegate { File.Delete(dich); }); else Thu(delegate { File.Move(dich, luu); }); }
                daThay.Add(ten);
                Thu(delegate { File.Move(f, dich); });
            }
            File.Delete(co);
        }
        catch (Exception e)
        {
            foreach (string ten in daThay)
                try
                {
                    string dich = Path.Combine(goc, ten), luu = Path.Combine(cu, ten);
                    if (!File.Exists(luu)) continue;
                    if (File.Exists(dich)) File.Delete(dich);
                    File.Move(luu, dich);
                }
                catch { }
            try { File.Delete(co); } catch { }
            MessageBox.Show("Cập nhật chưa được, game giữ bản cũ.\n\n" + e.Message, "XLuc Adventure", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        try { Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = goc, UseShellExecute = false }); return 0; }
        catch { return 1; }
    }

    // phần mềm diệt virus hay giữ tệp mới trong chốc lát, nên thử lại vài lần
    static void Thu(Action v)
    {
        for (int i = 0; ; i++)
            try { v(); return; }
            catch (Exception) { if (i >= 20) throw; Thread.Sleep(250); }
    }
}