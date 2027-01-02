using UnityEngine;
namespace XLuc
{
    // Duong.cs đổi "public class Duong" thành "public partial class Duong" là dùng được tệp này.
    public partial class Duong
    {
        /// Từ toạ độ thật tìm lại (s, o). Dò quanh sGan nên xe không bị nhảy sang khúc đường khác.
        public void Chieu(Vector3 p, float sGan, out float s, out float o)
        {
            s = sGan;
            float ben = 0f;
            for (int i = 0; i < 4; i++)
            {
                float f = Huong(s) * Mathf.Deg2Rad;
                Vector3 t = p - Diem(s);
                float doc = t.x * Mathf.Sin(f) + t.z * Mathf.Cos(f);
                ben = t.x * Mathf.Cos(f) - t.z * Mathf.Sin(f);
                if (Mathf.Abs(doc) < 0.002f) break;
                s = Mathf.Clamp(s + Mathf.Clamp(doc, -3f, 3f), -36f, Cuoi - 2f);
            }
            float tach = Tach(s), a = Mathf.Abs(ben);
            if (tach <= 0.01f) o = ben;
            else o = a >= 0.6f + tach ? ben - Mathf.Sign(ben) * tach : ben * 0.6f / (0.6f + tach);
        }

        public static float LechGoc(float a, float b) => Mathf.DeltaAngle(a, b);
    }
}
