using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace XLuc
{
    /// <summary>
    /// Tuyến dài 26 km nên cảnh cắt thành từng khúc 200 m nằm trong StreamingAssets/khuc.
    /// Chạy tới đâu nạp trước tới đó ở luồng phụ, khúc đã qua thì bỏ.
    /// </summary>
    public class NapKhuc : MonoBehaviour
    {
        public const float Dai = 200f, Dau = 2940f;
        public const int CoDinh = 32;                 // số byte mỗi đỉnh
        public static readonly VertexAttributeDescriptor[] Dang =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 2)
        };

        public Material[] vatLieu;
        public int soKhuc;
        public GameObject canhCu;            // khúc nhà tới Phú Đa, đi xa rồi thì tắt
        public float truoc = 1250f, sau = 260f, gan = 420f;

        class Luoi { public byte mat, co; public int nv, ni; public Bounds b; public byte[] v, t; }
        class DuLieuKhuc { public Vector3 goc; public List<Luoi> l; }
        class Khuc
        {
            public Task<DuLieuKhuc> doc;
            public GameObject g;
            public int xong;
            public bool du;
            public readonly List<Mesh> m = new List<Mesh>();
            public readonly List<Renderer> chiTiet = new List<Renderer>();
            public bool hienCt = true;
        }
        readonly Dictionary<int, Khuc> dang = new Dictionary<int, Khuc>();
        readonly List<int> bo = new List<int>();

        static string Tep(int k) => Path.Combine(Application.streamingAssetsPath, "khuc", k < 0 ? "nen.bin" : $"k{k:000}.bin");

        static DuLieuKhuc Doc(string f)
        {
            using (DeflateStream z = new DeflateStream(new MemoryStream(File.ReadAllBytes(f)), CompressionMode.Decompress))
            using (BinaryReader r = new BinaryReader(new BufferedStream(z, 1 << 16)))
            {
                DuLieuKhuc d = new DuLieuKhuc { goc = new Vector3(r.ReadSingle(), 0, r.ReadSingle()) };
                int n = r.ReadInt32();
                d.l = new List<Luoi>(n);
                for (int i = 0; i < n; i++)
                {
                    Luoi l = new Luoi { mat = r.ReadByte(), co = r.ReadByte(), nv = r.ReadInt32(), ni = r.ReadInt32() };
                    Vector3 a = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), b = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    l.b = new Bounds(a, b);
                    l.v = r.ReadBytes(l.nv * CoDinh);
                    l.t = r.ReadBytes(l.ni * (l.nv > 65535 ? 4 : 2));
                    d.l.Add(l);
                }
                return d;
            }
        }

        Khuc Goi(int k)
        {
            string f = Tep(k);
            Khuc q = new Khuc { doc = Task.Run(() => Doc(f)) };
            dang[k] = q;
            return q;
        }

        /// <summary>Đưa một lưới lên cạc hình; trả về true khi khúc đã đủ.</summary>
        bool Dung(int k, Khuc q)
        {
            if (q.du) return true;
            if (!q.doc.IsCompleted) return false;
            if (q.doc.IsFaulted) { Debug.LogError("XLuc: không đọc được khúc " + k + ": " + q.doc.Exception.InnerException?.Message); q.du = true; return true; }
            DuLieuKhuc d = q.doc.Result;
            if (!q.g) { q.g = new GameObject(k < 0 ? "NenXa" : "Khuc" + k); q.g.transform.SetParent(transform, false); q.g.transform.position = d.goc; }
            if (q.xong < d.l.Count)
            {
                Luoi l = d.l[q.xong++];
                const MeshUpdateFlags im = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
                Mesh m = new Mesh { name = "k" + k + "_" + q.xong };
                m.SetVertexBufferParams(l.nv, Dang);
                m.SetVertexBufferData(l.v, 0, 0, l.v.Length, 0, im);
                m.SetIndexBufferParams(l.ni, l.nv > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16);
                m.SetIndexBufferData(l.t, 0, 0, l.t.Length, im);
                m.SetSubMesh(0, new SubMeshDescriptor(0, l.ni) { bounds = l.b, vertexCount = l.nv }, im);
                m.bounds = l.b;
                m.UploadMeshData(true);
                q.m.Add(m);
                GameObject g = new GameObject(vatLieu[l.mat].name);
                g.transform.SetParent(q.g.transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = m;
                MeshRenderer r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = vatLieu[l.mat];
                r.shadowCastingMode = (l.co & 1) != 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                if ((l.co & 2) != 0) q.chiTiet.Add(r);
                l.v = l.t = null;
            }
            if (q.xong >= d.l.Count) { q.du = true; q.doc = null; }
            return q.du;
        }

        void Bo(Khuc q)
        {
            foreach (Mesh m in q.m) Destroy(m);
            if (q.g) Destroy(q.g);
        }

        /// <summary>Gọi mỗi khung hình. ngay = true thì nạp cho đủ rồi mới trả về (lúc bắt đầu hay hồi sinh).</summary>
        public void CapNhat(float s, bool ngay)
        {
            if (soKhuc <= 0) return;
            int a = Mathf.Max(0, Mathf.FloorToInt((s - sau - Dau) / Dai)), b = Mathf.Min(soKhuc - 1, Mathf.FloorToInt((s + truoc - Dau) / Dai));
            if (!dang.ContainsKey(-1)) Goi(-1);
            for (int k = a; k <= b; k++) if (!dang.ContainsKey(k)) Goi(k);
            bo.Clear();
            foreach (KeyValuePair<int, Khuc> q in dang) if (q.Key >= 0 && (q.Key < a - 1 || q.Key > b + 1)) bo.Add(q.Key);
            foreach (int k in bo) { Bo(dang[k]); dang.Remove(k); }
            // mỗi khung chỉ dựng vài lưới, khúc gần làm trước, để khỏi khựng
            int con = ngay ? 1 << 20 : 2;
            if (ngay) dang[-1].doc?.Wait();
            while (con > 0 && !dang[-1].du && dang[-1].doc.IsCompleted) { Dung(-1, dang[-1]); con--; }
            for (int k = a; k <= b; k++)
            {
                Khuc q = dang[k];
                if (ngay && !q.du) try { q.doc.Wait(); } catch { }
                while (con > 0 && !q.du && q.doc.IsCompleted) { Dung(k, q); con--; }
                float d0 = Dau + k * Dai;
                bool ct = s > d0 - gan && s < d0 + Dai + 80f;
                if (ct != q.hienCt || !q.du) { q.hienCt = ct; foreach (Renderer r in q.chiTiet) r.enabled = ct; }
            }
            bool cu = s < 3900f;
            if (canhCu && canhCu.activeSelf != cu) canhCu.SetActive(cu);
        }

        public bool DangCho(float s)
        {
            int k = Mathf.FloorToInt((s + 250f - Dau) / Dai);
            return k >= 0 && k < soKhuc && (!dang.TryGetValue(k, out Khuc q) || !q.du);
        }

        void OnDestroy() { foreach (Khuc q in dang.Values) foreach (Mesh m in q.m) Destroy(m); }
    }
}