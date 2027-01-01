using UnityEngine;

namespace XLuc
{
    public enum KieuTroi { NgauNhien, Nang, Suong, Mua }

    /// <summary>Nắng sớm, sương mù, mưa: chuyển dần ánh sáng, trời, sương, mặt đường ướt và hạt mưa.</summary>
    public class ThoiTiet : MonoBehaviour
    {
        public Light nang;
        public MeshRenderer mua;             // khối vệt mưa bám theo máy quay
        public ReflectionProbe phanChieu;

        /// <summary>Tất cả 0..1. Uot: mặt đường ướt, Suong: sương dày, May: trời xám, Mua: mưa đang rơi.</summary>
        public float Uot { get; private set; }
        public float Suong { get; private set; }
        public float May { get; private set; }
        public float Mua { get; private set; }

        static readonly int IdTroi = Shader.PropertyToID("_XLucTroiTiet"), IdChop = Shader.PropertyToID("_XLucChop"),
            IdGio = Shader.PropertyToID("_XLucGioMua"), IdVan = Shader.PropertyToID("_XLucVanToc");
        float uotM, suongM, mayM, muaM, chop, henChop = 9f, henSam = -1f, chupLai;

        struct Mau { public Color nang, troi, ngang, dat; public float manh, bong; }
        static Mau Tao(Color n, float m, float b, Color t, Color g, Color d) => new Mau { nang = n, manh = m, bong = b, troi = t, ngang = g, dat = d };
        static readonly Mau
            SangNang = Tao(new Color(1f, .74f, .50f), 1.55f, .90f, new Color(.56f, .58f, .68f), new Color(.62f, .50f, .47f), new Color(.30f, .24f, .20f)),
            SangSuong = Tao(new Color(1f, .78f, .60f), .95f, .72f, new Color(.72f, .66f, .66f), new Color(.68f, .57f, .52f), new Color(.36f, .30f, .26f)),
            SangMua = Tao(new Color(.70f, .78f, .90f), .42f, .45f, new Color(.60f, .65f, .73f), new Color(.49f, .53f, .59f), new Color(.25f, .25f, .25f));

        public void Dat(KieuTroi k, bool ngay)
        {
            bool m = k == KieuTroi.Mua, s = k == KieuTroi.Suong;
            uotM = muaM = m ? 1 : 0; mayM = m ? 1 : 0; suongM = s ? 1 : m ? .22f : 0;
            henChop = Random.Range(5f, 12f); henSam = -1f; chop = 0;
            if (!ngay) return;
            Uot = uotM; Mua = muaM; May = mayM; Suong = suongM;
            ApDung();
            ChupTroi();
        }

        public void CapNhat(float dt, Vector3 vanToc, AmThanh am)
        {
            bool doi = May != mayM || Suong != suongM;
            May = Mathf.MoveTowards(May, mayM, dt / 5f);
            Suong = Mathf.MoveTowards(Suong, suongM, dt / 5f);
            Mua = Mathf.MoveTowards(Mua, muaM > 0 && May > .45f ? muaM : muaM > 0 ? 0 : muaM, dt / 4f);
            Uot = Mathf.MoveTowards(Uot, uotM > 0 ? Mathf.Min(1, Mua * 1.1f) : 0, dt / (uotM > 0 ? 6f : 12f));
            if (doi && (chupLai -= dt) < 0) { chupLai = .7f; ChupTroi(); }

            chop = Mathf.Max(0, chop - dt * 5.5f);
            if (Mua > .7f && (henChop -= dt) < 0) { henChop = Random.Range(9f, 20f); chop = Random.Range(.5f, .9f); henSam = Random.Range(.5f, 1.6f); }
            if (henSam > 0 && (henSam -= dt) <= 0) am.Keu("sam");
            Shader.SetGlobalVector(IdVan, vanToc);
            ApDung();
        }

        void ChupTroi() { if (phanChieu) phanChieu.RenderProbe(); }

        void ApDung()
        {
            float s = Suong * (1 - May), n = Mathf.Max(0, 1 - s - May);
            Color Tron(System.Func<Mau, Color> f) => f(SangNang) * n + f(SangSuong) * s + f(SangMua) * May;
            float tong = Mathf.Max(.001f, n + s + May);
            nang.color = Tron(m => m.nang) / tong;
            nang.intensity = (SangNang.manh * n + SangSuong.manh * s + SangMua.manh * May) / tong + chop * .8f;
            nang.shadowStrength = (SangNang.bong * n + SangSuong.bong * s + SangMua.bong * May) / tong;
            RenderSettings.ambientSkyColor = Tron(m => m.troi) / tong * (1 + chop);
            RenderSettings.ambientEquatorColor = Tron(m => m.ngang) / tong * (1 + chop);
            RenderSettings.ambientGroundColor = Tron(m => m.dat) / tong;
            Shader.SetGlobalVector(IdTroi, new Vector4(Uot, Suong, May, Mua));
            Shader.SetGlobalFloat(IdChop, chop);
            Shader.SetGlobalVector(IdGio, new Vector4(1.6f, -11.5f, -.8f, 0));
            if (mua && mua.enabled != Mua > .01f) mua.enabled = Mua > .01f;
        }

        void OnDestroy() { Shader.SetGlobalVector(IdTroi, Vector4.zero); Shader.SetGlobalFloat(IdChop, 0); }
    }
}
