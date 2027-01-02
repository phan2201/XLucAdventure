using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
namespace XLuc
{
    /// Người chơi có đủ thân (Microsoft Rocketbox, giấy phép MIT): tự bẻ xương ngồi lái, đi bộ, với tay, nằm.
    /// Góc nhìn thứ nhất thì giấu đầu (chỉ còn bóng) để khỏi che mắt.
    public class NguoiLai
    {
        public const float Co = 0.95f;                     // mẫu gốc cao 1,86 m
        public readonly Transform goc;
        private readonly Transform[] x; private readonly Vector3[] p0; private readonly Quaternion[] q0, w0;
        private readonly Dictionary<string, int> ten = new Dictionary<string, int>();
        private readonly List<(SkinnedMeshRenderer r, string t)> phan = new List<(SkinnedMeshRenderer, string)>();
        private readonly Transform hong, lung1, lung2, co, dau;
        private readonly Transform[] vai = new Transform[2], tay = new Transform[2], cang = new Transform[2], ban = new Transform[2], dui = new Transform[2], chan = new Transform[2], goi = new Transform[2];
        private readonly Quaternion[] bu = new Quaternion[2]; private readonly Transform[][] ngon = new Transform[2][];
        public Transform Lung => lung2;
        public IEnumerable<SkinnedMeshRenderer> Luoi { get { foreach (var (r, _) in phan) yield return r; } }
        private Transform X(string t) => x[ten["Bip01 " + t]];

