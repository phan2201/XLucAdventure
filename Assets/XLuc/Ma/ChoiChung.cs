using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using UnityEngine;
using Random = UnityEngine.Random;

namespace XLuc
{
    /// <summary>
    /// Chơi chung 2 tới 4 người. Chủ phòng cho xe cộ, chó, báo thủ chạy quanh mọi người rồi gửi cho các máy kia; máy khách chỉ đặt xe theo đó.
    /// Đồ nằm yên (ổ gà, cát, cà phê, chốt công an) sinh từ một con số gốc chung nên khỏi gửi. Máy nào tự tính va chạm, té, công an của người máy đó.
    /// Mọi máy đọc chung một đồng hồ (GioVan) nên đèn đỏ và chỗ xe chạy khớp nhau. Người đi bộ trên hè thì mỗi máy tự bày.
    /// </summary>
    public partial class TroChoi
    {
        // ---------- phòng ----------
        Mang mang; Mang.TimPhong tim;
        bool vanChung, moBang, vanHet;
        byte vanSo; double vanBatDau; int hatVan; float hanVan, tuVan; KieuTroi troiVan = KieuTroi.Nang;
        double henGui, henBaoPhong, henDoiTroiChung; int nhipGui;

        public bool Chung => vanChung;
        public bool CoPhong => mang != null;
        public bool LaChuPhong => mang != null && mang.LaChu;
        public bool VanHet => vanHet;
        bool LaKhach => vanChung && !mang.LaChu;
        /// <summary>Giờ của ván, giây, máy nào cũng như nhau. Âm là còn đang đếm ngược.</summary>
        float GioVan => mang == null ? 0 : (float)(mang.Gio - vanBatDau);
        float GioXe => vanChung ? GioVan : T;

        /// <summary>Một người trong phòng, và kết quả của người đó trong ván.</summary>
        public class NguoiChoi { public int id, kq, nga; public string ten = ""; public float gio, tre; }
        public const int DangChayKQ = 0, ToiNoi = 1, TreGio = 3, RoiKQ = 4;
        public readonly List<NguoiChoi> phong = new List<NguoiChoi>();
        public static readonly Color[] MauBan = { new Color(1f, .36f, .22f), new Color(.25f, .62f, 1f), new Color(.32f, .86f, .38f), new Color(1f, .55f, .88f) };
        public int ToiLa => mang?.ToiLa ?? 0;
        NguoiChoi Nguoi(int id) => phong.Find(p => p.id == id);

        enum Thu : byte { Coi = 1, Dung, Xong, Phong, Bat, Keu, Troi, KetQua, BanCoi, VePhong }
        static readonly string[] TiengGui = { "coi", "sua", "vang", "rit" };

        static byte[] Viet(Thu k, Action<BinaryWriter> f)
        {
            using MemoryStream m = new MemoryStream(); using BinaryWriter w = new BinaryWriter(m);
            w.Write((byte)k); f?.Invoke(w); w.Flush(); return m.ToArray();
        }

        static string tenThu;
        public static string TenLuu
        {
            get => tenThu ?? PlayerPrefs.GetString("ten", "");
            set => PlayerPrefs.SetString("ten", Mang.LamSach(value, Mang.DaiTen));
        }

        public void MoPhong()
        {
            NgungTim(); DongMang();
            try { mang = new Mang(TenLuu.Length > 0 ? TenLuu : "Chủ phòng"); }
            catch (SocketException) { mang = null; manHinh.LoiPhong("Chưa mở phòng được: máy này đang mở sẵn một phòng, hoặc cổng " + Mang.Cong + " đang bận."); return; }
            GanMang(); phong.Clear(); phong.Add(new NguoiChoi { id = 0, ten = TenLuu.Length > 0 ? TenLuu : "Chủ phòng" });
            Mang.DoDiaChi(); manHinh.MoPhongCho();
        }

        /// <summary>Vào phòng theo địa chỉ gõ tay. Trả về lời nhắc nếu gõ sai.</summary>
        public string VaoPhong(string diaChi)
        {
            string a = (diaChi ?? "").Trim(); int c = a.IndexOf((char)58); if (c > 0) a = a.Substring(0, c);
            if (a.Split((char)46).Length != 4 || !IPAddress.TryParse(a, out IPAddress ip) || ip.AddressFamily != AddressFamily.InterNetwork) return "Địa chỉ gồm 4 số, ví dụ 26.12.34.56. Chủ phòng thấy địa chỉ này trong phòng chờ.";
            VaoPhong(new IPEndPoint(ip, Mang.Cong)); return null;
        }

        public void VaoPhong(IPEndPoint ep)
        {
            NgungTim(); DongMang();
            try { mang = new Mang(ep, TenLuu); }
            catch (SocketException e) { mang = null; manHinh.LoiPhong("Chưa vào phòng được: " + e.SocketErrorCode); return; }
            GanMang(); phong.Clear(); manHinh.MoDangVao();
        }

        void GanMang()
        {
            Application.runInBackground = true;
            mang.KhiTrangThai = NhanTrangThai; mang.KhiTin = NhanTin;
            mang.KhiDuocNhan = () => manHinh.MoPhongCho();
            mang.KhiVao = b => { phong.Add(new NguoiChoi { id = b.id, ten = b.ten }); BaoPhong(); };
            mang.KhiRoi = b =>
            {
                NguoiChoi p = Nguoi(b.id); if (p == null) return;
                if (vanChung) { if (p.kq == DangChayKQ) { p.kq = RoiKQ; p.gio = GioVan; } TinKetQua(); }
                else { phong.Remove(p); BaoPhong(); }
            };
            mang.KhiMat = ly => { mang = null; Application.runInBackground = DangThu; if (vanChung) DongVan(); manHinh.VeTimPhong(ly); };
        }

        public void RoiPhong()
        {
            DongMang(); if (vanChung) DongVan(); else VeDau();
        }
        void DongMang() { if (mang == null) return; mang.KhiMat = null; mang.Dispose(); mang = null; Application.runInBackground = DangThu; }
        void DonMang() { DongMang(); NgungTim(); Phim.Khoa = false; }
        void OnApplicationQuit() => DongMang();

        public void BatTim() { if (tim == null) try { tim = new Mang.TimPhong(); } catch (SocketException) { } }
        public void NgungTim() { tim?.Dispose(); tim = null; }
        public IReadOnlyList<Mang.TimPhong.Phong> PhongThay => tim?.phong;

