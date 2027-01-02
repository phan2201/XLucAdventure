using UnityEngine;

namespace XLuc
{
    /// <summary>Tim đường lấy từ bản đồ thật, tỷ lệ 1:1: đổi (s = mét đã đi, o = lệch ngang) ra toạ độ.</summary>
    public partial class Duong
    {
        [System.Serializable]
        class DuLieu { public float b0, b1, dich, cuoi, vong, dx, dz; public float[] cau2, nga, p, q; }

        const float Buoc = 4f;     // mỗi điểm cách nhau 4 m, 10 điểm đầu nằm trước vạch xuất phát
        readonly DuLieu d;
        readonly int n;

        public float DauCau => d.b0;
        public float CuoiCau => d.b1;
        public float Dich => d.dich;
        public float Cuoi => d.cuoi;
        /// <summary>Vòng xoay: đường tách ra ôm hai bên đảo giữa.</summary>
        public float VongXoay => d.vong;
        /// <summary>Các ngã tư có đèn.</summary>
        public float[] Nga => d.nga;
        public float[] Cau2 => d.cau2;
        /// <summary>Cả bản đồ dời đi chừng này để gốc toạ độ nằm giữa tuyến, số nhỏ thì hình không rung.</summary>
        public Vector3 Doi => new Vector3(-d.dx, 0, -d.dz);
        public int SoDiem => n;

        public Duong(string json)
        {
            d = JsonUtility.FromJson<DuLieu>(json);
            n = d.p.Length / 4;
            for (int i = 0; i < n; i++) { d.p[i * 4] -= d.dx; d.p[i * 4 + 2] -= d.dz; }
        }

        void O(float s, out int i, out float u)
        {
            float f = Mathf.Clamp(s / Buoc + 10f, 0f, n - 1.01f);
            i = (int)f;
            u = f - i;
        }

        float P(int i, int k) => d.p[i * 4 + k];
        float Q(float s, int k) { O(s, out int i, out float u); return Mathf.Lerp(d.q[i * 4 + k], d.q[i * 4 + 4 + k], u); }

        /// <summary>Nửa bề ngang chạy được: đường quê hẹp, vào quốc lộ thì rộng ra.</summary>
        public float Rong(float s) => Q(s, 0);
        /// <summary>Nửa bề ngang dải phân cách giữa đường, 0 là không có.</summary>
        public float Giua(float s) => Q(s, 1);
        /// <summary>Đường tách thêm ra mỗi bên bao nhiêu mét (chỗ vòng xoay).</summary>
        public float Tach(float s) => Q(s, 2);
        /// <summary>Phố xá đông cỡ nào: 0 là đồng trống, 1 là giữa phố.</summary>
        public float Dong(float s)
        {
            float n = Q(s, 3), pho = Mathf.Clamp01((Rong(s) - 4.8f) / 1.5f), vao = Mathf.Clamp01((s - 21800f) / 800f);
            return Mathf.Lerp(.3f * Mathf.Clamp01(n / 30f), Mathf.Lerp(.45f + .3f * Mathf.Clamp01(n / 18f), 1f, vao), pho);
        }
        public float NhaQuanh(float s) => Q(s, 3);

        public bool TrenCau(float s, float them = 30f)
        {
            if (s > d.b0 - them && s < d.b1 + them) return true;
            for (int i = 0; i + 1 < d.cau2.Length; i += 2) if (s > d.cau2[i] - them && s < d.cau2[i + 1] + them) return true;
            return false;
        }

        /// <summary>Hướng đường tại s, độ (0 là +z).</summary>
        public float Huong(float s)
        {
            O(s, out int i, out float u);
            return Mathf.Lerp(P(i, 3), P(i + 1, 3), u) * Mathf.Rad2Deg;
        }

        /// <summary>Hướng xe chạy ở lệch o: chỗ vòng xoay thì xe phải bẻ theo.</summary>
        public float Huong(float s, float o)
        {
            float h = Huong(s), e = Tach(s + 1.5f) - Tach(s - 1.5f);
            return Mathf.Abs(e) < 1e-3f ? h : h + Mathf.Atan(e / 3f * Mathf.Clamp(o, -1f, 1f)) * Mathf.Rad2Deg;
        }

        public Vector3 Diem(float s, float o = 0f, float cao = 0f)
        {
            O(s, out int i, out float u);
            float h = Mathf.Lerp(P(i, 3), P(i + 1, 3), u), t = Mathf.Lerp(d.q[i * 4 + 2], d.q[i * 4 + 6], u);
            if (t > .01f) o += Mathf.Clamp(o / .6f, -1f, 1f) * t;
            return new Vector3(
                Mathf.Lerp(P(i, 0), P(i + 1, 0), u) + Mathf.Cos(h) * o,
                Mathf.Lerp(P(i, 1), P(i + 1, 1), u) + cao,
                Mathf.Lerp(P(i, 2), P(i + 1, 2), u) - Mathf.Sin(h) * o);
        }

        /// <summary>Mặt đường hơi khum: giữa cao hơn mép 5 cm.</summary>
        public static float Khum(float o) => 0.05f - 0.011f * Mathf.Min(Mathf.Abs(o), 9f);
    }
}