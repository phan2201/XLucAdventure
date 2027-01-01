using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

/// <summary>Nén thư mục bản chơi thành zip và ghi phienban.json: mã SHA-256 cùng vị trí từng tệp trong zip.</summary>
public static class DongGoi
{
    static string Chu(string s)
    {
        StringBuilder b = new StringBuilder("\"");
        foreach (char c in s) { if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < 32) b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c); }
        return b.Append('"').ToString();
    }

    public static int Lam(string thuMuc, string zip, string json, string ban, string mota, string tienTo)
    {
        thuMuc = Path.GetFullPath(thuMuc).TrimEnd('\\');
        if (File.Exists(zip)) File.Delete(zip);
        Dictionary<string, string> ma = new Dictionary<string, string>();
        List<string> ds = new List<string>(Directory.GetFiles(thuMuc, "*", SearchOption.AllDirectories));
        ds.Sort(StringComparer.Ordinal);
        using (ZipArchive z = ZipFile.Open(zip, ZipArchiveMode.Create))
            foreach (string f in ds)
            {
                string ten = f.Substring(thuMuc.Length + 1).Replace('\\', '/');
                if (ten.Contains("DoNotShip") || ten.StartsWith(".capnhat")) continue;
                z.CreateEntryFromFile(f, tienTo + ten, CompressionLevel.Optimal);
                using (SHA256 h = SHA256.Create()) using (FileStream s = File.OpenRead(f)) ma[ten] = BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").ToLowerInvariant();
            }
        byte[] b = File.ReadAllBytes(zip);
        int c = b.Length - 22;
        while (BitConverter.ToUInt32(b, c) != 0x06054b50) c--;
        int n = BitConverter.ToUInt16(b, c + 10), q = (int)BitConverter.ToUInt32(b, c + 16);
        StringBuilder o = new StringBuilder("{\"ban\":" + Chu(ban) + ",\"mota\":" + Chu(mota) + ",\"tep\":[");
        for (int i = 0; i < n; i++)
        {
            if (BitConverter.ToUInt32(b, q) != 0x02014b50) throw new InvalidDataException("zip lạ");
            int kieu = BitConverter.ToUInt16(b, q + 10), lt = BitConverter.ToUInt16(b, q + 28), lx = BitConverter.ToUInt16(b, q + 30), lc = BitConverter.ToUInt16(b, q + 32);
            uint nen = BitConverter.ToUInt32(b, q + 20), dai = BitConverter.ToUInt32(b, q + 24); int dau = (int)BitConverter.ToUInt32(b, q + 42);
            string ten = Encoding.UTF8.GetString(b, q + 46, lt).Substring(tienTo.Length);
            int vt = dau + 30 + BitConverter.ToUInt16(b, dau + 26) + BitConverter.ToUInt16(b, dau + 28);
            o.Append(i > 0 ? ",\n" : "\n").Append("{\"ten\":" + Chu(ten) + ",\"dai\":" + dai + ",\"sha\":\"" + ma[ten] + "\",\"vt\":" + vt + ",\"nen\":" + nen + ",\"kieu\":" + kieu + "}");
            q += 46 + lt + lx + lc;
        }
        File.WriteAllText(json, o.Append("\n]}\n").ToString(), new UTF8Encoding(false));
        return n;
    }
}