        /// <summary>Chủ phòng báo danh sách người và cài đặt cho cả phòng.</summary>
        void BaoPhong()
        {
            if (!LaChuPhong) return;
            foreach (Mang.Ban b in mang.ban) { NguoiChoi p = Nguoi(b.id); if (p != null) p.tre = b.tre; }
            mang.TinHet(Viet(Thu.Phong, w =>
            {
                w.Write((byte)DoKho); w.Write((byte)Troi); w.Write((byte)phong.Count);
                foreach (NguoiChoi p in phong) { w.Write((byte)p.id); w.Write(p.tre); Mang.GhiChu(w, p.ten); }
            }));
            manHinh.VePhong();
        }

        // ---------- bắt đầu và kết thúc ván ----------
        public void BatDauChung(float tu = 0)
        {
            if (!LaChuPhong || vanChung) return;
            KieuTroi k = Troi;
            if (k == KieuTroi.NgauNhien) { float r = Random.value; k = r < .42f ? KieuTroi.Nang : r < .66f ? KieuTroi.Suong : KieuTroi.Mua; }
            byte so = (byte)(vanSo + 1); int hat = Random.Range(1, int.MaxValue); double luc = mang.Gio + 3.9;
            float han = gioiHan * muc.gio * (k == KieuTroi.Mua ? 1.05f : 1f); SuaHan(ref han);
            mang.TinHet(Viet(Thu.Bat, w => { w.Write(so); w.Write(hat); w.Write(luc); w.Write(han); w.Write(tu); w.Write((byte)DoKho); w.Write((byte)k); }));
            henDoiTroiChung = Troi == KieuTroi.NgauNhien ? Random.Range(170f, 380f) : 1e9;
            VaoVan(so, hat, luc, han, tu, k);
        }

        void VaoVan(byte so, int hat, double luc, float han, float tu, KieuTroi troi)
        {
            vanSo = so; hatVan = hat; vanBatDau = luc; hanVan = han; tuVan = tu; troiVan = troi; vanHet = false; moBang = false; gioXeMoi = -99;
            foreach (NguoiChoi p in phong) { p.kq = DangChayKQ; p.gio = 0; p.nga = 0; }
            vanChung = true; if (mang.LaChu) mang.DangChay = true;
            Phim.Khoa = false; tieu.Clear();
            foreach (HinhBan h in hinh.Values) { h.coTin = false; h.cha.SetActive(false); }
            manHinh.DongPhong(); BatDauVan();
            if (mang.LaChu)
                foreach (NguoiChoi p in phong)
                    tieu.Add(new Tieu { id = p.id, con = true, chay = true, S = tu, o = 2f, raiSo = p.id == 0 ? raiSo : 0, henBay = henBay, henBaoThuToi = henBaoThuToi, henCat = henCat, henVuot = henVuot, henThang = henThang, henXeSau = 2f });
            foreach (NguoiChoi p in phong) if (p.id != ToiLa) Hinh(p.id);
            XepMinh(true);
        }

        /// <summary>Người của máy này xong phần mình: tới nơi hay hết giờ. Bị công an tóm thì chỉ bị giam rồi chạy tiếp (CongAn.cs).</summary>
        void XongChung(int kq)
        {
            if (CheDoHienTai == CheDo.Het) return;
            NguoiChoi p = Nguoi(ToiLa); if (p == null || p.kq != DangChayKQ) return;
            p.kq = kq; p.gio = GioVan; p.nga = SoNga;
            CheDoHienTai = CheDo.Het; V = 0; biTom = false; XoaCongAn(); moBang = false; Phim.Khoa = false;
            GhiViec("xong-chung " + kq); GhiViec("ket-qua");
            if (mang.LaChu) TinKetQua(); else mang.Tin(mang.ban[0], Viet(Thu.Xong, w => { w.Write(vanSo); w.Write((byte)kq); w.Write(p.gio); w.Write((byte)Mathf.Min(SoNga, 255)); }));
            manHinh.MoManHinh(CheDo.Het); manHinh.HienKetQuaChung(this);
            amThanh.Keu(kq == ToiNoi && HangToi() == 1 ? "thang" : kq == ToiNoi ? "ca" : "thua");
        }

        /// <summary>Mình về thứ mấy trong số người đã tới nơi.</summary>
        public int HangToi() { NguoiChoi m = Nguoi(ToiLa); int h = 1; if (m != null) foreach (NguoiChoi p in phong) if (p != m && p.kq == ToiNoi && (p.gio < m.gio || m.kq != ToiNoi)) h++; return h; }

        void TinKetQua()
        {
            vanHet = phong.TrueForAll(p => p.kq != DangChayKQ);
            mang.TinHet(Viet(Thu.KetQua, w =>
            {
                w.Write(vanSo); w.Write((byte)phong.Count);
                foreach (NguoiChoi p in phong) { w.Write((byte)p.id); w.Write((byte)p.kq); w.Write(p.gio); w.Write((byte)Mathf.Min(p.nga, 255)); }
            }));
            if (CheDoHienTai == CheDo.Het) manHinh.HienKetQuaChung(this);
        }

        /// <summary>Chủ phòng đưa cả phòng về phòng chờ.</summary>
        public void VanMoi()
        {
            if (!LaChuPhong || !vanChung || !vanHet) return;
            mang.TinHet(Viet(Thu.VePhong, null)); VePhongCho();
        }
        void VePhongCho()
        {
            DongVan(); if (mang == null) return;
            if (mang.LaChu) { mang.DangChay = false; phong.RemoveAll(p => p.id != 0 && !mang.ban.Exists(b => b.id == p.id)); BaoPhong(); }
            manHinh.MoPhongCho();
        }

        /// <summary>Dọn ván chơi chung, trả cài đặt riêng của máy này về như cũ.</summary>
        void DongVan()
        {
            vanChung = false; moBang = false; vanHet = false; Phim.Khoa = false; tieu.Clear(); tieuNay = null;
            foreach (HinhBan h in hinh.Values) { h.cha.SetActive(false); h.coTin = false; }
            XepMinh(true);
            if (!LaChuPhong)
            {
                DoKho = (MucDo)Mathf.Clamp(PlayerPrefs.GetInt("doKho", 1), 0, 2); muc = CacMuc[(int)DoKho];
                Troi = (KieuTroi)Mathf.Clamp(PlayerPrefs.GetInt("troi", 0), 0, 4);
            }
            VeDau();
        }
        void XepMinh(bool hien) { if (ta.goc.gameObject.activeSelf != hien) { ta.goc.gameObject.SetActive(hien); ta.nguoi.goc.gameObject.SetActive(hien); } }

