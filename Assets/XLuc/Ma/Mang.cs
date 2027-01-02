using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace XLuc
{
    /// <summary>
    /// Đường dây nối các máy chơi chung: UDP, một máy mở phòng, tối đa 3 máy vào. Không qua máy chủ nào ở ngoài.
    /// Hai kiểu gửi: trạng thái (mất gói thì thôi, gói sau bù) và tin (gửi lại tới khi bên kia báo đã nhận, đúng thứ tự).
    /// Gói tới từ mạng thì coi như không tin được: đọc hụt hay sai khoá là bỏ.
    /// </summary>
    public class Mang : IDisposable
    {
        public static int Cong = 47720;
        public const int ToiDa = 4, DaiTen = 14;
        const byte GiaoThuc = 1;
        const double HetCho = 8;
        enum Goi : byte { Tim, Co, Xin, Nhan, Tu, TrangThai, Tin, Da, Do, Dap, Thoi }

        internal class Cho { public ushort so; public byte[] d; public double gui; }
        public class Ban
        {
            public int id; public string ten = ""; public float tre;      // tre: độ trễ đi về, giây
            internal IPEndPoint ep; internal uint khoa, ma; internal double nghe; internal ushort guiSo, nhanSo;
            internal readonly List<Cho> cho = new List<Cho>();
            internal readonly Dictionary<ushort, byte[]> som = new Dictionary<ushort, byte[]>();
        }

        public readonly bool LaChu;
        public int ToiLa { get; private set; }
        /// <summary>Chủ phòng: các máy đã vào. Máy khách: chỉ có chủ phòng, số 0.</summary>
        public readonly List<Ban> ban = new List<Ban>();
        public bool DaVao { get; private set; }
        public bool DangChay;                       // ván đang chạy thì không nhận thêm người
        public long Nhan { get; private set; }
        public long Gui { get; private set; }

        public Action<int, BinaryReader> KhiTrangThai, KhiTin;
        public Action<Ban> KhiVao, KhiRoi;
        public Action KhiDuocNhan;
        public Action<string> KhiMat;               // mất phòng, kèm lý do để hiện lên màn hình

        readonly Socket day;
        readonly byte[] hop = new byte[2048];
        readonly MemoryStream ms = new MemoryStream(2048);
        readonly BinaryWriter w;
        readonly string tenToi;
        readonly uint maXin;
        readonly double batDau;
        double henXin, henDo, lech; bool coLech, dong;
        readonly List<(double tre, double lech)> mau = new List<(double, double)>();

        /// <summary>Thử trên một máy: chỉ nghe trong máy, giả trễ và rớt gói. Bản chơi thật luôn để trống.</summary>
        public static bool ChiMayNay; public static float TreThu, RungThu, RotThu;
        readonly List<(double luc, byte[] d, IPEndPoint tu)> hoan = new List<(double, byte[], IPEndPoint)>();

        public static double Luc => Time.realtimeSinceStartupAsDouble;
        /// <summary>Giờ của máy chủ phòng, máy nào cũng đọc ra gần như nhau.</summary>
        public double Gio => Luc + lech;
        public bool DaChinhGio => LaChu || coLech;

        /// <summary>Mở phòng.</summary>
        public Mang(string ten)
        {
            LaChu = DaVao = true; tenToi = LamSach(ten, DaiTen); w = new BinaryWriter(ms); batDau = Luc;
            day = TaoDay(); day.Bind(new IPEndPoint(ChiMayNay ? IPAddress.Loopback : IPAddress.Any, Cong));
        }

        /// <summary>Xin vào phòng ở địa chỉ này.</summary>
        public Mang(IPEndPoint cho, string ten)
        {
            tenToi = LamSach(ten, DaiTen); w = new BinaryWriter(ms); batDau = Luc;
            maXin = (uint)Guid.NewGuid().GetHashCode();
            day = TaoDay(); day.Bind(new IPEndPoint(ChiMayNay ? IPAddress.Loopback : IPAddress.Any, 0));
            ban.Add(new Ban { id = 0, ep = cho, nghe = batDau });
        }

        internal static Socket TaoDay()
        {
            Socket s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false, EnableBroadcast = true };
            try { s.ReceiveBufferSize = s.SendBufferSize = 1 << 18; } catch { }
            try { s.IOControl(-1744830452, new byte[] { 0, 0, 0, 0 }, null); } catch { }      // máy bên kia tắt ngang thì Windows đừng quăng lỗi vào đây
            return s;
        }

        // ---------- gói ----------
        BinaryWriter Mo(Goi g, uint khoa) { ms.SetLength(0); w.Write((byte)88); w.Write((byte)76); w.Write(GiaoThuc); w.Write((byte)g); w.Write(khoa); return w; }
        void Day(IPEndPoint ep)
        {
            w.Flush(); Gui += ms.Length;
            try { day.SendTo(ms.GetBuffer(), 0, (int)ms.Length, SocketFlags.None, ep); } catch (SocketException) { } catch (ObjectDisposedException) { }
        }

        public static string LamSach(string s, int dai)
        {
            StringBuilder b = new StringBuilder();
            foreach (char c in s ?? "") if (!char.IsControl(c) && !char.IsSurrogate(c) && c != (char)60 && c != (char)62 && c != (char)92) b.Append(c);
            string r = b.ToString().Trim(); return r.Length > dai ? r.Substring(0, dai).Trim() : r;
        }
        public static void GhiChu(BinaryWriter w, string s) { byte[] b = Encoding.UTF8.GetBytes(s ?? ""); int n = Mathf.Min(b.Length, 255); w.Write((byte)n); w.Write(b, 0, n); }
        public static string DocChu(BinaryReader r, int dai)
        {
            int n = r.ReadByte(); byte[] b = r.ReadBytes(n); if (b.Length < n) throw new EndOfStreamException();
            return LamSach(Encoding.UTF8.GetString(b), dai);
        }
        /// <summary>Số thực đọc từ mạng: hỏng hoặc quá cỡ thì coi là gói hỏng.</summary>
        public static float DocSo(BinaryReader r, float tran)
        {
            float f = r.ReadSingle(); if (float.IsNaN(f) || float.IsInfinity(f) || Mathf.Abs(f) > tran) throw new InvalidDataException(); return f;
        }

        // ---------- gửi ----------
        /// <summary>Trạng thái: gửi một lần. Khi viết xong thì gọi GuiTrangThai.</summary>
        public BinaryWriter MoTrangThai(Ban b) => Mo(Goi.TrangThai, b.khoa);
        public void GuiTrangThai(Ban b) => Day(b.ep);

        public void Tin(Ban b, byte[] d)
        {
            Cho c = new Cho { so = b.guiSo++, d = d, gui = Luc }; b.cho.Add(c); GuiTin(b, c);
        }
        public void TinHet(byte[] d, int tru = -1) { foreach (Ban b in ban) if (b.id != tru) Tin(b, d); }
        void GuiTin(Ban b, Cho c) { Mo(Goi.Tin, b.khoa); w.Write(c.so); w.Write(c.d); Day(b.ep); }

        // ---------- mỗi khung hình ----------
        public void Buoc()
        {
            if (dong) return;
            double t = Luc;
            NhanHet(t);
            if (dong) return;
            if (!DaVao)
            {
                if (t - batDau > 6) { Mat("Không thấy phòng ở địa chỉ này. Coi lại địa chỉ, hai máy phải chung một mạng Radmin VPN và chủ phòng phải cho game qua tường lửa Windows."); return; }
                if (t > henXin) { henXin = t + .4; Mo(Goi.Xin, 0); w.Write(maXin); GhiChu(w, Application.version); GhiChu(w, tenToi); Day(ban[0].ep); }
                return;
            }
            for (int i = ban.Count - 1; i >= 0 && !dong; i--)
            {
                Ban b = ban[i];
                foreach (Cho c in b.cho) if (t - c.gui > Math.Max(.12, b.tre * 1.5)) { c.gui = t; GuiTin(b, c); }
                if (t - b.nghe <= HetCho) continue;
                if (LaChu) Bo(b); else Mat("Mất liên lạc với chủ phòng.");
            }
            if (!dong && !LaChu && t > henDo) { henDo = t + (mau.Count < 8 ? .12 : .7); Mo(Goi.Do, ban[0].khoa); w.Write(t); w.Write(ban[0].tre); Day(ban[0].ep); }
        }

        void Bo(Ban b) { if (!ban.Remove(b)) return; KhiRoi?.Invoke(b); }
        void Mat(string vi) { if (dong) return; Dispose(); KhiMat?.Invoke(vi); }

        void NhanHet(double t)
        {
            EndPoint tu = new IPEndPoint(IPAddress.Any, 0);
            for (int i = 0; i < 600 && !dong; i++)
            {
                int n;
                try { if (day.Available <= 0) break; n = day.ReceiveFrom(hop, ref tu); }
                catch (SocketException e) when (e.SocketErrorCode == SocketError.WouldBlock) { break; }
                catch (SocketException) { continue; }
                catch (ObjectDisposedException) { return; }
                Nhan += n;
                if (TreThu > 0 || RotThu > 0)
                {
                    if (UnityEngine.Random.value < RotThu) continue;
                    byte[] d = new byte[n]; Buffer.BlockCopy(hop, 0, d, 0, n); hoan.Add((t + TreThu + UnityEngine.Random.value * RungThu, d, (IPEndPoint)tu)); continue;
                }
                Xu(hop, n, (IPEndPoint)tu, t);
            }
            for (int i = 0; i < hoan.Count && !dong; i++) if (hoan[i].luc <= t) { var h = hoan[i]; hoan.RemoveAt(i--); Xu(h.d, h.d.Length, h.tu, t); }
        }

        void Xu(byte[] d, int n, IPEndPoint tu, double t)
        {
            if (n < 8 || d[0] != 88 || d[1] != 76) return;
            Goi g = (Goi)d[3];
            bool khacBan = d[2] != GiaoThuc;
            if (khacBan && g != Goi.Xin) return;
            using BinaryReader r = new BinaryReader(new MemoryStream(d, 4, n - 4, false));
            try
            {
                uint khoa = r.ReadUInt32();
                if (LaChu && g == Goi.Tim) { Mo(Goi.Co, 0); GhiChu(w, tenToi); w.Write((byte)(ban.Count + 1)); w.Write(DangChay); GhiChu(w, Application.version); Day(tu); return; }
                if (LaChu && g == Goi.Xin) { XetXin(r, tu, t, khacBan); return; }
                if (!LaChu && !DaVao)
                {
                    if (!tu.Equals(ban[0].ep) || g != Goi.Nhan && g != Goi.Tu || r.ReadUInt32() != maXin) return;
                    if (g == Goi.Tu) { int ly = r.ReadByte(); string bn = DocChu(r, 12); Mat(ly == 1 ? "Phòng đủ người rồi." : ly == 2 ? "Phòng đang chạy dở, đợi ván sau rồi vào." : $"Phòng chơi bản {bn}, máy này bản {Application.version}. Cập nhật cho giống nhau rồi vào lại."); return; }
                    int id = r.ReadByte(); if (id < 1 || id >= ToiDa) return;
                    ToiLa = id; ban[0].khoa = r.ReadUInt32(); ban[0].nghe = t; DaVao = true; KhiDuocNhan?.Invoke(); return;
                }
                Ban b = null;
                foreach (Ban q in ban) if (q.khoa == khoa && q.ep.Equals(tu)) { b = q; break; }
                if (b == null) return;
                b.nghe = t;
                switch (g)
                {
                    case Goi.TrangThai: KhiTrangThai?.Invoke(b.id, r); break;
                    case Goi.Da: { ushort so = r.ReadUInt16(); b.cho.RemoveAll(c => c.so == so); break; }
                    case Goi.Tin:
                    {
                        ushort so = r.ReadUInt16(); Mo(Goi.Da, b.khoa); w.Write(so); Day(b.ep);
                        ushort cach = (ushort)(so - b.nhanSo); if (cach >= 1024 || b.som.ContainsKey(so)) break;      // đã nhận rồi
                        b.som[so] = r.ReadBytes(n);
                        while (!dong && b.som.TryGetValue(b.nhanSo, out byte[] x))
                        {
                            b.som.Remove(b.nhanSo); b.nhanSo++;
                            using BinaryReader rr = new BinaryReader(new MemoryStream(x, false));
                            try { KhiTin?.Invoke(b.id, rr); } catch (EndOfStreamException) { } catch (InvalidDataException) { }
                        }
                        break;
                    }
                    case Goi.Do: if (LaChu) { double tc = r.ReadDouble(); b.tre = Mathf.Clamp(r.ReadSingle(), 0, 9); Mo(Goi.Dap, b.khoa); w.Write(tc); w.Write(t); Day(b.ep); } break;
                    case Goi.Dap: if (!LaChu) ChinhGio(t, r.ReadDouble(), r.ReadDouble()); break;
                    case Goi.Thoi: if (LaChu) Bo(b); else Mat("Chủ phòng đã đóng phòng."); break;
                }
            }
            catch (EndOfStreamException) { }
            catch (InvalidDataException) { }
            catch (Exception e) { Debug.LogException(e); }
        }

        void XetXin(BinaryReader r, IPEndPoint tu, double t, bool khacBan)
        {
            uint ma = r.ReadUInt32(); string bn = DocChu(r, 12), ten = DocChu(r, DaiTen);
            Ban b = ban.Find(q => q.ep.Equals(tu) && q.ma == ma);
            int ly = b != null ? 0 : khacBan || bn != Application.version ? 3 : ban.Count >= ToiDa - 1 ? 1 : DangChay ? 2 : 0;
            if (ly > 0) { Mo(Goi.Tu, 0); w.Write(ma); w.Write((byte)ly); GhiChu(w, Application.version); Day(tu); return; }
            bool moi = b == null;
            if (moi)
            {
                int id = 1; while (ban.Exists(q => q.id == id)) id++;
                b = new Ban { id = id, ep = tu, ma = ma, ten = ten.Length > 0 ? ten : "Xế " + (id + 1), khoa = (uint)Guid.NewGuid().GetHashCode() | 1u, nghe = t };
                ban.Add(b);
            }
            Mo(Goi.Nhan, 0); w.Write(ma); w.Write((byte)b.id); w.Write(b.khoa); Day(tu);
            if (moi) KhiVao?.Invoke(b);
        }

        /// <summary>So giờ với chủ phòng: lấy lần hỏi đáp nhanh nhất gần đây, chỉnh từ từ cho khỏi giật.</summary>
        void ChinhGio(double t, double hoi, double gioChu)
        {
            double di = t - hoi; if (di < 0 || di > 5 || double.IsNaN(gioChu) || double.IsInfinity(gioChu)) return;
            ban[0].tre = ban[0].tre <= 0 ? (float)di : Mathf.Lerp(ban[0].tre, (float)di, .25f);
            mau.Add((di, gioChu + di * .5 - t)); if (mau.Count > 14) mau.RemoveAt(0);
            var tot = mau[0]; foreach (var m in mau) if (m.tre < tot.tre) tot = m;
            lech = !coLech || Math.Abs(tot.lech - lech) > .25 ? tot.lech : lech + (tot.lech - lech) * .2; coLech = mau.Count >= 3;
        }

        public void Dispose()
        {
            if (dong) return;
            if (DaVao) foreach (Ban b in ban) for (int i = 0; i < 3; i++) { Mo(Goi.Thoi, b.khoa); Day(b.ep); }
            dong = true; try { day.Close(); } catch { }
        }

        // ---------- địa chỉ máy này và tìm phòng ----------
        /// <summary>Địa chỉ của máy trong các mạng đang nối, Radmin VPN (26.x) đứng đầu. Dò ở luồng phụ vì có máy dò lâu.</summary>
        public static volatile List<(IPAddress ip, IPAddress loa)> DiaChi = new List<(IPAddress, IPAddress)>();
        static Task dangDo;
        public static void DoDiaChi()
        {
            if (dangDo != null && !dangDo.IsCompleted) return;
            dangDo = Task.Run(() =>
            {
                var ds = new List<(IPAddress, IPAddress)>();
                try
                {
                    foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
                    {
                        if (n.OperationalStatus == OperationalStatus.Down || n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                        foreach (UnicastIPAddressInformation u in n.GetIPProperties().UnicastAddresses)
                        {
                            if (u.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                            byte[] a = u.Address.GetAddressBytes(), m = null; if (a[0] == 127 || a[0] == 169 && a[1] == 254) continue;
                            try { m = u.IPv4Mask?.GetAddressBytes(); } catch { }
                            if (m == null || m[0] == 0) m = a[0] == 26 ? new byte[] { 255, 0, 0, 0 } : new byte[] { 255, 255, 255, 0 };
                            byte[] l = new byte[4]; for (int i = 0; i < 4; i++) l[i] = (byte)(a[i] | ~m[i]);
                            ds.Add((u.Address, new IPAddress(l)));
                        }
                    }
                }
                catch (Exception) { }
                ds.Sort((x, y) => (y.Item1.GetAddressBytes()[0] == 26).CompareTo(x.Item1.GetAddressBytes()[0] == 26));
                DiaChi = ds;
            });
        }

        /// <summary>Hỏi khắp mạng chung xem ai đang mở phòng.</summary>
        public class TimPhong : IDisposable
        {
            public class Phong { public IPEndPoint ep; public string ten, ban; public int so; public bool dangChay; public double luc; }
            public readonly List<Phong> phong = new List<Phong>();
            readonly Socket s = TaoDay(); readonly byte[] hop = new byte[512]; double hen;
            public TimPhong() { s.Bind(new IPEndPoint(ChiMayNay ? IPAddress.Loopback : IPAddress.Any, 0)); }
            public void Buoc()
            {
                double t = Luc;
                if (t > hen)
                {
                    hen = t + 1.3; DoDiaChi(); byte[] h = { 88, 76, GiaoThuc, (byte)Goi.Tim, 0, 0, 0, 0 };
                    void Hoi(IPAddress a) { try { s.SendTo(h, new IPEndPoint(a, Cong)); } catch (SocketException) { } }
                    Hoi(IPAddress.Loopback);
                    if (!ChiMayNay) { Hoi(IPAddress.Broadcast); foreach (var (_, loa) in DiaChi) Hoi(loa); }
                }
                EndPoint tu = new IPEndPoint(IPAddress.Any, 0);
                for (int i = 0; i < 40; i++)
                {
                    int n;
                    try { if (s.Available <= 0) break; n = s.ReceiveFrom(hop, ref tu); } catch (SocketException) { continue; }
                    if (n < 8 || hop[0] != 88 || hop[1] != 76 || hop[2] != GiaoThuc || hop[3] != (byte)Goi.Co) continue;
                    try
                    {
                        using BinaryReader r = new BinaryReader(new MemoryStream(hop, 8, n - 8, false)); IPEndPoint ep = (IPEndPoint)tu;
                        string ten = DocChu(r, DaiTen); int so = Mathf.Clamp(r.ReadByte(), 1, ToiDa); bool ch = r.ReadBoolean(); string bn = DocChu(r, 12);
                        // một phòng trả lời qua nhiều mạng thì chỉ hiện một dòng
                        Phong p = phong.Find(q => q.ep.Equals(ep)) ?? phong.Find(q => q.ten == ten && IPAddress.IsLoopback(q.ep.Address) != IPAddress.IsLoopback(ep.Address));
                        if (p == null) { if (phong.Count >= 8) continue; phong.Add(p = new Phong { ep = new IPEndPoint(ep.Address, ep.Port) }); }
                        p.ten = ten; p.so = so; p.dangChay = ch; p.ban = bn; p.luc = t;
                    }
                    catch (EndOfStreamException) { }
                }
                phong.RemoveAll(p => t - p.luc > 4);
            }
            public void Dispose() { try { s.Close(); } catch { } }
        }
    }
}
