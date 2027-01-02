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
        /// Đang gõ tên, gõ địa chỉ hay mở bảng nút lúc chơi chung thì phím không lái xe.
        public static bool Khoa;
        public static bool Giu(KeyCode k) => Khoa ? false : LaMay ? MayGiu(k) : Input.GetKey(k);
        public static bool Bam(KeyCode k) => Khoa ? false : LaMay ? MayBam(k) : Input.GetKeyDown(k);
        public static float Ngang() => Khoa ? 0f : LaMay ? MayLai().x : Input.GetAxisRaw("Horizontal");
        public static float Doc() => Khoa ? 0f : LaMay ? MayLai().y : Input.GetAxisRaw("Vertical");
        public static Vector2 Chuot() => Khoa || LaMay ? Vector2.zero : new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
    }
}