        // ---------- mỗi khung hình ----------
        /// <summary>Chạy trước khi người của máy này nhúc nhích: nhận tin, đưa xe cộ tới đúng giờ.</summary>
        void ChungTruoc()
        {
            tim?.Buoc();
            if (mang == null) return;
            mang.Buoc();
            if (mang == null) return;
            double t = Mang.Luc;
            if (mang.LaChu && !vanChung && t > henBaoPhong) { henBaoPhong = t + 2; BaoPhong(); }
            if (!vanChung) return;
            if (moBang && Input.GetKeyDown(KeyCode.Escape) && Time.frameCount != khungMo) ChayTiep();
            float dt = Mathf.Min(Time.deltaTime, .1f);
            if (CheDoHienTai is CheDo.Chay or CheDo.Nga) { T = Mathf.Max(0, GioVan); if (T > HanGio) XongChung(TreGio); }
            if (mang.LaChu)
            {
                if (GioVan > henDoiTroiChung)
                {
                    henDoiTroiChung = GioVan + Random.Range(230f, 430f);
                    KieuTroi k = thoiTiet.Mua < .3f && Random.value < .55f ? KieuTroi.Mua : Random.value < .75f ? KieuTroi.Nang : KieuTroi.Suong;
                    thoiTiet.Dat(k, false); mang.TinHet(Viet(Thu.Troi, w => w.Write((byte)k)));
                }
                double luc0 = DangThu ? Mang.Luc : 0;
                if (GioVan > 0) for (float r = dt; r > 0; r -= .025f) TheGioi(Mathf.Min(r, .025f));
                if (DangThu) { tonCong += (float)(Mang.Luc - luc0); tonNhat = Mathf.Max(tonNhat, (float)(Mang.Luc - luc0)); tonSo++; }
            }
            else ChayXeKhach(dt);
            RaiTinh(); DonTinh(); NgheBaoThu(dt); DiBoHe(dt);
        }
        int khungMo, tonSo; float tonCong, tonNhat;      // ton...: bản thử đo coi lo xe cộ cho cả phòng tốn bao nhiêu

        /// <summary>Chạy sau khi người của máy này đã nhúc nhích: đặt bạn chơi, gửi chỗ của mình.</summary>
        void ChungSau()
        {
            if (!vanChung) return;
            foreach (KeyValuePair<int, HinhBan> h in hinh) h.Value.Buoc(this, Nguoi(h.Key));
            GhiChung();
            if (CheDoHienTai == CheDo.Het) NgoiXem();
            double t = Mang.Luc;
            if (t < henGui) return;
            henGui = Math.Max(henGui + .05, t); nhipGui++;
            TTNguoi m = ChupMinh();
            if (!mang.LaChu) { BinaryWriter w = mang.MoTrangThai(mang.ban[0]); w.Write(vanSo); w.Write((byte)1); m.Ghi(w); mang.GuiTrangThai(mang.ban[0]); return; }
            foreach (Mang.Ban b in mang.ban)
            {
                BinaryWriter w = mang.MoTrangThai(b); w.Write(vanSo); w.Write((byte)2); w.Write((byte)0); m.Ghi(w);
                foreach (KeyValuePair<int, HinhBan> h in hinh) if (h.Key != b.id && h.Value.coTin && Nguoi(h.Key)?.kq != RoiKQ) { w.Write((byte)h.Key); h.Value.tt.Ghi(w); }
                mang.GuiTrangThai(b);
                GuiXe(b, hinh.TryGetValue(b.id, out HinhBan hb) && hb.coTin ? hb.tt.S : tuVan);
            }
        }

        /// <summary>Xong phần mình rồi thì ngồi coi người còn đang chạy.</summary>
        void NgoiXem()
        {
            HinhBan h = null; float xa = -1;
            foreach (NguoiChoi p in phong) if (p.id != ToiLa && p.kq == DangChayKQ && hinh.TryGetValue(p.id, out HinhBan b) && b.coTin && b.tt.S > xa) { xa = b.tt.S; h = b; }
            XepMinh(h == null);
            if (h == null) return;
            if (Mathf.Abs(S - h.tt.S) > 250f)
            {
                // nhảy qua coi người khác ở xa: bày lại đồ trên đường và nạp cảnh chỗ đó
                S = 1e6f; DonTinh(); raiTinh = 0; S = h.tt.S; nap.CapNhat(S, true);
            }
            S = h.tt.S; o = oMuon = h.tt.o; viTri = h.p; huongXe = huongDi = h.huong; laiMuot = nghieng = 0;
            thanXe.localRotation = Quaternion.identity;
        }

        // ---------- tin ----------
        void NhanTin(int tu, BinaryReader r)
        {
            Thu k = (Thu)r.ReadByte();
            if (mang.LaChu)
            {
                if (!vanChung) return;
                Tieu t = tieu.Find(x => x.id == tu);
                switch (k)
                {
                    case Thu.Coi:
                        if (r.ReadByte() != vanSo || t == null || !t.con) return;
                        DocTieu(t); MuonCho(t, NgheCoi); TiengCoi(tu);
                        foreach (Mang.Ban b in mang.ban) if (b.id != tu) mang.Tin(b, Viet(Thu.BanCoi, w => w.Write((byte)tu)));
                        break;
                    case Thu.Dung: { if (r.ReadByte() != vanSo) return; int ma = r.ReadUInt16(), loai = r.ReadByte(); Vat q = xe.Find(x => x.ma == ma); if (q != null) BiDung(q, loai); break; }
                    case Thu.Xong:
                    {
                        if (r.ReadByte() != vanSo) return; int kq = r.ReadByte(); float gio = Mang.DocSo(r, 1e5f); int nga = r.ReadByte(); NguoiChoi p = Nguoi(tu);
                        if (p == null || p.kq != DangChayKQ || kq != ToiNoi && kq != TreGio) return;
                        p.kq = kq; p.gio = Mathf.Min(gio, GioVan + .5f); p.nga = nga; BaoXong(p); TinKetQua(); break;
                    }
                }
                return;
            }
            switch (k)
            {
                case Thu.Phong:
                {
                    DoKho = (MucDo)Mathf.Clamp(r.ReadByte(), 0, 2); muc = CacMuc[(int)DoKho]; Troi = (KieuTroi)Mathf.Clamp(r.ReadByte(), 0, 4);
                    int n = Mathf.Min((int)r.ReadByte(), Mang.ToiDa); if (!vanChung) phong.Clear();
                    for (int i = 0; i < n; i++) { int id = r.ReadByte(); float tre = Mang.DocSo(r, 99f); string ten = Mang.DocChu(r, Mang.DaiTen); NguoiChoi p = Nguoi(id); if (p == null) { if (vanChung) continue; phong.Add(p = new NguoiChoi { id = id }); } p.ten = ten; p.tre = tre; }
                    manHinh.VePhong(); break;
                }
                case Thu.Bat:
                {
                    byte so = r.ReadByte(); int hat = r.ReadInt32(); double luc = r.ReadDouble(); float han = Mang.DocSo(r, 1e5f), tu0 = Mathf.Clamp(Mang.DocSo(r, 1e5f), 0, d.Dich - 100f);
                    if (double.IsNaN(luc) || Math.Abs(luc - mang.Gio) > 60) return;
                    DoKho = (MucDo)Mathf.Clamp(r.ReadByte(), 0, 2); muc = CacMuc[(int)DoKho];
                    VaoVan(so, hat, luc, han, tu0, (KieuTroi)Mathf.Clamp(r.ReadByte(), 1, 4)); break;
                }
                case Thu.Keu: { int i = r.ReadByte(); if (vanChung && i < TiengGui.Length) amThanh.Keu(TiengGui[i]); break; }
                case Thu.Troi: if (vanChung) thoiTiet.Dat((KieuTroi)Mathf.Clamp(r.ReadByte(), 1, 4), false); break;
                case Thu.BanCoi: TiengCoi(r.ReadByte()); break;
                case Thu.VePhong: if (vanChung) VePhongCho(); break;
                case Thu.KetQua:
                {
                    if (r.ReadByte() != vanSo || !vanChung) return;
                    for (int n = r.ReadByte(); n > 0; n--)
                    {
                        NguoiChoi p = Nguoi(r.ReadByte()); int kq = r.ReadByte(); float gio = Mang.DocSo(r, 1e5f); int nga = r.ReadByte(); if (p == null) continue;
                        bool moi = p.kq == DangChayKQ && kq != DangChayKQ && p.id != ToiLa; if (p.id == ToiLa && kq == DangChayKQ) continue;
                        p.kq = kq; p.gio = gio; p.nga = nga; if (moi) BaoXong(p);
                    }
                    vanHet = phong.TrueForAll(p => p.kq != DangChayKQ);
                    if (CheDoHienTai == CheDo.Het) manHinh.HienKetQuaChung(this);
                    break;
                }
            }
        }

