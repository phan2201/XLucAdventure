using UnityEngine;
using UnityEngine.Rendering;
namespace XLuc
{
    /// Xe của người chơi (Exciter 150, PhamDucDuy, CC-BY): thân xe, cổ lái xoay riêng có đồng hồ và gương, người ngồi trên.
    public class XeTa
    {
        public static readonly Vector3 ChoLai = new Vector3(0f, 1.0f, 0.36f), Truc = new Vector3(0f, 0.9f, -0.43f);      // tâm và trục cổ lái
        public static readonly Vector3 NamTay = new Vector3(0.285f, 0.095f, -0.03f), Yen = new Vector3(0f, 0.86f, -0.27f), Gac = new Vector3(0.175f, 0.345f, -0.06f), Mat = new Vector3(0f, 1.5f, -0.14f);
        public static readonly Vector3 TamDh = new Vector3(0f, 0.1345f, -0.0166f), ChoDh = new Vector3(0f, 0.142f, -0.032f);
        public static readonly Quaternion XoayDh = Quaternion.Euler(-8f, 0f, 0f); public const float CoDh = 0.62f;
        private static readonly Vector3 MatDh = new Vector3(0f, 0.8645f, -0.5026f);

        public readonly Transform goc; public readonly NguoiLai nguoi;
        private readonly Transform lai, kim, balo; private float pha; private Vector3 choCu;
        public XeTa(CanhThem canh, Transform cho, Color? mau = null)
        {
            goc = new GameObject("XeTa").transform; goc.SetParent(cho, false); var son = new Material(canh.MatSon) { name = "son xe" }; son.SetFloat("_Nham", 0.34f);
            var than = canh.Dung("ta_than", goc); lai = canh.Dung("ta_lai", goc); lai.localPosition = ChoLai;
            foreach (var t in new[] { than, lai }) foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) if (r.sharedMaterial == canh.MatSon) r.sharedMaterial = son;
            var dh = new GameObject("dongho").transform; dh.SetParent(lai, false); dh.localPosition = ChoDh; dh.localRotation = XoayDh; dh.localScale = Vector3.one * CoDh; canh.Dung("ta_dh", dh).localPosition = -TamDh;
            kim = new GameObject("kim").transform; kim.SetParent(dh, false); kim.localPosition = new Vector3(0f, 0.1275f, -0.0285f) + MatDh * 0.003f - TamDh;
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(b.GetComponent("Collider")); b.transform.SetParent(kim, false); b.transform.localPosition = new Vector3(0f, 0f, 0.02f); b.transform.localScale = new Vector3(0.0036f, 0.0016f, 0.056f);
            var mk = new Material(canh.MatSon) { name = "kim" }; mk.SetColor("_BaseColor", new Color(1f, 0.16f, 0.08f)); mk.SetFloat("_Sang", 1.2f); b.GetComponent<MeshRenderer>().sharedMaterial = mk;
            foreach (var r in dh.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            if (mau is Color mm)      // xe bạn chơi: pha màu riêng cho dễ nhận ra nhau
            {
                var doiMau = new System.Collections.Generic.Dictionary<Material, Material>();
                foreach (var t in new[] { than, lai }) foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
                {
                    if (r.sharedMaterial == mk || r.transform.IsChildOf(dh)) continue;
                    if (!doiMau.TryGetValue(r.sharedMaterial, out var x)) { doiMau[r.sharedMaterial] = x = new Material(r.sharedMaterial); x.SetColor("_BaseColor", Color.Lerp(Color.white, mm, 0.65f) * 1.35f); }
                    r.sharedMaterial = x;
                }
            }
            nguoi = canh.DungNguoi(cho, mau); balo = canh.Dung("balo", nguoi.Lung); balo.SetPositionAndRotation(nguoi.goc.TransformPoint(new Vector3(0f, 1.02f, -0.3f)), nguoi.goc.rotation);
            Quay(0f);
        }
        public void Xoay(float g) => lai.localRotation = Quaternion.AngleAxis(g, Truc);
        public void Quay(float kmh) { float a = (210f - Mathf.Clamp(kmh, 0f, 145f) / 140f * 240f) * Mathf.Deg2Rad; kim.localRotation = Quaternion.LookRotation(Vector3.right * Mathf.Cos(a) + new Vector3(0f, 0.5026f, 0.8645f) * Mathf.Sin(a), MatDh); }
        public Vector3 Nam(int ben) => lai.TransformPoint(new Vector3(NamTay.x * ben, NamTay.y, NamTay.z));
        public void Ngoi(float chui, float ngo, bool coDau, bool coBalo) { nguoi.Hien(coDau); Deo(coBalo); nguoi.Ngoi(goc, Yen, Nam(-1), Nam(1), Gac, chui, ngo); choCu = goc.position; }
        /// voi: 0..1 mỗi tay; tayT, tayP: chỗ tay đặt vào.
        public void Bo(Vector3 dat, float huong, Vector3 mat, float dt, float voiT, float voiP, Vector3 tayT, Vector3 tayP, bool coBalo, bool coDau = false)
        {
            float di = new Vector2(dat.x - choCu.x, dat.z - choCu.z).magnitude; choCu = dat; if (di < 1f) pha += di / 0.78f * Mathf.PI; float v = dt > 0f ? di / dt : 0f; buoc = Mathf.Lerp(buoc, Mathf.Clamp01(v / 2.4f), 1f - Mathf.Exp(-dt * 9f));
            nguoi.Hien(coDau); Deo(coBalo); nguoi.Dung(dat, Quaternion.Euler(0f, huong, 0f), mat, pha, buoc, voiT, voiP, tayT, tayP);
        }
        private float buoc;
        public void Van(Vector3 mat, Quaternion q, bool coBalo, bool coDau = false) { nguoi.Hien(coDau); Deo(coBalo); nguoi.Van(mat, q, Time.time); choCu = mat; }
        private void Deo(bool co) { if (balo.gameObject.activeSelf != co) balo.gameObject.SetActive(co); }
    }
    public partial class CanhThem
    {
        private readonly System.Collections.Generic.Dictionary<string, Texture2D> anhNguoi = new();
        private Texture2D AnhNguoi(string t) => anhNguoi.TryGetValue(t, out var a) ? a : anhNguoi[t] = Anh(t, false);
        public NguoiLai DungNguoi(Transform cho, Color? mau = null)
        {
            using var r = Mo("nguoi"); Material da = null, than = null;
            Material Vat(string t, float nham) { var m = new Material(matXe) { name = t }; m.SetTexture("_BaseMap", AnhNguoi(t)); m.SetFloat("_Xuoc", 0f); m.SetFloat("_Kim", 0f); m.SetFloat("_Nham", nham); return m; }
            return new NguoiLai(r, cho, t =>
            {
                if (t == "nguoi_non") { var m = new Material(matSon) { name = t }; m.SetFloat("_Nham", 0.28f); if (mau is Color c) m.SetColor("_BaseColor", c * 1.6f); return m; }
                if (t == "nguoi_dau") return da ??= Vat(t, 0.62f);
                if (t.StartsWith("nguoi_than")) return than ??= Vat("nguoi_than", 0.82f);
                var k = Vat(t, 0.7f); CatLa(k); return k;
            });
        }
    }
}