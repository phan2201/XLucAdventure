using System;
using UnityEngine;
namespace XLuc
{
    /// Gom mọi phím vào một chỗ để bot chạy thử thay được tay người (gán Phim.May).
    public static class Phim
    {
        public static Func<KeyCode, bool> MayGiu, MayBam;
        public static Func<Vector2> MayLai;
        public static bool LaMay => MayLai != null;
        public static bool Giu(KeyCode k) => LaMay ? MayGiu(k) : Input.GetKey(k);
        public static bool Bam(KeyCode k) => LaMay ? MayBam(k) : Input.GetKeyDown(k);
        public static float Ngang() => LaMay ? MayLai().x : Input.GetAxisRaw("Horizontal");
        public static float Doc() => LaMay ? MayLai().y : Input.GetAxisRaw("Vertical");
        public static Vector2 Chuot() => LaMay ? Vector2.zero : new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
    }
}