        void BaoXong(NguoiChoi p) => manHinh.Bao(p.ten + (p.kq == ToiNoi ? " tới nơi rồi!" : p.kq == TreGio ? " trễ giờ rồi!" : " rời phòng"), true);

        void TiengCoi(int id) { if (vanChung && hinh.TryGetValue(id, out HinhBan h) && h.coTin) amThanh.Keu("bim", To(h.p)); }
        /// <summary>Tiếng ở chỗ đó nghe to cỡ nào, 0 tới 1.</summary>
        float To(Vector3 p) { float x = (p - ChoDung).magnitude; return x > 140f ? 0 : 1f / (1f + x * x / 500f); }

        /// <summary>Mình bóp còi: khách nhờ chủ phòng bảo xe cộ né, chủ phòng thì báo cho bạn bè nghe.</summary>
        void BaoCoi()
        {
            if (LaKhach) mang.Tin(mang.ban[0], Viet(Thu.Coi, w => w.Write(vanSo)));
            else mang.TinHet(Viet(Thu.BanCoi, w => w.Write((byte)0)));
        }

        /// <summary>Mình đụng trúng xe nào đó. 0: tông, 1: xe tông người đi bộ, 2: vỡ thùng xốp.</summary>
        void BaoDung(Vat q, int loai) { if (LaKhach) mang.Tin(mang.ban[0], Viet(Thu.Dung, w => { w.Write(vanSo); w.Write(q.ma); w.Write((byte)loai); })); }
        static void BiDung(Vat q, int loai)
        {
            if (loai == 2) { if (q.vai == Vai.Thung) q.bo = true; }
            else if (loai == 1) HamXe(q);
            else if (q.vai == Vai.Ngang) q.vNgang *= .25f; else if (q.vai == Vai.Xe) q.that *= .35f;
        }

        /// <summary>Tiếng của xe cộ, chó: chơi chung thì ai ở gần cũng nghe.</summary>
        void KeuO(string k)
        {
            if (!vanChung) { amThanh.Keu(k); return; }
            int i = Array.IndexOf(TiengGui, k);
            foreach (Tieu t in tieu)
            {
                if (!t.con || Mathf.Abs(t.S - S) > 90f) continue;
                if (t.id == ToiLa) amThanh.Keu(k); else if (i >= 0) { Mang.Ban b = mang.ban.Find(x => x.id == t.id); if (b != null) mang.Tin(b, Viet(Thu.Keu, w => w.Write((byte)i))); }
            }
        }

        // ---------- chủ phòng: cho xe cộ chạy quanh mọi người ----------
        /// <summary>Một người đang chạy, kèm mấy cái hẹn bày trò riêng quanh người đó.</summary>
        class Tieu
        {
            public int id, raiSo; public bool con, chay, bo; public float S, o, V; public Vector3 pXe;
            public float henBay, henBaoThuToi, henCat, henXeCo, henXeSau, bamTim, henVuot, henThang;
            public List<HenCho> henCho = new List<HenCho>();
        }
        readonly List<Tieu> tieu = new List<Tieu>();
        readonly List<List<Vat>> nhom = new List<List<Vat>>();
        Tieu tieuNay; bool tieuChay;

        /// <summary>Có người khác đang nhìn thấy chỗ này không, để khỏi bày xe ra trước mắt họ.</summary>
        bool CoAiThay(float s, float tam) { foreach (Tieu t in tieu) if (t != tieuNay && t.con && s - t.S > -100f && s - t.S < tam) return true; return false; }
        bool CoAiToi(float s) { foreach (Tieu t in tieu) if (t.con && s - t.S >= -15f && s - t.S <= 330f) return true; return false; }

        /// <summary>Cập nhật chỗ của người này theo tin mới nhất.</summary>
        void DocTieu(Tieu t)
        {
            NguoiChoi p = Nguoi(t.id); t.con = p != null && p.kq == DangChayKQ;
            if (!t.con) return;
            if (t.id == ToiLa) { t.S = S; t.o = o; t.V = V; t.bo = DangBo; t.chay = CheDoHienTai == CheDo.Chay && Ca != CaVu.KiemTra; t.pXe = pXe; return; }
            if (!hinh.TryGetValue(t.id, out HinhBan h) || !h.coTin) return;
            TTNguoi m = h.tt; t.V = m.V; t.S = m.S + m.V * Mathf.Clamp(GioVan - m.t, 0, .4f); t.o = m.o; t.bo = m.kieu is 1 or 2; t.chay = m.kieu == 0 && (m.co & 128) == 0; t.pXe = m.xe;
        }