        public NguoiLai(BinaryReader r, Transform cho, System.Func<string, Material> vat)
        {
            goc = new GameObject("NguoiLai").transform; goc.SetParent(cho, false); goc.localScale = Vector3.one * Co;
            int n = r.ReadInt32(); x = new Transform[n]; p0 = new Vector3[n]; q0 = new Quaternion[n]; w0 = new Quaternion[n]; var bp = new Matrix4x4[n];
            Vector3 V3() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < n; i++)
            {
                string t = r.ReadString(); int c = r.ReadInt32(); x[i] = new GameObject(t).transform; x[i].SetParent(c < 0 ? goc : x[c], false); ten[t] = i;
                p0[i] = V3(); q0[i] = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); x[i].localPosition = p0[i]; x[i].localRotation = q0[i];
                for (int k = 0; k < 16; k++) bp[i][k] = r.ReadSingle();
            }
            for (int i = 0; i < n; i++) w0[i] = Quaternion.Inverse(goc.rotation) * x[i].rotation;
            for (int m = r.ReadInt32(); m > 0; m--)
            {
                string t = r.ReadString(); int nv = r.ReadInt32(), ni = r.ReadInt32(); var v = new Vector3[nv]; var ph = new Vector3[nv]; var u = new Vector2[nv]; var c = new Color32[nv]; var b = new BoneWeight[nv]; var tg = new int[ni];
                for (int i = 0; i < nv; i++) { v[i] = V3(); ph[i] = V3(); u[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); c[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), 255); b[i] = new BoneWeight { boneIndex0 = r.ReadByte(), boneIndex1 = r.ReadByte(), boneIndex2 = r.ReadByte(), boneIndex3 = r.ReadByte(), weight0 = r.ReadSingle(), weight1 = r.ReadSingle(), weight2 = r.ReadSingle(), weight3 = r.ReadSingle() }; }
                for (int i = 0; i < ni; i++) tg[i] = r.ReadInt32();
                var l = new Mesh { name = t, vertices = v, normals = ph, uv = u, colors32 = c, boneWeights = b, bindposes = bp, triangles = tg }; l.RecalculateBounds();
                var g = new GameObject(t); g.transform.SetParent(goc, false); var s = g.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = l; s.bones = x; s.rootBone = x[0]; s.sharedMaterial = vat(t); s.quality = SkinQuality.Bone4; s.updateWhenOffscreen = true; phan.Add((s, t));
            }
            hong = x[ten["Bip01"]]; lung1 = X("Spine1"); lung2 = X("Spine2"); co = X("Neck"); dau = X("Head");
            for (int i = 0; i < 2; i++)
            {
                string b = i == 0 ? "L " : "R "; vai[i] = X(b + "Clavicle"); tay[i] = X(b + "UpperArm"); cang[i] = X(b + "Forearm"); ban[i] = X(b + "Hand"); dui[i] = X(b + "Thigh"); goi[i] = X(b + "Calf"); chan[i] = X(b + "Foot");
                var ds = new List<Transform>(); for (int f = 1; f < 5; f++) foreach (string d in new[] { "", "1", "2" }) if (ten.ContainsKey($"Bip01 {b}Finger{f}{d}")) ds.Add(X($"{b}Finger{f}{d}")); ngon[i] = ds.ToArray();
                // khung bàn tay lúc dựng mẫu: hướng ngón và mặt lưng bàn tay
                Vector3 f0 = Huong(ban[i], X(b + "Finger2")), ngang = Huong(X(b + "Finger1"), X(b + "Finger4")), lung = Vector3.Cross(f0, ngang).normalized; if (Vector3.Dot(lung, new Vector3(i == 0 ? -1f : 1f, 0.3f, 0f)) < 0f) lung = -lung;
                bu[i] = Quaternion.Inverse(Quaternion.LookRotation(f0, lung)) * w0[ten["Bip01 " + b + "Hand"]];
            }
        }
        private Vector3 Huong(Transform a, Transform b) => goc.InverseTransformDirection(b.position - a.position).normalized;
        /// dau: hiện đầu (màn chính) hay chỉ lấy bóng (góc nhìn thứ nhất).
        public void Hien(bool coDau)
        {
            foreach (var (r, t) in phan)
            {
                bool cat = t.EndsWith("#1"); ShadowCastingMode b = cat ? ShadowCastingMode.Off : coDau ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
                bool h = cat ? !coDau : true; if (r.enabled != h) r.enabled = h; if (r.shadowCastingMode != b) r.shadowCastingMode = b;
            }
        }
        private void VeGoc() { for (int i = 0; i < x.Length; i++) { x[i].localPosition = p0[i]; x[i].localRotation = q0[i]; } }
        private void Cui(Transform t, float g) => t.rotation = Quaternion.AngleAxis(g, goc.right) * t.rotation;
        private static void Xoay(Transform a, Transform b, Vector3 toi) => a.rotation = Quaternion.FromToRotation(b.position - a.position, toi - a.position) * a.rotation;
        /// Gập hai khúc xương cho đầu mút tới đúng chỗ, khuỷu lệch về phía "ra".
        private static void Gap(Transform a, Transform b, Transform c, Vector3 toi, Vector3 ra)
        {
            float m = (b.position - a.position).magnitude, n = (c.position - b.position).magnitude; Vector3 h = toi - a.position; float d = Mathf.Clamp(h.magnitude, Mathf.Abs(m - n) + 0.01f, m + n - 0.004f); h.Normalize();
            Vector3 p = (ra - h * Vector3.Dot(ra, h)).normalized; float cs = Mathf.Clamp((m * m + d * d - n * n) / (2f * m * d), -1f, 1f);
            Xoay(a, b, a.position + h * (m * cs) + p * (m * Mathf.Sqrt(1f - cs * cs))); Xoay(b, c, a.position + h * d);
        }
        /// toi: chỗ lòng bàn tay nắm vào; huong: hướng ngón tay; lung: hướng lưng bàn tay.
        private void Tay(int i, Vector3 toi, Vector3 huong, Vector3 lung, Vector3 khuyu, float nam)
        {
            Vector3 co_ = toi - huong * 0.085f + lung * 0.032f;
            Vector3 v = co_ - tay[i].position; float thieu = v.magnitude - (cang[i].position - tay[i].position).magnitude - (ban[i].position - cang[i].position).magnitude + 0.02f;
            if (thieu > 0f) vai[i].rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(tay[i].position - vai[i].position, v), Mathf.Min(0.35f, thieu * 4f)) * vai[i].rotation;      // với thêm bằng bả vai
            Gap(tay[i], cang[i], ban[i], co_, khuyu); ban[i].rotation = Quaternion.LookRotation(huong, lung) * bu[i];
            Vector3 truc = Vector3.Cross(lung, huong).normalized; foreach (var f in ngon[i]) f.rotation = Quaternion.AngleAxis(nam, truc) * f.rotation;
        }
        private void BanChan(int i, float nghieng) { chan[i].rotation = goc.rotation * Quaternion.Euler(nghieng, i == 0 ? -6f : 6f, 0f) * w0[ten[chan[i].name]]; }

        /// Ngồi trên xe. gocXe là gốc xe (đã nghiêng), nam[] là hai tay nắm, gac[] là chỗ để chân.
        public void Ngoi(Transform gocXe, Vector3 yen, Vector3 namT, Vector3 namP, Vector3 gac, float chui, float ngo)
        {
            VeGoc(); goc.SetPositionAndRotation(gocXe.position, gocXe.rotation); hong.position = gocXe.TransformPoint(yen);
            float c = 21f + chui * 20f; Cui(hong, c * 0.45f); Cui(lung1, c * 0.3f); Cui(lung2, c * 0.25f); Cui(co, -c * 0.45f); Cui(dau, -c * 0.4f); dau.rotation = Quaternion.AngleAxis(ngo, goc.up) * dau.rotation;
            for (int i = 0; i < 2; i++)
            {
                float b = i == 0 ? -1f : 1f; Vector3 g = gocXe.TransformPoint(new Vector3(gac.x * b, gac.y, gac.z));
                Gap(dui[i], goi[i], chan[i], g, goc.TransformDirection(new Vector3(b * 0.28f, 0.35f, 1f))); BanChan(i, 4f);
                Tay(i, i == 0 ? namT : namP, goc.TransformDirection(new Vector3(-b * 0.12f, -0.42f, 0.9f)).normalized, goc.TransformDirection(new Vector3(0f, 0.9f, 0.42f)).normalized, goc.TransformDirection(new Vector3(b * 0.55f, -1f, -0.1f)), 52f);
            }
        }
        /// Đứng, đi bộ, cúi. mat: chỗ con mắt; dat: mặt đất dưới chân; voiT, voiP: 0..1 tay với tới hai điểm tayT, tayP.
        public void Dung(Vector3 dat, Quaternion huong, Vector3 mat, float pha, float buoc, float voiT, float voiP, Vector3 tayT, Vector3 tayP)
        {
            VeGoc(); goc.SetPositionAndRotation(dat, huong); float ha = Mathf.Clamp01((1.57f - (mat.y - dat.y)) / 0.72f), c = 6f * buoc + 38f * ha;
            Cui(hong, c * 0.4f); Cui(lung1, c * 0.35f); Cui(lung2, c * 0.25f);
            Vector3 le = mat - goc.up * 0.17f - goc.forward * (0.07f - 0.02f * ha) - co.position; goc.position += new Vector3(le.x, 0f, le.z); hong.position += Vector3.up * le.y;
            for (int i = 0; i < 2; i++)
            {
                float b = i == 0 ? -1f : 1f, f = pha + (i == 0 ? 0f : Mathf.PI), z = Mathf.Cos(f) * 0.3f * buoc, len = Mathf.Max(0f, -Mathf.Sin(f)) * 0.11f * buoc;
                Gap(dui[i], goi[i], chan[i], dat + huong * new Vector3(b * 0.11f, 0.095f + len, z - 0.02f + ha * 0.12f), goc.TransformDirection(new Vector3(b * 0.25f, 0.1f, 1f))); BanChan(i, len * 160f);
                float voi = i == 0 ? voiT : voiP; Vector3 xuong = tay[i].position + huong * new Vector3(b * 0.07f, -0.53f, 0.06f - Mathf.Cos(f) * 0.2f * buoc), t = Vector3.Lerp(xuong, i == 0 ? tayT : tayP, voi);
                Tay(i, t, Vector3.Slerp(huong * new Vector3(0f, -1f, 0.15f), huong * new Vector3(0f, -0.35f, 0.94f), voi).normalized, Vector3.Slerp(huong * new Vector3(b, 0f, 0.1f), huong * new Vector3(0f, 0.94f, 0.35f), voi).normalized, huong * new Vector3(b * 0.6f, -0.4f, -0.8f), Mathf.Lerp(18f, 34f, voi));
            }
        }
        /// Văng hoặc nằm: thân theo góc đưa vào, hai chân co duỗi, hai tay xoải ra.
        public void Van(Vector3 mat, Quaternion q, float t)
        {
            VeGoc(); goc.SetPositionAndRotation(mat, q); goc.position += mat - goc.up * 0.15f - goc.forward * 0.08f - co.position;
            for (int i = 0; i < 2; i++)
            {
                float b = i == 0 ? -1f : 1f; Vector3 d = dui[i].position;
                Gap(dui[i], goi[i], chan[i], d + q * new Vector3(b * 0.14f, -0.2f - 0.12f * b - 0.08f * Mathf.Sin(t * 7f + i * 2f), 0.62f - 0.06f * b), q * new Vector3(b * 0.3f, 0.3f, 1f)); BanChan(i, -15f);
                Tay(i, tay[i].position + q * new Vector3(b * 0.36f, 0.05f + 0.12f * Mathf.Sin(t * 9f + i * 3f), 0.34f), q * new Vector3(b * 0.5f, 0.3f, 0.8f).normalized, q * new Vector3(b * 0.3f, 0.9f, -0.3f).normalized, q * new Vector3(b, -0.6f, 0f), 14f);
            }
        }
    }
}