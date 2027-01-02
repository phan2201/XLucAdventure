using UnityEngine;
namespace XLuc
{
    /// Máy quay góc nhìn thứ nhất: ngồi trên xe nhìn qua tay lái, chuột ngó quanh; té thì lộn theo người; đi bộ nhìn tự do.
    public partial class TroChoi
    {
        public static float nhayChuot = 2.2f;
        private XeTa ta;                // xe và người của mình, đủ thân
        private float doiCam, voi;
        private const float CaoMat = 1.47f;

        /// Mắt tự đưa về phía đường sắp tới: vô cua thì nhìn vô cua, drift thì nhìn theo hướng xe đang trôi.
        private float NhinCua()
        {
            float g = laiMuot * 5f * Mathf.Clamp01(V / 8f), h = d.Huong(S, o);
            if (Mathf.Abs(Duong.LechGoc(huongXe, h)) > 90f) return g;
            float cua = Mathf.Abs(Duong.LechGoc(d.Huong(S - 2f), d.Huong(S + 12f + V * 0.9f))), gat = Mathf.Clamp01((cua - 8f) / 20f) * Mathf.Clamp01(V / 6f);
            return g + Mathf.Clamp(Duong.LechGoc(huongXe, d.Huong(S + 8f + V * 0.7f, o)), -50f, 50f) * 0.55f * gat - LechDuoi * 0.3f;
        }

        private void CamNhat(bool ngay)
        {
            Transform c = mayQuay.transform; float dt = Time.deltaTime;
            Vector2 ch = CheDoHienTai is CheDo.Chay or CheDo.Nga ? Phim.Chuot() * nhayChuot : Vector2.zero;
            if (CheDoHienTai is CheDo.Chay or CheDo.Nga && !moBang) { if (Cursor.lockState != CursorLockMode.Locked && !Phim.LaMay) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; } }
            else if (Cursor.lockState != CursorLockMode.None) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            Vector3 rungV = CheDoHienTai == CheDo.Dung ? Vector3.zero : Random.insideUnitSphere * rung * 0.05f;
            float muonFov = 66f + Mathf.Clamp01(V / 32f) * 12f + (tangToc > 0f ? 6f : 0f) - (chamLai > 0f ? 5f : 0f);
            if (DangBo)
            {
                muonFov = 66f;
                if (buocNga == BuocNga.Di) { matNgang += ch.x; matDoc = Mathf.Clamp(matDoc - ch.y, -70f, 72f); }
                else { matNgang += ch.x * 0.5f; matDoc = Mathf.Lerp(matDoc, buocNga == BuocNga.Nam ? -38f : 0f, dt * 3f); }
                float matCao = buocNga == BuocNga.Bay ? Mathf.Max(0.3f, nguoiCao + 0.35f) : buocNga == BuocNga.Nam ? Mathf.Lerp(CaoMat + 0.1f, 0.3f, Mathf.Clamp01(henNam * 1.4f)) : CaoMat + 0.1f - cuiNhat * (viecGiu == "dung" ? 0.3f * (1f - TienGiu) : 0.72f) + Mathf.Abs(Mathf.Sin(buocDi / 0.78f * Mathf.PI)) * 0.045f;
                Vector3 p = nguoi; p.y = CaoDat(nguoi) + matCao;
                Quaternion lon = buocNga == BuocNga.Bay ? Quaternion.Euler(-lanNguoi * 0.55f, 0f, Mathf.Sin(lanNguoi * 0.02f) * 35f) : buocNga == BuocNga.Nam ? Quaternion.Euler(0f, 0f, 24f * Mathf.Clamp01(henNam)) : Quaternion.identity;
                c.SetPositionAndRotation(p + rungV, Quaternion.Euler(0f, matNgang, 0f) * Quaternion.Euler(matDoc + cuiNhat * (viecGiu == "dung" ? 14f * (1f - TienGiu) : 28f), 0f, 0f) * lon);
            }
            else if (CheDoHienTai is CheDo.Chay or CheDo.Dung || biTom)
            {
                henNhin = ch.sqrMagnitude > 0.0004f ? 1.6f : henNhin - dt;
                nhinNgang = Mathf.Clamp(nhinNgang + ch.x, -165f, 165f); nhinDoc = Mathf.Clamp(nhinDoc - ch.y, -45f, 50f);
                if (Phim.Giu(KeyCode.X)) { nhinNgang = Mathf.MoveTowards(nhinNgang, 168f, dt * 900f); henNhin = 0.05f; }       // X: ngoái lại coi sau lưng
                else if (henNhin < 0f && V > 2f) { float k = 1f - Mathf.Exp(-dt * 4.5f); nhinNgang = Mathf.Lerp(nhinNgang, NhinCua(), k); nhinDoc = Mathf.Lerp(nhinDoc, 0f, k); }
                Quaternion than = Quaternion.Euler(0f, huongXe, 0f) * Quaternion.Euler(0f, 0f, -nghieng * Mathf.Rad2Deg);
                Vector3 dau_ = viTri + Vector3.up * cao + than * (XeTa.Mat + new Vector3(0f, -Mathf.Sin(sup * Mathf.PI) * 0.1f + chui * 0.0016f - 0.03f * CuiDau, chui * -0.003f + 0.11f * CuiDau));
                dau_.y += Mathf.Sin(Time.time * 29f) * (0.0012f * Mathf.Clamp01(V / 20f) + 0.012f * rocXe + 0.008f * phuCat);
                c.SetPositionAndRotation(dau_ + rungV, Quaternion.Euler(0f, huongXe, 0f) * Quaternion.Euler(9f + chui * 0.16f - vCao * 1.1f, 0f, -nghieng * 21f) * Quaternion.Euler(nhinDoc, nhinNgang, 0f));
            }
            else
            {   // màn chính và màn kết quả: cho ngắm xe từ sau
                Vector3 t = Toi; c.position = viTri - t * 3.6f + Vector3.up * 1.75f - Phai * 1.9f; c.rotation = Quaternion.LookRotation(viTri + t * 5f - Phai * 0.9f + Vector3.up * 0.9f - c.position); muonFov = 50f;
            }
            fov = ngay ? muonFov : Mathf.Lerp(fov, muonFov, 1f - Mathf.Exp(-dt * 4.3f));
            mayQuay.fieldOfView = fov; mayQuay.nearClipPlane = 0.08f;
            bool thu1 = !DangBo && (CheDoHienTai is CheDo.Chay or CheDo.Dung || biTom);
            if (DangBo) XepBo(c, dt); else XepNgoi(thu1);
        }
        private float CuiDau => Mathf.Clamp01(nhinDoc / 50f);       // cúi nhìn xuống thì đầu chồm tới, thấy được người mình