        void VaoCho(Tieu t)
        {
            tieuNay = t; tieuChay = t.chay; S = t.S; o = t.o; V = t.V; pXe = t.pXe; raiSo = t.raiSo; henCho = t.henCho;
            henBay = t.henBay; henBaoThuToi = t.henBaoThuToi; henCat = t.henCat; henXeCo = t.henXeCo; henXeSau = t.henXeSau; bamTim = t.bamTim; henVuot = t.henVuot; henThang = t.henThang;
        }
        void RaCho(Tieu t)
        {
            // hai người chạy gần nhau thì một trò bày chung, khỏi bị dồn gấp đôi
            foreach (Tieu k in tieu)
            {
                if (k == t || !k.con || Mathf.Abs(k.S - t.S) > 300f) continue;
                if (henBay > t.henBay) k.henBay = Mathf.Max(k.henBay, henBay);
                if (henBaoThuToi > t.henBaoThuToi) k.henBaoThuToi = Mathf.Max(k.henBaoThuToi, henBaoThuToi);
                if (henCat > t.henCat) k.henCat = Mathf.Max(k.henCat, henCat);
                if (henVuot > t.henVuot + 1f) k.henVuot = Mathf.Max(k.henVuot, henVuot);
                if (henThang > t.henThang + 1f) k.henThang = Mathf.Max(k.henThang, henThang);
                if (henXeSau > t.henXeSau) k.henXeSau = Mathf.Max(k.henXeSau, henXeSau);
            }
            t.raiSo = raiSo; t.henCho = henCho; t.henBay = henBay; t.henBaoThuToi = henBaoThuToi; t.henCat = henCat; t.henXeCo = henXeCo; t.henXeSau = henXeSau; t.bamTim = bamTim; t.henVuot = henVuot; t.henThang = henThang;
            tieuNay = null;
        }

        /// <summary>Chạy một việc như thể mình đang ở chỗ người kia, xong trả lại nguyên vẹn.</summary>
        void MuonCho(Tieu t, Action viec)
        {
            float s0 = S, o0 = o, v0 = V; Vector3 x0 = pXe;
            VaoCho(t); viec(); RaCho(t);
            S = s0; o = o0; V = v0; pXe = x0;
        }

        void TheGioi(float dt)
        {
            foreach (Tieu t in tieu) DocTieu(t);
            if (!tieu.Exists(t => t.con)) return;
            float s0 = S, o0 = o, v0 = V; Vector3 x0 = pXe;
            foreach (Tieu t in tieu)
            {
                if (!t.con) continue;
                VaoCho(t);
                GoiChuyen(dt); RaiDong(); GiuXeCo(false); LamKho(dt);
                henCho.RemoveAll(h => h.tt == 3);
                if (!t.chay || V < 6f) SinhXeSau(dt);
                if (t.bo) foreach (Vat q in xe) if (!q.bo && Mathf.Abs(q.s - S) < 30f) DeChung(q);
                RaCho(t);
            }
            tieuNay = null; XeCatNgang(dt);
            caRuot.Clear();
            if (Ca == CaVu.Ruot) foreach (XeCA c in doi) if (c.cho <= 0) caRuot.Add((c.s, c.o));
            foreach (HinhBan h in hinh.Values) if (h.coTin) for (int i = 0; i < h.tt.soCa; i++) { d.Chieu(h.tt.pCa[i], h.tt.S, out float cs, out float co); caRuot.Add((cs, co)); }

            // xe nào theo người nấy: chỉ so với xe quanh đó nên đông người vẫn nhẹ
            List<Vat> tat = xe;
            while (nhom.Count < tieu.Count) nhom.Add(new List<Vat>());
            foreach (List<Vat> n in nhom) n.Clear();
            foreach (Vat f in tat) { Tieu t = GanNhat(f.s); int i = tieu.IndexOf(t); for (int j = 0; j < i; j++) if (tieu[j].con && Mathf.Abs(tieu[j].S - t.S) < 700f) { i = j; break; } nhom[i].Add(f); }
            foreach (List<Vat> n in nhom)
            {
                xe = n;
                for (int i = 0; i < n.Count; i++)
                {
                    Vat f = n[i]; Tieu t = GanNhat(f.s); S = t.S; o = t.o; V = t.V;
                    XeMotBuoc(f, dt);
                    f.voGui = (f.o - f.oGui) / dt; f.oGui = f.o;
                }
            }
            xe = tat; S = s0; o = o0; V = v0; pXe = x0;
            if (them.Count > 0) { xe.AddRange(them); them.Clear(); }
            for (int i = xe.Count - 1; i >= 0; i--)
            {
                Vat f = xe[i]; bool can = false;
                if (!f.bo) foreach (Tieu t in tieu) if (t.con && f.s - t.S > -122f && f.s - t.S < 760f) { can = true; break; }
                if (can) continue;
                f.bo = true; Destroy(f.t.gameObject); xe.RemoveAt(i);
            }
        }

        /// <summary>Xe này đang dính tới ai: người sắp gặp nó, không có thì người vừa qua.</summary>
        Tieu GanNhat(float s)
        {
            Tieu c = null; float m = 1e9f;
            foreach (Tieu t in tieu) { if (!t.con) continue; float x = s - t.S, k = x >= -10f ? Mathf.Abs(x) : 30f - x * 1.5f; if (k < m) { m = k; c = t; } }
            return c;
        }

        // ---------- gửi và nhận xe cộ ----------
        void GuiXe(Mang.Ban b, float giua)
        {
            BinaryWriter w = null; float gio = GioVan;
            foreach (Vat f in xe)
            {
                float x = f.s - giua; if (f.bo || x < -125f || x > 465f) continue;
                if (Mathf.Abs(x) > 130f && (f.ma + nhipGui) % 4 != 0) continue;      // ở xa thì gửi thưa
                if (w == null) { w = mang.MoTrangThai(b); w.Write(vanSo); w.Write((byte)3); w.Write(gio); }
                GhiXe(w, f); w.Flush();
                if (w.BaseStream.Length > 1120) { mang.GuiTrangThai(b); w = null; }
            }
            if (w != null) mang.GuiTrangThai(b);
        }

        static short Ngan(float f, float he) => (short)Mathf.Clamp(Mathf.RoundToInt(f * he), -32767, 32767);
        static sbyte Nho(float f, float he) => (sbyte)Mathf.Clamp(Mathf.RoundToInt(f * he), -127, 127);
        static float Goc(float g) => Mathf.DeltaAngle(0, g);

        void GhiXe(BinaryWriter w, Vat f)
        {
            bool du = f.vai != Vai.Xe && f.vai != Vai.Ngang;
            w.Write(f.ma); w.Write((byte)Array.IndexOf(loaiXe, f.k)); w.Write(f.mauSo);
            w.Write((byte)((int)f.vai | (f.phanh > 0 ? 8 : 0) | (f.bocDau ? 16 : 0)));
            int s = Mathf.Clamp(Mathf.RoundToInt((f.s + 200f) * 100f), 0, 0xFFFFFF); w.Write((byte)s); w.Write((byte)(s >> 8)); w.Write((byte)(s >> 16));
            w.Write(Ngan(f.o, 500)); w.Write(Ngan(f.vai == Vai.Xe ? f.that : f.v, 500)); w.Write(Nho(f.vai == Vai.Ngang ? f.vNgang : f.voGui, 10)); w.Write(Nho(f.lan, 1));
            if (!du) return;
            w.Write(Ngan(f.cao, 1000)); w.Write(Ngan(Goc(f.lat), 180)); w.Write(Nho(f.mat != 0 ? f.mat : f.o0 > 0 ? 78f : -78f, 1)); w.Write((byte)f.tt); w.Write((byte)Mathf.Clamp(f.hen * 50f, 0, 255));
        }

