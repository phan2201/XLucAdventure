using UnityEngine;

namespace XLuc
{
    /// <summary>Máy 4 thì, hộp số 4 cấp. Tốc độ tính bằng đơn vị của đường (số trên đồng hồ = v × 3).</summary>
    [System.Serializable]
    public class HopSo
    {
        public const float TuaKhong = 1400f, TuaDo = 8500f, TuaCat = 9300f;
        [Tooltip("Tốc độ trên đồng hồ khi kịch vòng tua ở từng số")]
        public float[] kichSo = { 38f, 62f, 87f, 114f };
        [Tooltip("Lực kéo từng số")]
        public float[] luc = { 11.5f, 8.2f, 6.1f, 4.9f };
        public float phanh = 15f, canGio = .0037f;

        public int So { get; private set; } = 1;
        public float Tua { get; private set; } = TuaKhong;
        public bool TuDong { get; set; }
        public float GiaToc { get; private set; }
        public bool DangCat => catGa > 0;
        float catGa, nghi;

        public void DatLai() { So = 1; Tua = TuaKhong; catGa = nghi = GiaToc = 0; }

        float TuaTheo(int so, float v) => v * 3f / kichSo[so - 1] * TuaCat;

        /// <summary>Trả về 1: sang được, 2: sang đúng nhịp tua, 0: không sang.</summary>
        public int Len(float v)
        {
            if (So >= kichSo.Length || catGa > 0) return 0;
            bool dep = Tua > 7000f && Tua < 8700f;
            So++; catGa = .2f; nghi = .45f;
            return dep ? 2 : 1;
        }

        public bool Xuong(float v)
        {
            if (So <= 1 || catGa > 0 || TuaTheo(So - 1, v) > TuaCat + 300f) return false;
            So--; catGa = .16f; nghi = .45f;
            return true;
        }

        static float MoMen(float tua)
        {
            if (tua > TuaCat) return 0;
            float u = (tua - 6200f) / 6400f;
            return (1f - u * u) * Mathf.Clamp(tua / 2800f, .35f, 1f);
        }

        /// <summary>Một bước thời gian, trả về vận tốc mới. themLuc: nhân lực khi vừa uống cà phê.</summary>
        public float Buoc(float dt, float v, float ga, float thang, float themLuc)
        {
            catGa -= dt; nghi -= dt;
            if (TuDong && nghi <= 0)
            {
                float t = TuaTheo(So, v);
                if (t > Mathf.Lerp(5600f, 8100f, ga)) Len(v);
                else if (So > 1 && t < Mathf.Lerp(2700f, 3900f, ga)) Xuong(v);
            }
            float banh = TuaTheo(So, v);
            // xe chưa chạy kịp thì côn tự động trượt, máy vẫn lên ga được
            float con = So == 1 ? TuaKhong + ga * 2900f : TuaKhong + ga * 600f;
            float muon = catGa > 0 ? Mathf.Max(banh * .9f, TuaKhong) : Mathf.Max(banh, con);
            if (muon > TuaCat) muon = TuaCat;
            Tua += (muon - Tua) * (1f - Mathf.Exp(-dt * 16f));
            float keo = catGa > 0 || banh >= TuaCat ? 0 : ga * luc[So - 1] * MoMen(Tua) * themLuc;
            float ghi = (1f - ga) * (.5f + 2.6f * Mathf.Clamp01(banh / TuaCat) * luc[So - 1] / luc[0]);
            if (banh > TuaCat) ghi += 5f;
            GiaToc = keo - ghi - .25f - canGio * v * v - thang * phanh;
            return Mathf.Max(0, v + GiaToc * dt);
        }

        /// <summary>Ga đứng yên lúc đếm ngược.</summary>
        public void NoMay(float dt, float ga) => Tua += (TuaKhong + ga * 5200f - Tua) * (1f - Mathf.Exp(-dt * 7f));
    }
}
