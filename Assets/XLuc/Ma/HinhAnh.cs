using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace XLuc
{
    /// Phối màu kiểu phim: C đổi bộ màu. Chạy bằng một Volume riêng đè lên Volume có sẵn, không sửa file nào của dự án.
    public class PhoiMau
    {
        private struct Bo
        {
            public string ten; public float phoi, tuong, bao, nhiet, tim, nhoe, nguong, loe, toi, hat, tia;
            public Vector4 bongToi, giua, sangT; public Color tachToi, tachSang; public float canTach;
        }
        private static Vector4 Mau(float r, float g, float b, float w = 0f) => new Vector4(r, g, b, w);
        private static readonly Bo[] cacBo =
        {
            // xanh lạnh ở vùng tối, cam ở vùng nắng
            new Bo { ten = "Điện ảnh", phoi = 0.62f, tuong = 8f, bao = 6f, nhiet = 5f, tim = -2f, loe = 0.6f, nguong = 0.95f, nhoe = 0.72f, toi = 0.22f, hat = 0.16f, tia = 1.7f, bongToi = Mau(0.93f, 1f, 1.10f, -0.015f), giua = Mau(1.01f, 1f, 0.985f), sangT = Mau(1.06f, 1f, 0.93f, 0.02f), tachToi = new Color(0.36f, 0.49f, 0.60f), tachSang = new Color(0.66f, 0.50f, 0.36f), canTach = 12f },
            new Bo { ten = "Rực rỡ", phoi = 0.38f, tuong = 13f, bao = 26f, nhiet = 7f, tim = 0f, loe = 0.55f, nguong = 1f, nhoe = 0.66f, toi = 0.16f, hat = 0.04f, tia = 1.3f, bongToi = Mau(0.99f, 1f, 1.02f), giua = Mau(1.01f, 1.01f, 0.98f, 0.02f), sangT = Mau(1.02f, 1.01f, 0.98f), tachToi = new Color(0.5f, 0.5f, 0.5f), tachSang = new Color(0.52f, 0.5f, 0.47f), canTach = 0f },
            new Bo { ten = "Huế mộng", phoi = 0.56f, tuong = 2f, bao = -8f, nhiet = -5f, tim = 7f, loe = 0.85f, nguong = 0.85f, nhoe = 0.8f, toi = 0.24f, hat = 0.12f, tia = 2.2f, bongToi = Mau(0.97f, 0.97f, 1.08f, 0.02f), giua = Mau(1.01f, 0.99f, 1.02f, 0.02f), sangT = Mau(1.03f, 0.99f, 1f), tachToi = new Color(0.46f, 0.43f, 0.60f), tachSang = new Color(0.58f, 0.49f, 0.47f), canTach = 5f },
            new Bo { ten = "Phim cũ", phoi = 0.52f, tuong = 8f, bao = -16f, nhiet = 15f, tim = 3f, loe = 0.5f, nguong = 0.95f, nhoe = 0.7f, toi = 0.36f, hat = 0.42f, tia = 1.5f, bongToi = Mau(1.03f, 1f, 0.95f, 0.035f), giua = Mau(1.02f, 1f, 0.95f), sangT = Mau(1.05f, 1.01f, 0.9f, -0.03f), tachToi = new Color(0.45f, 0.50f, 0.44f), tachSang = new Color(0.63f, 0.54f, 0.38f), canTach = 0f },
            new Bo { ten = "Gốc", tia = 1f }
        };
        private readonly Volume v; private readonly VolumeProfile p; private int bo;
        private readonly ColorAdjustments ca; private readonly WhiteBalance wb; private readonly Bloom bl; private readonly LiftGammaGain lgg; private readonly SplitToning st; private readonly Vignette vg; private readonly FilmGrain fg; private readonly ChromaticAberration qs; private readonly DepthOfField mo;
        public float Tia => cacBo[bo].tia;
        public string Ten => cacBo[bo].ten;
        private readonly Material[] sang; private readonly float[] sangGoc;

        public PhoiMau(Transform cha, IEnumerable<Material> tuSang)
        {
            v = new GameObject("PhoiMau").AddComponent<Volume>(); v.transform.SetParent(cha, false); v.isGlobal = true; v.priority = 20f;
            p = ScriptableObject.CreateInstance<VolumeProfile>(); v.sharedProfile = p;
            ca = p.Add<ColorAdjustments>(); wb = p.Add<WhiteBalance>(); bl = p.Add<Bloom>(); lgg = p.Add<LiftGammaGain>(); st = p.Add<SplitToning>(); vg = p.Add<Vignette>(); fg = p.Add<FilmGrain>(); qs = p.Add<ChromaticAberration>(); mo = p.Add<DepthOfField>();
            mo.mode.Override(DepthOfFieldMode.Gaussian); mo.gaussianStart.Override(70f); mo.gaussianEnd.Override(420f); mo.gaussianMaxRadius.Override(0.7f); mo.highQualitySampling.Override(false);
            sang = tuSang.ToArray(); sangGoc = sang.Select(m => m.GetFloat("_Sang")).ToArray();
            Chon(Mathf.Clamp(PlayerPrefs.GetInt("phoiMau", 0), 0, cacBo.Length - 1));
        }
        public string Doi() { Chon((bo + 1) % cacBo.Length); PlayerPrefs.SetInt("phoiMau", bo); return Ten; }
        public void Chon(int i)
        {
            bo = i; var b = cacBo[i]; v.weight = b.ten == "Gốc" ? 0f : 1f; if (v.weight == 0f) return;
            ca.postExposure.Override(b.phoi); ca.contrast.Override(b.tuong); ca.saturation.Override(b.bao);
            wb.temperature.Override(b.nhiet); wb.tint.Override(b.tim);
            bl.threshold.Override(b.nguong); bl.intensity.Override(b.loe); bl.scatter.Override(b.nhoe); bl.tint.Override(new Color(1f, 0.93f, 0.86f)); bl.highQualityFiltering.Override(true);
            lgg.lift.Override(b.bongToi); lgg.gamma.Override(b.giua); lgg.gain.Override(b.sangT);
            st.shadows.Override(b.tachToi); st.highlights.Override(b.tachSang); st.balance.Override(b.canTach);
            vg.intensity.Override(b.toi); vg.smoothness.Override(0.55f);
            fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(b.hat);
        }
        /// uot, may: 0..1 lấy từ thời tiết; toc 0..1; choang: vừa té thì nhoè màu viền.
        public void CapNhat(float uot, float may, float dem, float toc, float choang)
        {
            float k = Mathf.Max(may, uot * 0.6f) * (1f - dem);
            if (v.weight > 0f) { var b = cacBo[bo]; ca.postExposure.value = b.phoi + k * 0.42f + dem * 0.35f; ca.contrast.value = b.tuong * (1f - k * 0.45f); wb.temperature.value = b.nhiet - k * 9f; bl.intensity.value = b.loe * (1f + k * 0.5f + dem * 0.7f); qs.intensity.Override(Mathf.Clamp01(toc * 0.12f + choang)); }
            for (int i = 0; i < sang.Length; i++) sang[i].SetFloat("_Sang", sangGoc[i] * (1f + k * 1.5f + dem * 4f));          // trời tối thì biển hiệu, cửa kính rực hơn
        }
    }

    /// Gương nước trên mặt đường: một máy quay lật qua mặt đường vẽ vào ảnh, lưới vũng nước lấy ảnh đó theo đúng chỗ trên màn hình.
    public class GuongNuoc
    {
        private const int Lop = 4;                                     // lớp Water có sẵn
        private readonly Camera cam; private readonly Duong d; private readonly Mesh m; private readonly MeshRenderer r; private readonly Material mt;
        private RenderTexture rt; private readonly List<Vector3> dv = new(); private readonly List<Vector2> uv = new(); private readonly List<Color> mau = new(); private readonly List<int> tam = new();
        private readonly List<float> mep = new(); private static readonly int IdToc = Shader.PropertyToID("_XLucToc"), IdNhoe = Shader.PropertyToID("_XLucNhoe");
        private float sCu = -999f, uotCu = -1f, tocGoc, nhoeGoc; public bool Bat = true;
        public Renderer Hinh => r;

        public GuongNuoc(Transform cha, Duong d, Camera chinh)
        {
            this.d = d; var g = new GameObject("VungNuoc") { layer = Lop }; g.transform.SetParent(cha, false); m = new Mesh { name = "VungNuoc" }; m.MarkDynamic(); g.AddComponent<MeshFilter>().sharedMesh = m;
            r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; mt = new Material(Shader.Find("Sprites/Default")) { name = "VungNuoc", renderQueue = 2990 }; r.sharedMaterial = mt;
            cam = new GameObject("MayGuong").AddComponent<Camera>(); cam.transform.SetParent(cha, false); cam.CopyFrom(chinh); cam.depth = chinh.depth - 10f; cam.cullingMask = chinh.cullingMask & ~(1 << Lop); cam.allowMSAA = false;
            var a = cam.GetUniversalAdditionalCameraData(); a.renderPostProcessing = false; a.renderShadows = false; a.requiresColorOption = CameraOverrideOption.Off;
            Bat = PlayerPrefs.GetInt("guong", 1) == 1;
            RenderPipelineManager.beginCameraRendering += Truoc; RenderPipelineManager.endCameraRendering += Sau;
        }
        public void Huy() { RenderPipelineManager.beginCameraRendering -= Truoc; RenderPipelineManager.endCameraRendering -= Sau; if (rt) rt.Release(); }
        private void Truoc(ScriptableRenderContext c, Camera k) { if (k != cam) return; GL.invertCulling = true; tocGoc = Shader.GetGlobalFloat(IdToc); Shader.SetGlobalFloat(IdToc, 0f); nhoeGoc = Shader.GetGlobalFloat(IdNhoe); Shader.SetGlobalFloat(IdNhoe, 0f); }
        private void Sau(ScriptableRenderContext c, Camera k) { if (k != cam) return; GL.invertCulling = false; Shader.SetGlobalFloat(IdToc, tocGoc); Shader.SetGlobalFloat(IdNhoe, nhoeGoc); }
        public bool Doi() { Bat = !Bat; PlayerPrefs.SetInt("guong", Bat ? 1 : 0); return Bat; }

        private static float Nhieu(float x, float y) => Mathf.PerlinNoise(x + 731.3f, y + 212.7f);
        /// Độ ướt từng chỗ: trời khô vẫn còn ít vũng đọng từ đêm qua, mưa thì vũng loang gần kín đường.
        private float Dong(float s, float o, float rong, float uot)
        {
            float n = Nhieu(s * 0.13f, o * 0.42f) * 0.62f + Nhieu(s * 0.55f, o * 0.95f) * 0.28f + Nhieu(s * 1.9f, o * 2.3f) * 0.1f, le = Mathf.Abs(o) / rong;
            float ng = Mathf.Lerp(0.625f - 0.05f * le * le, 0.36f, uot);
            float a = Mathf.SmoothStep(0f, 1f, (n - ng) / Mathf.Lerp(0.035f, 0.09f, uot));
            return Mathf.Max(a, uot * 0.42f) * Mathf.Clamp01((1f - le) * rong * 2.5f);
        }
        public void CapNhat(Camera chinh, float S, float uot, float dem, bool chay)
        {
            uot = Mathf.Max(uot, dem * 0.9f);          // đêm: gần kín mặt đường soi đèn
            bool h = Bat && chay && chinh.enabled; if (r.enabled != h) { r.enabled = h; } cam.enabled = h; if (!h) return;
            int w = Mathf.Max(320, Screen.width / 2), c = Mathf.Max(180, Screen.height / 2);
            if (!rt || rt.width != w || rt.height != c) { if (rt) rt.Release(); rt = new RenderTexture(w, c, 24, RenderTextureFormat.RGB111110Float) { name = "Guong", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; cam.targetTexture = rt; mt.mainTexture = rt; }
            float s0 = Mathf.Floor(S / 2f) * 2f; if (s0 != sCu || Mathf.Abs(uot - uotCu) > 0.02f) DungLuoi(s0, uot);
            // lật máy quay qua mặt đường trước mũi xe
            Vector3 a = d.Diem(S - 2f, 0f), b = d.Diem(S + 26f, 0f), doc = (b - a).normalized; Vector3 ngang = new Vector3(doc.z, 0f, -doc.x).normalized, n = Vector3.Cross(doc, ngang); if (n.y < 0f) n = -n;
            float D = -Vector3.Dot(n, a) - 0.02f; var L = Matrix4x4.identity;
            L.m00 = 1f - 2f * n.x * n.x; L.m01 = -2f * n.x * n.y; L.m02 = -2f * n.x * n.z; L.m03 = -2f * D * n.x;
            L.m10 = -2f * n.y * n.x; L.m11 = 1f - 2f * n.y * n.y; L.m12 = -2f * n.y * n.z; L.m13 = -2f * D * n.y;
            L.m20 = -2f * n.z * n.x; L.m21 = -2f * n.z * n.y; L.m22 = 1f - 2f * n.z * n.z; L.m23 = -2f * D * n.z;
            Vector3 cho = chinh.transform.position; cam.transform.position = L.MultiplyPoint(cho); cam.transform.rotation = Quaternion.LookRotation(L.MultiplyVector(chinh.transform.forward), L.MultiplyVector(chinh.transform.up));
            cam.fieldOfView = chinh.fieldOfView; cam.aspect = chinh.aspect; cam.nearClipPlane = 0.1f; cam.farClipPlane = chinh.farClipPlane;
            cam.worldToCameraMatrix = chinh.worldToCameraMatrix * L; cam.ResetProjectionMatrix();
            Matrix4x4 V = cam.worldToCameraMatrix; Vector3 pv = V.MultiplyPoint(a + n * 0.04f), nv = V.MultiplyVector(n).normalized;
            cam.projectionMatrix = cam.CalculateObliqueMatrix(new Vector4(nv.x, nv.y, nv.z, -Vector3.Dot(pv, nv)));
            // toạ độ ảnh và độ trong theo góc nhìn
            Matrix4x4 VP = chinh.projectionMatrix * chinh.worldToCameraMatrix; float t = Time.time;
            for (int i = 0; i < dv.Count; i++)
            {
                Vector3 q = dv[i]; Vector4 k = VP * new Vector4(q.x, q.y, q.z, 1f); float ww = Mathf.Max(k.w, 0.05f); float gon = uot * 0.006f * Mathf.Sin(q.x * 5.3f + t * 7f) * Mathf.Cos(q.z * 4.7f - t * 6f);
                uv[i] = new Vector2(k.x / ww * 0.5f + 0.5f + gon, k.y / ww * 0.5f + 0.5f + gon * 1.5f);
                Vector3 v = cho - q; float cs = Mathf.Clamp01(v.y / Mathf.Max(v.magnitude, 0.01f)), x = 1f - cs, f = 0.06f + 0.9f * x * x * x * x; f = Mathf.Lerp(f, 0.14f + 0.86f * x * x, dem); mau[i] = new Color(0.93f, 0.95f, 0.97f, mep[i] * Mathf.Clamp01(f) * 0.92f);
            }
            m.SetUVs(0, uv); m.SetColors(mau);
        }
        private void DungLuoi(float s0, float uot)
        {
            sCu = s0; uotCu = uot; dv.Clear(); uv.Clear(); mau.Clear(); tam.Clear(); mep.Clear(); const int cot = 27; int hang = 0;
            for (float s = s0 - 4f; s < s0 + 120f; s += s < s0 + 14f ? 0.33f : s < s0 + 40f ? 0.8f : 2f, hang++)
            {
                float rg = d.Rong(s);
                for (int j = 0; j < cot; j++)
                {
                    float o = Mathf.Lerp(-rg, rg, j / (cot - 1f)); dv.Add(d.Diem(s, o, Duong.Khum(o) + 0.018f)); mep.Add(s < 0f ? 0f : Dong(s, o, rg, uot) * Mathf.Clamp01((s0 + 118f - s) / 30f)); uv.Add(Vector2.zero); mau.Add(Color.clear);
                }
            }
            for (int i = 0; i < hang - 1; i++) for (int j = 0; j < cot - 1; j++)
            {
                int a = i * cot + j; if (mep[a] + mep[a + 1] + mep[a + cot] + mep[a + cot + 1] < 0.004f) continue;
                tam.Add(a); tam.Add(a + cot); tam.Add(a + 1); tam.Add(a + 1); tam.Add(a + cot); tam.Add(a + cot + 1);
            }
            m.Clear(); m.SetVertices(dv); m.SetTriangles(tam, 0);
        }
    }

    /// Đồ vỉa hè: mỗi loại một kho vật thể, chỉ bật món nằm trong khoảng nhìn rồi dùng lại món đã qua.
    /// (Bản trước vẽ bằng GPU instancing, nhưng bản build không kèm biến thể shader đó nên không hiện gì.)
    public class VatPho
    {
        private class Loai { public float[] s; public Vector3[] p; public Quaternion[] q; public Mesh[] luoi; public Material[] vl; public float xa, co = 1f; public readonly Dictionary<int, GameObject> dang = new(); public readonly Stack<GameObject> kho = new(); }
        private readonly List<Loai> ds = new(); private readonly Transform cha; private readonly List<int> bo = new(); private float sCu = -1e9f;
        private static readonly HashSet<string> Cao = new() { "dua", "chuoi", "tre", "quanviet", "nhacho" };
        public VatPho(string tep, Func<string, (Mesh, Material)[]> lay)
        {
            cha = new GameObject("VatPho").transform;
            if (!File.Exists(tep)) return;
            using var r = new BinaryReader(new BufferedStream(new DeflateStream(new MemoryStream(File.ReadAllBytes(tep)), CompressionMode.Decompress), 1 << 16)); int n = r.ReadInt32();
            for (int i = 0; i < n; i++)
            {
                string ten = r.ReadString(); int k = r.ReadInt32(); var s = new float[k]; var p = new Vector3[k]; var q = new Quaternion[k];
                for (int j = 0; j < k; j++) { s[j] = r.ReadSingle(); p[j] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); q[j] = Quaternion.Euler(0f, r.ReadSingle(), ten == "xe" ? 7f : 0f); }
                var a = lay(ten == "xe" ? "xekhong" : ten); if (a.Length == 0) continue;
                float xa = Cao.Contains(ten) ? 320f : 170f; var luoi = a.Select(x => x.Item1).ToArray();
                if (ten == "quanviet")
                {   // chỉ có một mẫu quán nên đổi màu, cỡ, độ xoay cho đỡ giống nhau
                    Color[] mq = { Color.white, new Color(0.78f, 0.92f, 1.06f), new Color(1.08f, 0.84f, 0.70f), new Color(0.80f, 1.0f, 0.78f), new Color(1.06f, 0.98f, 0.74f) };
                    for (int c = 0; c < mq.Length; c++)
                    {
                        var i2 = Enumerable.Range(0, k).Where(j => j % mq.Length == c).ToArray();
                        ds.Add(new Loai { s = i2.Select(j => s[j]).ToArray(), p = i2.Select(j => p[j]).ToArray(), q = i2.Select(j => q[j] * Quaternion.Euler(0f, (j * 37 % 9 - 4) * 1.1f, 0f)).ToArray(), luoi = luoi, vl = a.Select(x => Nhan(x.Item2, mq[c])).ToArray(), xa = xa, co = 0.93f + c * 0.035f });
                    }
                    continue;
                }
                if (ten != "xe") { ds.Add(new Loai { s = s, p = p, q = q, luoi = luoi, vl = a.Select(x => x.Item2).ToArray(), xa = xa }); continue; }
                Color[] son = { Color.white, new Color(0.62f, 0.66f, 0.74f), new Color(0.55f, 0.75f, 1.1f), new Color(0.35f, 0.35f, 0.38f) };    // bốn màu xe
                for (int c = 0; c < son.Length; c++)
                {
                    var i2 = Enumerable.Range(0, k).Where(j => (j * 7 + j / 3) % son.Length == c).ToArray();
                    ds.Add(new Loai { s = i2.Select(j => s[j]).ToArray(), p = i2.Select(j => p[j]).ToArray(), q = i2.Select(j => q[j]).ToArray(), luoi = luoi, vl = a.Select(x => Nhan(x.Item2, son[c])).ToArray(), xa = xa });
                }
            }
        }
        /// Mọi chỗ đang có đồ, để xếp thêm đồ khỏi chồng lên nhau.
        public IEnumerable<Vector3> MoiCho => ds.SelectMany(l => l.p);
        /// Thêm một loại đồ xếp bằng mã lúc mở game (DoLe.cs).
        public void Them((Mesh, Material)[] a, List<(float s, Vector3 p, Quaternion q)> x, float xa, float co, Color mau)
        {
            if (a.Length == 0 || x.Count == 0) return; x.Sort((m, n) => m.s.CompareTo(n.s));
            ds.Add(new Loai { s = x.Select(k => k.s).ToArray(), p = x.Select(k => k.p).ToArray(), q = x.Select(k => k.q).ToArray(), luoi = a.Select(k => k.Item1).ToArray(), vl = a.Select(k => mau == Color.white ? k.Item2 : Nhan(k.Item2, mau)).ToArray(), xa = xa, co = co });
        }
        private static Material Nhan(Material g, Color c) { var m = new Material(g); if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * c); return m; }
        private GameObject Lay(Loai l)
        {
            if (l.kho.Count > 0) { var x = l.kho.Pop(); x.SetActive(true); return x; }
            var g = new GameObject("vat"); g.transform.SetParent(cha, false);
            for (int i = 0; i < l.luoi.Length; i++) { var k = new GameObject("phan"); k.transform.SetParent(g.transform, false); k.AddComponent<MeshFilter>().sharedMesh = l.luoi[i]; k.AddComponent<MeshRenderer>().sharedMaterial = l.vl[i]; }
            return g;
        }
        /// Chỗ này có đồ vỉa hè nào đang đứng không (cho người đi bộ tránh).
        public bool Vuong(Vector3 p, float r)
        {
            foreach (var l in ds) foreach (int k in l.dang.Keys) { float x = l.p[k].x - p.x, z = l.p[k].z - p.z, t = r + (l.xa > 200f ? 0.9f : 0.3f); if (x * x + z * z < t * t) return true; }
            return false;
        }
        public void Ve(float S)
        {
            if (Mathf.Abs(S - sCu) < 4f) return; sCu = S;
            foreach (var l in ds)
            {
                int a = Array.BinarySearch(l.s, S - 45f), b = Array.BinarySearch(l.s, S + l.xa); if (a < 0) a = ~a; if (b < 0) b = ~b;
                bo.Clear(); foreach (var k in l.dang) if (k.Key < a || k.Key >= b) bo.Add(k.Key);
                foreach (int k in bo) { var g = l.dang[k]; g.SetActive(false); l.kho.Push(g); l.dang.Remove(k); }
                for (int k = a; k < b; k++) if (!l.dang.ContainsKey(k)) { var g = Lay(l); g.transform.SetPositionAndRotation(l.p[k], l.q[k]); g.transform.localScale = Vector3.one * l.co; l.dang[k] = g; }
            }
        }
    }
    public partial class TroChoi
    {
        private PhoiMau phoiMau; private GuongNuoc guong; private VatPho vatPho; private RungCay rungCay; private DoLe doLe;
        private void TaoHinhAnh()
        {
            // chép vật liệu ra bản riêng để lúc chạy trong Editor không làm đổi file gốc
            for (int i = 0; i < nap.vatLieu.Length; i++) if (nap.vatLieu[i] && nap.vatLieu[i].name is "Pho_bienhieu" or "Pho_bienduong" or "Pho_caotang") { nap.vatLieu[i] = new Material(nap.vatLieu[i]) { name = nap.vatLieu[i].name }; if (nap.vatLieu[i].name == "Pho_bienhieu") nap.vatLieu[i].SetFloat("_Sang", 0.34f); if (nap.vatLieu[i].name == "Pho_caotang") nap.vatLieu[i].SetFloat("_CuaSo", 1f); }
            phoiMau = new PhoiMau(transform, nap.vatLieu.Where(m => m && m.name == "Pho_bienhieu").Concat(canh.VatSang));
            vatPho = new VatPho(Path.Combine(Application.streamingAssetsPath, "them", "vatpho.bin"), canh.LuoiCua);
            doLe = new DoLe(d, dat, soNgaCu, canh, vatPho); if (DangThu) Debug.Log("do le: " + doLe.Ke);
            rungCay = new RungCay(d, dat, nap.vatLieu, canh.AnhPh("ph_cay_la")); if (DangThu) Debug.Log($"rung {rungCay.SoCay} cay: " + string.Join(" ", rungCay.Doan.Select(x => $"{x.x:0}-{x.y:0}{(x.z > 0 ? "P" : "T")}")));
            guong = new GuongNuoc(transform, d, mayQuay);
            demPho = new DemPho(d, dat, soNgaCu, nap.vatLieu.First(m => m && m.name == "Pho_son"), hieuUng.hatSang, doLe.DenCo);
        }
        private void CapNhatHinhAnh()
        {
            if (Phim.Bam(KeyCode.C)) manHinh.Bao("Màu: " + phoiMau.Doi(), vang: false);
            if (Phim.Bam(KeyCode.G)) manHinh.Bao(guong.Doi() ? "Gương nước: bật" : "Gương nước: tắt", vang: false);
            phoiMau.CapNhat(thoiTiet.Uot, thoiTiet.May, thoiTiet.Dem, Mathf.Clamp01((V - 18f) / 14f), DangBo && buocNga != BuocNga.Di ? 0.55f : 0f);
            guong.CapNhat(mayQuay, S, thoiTiet.Uot, thoiTiet.Dem, CheDoHienTai != CheDo.Dung);
            vatPho.Ve(S); rungCay.Ve(S); CapNhatDem();
        }
        private void OnDestroy() { DonMang(); guong?.Huy(); }
    }
}