        readonly Dictionary<int, Vat> theoMa = new Dictionary<int, Vat>();
        float gioXeMoi;

        void DocXe(BinaryReader r, float gio)
        {
            int ma = r.ReadUInt16(), loai = r.ReadByte(), mauSo = r.ReadByte(), c = r.ReadByte(); Vai vai = (Vai)(c & 7); bool du = vai != Vai.Xe && vai != Vai.Ngang;
            float s = (r.ReadByte() | r.ReadByte() << 8 | r.ReadByte() << 16) / 100f - 200f, lech = r.ReadInt16() / 500f, v = r.ReadInt16() / 500f, vo = r.ReadSByte() / 10f, lan = r.ReadSByte(), cao_ = 0, lat = 0, mat = 0, hen = 0; int tt = 0;
            if (du) { cao_ = r.ReadInt16() / 1000f; lat = r.ReadInt16() / 180f; mat = r.ReadSByte(); tt = r.ReadByte(); hen = r.ReadByte() / 50f; }
            if (loai >= loaiXe.Length || vai > Vai.Ngang || Mathf.Abs(s - S) > 900f) return;
            LoaiXe k = loaiXe[loai];
            if (theoMa.TryGetValue(ma, out Vat f) && (f.k != k || f.mauSo != mauSo)) { BoXe(f); f = null; }
            if (f == null)
            {
                if (xe.Count > 500 || k == null || !k.mau) return;
                f = TaoVat(k, mauSo, s, lech); f.ma = (ushort)ma; f.tNhan = -1; theoMa[ma] = f; xe.Add(f); f.cao = cao_; f.lat = lat; f.lan = lan; f.mat = mat;
            }
            else if (gio <= f.tNhan) return;
            f.vCao = du && f.tNhan > 0 && f.vai == vai ? Mathf.Clamp((cao_ - f.caoN) / Mathf.Max(.02f, gio - (float)f.tNhan), -14f, 9f) : 0;
            f.vai = vai; f.bocDau = (c & 16) != 0; f.tt = tt; f.hen = hen; f.phanh = (c & 8) != 0 ? 1 : 0;
            f.tNhan = gio; f.sN = s; f.oN = lech; f.vN = v; f.voN = vo; f.caoN = cao_; f.latN = lat; f.lanN = lan; f.matN = mat;
            if (f.phanh > 0 && !f.denThang) f.denThang = GanDenThang(f);
            if (f.denThang && f.denThang.activeSelf != f.phanh > 0) f.denThang.SetActive(f.phanh > 0);
        }
        void BoXe(Vat f) { f.bo = true; theoMa.Remove(f.ma); xe.Remove(f); Destroy(f.t.gameObject); }

        /// <summary>Máy khách: đưa xe tới chỗ nó đang ở ngay lúc này theo giờ chung, sai bao nhiêu thì kéo dần về.</summary>
        void ChayXeKhach(float dt)
        {
            float g = GioVan, keo = 1 - Mathf.Exp(-dt * 11f); if (vanHet) return; if (g < 0) dt = 0;      // đang đếm ngược thì xe cộ còn đứng yên
            for (int i = xe.Count - 1; i >= 0; i--)
            {
                Vat f = xe[i];
                if (gioXeMoi - f.tNhan > (Mathf.Abs(f.s - S) < 110f ? .5f : 1.2f)) { BoXe(f); continue; }
                if (f.bo) continue;
                float tuoi = Mathf.Clamp(g - Mathf.Max(0, (float)f.tNhan), 0, .6f), s = f.sN + f.vN * tuoi, lech = f.oN + f.voN * Mathf.Min(tuoi, .3f);
                f.s += f.vN * dt; f.o += f.voN * dt;
                if (Mathf.Abs(s - f.s) > 8f) f.s = s; else f.s += (s - f.s) * keo;
                if (Mathf.Abs(lech - f.o) > 4f) f.o = lech; else f.o += (lech - f.o) * keo;
                f.that = f.v = f.vN; f.v0 = f.vN; f.vNgang = f.voN; f.o0 = f.vai == Vai.Cho ? f.matN : f.o;
                f.lan = Mathf.Lerp(f.lan, f.lanN, keo); f.mat = Mathf.Lerp(f.mat, f.matN, keo);
                f.cao = Mathf.Lerp(f.cao, Mathf.Max(0, f.caoN + f.vCao * Mathf.Min(tuoi, .2f)), 1 - Mathf.Exp(-dt * 20f));
                f.lat = Mathf.LerpAngle(f.lat, f.latN + (f.vai == Vai.ChoBay && f.tt == 0 ? 640f : f.vai == Vai.Thung && f.caoN > 0 ? 300f : 0) * Mathf.Min(tuoi, .2f), 1 - Mathf.Exp(-dt * 20f));
            }
        }

        // ---------- bạn chơi ----------
        void NhanTrangThai(int tu, BinaryReader r)
        {
            if (!vanChung || r.ReadByte() != vanSo) return;
            int k = r.ReadByte();
            if (mang.LaChu) { if (k == 1) DatTT(tu, r); return; }
            if (k == 2) while (r.BaseStream.Position < r.BaseStream.Length) DatTT(r.ReadByte(), r);
            else if (k == 3)
            {
                float gio = Mang.DocSo(r, 1e5f); gioXeMoi = Mathf.Max(gioXeMoi, gio);
                while (r.BaseStream.Position < r.BaseStream.Length) DocXe(r, gio);
            }
        }
        void DatTT(int id, BinaryReader r)
        {
            TTNguoi m = new TTNguoi(); m.Doc(r);
            if (id == ToiLa || Nguoi(id) == null) return;
            HinhBan h = Hinh(id); if (h.coTin && m.t <= h.tt.t) return;
            h.Nhan(m);
        }

        readonly Dictionary<int, HinhBan> hinh = new Dictionary<int, HinhBan>();
        HinhBan Hinh(int id) { if (!hinh.TryGetValue(id, out HinhBan h)) hinh[id] = h = new HinhBan(canh, transform, MauBan[id % MauBan.Length]); return h; }