        private void XepNgoi(bool thu1)
        {
            if (thu1) ta.goc.SetPositionAndRotation(viTri + Vector3.up * (cao - Mathf.Sin(sup * Mathf.PI) * 0.06f), Quaternion.Euler(0f, huongXe, 0f) * Quaternion.Euler(-vCao * 1.4f - chui * 0.1f, 0f, -nghieng * Mathf.Rad2Deg));
            else ta.goc.SetPositionAndRotation(thanXe.position, thanXe.rotation);
            ta.Quay(V * 3f); ta.Xoay(laiMuot * Mathf.Lerp(20f, 4f, V / 18f) - LechDuoi * 0.6f); ta.Ngoi(0f, thu1 ? Mathf.Clamp(nhinNgang, -60f, 60f) : 0f, !thu1, coBalo); voi = 0f;
        }

        /// Văng, nằm, đi bộ, cúi nhặt đồ, đỡ xe, dắt xe: thân người theo đúng chỗ con mắt.
        private void XepBo(Transform c, float dt)
        {
            ta.Quay(0f); ta.Xoay(dangDat ? 0f : 24f * Mathf.Clamp01(xeLat / 60f) * xeBen); Vector3 mat = c.position; float mg = matNgang;
            if (buocNga == BuocNga.Bay) { ta.Van(mat, Quaternion.Euler(0f, mg, 0f) * Quaternion.Euler(-lanNguoi * 0.55f - 20f, 0f, 0f), coBalo); return; }
            Vector3 dat_ = nguoi; dat_.y = CaoDat(nguoi);
            if (buocNga == BuocNga.Nam && mat.y - dat_.y < 0.85f) { ta.Van(mat, Quaternion.Euler(0f, mg, 0f) * Quaternion.Euler(-Mathf.Lerp(78f, 25f, (mat.y - dat_.y - 0.3f) / 0.55f), 0f, 0f), coBalo); return; }
            bool lam = buocNga == BuocNga.Di && giu > 0f; voi = Mathf.MoveTowards(voi, lam || dangDat ? 1f : 0f, dt * 4f);
            Vector3 phai = Quaternion.Euler(0f, mg, 0f) * Vector3.right, t, p; float vt = voi;
            if (viecGiu == "balo" && lam) { Vector3 b = balo.gameObject.activeSelf ? balo.position + Vector3.up * 0.16f : mat - Vector3.up * 0.4f; t = b - phai * 0.17f; p = b + phai * 0.17f; }
            else if (viecGiu == "dung" && lam) { t = ta.Nam(-1); p = ta.goc.TransformPoint(new Vector3(0f, 0.86f, -0.45f)); if (Vector3.Dot(p - t, phai) < 0f) (t, p) = (p, t); }
            else { t = p = ta.Nam(-1); vt = 0f; }        // dắt xe: tay phải nắm ghi đông bên mình
            ta.Bo(dat_, mg, mat, dt, vt, voi, t, p, coBalo);
        }
    }
}