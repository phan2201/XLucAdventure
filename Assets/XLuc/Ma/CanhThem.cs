using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
namespace XLuc
{
    /// Nạp mẫu 3D và cảnh thêm từ StreamingAssets/them: xe không người, công an, ba lô, tay lái, nhà cao tầng, biển tốc độ, đèn, rào cuối đường.
    public partial class CanhThem
    {
        [Serializable] private class DuLieu { public float[] vung; public float[] den; public float[] cua; public float[] rao; }
        private readonly DuLieu dl;
        private readonly string goc = Path.Combine(Application.streamingAssetsPath, "them");
        private readonly Dictionary<string, GameObject> mau = new Dictionary<string, GameObject>();
        private readonly Transform khoMau, cha;
        private readonly Material matXe, matSon;
        private readonly List<(Transform t, float s)> nha = new List<(Transform, float)>();
        private readonly Duong d;
        private class Den { public int i; public Renderer[][] bong = { new Renderer[4], new Renderer[4], new Renderer[4] }; public GameObject g; public float s; }
        private readonly List<Den> den = new List<Den>();
        public float[] Cua => dl.cua;
        public Material MatSon => matSon;
        public readonly List<Material> VatSang = new List<Material>();      // biển hiệu, kính tầng trệt tự sáng
        public (Mesh, Material)[] LuoiCua(string t)
        {
            if (!mau.TryGetValue(t, out var g)) return Array.Empty<(Mesh, Material)>();
            var a = g.GetComponentsInChildren<MeshFilter>(true); var k = new (Mesh, Material)[a.Length];
            for (int i = 0; i < a.Length; i++) k[i] = (a[i].sharedMesh, a[i].GetComponent<MeshRenderer>().sharedMaterial);
            return k;
        }

        public CanhThem(Duong d, Renderer xeMinh, Material son, Material caoTang, Material[] bongDen)
        {
            this.d = d;
            dl = JsonUtility.FromJson<DuLieu>(File.ReadAllText(Path.Combine(goc, "them.json")));
            cha = new GameObject("CanhThem").transform; khoMau = new GameObject("MauThem").transform; khoMau.gameObject.SetActive(false);
            matXe = xeMinh.sharedMaterial; matSon = son;
            foreach (string t in new[] { "xekhong", "canhsat", "ruot", "balo", "ta_than", "ta_lai", "ta_dh", "den", "bien50", "bien60", "bien70", "rao", "quancoc", "chaucay", "thungrac" }.Concat(MauTaiThem).Concat(Directory.GetFiles(goc, "ph_*.bin").Select(f => Path.GetFileNameWithoutExtension(f)))) NapMau(t);
            NapNha(caoTang);
            int n0 = d.Nga.Length; var s = new List<float>();
            for (int i = 0; i + 1 < dl.den.Length; i += 2) s.Add(dl.den[i]);
            d.ThemNga(s.ToArray());
            for (int i = n0; i < d.Nga.Length; i++) DungDen(i, bongDen);
            DungBien(); DungRao();
        }
        public bool CoXeNgang(int i, int cu) => i < cu || dl.den[(i - cu) * 2 + 1] > 0.5f;