        TTNguoi ChupMinh()
        {
            TTNguoi m = new TTNguoi { t = GioVan, S = S, o = o, V = V };
            if (CheDoHienTai == CheDo.Het) { m.kieu = 3; m.p = viTri; return m; }
            m.co = (byte)((coBalo ? 1 : 0) | (BiGiam ? 64 : 0));
            m.soCa = 0;
            if (Ca == CaVu.Ruot) foreach (XeCA c in doi) if (c.cho <= 0 && m.soCa < 2) { m.pCa[m.soCa] = c.t.position; m.hCa[m.soCa] = c.huong; m.nCa[m.soCa++] = c.nghieng; }
            if (!DangBo)
            {
                m.kieu = 0; m.p = viTri + Vector3.up * cao; float h = huongDi * Mathf.Deg2Rad; m.v = new Vector3(Mathf.Sin(h), 0, Mathf.Cos(h)) * (V - vLui);
                m.huong = huongXe; m.nghieng = nghieng; m.lai = laiMuot; m.lech = LechDuoi; m.chui = chui; m.ngo = Mathf.Clamp(nhinNgang, -60f, 60f); if (Ca == CaVu.KiemTra) m.co |= 128;
                return m;
            }
            m.kieu = (byte)(buocNga == BuocNga.Di ? 2 : 1); m.p = nguoi; m.v = vNguoi; m.huong = matNgang; m.mat = mayQuay.transform.position - nguoi; m.lan = lanNguoi;
            m.co |= (byte)((dangDat ? 2 : 0) | (giu > 0 ? 4 : 0) | (viecGiu == "balo" ? 8 : viecGiu == "dung" ? 16 : 0) | (buocNga == BuocNga.Bay ? 32 : 0));
            m.xe = pXe; m.xe.y = CaoDat(pXe) + xeCao; m.xeH = xeHuong; m.xeLat = xeLat; m.xeBen = xeBen; m.balo = pBalo; m.balo.y = CaoDat(pBalo) + baloCao; m.baloLan = baloLan;
            return m;
        }

        // ---------- cho màn hình ----------
        public bool DangGiam(int id) => id == ToiLa ? BiGiam : hinh.TryGetValue(id, out HinhBan h) && h.BiGiam;
        /// <summary>Bạn chơi đang thấy được: chỗ để tên, tên, màu, cách mình bao nhiêu mét đường.</summary>
        public IEnumerable<(NguoiChoi p, Vector3 cho, bool hien, float cach, float s)> BanBe()
        {
            foreach (NguoiChoi p in phong)
                if (p.id != ToiLa && hinh.TryGetValue(p.id, out HinhBan h)) yield return (p, h.ChoTen, h.cha.activeSelf, h.tt.S - S, h.tt.S);
        }
    }

    /// <summary>Chỗ đứng, tư thế của một người tại một lúc, gửi 20 lần mỗi giây.</summary>
    public class TTNguoi
    {
        public float t, S, o, V, huong, nghieng, lai, lech, chui, ngo, lan, xeH, xeLat, xeBen, baloLan; public byte kieu, co; public int soCa;      // kieu: 0 ngồi xe, 1 văng hoặc nằm, 2 đi bộ, 3 đã xong
        public Vector3 p, v, mat, xe, balo; public readonly Vector3[] pCa = new Vector3[2]; public readonly float[] hCa = new float[2], nCa = new float[2];

        static void W(BinaryWriter w, Vector3 a) { w.Write(a.x); w.Write(a.y); w.Write(a.z); }
        static Vector3 R(BinaryReader r) => new Vector3(Mang.DocSo(r, 5e4f), Mang.DocSo(r, 5e4f), Mang.DocSo(r, 5e4f));
        static void G(BinaryWriter w, float g) => w.Write((short)(Mathf.DeltaAngle(0, g) * 180f));
        static float G(BinaryReader r) => r.ReadInt16() / 180f;

        public void Ghi(BinaryWriter w)
        {
            w.Write(t); w.Write(kieu); w.Write(co); w.Write((byte)soCa); w.Write(S); w.Write(o); w.Write(V); W(w, p);
            for (int i = 0; i < soCa; i++) { W(w, pCa[i]); G(w, hCa[i]); G(w, nCa[i]); }
            if (kieu == 3) return;
            W(w, v); G(w, huong);
            if (kieu == 0) { w.Write(nghieng); w.Write(lai); G(w, lech); w.Write(chui); G(w, ngo); return; }
            W(w, mat); G(w, lan); W(w, xe); G(w, xeH); G(w, xeLat); w.Write(xeBen >= 0); W(w, balo); G(w, baloLan);
        }
        public void Doc(BinaryReader r)
        {
            t = Mang.DocSo(r, 1e5f); kieu = r.ReadByte(); co = r.ReadByte(); soCa = r.ReadByte(); if (kieu > 3 || soCa > 2) throw new InvalidDataException();
            S = Mang.DocSo(r, 4e4f); o = Mang.DocSo(r, 1e3f); V = Mang.DocSo(r, 200f); p = R(r);
            for (int i = 0; i < soCa; i++) { pCa[i] = R(r); hCa[i] = G(r); nCa[i] = G(r); }
            if (kieu == 3) return;
            v = Vector3.ClampMagnitude(R(r), 80f); huong = G(r);
            if (kieu == 0) { nghieng = Mang.DocSo(r, 9f); lai = Mang.DocSo(r, 9f); lech = G(r); chui = Mang.DocSo(r, 99f); ngo = G(r); return; }
            mat = Vector3.ClampMagnitude(R(r), 4f); lan = G(r); xe = R(r); xeH = G(r); xeLat = G(r); xeBen = r.ReadBoolean() ? 1f : -1f; balo = R(r); baloLan = G(r);
        }
    }

    public partial class TroChoi
    {
        /// <summary>Hình của một bạn chơi: xe, người, ba lô rơi, xe công an đang rượt theo.</summary>
        class HinhBan
        {
            public readonly GameObject cha; readonly XeTa x; readonly Transform balo; readonly Transform[] ca = new Transform[2]; readonly Renderer[][] chop = new Renderer[2][];
            public TTNguoi tt = new TTNguoi(); public bool coTin; public Vector3 p; public float huong;
            float nghieng, lai, lech, voi; Vector3 mat, pXe; float xeH, xeLat; int kieuCu; bool giamCu;
            /// <summary>Bạn này đang bị công an giam.</summary>
            public bool BiGiam => coTin && tt.kieu != 3 && (tt.co & 64) != 0;

            public HinhBan(CanhThem canh, Transform cho, Color mau)
            {
                cha = new GameObject("BanChoi"); cha.transform.SetParent(cho, false);
                x = new XeTa(canh, cha.transform, mau); balo = canh.Dung("balo", cha.transform); balo.gameObject.SetActive(false);
                for (int i = 0; i < 2; i++) { ca[i] = canh.Dung("ruot", cha.transform); chop[i] = canh.GanDenChop(ca[i]); ca[i].gameObject.SetActive(false); }
                cha.SetActive(false);
            }

