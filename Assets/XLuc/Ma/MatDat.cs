using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
namespace XLuc
{
    /// Bản đồ mặt đất quanh tuyến (90 m mỗi bên): ô 0,5 m ghi loại mặt, ô 1 m ghi độ cao. Dùng thay cho collider.
    public class MatDat
    {
        public const int Het = 0, Nhua = 1, Dat = 2, VatCan = 3, Nuoc = 4, PhanCach = 5;
        private class O { public byte[] k = new byte[4096]; public short[] h = new short[1024]; }
        private readonly Dictionary<long, O> kho = new Dictionary<long, O>();
        private long khoaCu = long.MinValue; private O oCu;

        private static long Khoa(int a, int b) => ((long)a << 32) ^ (uint)b;

        public MatDat(string tep)
        {
            using var z = new DeflateStream(new MemoryStream(File.ReadAllBytes(tep)), CompressionMode.Decompress);
            using var r = new BinaryReader(new BufferedStream(z, 1 << 16));
            int n = r.ReadInt32();
            for (int i = 0; i < n; i++)
            {
                int a = r.ReadInt16(), b = r.ReadInt16();
                var q = new O { k = r.ReadBytes(4096) };
                System.Buffer.BlockCopy(r.ReadBytes(2048), 0, q.h, 0, 2048);
                kho[Khoa(a, b)] = q;
            }
        }

        private O Tim(int a, int b)
        {
            long k = Khoa(a, b);
            if (k == khoaCu) return oCu;
            kho.TryGetValue(k, out oCu); khoaCu = k;
            return oCu;
        }

        public int Loai(float x, float z)
        {
            int ix = Mathf.FloorToInt(x * 2f), iz = Mathf.FloorToInt(z * 2f);
            O q = Tim(ix >> 6, iz >> 6);
            return q == null ? Het : q.k[(iz & 63) * 64 + (ix & 63)];
        }
        public int Loai(Vector3 p) => Loai(p.x, p.z);

        private float H(int ix, int iz, float thay)
        {
            O q = Tim(ix >> 5, iz >> 5);
            return q == null ? thay : q.h[(iz & 31) * 32 + (ix & 31)] * 0.01f;
        }

        public float Cao(float x, float z, float thay)
        {
            x -= 0.5f; z -= 0.5f;
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
            float u = x - ix, v = z - iz;
            return Mathf.Lerp(Mathf.Lerp(H(ix, iz, thay), H(ix + 1, iz, thay), u), Mathf.Lerp(H(ix, iz + 1, thay), H(ix + 1, iz + 1, thay), u), v);
        }

        public static bool ChanXe(int k) => k == Het || k == VatCan || k == Nuoc || k == PhanCach;
        public static bool ChanNguoi(int k) => k == Het || k == VatCan || k == Nuoc;

        /// Hướng trống quanh một điểm bị chặn (dùng làm pháp tuyến để trượt dọc tường).
        public Vector3 HuongTrong(Vector3 p, bool xe)
        {
            Vector3 n = Vector3.zero;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                for (float r = 0.5f; r < 1.6f; r += 0.5f)
                {
                    var h = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    int k = Loai(p + h * r);
                    if (!(xe ? ChanXe(k) : ChanNguoi(k))) n += h;
                }
            }
            return n.sqrMagnitude < 0.01f ? Vector3.zero : n.normalized;
        }
    }
}