        private static Mesh DocLuoi(BinaryReader r)
        {
            int nv = r.ReadInt32(), ni = r.ReadInt32(); var v = new Vector3[nv]; var n = new Vector3[nv]; var u = new Vector2[nv]; var c = new Color32[nv];
            for (int i = 0; i < nv; i++) v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < nv; i++) n[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < nv; i++) u[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < nv; i++) c[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
            var t = new int[ni]; for (int i = 0; i < ni; i++) t[i] = r.ReadInt32();
            var m = new Mesh { indexFormat = nv > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = v, normals = n, uv = u, colors32 = c, triangles = t };
            m.RecalculateBounds(); return m;
        }
        private BinaryReader Mo(string t) => new BinaryReader(new BufferedStream(new DeflateStream(new MemoryStream(File.ReadAllBytes(Path.Combine(goc, t + ".bin"))), CompressionMode.Decompress), 1 << 16));
        private Texture2D Anh(string t, bool lap)
        {
            var x = new Texture2D(2, 2, TextureFormat.RGBA32, true, false) { name = t, wrapMode = lap ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, anisoLevel = 8 };
            x.LoadImage(File.ReadAllBytes(Path.Combine(goc, t + ".png")), true); return x;
        }
        private void NapMau(string t)
        {
            if (!File.Exists(Path.Combine(goc, t + ".bin"))) { Debug.LogWarning("XLuc: thiếu mẫu " + t); return; }
            using var r = Mo(t); var g = new GameObject(t); g.transform.SetParent(khoMau, false);
            int phan = r.ReadInt32();                       // một mẫu có thể gồm phần có ảnh và phần sơn màu đỉnh
            for (int i = 0; i < phan; i++)
            {
                string anh = r.ReadString(); var m = DocLuoi(r); m.name = t + i; m.UploadMeshData(true);
                var k = new GameObject(t + i); k.transform.SetParent(g.transform, false); k.AddComponent<MeshFilter>().sharedMesh = m;
                var q = k.AddComponent<MeshRenderer>();
                if (anh == "") q.sharedMaterial = matSon; else if (anh.StartsWith("ph_")) q.sharedMaterial = VatPh(anh); else { var mt = new Material(matXe) { name = anh }; mt.SetTexture("_BaseMap", Anh(anh, false)); mt.SetFloat("_Xuoc", t.StartsWith("xe") || t.StartsWith("bantai") || t.StartsWith("vespa") || t == "ruot" ? 0.45f : 0f); if (t is "dua" or "chuoi" or "tre") CatLa(mt); if (anh == "mattoc") mt.SetFloat("_Sang", 0.75f); q.sharedMaterial = mt; }
            }
            mau[t] = g;
        }
        private readonly Dictionary<string, Material> vatPh = new Dictionary<string, Material>();
        /// Vật liệu của model Poly Haven (đổi bằng PhNhap): "_la" là ảnh có phần trong suốt, "_sang" là mặt kính đèn.
        private Material VatPh(string a)
        {
            if (vatPh.TryGetValue(a, out var m)) return m;
            if (a.EndsWith("_sang")) { m = new Material(matSon) { name = a }; m.SetColor("_BaseColor", new Color(1f, 0.82f, 0.55f)); m.SetFloat("_Sang", 0.35f); VatSang.Add(m); }
            else { m = new Material(matXe) { name = a }; m.SetTexture("_BaseMap", Anh(a, true)); m.SetFloat("_Xuoc", 0f); m.SetFloat("_Kim", 0f); m.SetFloat("_Nham", 0.72f); if (a.Contains("trash") || a.Contains("tyre")) m.SetColor("_BaseColor", new Color(2.2f, 2.2f, 2.3f)); if (a.EndsWith("_la")) CatLa(m); }
            return vatPh[a] = m;
        }
        public Texture2D AnhPh(string a) => File.Exists(Path.Combine(goc, a + ".png")) ? Anh(a, false) : null;
        /// Lá cây vẽ trên miếng phẳng: cắt theo phần trong suốt của ảnh, nhìn được cả hai mặt.
        private static void CatLa(Material m)
        {
            m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cat", 1f); m.SetFloat("_Cutoff", 0.4f); m.SetFloat("_Cull", 0f); m.SetFloat("_Nham", 0.85f);
            m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)RenderQueue.AlphaTest;
        }
        public Transform Dung(string t, Transform cho)
        {
            if (!mau.TryGetValue(t, out var g)) { var r = new GameObject(t); r.transform.SetParent(cho, false); return r.transform; }
            var x = UnityEngine.Object.Instantiate(g, cho, false); x.name = t; return x.transform;
        }
        /// Hai bóng chớp xanh đỏ gắn trên xe công an.
        public Renderer[] GanDenChop(Transform xe)
        {
            var a = new Renderer[2];
            for (int i = 0; i < 2; i++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Sphere); UnityEngine.Object.Destroy(b.GetComponent("Collider")); b.transform.SetParent(xe, false);
                b.transform.localPosition = new Vector3(i == 0 ? -0.24f : 0.24f, 1.27f, 0.62f); b.transform.localScale = Vector3.one * 0.11f;
                a[i] = b.GetComponent<MeshRenderer>(); a[i].sharedMaterial = MatChop(i); a[i].shadowCastingMode = ShadowCastingMode.Off;
            }
            return a;
        }
        private readonly Material[] chop = new Material[2];
        private Material MatChop(int i) { if (!chop[i]) { chop[i] = new Material(matSon) { name = "chop" + i }; chop[i].SetColor("_BaseColor", i == 0 ? new Color(0.1f, 0.3f, 3f) : new Color(3f, 0.1f, 0.08f)); chop[i].SetFloat("_Sang", 2f); } return chop[i]; }
        private void NapNha(Material caoTang)
        {
            if (!File.Exists(Path.Combine(goc, "nha.bin"))) return;
            using var r = Mo("nha"); var ds = new Dictionary<string, Material>(); int n = r.ReadInt32();
            for (int i = 0; i < n; i++)
            {
                float s = r.ReadSingle(); var p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); int phan = r.ReadInt32();
                var g = new GameObject("NhaCao" + i).transform; g.SetParent(cha, false); g.position = p;
                for (int j = 0; j < phan; j++)
                {
                    string a = r.ReadString(); var m = DocLuoi(r); m.UploadMeshData(true);
                    if (!ds.TryGetValue(a, out var mt)) { if (a == "") mt = matSon; else { mt = new Material(caoTang) { name = a }; mt.SetTexture("_BaseMap", Anh(a, true)); mt.SetFloat("_Nham", a.Contains("kinh") ? 0.16f : 0.6f); mt.SetFloat("_CuaSo", a.StartsWith("nha") || a.StartsWith("kinh") ? 1f : 0f); if (a.Contains("sang")) { mt.SetFloat("_Sang", a.StartsWith("bien") ? 0.5f : 0.32f); VatSang.Add(mt); } } ds[a] = mt; }
                    var k = new GameObject("p" + j); k.transform.SetParent(g, false); k.AddComponent<MeshFilter>().sharedMesh = m; k.AddComponent<MeshRenderer>().sharedMaterial = mt;
                }
                nha.Add((g, s));
            }
        }
        private Vector3 Cho(float s, float o) => d.Diem(s, o, -0.06f);
        private void DungDen(int i, Material[] bongDen)
        {
            float s = d.Nga[i]; var q = new Den { i = i, s = s, g = new GameObject("DenMoi" + i) }; q.g.transform.SetParent(cha, false);
            // hai cột mỗi chiều: một cột thấp trước vạch dừng, một cột vươn ra lòng đường phía bên kia ngã tư
            for (int k = 0; k < 2; k++)
            {
                float chieu = k == 0 ? 1f : -1f; float s2 = s + chieu * 12f;
                var t = Dung("den", q.g.transform); t.SetPositionAndRotation(Cho(s2, chieu * (d.Rong(s2) + 0.8f)), Quaternion.Euler(0f, d.Huong(s2) + (k == 0 ? 180f : 0f), 0f));
                float vuon = Mathf.Clamp(d.Rong(s2) * 0.45f + 0.8f, 2.2f, 4.6f); t.localScale = Vector3.one;
                for (int m = 0; m < 3; m++) for (int cao = 0; cao < 2; cao++)
                {
                    var b = GameObject.CreatePrimitive(PrimitiveType.Sphere); UnityEngine.Object.Destroy(b.GetComponent("Collider")); b.transform.SetParent(t, false);
                    b.transform.localPosition = cao == 0 ? new Vector3(0f, 3.34f - m * 0.3f, 0.13f) : new Vector3(3.4f, 6.04f - m * 0.4f, 0.16f); b.transform.localScale = new Vector3(1f, 1f, 0.35f) * (cao == 0 ? 0.21f : 0.29f);
                    var r = b.GetComponent<MeshRenderer>(); r.sharedMaterial = bongDen[m]; r.shadowCastingMode = ShadowCastingMode.Off; q.bong[m][k * 2 + cao] = r;
                }
            }
            q.g.SetActive(false); den.Add(q);
        }
        /// mauDen: 0 xanh, 1 vàng, 2 đỏ
        public void CapNhat(float s, Func<int, int> mauDen)
        {
            foreach (var q in den)
            {
                float x = q.s - s; bool h = x > -60f && x < 620f; if (q.g.activeSelf != h) q.g.SetActive(h); if (!h) continue;
                int m = mauDen(q.i); for (int k = 0; k < 3; k++) foreach (var r in q.bong[k]) r.enabled = k == 2 - m;
            }
            foreach (var (t, sn) in nha) { bool h = sn - s < 2600f && sn - s > -700f; if (t.gameObject.activeSelf != h) t.gameObject.SetActive(h); }
        }
        public float GioiHan(float s) { float v = 50f; for (int i = 0; i + 1 < dl.vung.Length && dl.vung[i] <= s; i += 2) v = dl.vung[i + 1]; return v; }
        private void DungBien()
        {
            var cho = new List<float>();
            for (int i = 0; i + 1 < dl.vung.Length; i += 2) { float s = Mathf.Max(30f, dl.vung[i]); float e = i + 2 < dl.vung.Length ? dl.vung[i + 2] : d.Dich; cho.Add(s); for (s += 900f; s < e - 350f; s += 900f) cho.Add(s); }
            foreach (float s in d.Nga) cho.Add(s + 45f);     // sau mỗi ngã tư nhắc lại
            foreach (float s0 in cho)
            {
                float s = s0; if (s > d.Dich - 60f) continue; int v = (int)GioiHan(s + 1f);
                Dung("bien" + v, cha).SetPositionAndRotation(Cho(s, d.Rong(s) + 0.75f), Quaternion.Euler(0f, d.Huong(s) + 180f, 0f));
                if (d.Giua(s) > 1.2f) Dung("bien" + v, cha).SetPositionAndRotation(Cho(s, d.Giua(s) * 0.3f) + Vector3.up * 0.3f, Quaternion.Euler(0f, d.Huong(s) + 180f, 0f));
            }
        }
        private void DungRao()
        {
            for (int i = 0; i + 3 < dl.rao.Length; i += 4)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(dl.rao[i + 3] / 1.9f)); var q = Quaternion.Euler(0f, dl.rao[i + 2], 0f);
                for (int k = 0; k < n; k++) Dung("rao", cha).SetPositionAndRotation(new Vector3(dl.rao[i], 0f, dl.rao[i + 1]) + q * new Vector3((k - (n - 1) * 0.5f) * 1.9f, 0f, 0f), q);
            }
        }
        public void DatCaoRao(MatDat m) { foreach (Transform t in cha) if (t.name == "rao") { var p = t.position; p.y = m.Cao(p.x, p.z, 0f); t.position = p; } }
    }
    public partial class Duong
    {
        public void ThemNga(float[] s) { var a = new float[d.nga.Length + s.Length]; d.nga.CopyTo(a, 0); s.CopyTo(a, d.nga.Length); d.nga = a; }
    }
}