            public Vector3 ChoTen => tt.kieu == 0 ? p + Vector3.up * 1.35f : p + Vector3.up * Mathf.Max(.7f, mat.y - .1f);

            public void Nhan(TTNguoi m)
            {
                bool nhay = !coTin || tt.kieu == 3 || (m.p - p).sqrMagnitude > 200f;
                tt = m; coTin = true; if (!nhay) return;
                p = m.p; huong = m.huong; nghieng = m.nghieng; lai = m.lai; lech = m.lech; mat = m.mat; pXe = m.xe; xeH = m.xeH; xeLat = m.xeLat; kieuCu = m.kieu;
            }

            public void Buoc(TroChoi g, NguoiChoi ai)
            {
                bool thay = coTin && ai != null && ai.kq == DangChayKQ && tt.kieu != 3 && Mathf.Abs(tt.S - g.S) < 480f;
                if (cha.activeSelf != thay) cha.SetActive(thay);
                float dt = Time.deltaTime, k = 1 - Mathf.Exp(-dt * 12f); if (!coTin) return;
                if (BiGiam != giamCu) { giamCu = BiGiam; if (giamCu && ai != null && ai.kq == DangChayKQ) g.manHinh.Bao($"{ai.ten} bị công an tóm!", true); }
                Vector3 muon = tt.p + tt.v * Mathf.Clamp(g.GioVan - tt.t, 0, .4f);
                p += tt.v * dt; p = (muon - p).sqrMagnitude > 120f ? muon : Vector3.Lerp(p, muon, k);
                huong = Mathf.LerpAngle(huong, tt.huong, k);
                if (tt.kieu != kieuCu)
                {
                    if (kieuCu == 0 && tt.kieu == 1) { g.amThanh.Keu("tong", g.To(p)); if (thay) g.hieuUng.TiaLua(p + Vector3.up * .5f, tt.v, 30); }
                    if (tt.kieu != 0 && kieuCu == 0) { mat = tt.mat; pXe = tt.xe; xeH = tt.xeH; xeLat = 0; }
                    kieuCu = tt.kieu;
                }
                if (!thay) return;
                bool coBalo = (tt.co & 1) != 0;
                for (int i = 0; i < 2; i++)
                {
                    bool co = i < tt.soCa; if (ca[i].gameObject.activeSelf != co) { ca[i].gameObject.SetActive(co); if (co) ca[i].position = tt.pCa[i]; }
                    if (!co) continue;
                    Quaternion q = Quaternion.Euler(0, tt.hCa[i], -tt.nCa[i]); ca[i].SetPositionAndRotation(Vector3.Lerp(ca[i].position + tt.v * dt, tt.pCa[i] + tt.v * Mathf.Clamp(g.GioVan - tt.t, 0, .4f), k), Quaternion.Slerp(ca[i].rotation, q, k));
                    bool nhay = Mathf.Repeat(Time.time * 5f, 1f) < .5f; chop[i][0].enabled = nhay; chop[i][1].enabled = !nhay;
                }
                if (tt.kieu == 0)
                {
                    if (balo.gameObject.activeSelf) balo.gameObject.SetActive(false);
                    nghieng = Mathf.Lerp(nghieng, tt.nghieng, k); lai = Mathf.Lerp(lai, tt.lai, k); lech = Mathf.Lerp(lech, tt.lech, k);
                    x.goc.SetPositionAndRotation(p, Quaternion.Euler(0, huong, 0) * Quaternion.Euler(-tt.chui * .1f, 0, -nghieng * Mathf.Rad2Deg));
                    x.Quay(tt.V * 3f); x.Xoay(lai * Mathf.Lerp(20f, 4f, tt.V / 18f) - lech * .6f); x.Ngoi(0, tt.ngo, true, coBalo); voi = 0; return;
                }
                // té, nằm, đi bộ, nhặt đồ, dắt xe
                bool dat = (tt.co & 2) != 0, lam = (tt.co & 4) != 0;
                mat = Vector3.Lerp(mat, tt.mat, k); pXe = (tt.xe - pXe).sqrMagnitude > 60f ? tt.xe : Vector3.Lerp(pXe + (dat ? tt.v * dt : Vector3.zero), tt.xe + (dat ? tt.v * Mathf.Clamp(g.GioVan - tt.t, 0, .3f) : Vector3.zero), k); xeH = Mathf.LerpAngle(xeH, tt.xeH, k); xeLat = Mathf.Lerp(xeLat, tt.xeLat, k);
                x.goc.SetPositionAndRotation(pXe + Vector3.up * (.16f * Mathf.Sin(xeLat * Mathf.Deg2Rad)), Quaternion.Euler(0, xeH, 0) * Quaternion.Euler(0, 0, -xeLat * tt.xeBen));
                x.Quay(0); x.Xoay(dat ? 0 : 24f * Mathf.Clamp01(xeLat / 60f) * tt.xeBen);
                if (balo.gameObject.activeSelf == coBalo) { balo.gameObject.SetActive(!coBalo); balo.position = tt.balo; }
                if (!coBalo) balo.SetPositionAndRotation(Vector3.Lerp(balo.position, tt.balo, k), Quaternion.Euler(tt.baloLan, huong * .3f, 0));
                Vector3 m = p + mat; Quaternion h = Quaternion.Euler(0, huong, 0);
                if (tt.kieu == 1)
                {
                    bool bay = (tt.co & 32) != 0;
                    if (bay) { x.Van(m, h * Quaternion.Euler(-tt.lan * .55f - 20f, 0, 0), coBalo, true); return; }
                    if (mat.y < .85f) { x.Van(m, h * Quaternion.Euler(-Mathf.Lerp(78f, 25f, (mat.y - .3f) / .55f), 0, 0), coBalo, true); return; }
                }
                voi = Mathf.MoveTowards(voi, lam || dat ? 1f : 0f, dt * 4f);
                Vector3 phai = h * Vector3.right, t, q2; float vt = voi;
                if (lam && (tt.co & 8) != 0) { Vector3 b = balo.position + Vector3.up * .16f; t = b - phai * .17f; q2 = b + phai * .17f; }
                else if (lam && (tt.co & 16) != 0) { t = x.Nam(-1); q2 = x.goc.TransformPoint(new Vector3(0, .86f, -.45f)); if (Vector3.Dot(q2 - t, phai) < 0) (t, q2) = (q2, t); }
                else { t = q2 = x.Nam(-1); vt = 0; }
                x.Bo(p, huong, m, dt, vt, voi, t, q2, coBalo, true);
            }
        }
    }
}
