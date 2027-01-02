using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace XLuc.CaiDat
{
    /// <summary>Gắn gạch, gỉ, xước và tia nắng khối vào vật liệu, bộ vẽ có sẵn. Chạy lại bao nhiêu lần cũng được; Dung() cũng gọi vào đây.</summary>
    public static partial class DungCanh
    {
        [MenuItem("XLuc/Gắn gạch, gỉ, xước, tia nắng", priority = 21)]
        public static void NangHinh()
        {
            foreach (Material m in AssetDatabase.FindAssets("t:Material", new[] { SinhRa }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Material>())
            {
                if (!m.HasProperty("_Gach")) continue;
                string t = m.name;
                m.SetFloat("_Gach", t == "Pho_tuong" ? .6f : 0);
                m.SetFloat("_Gi", t.EndsWith("_ve27") ? .5f : t.StartsWith("thuong_156") ? .35f : 0);       // mái tôn, lan can sắt
                m.SetFloat("_Xuoc", t.StartsWith("Xe_") && t != "Xe_ch" && t != "Xe_cf" ? (t.StartsWith("Xe_x") && t != "Xe_xm0" ? .5f : .35f) : 0);
                EditorUtility.SetDirty(m);
            }

            string f = SinhRa + "/TiaKhoi.mat";
            Material tia = AssetDatabase.LoadAssetAtPath<Material>(f);
            if (!tia) AssetDatabase.CreateAsset(tia = new Material(Shader.Find("Hidden/XLuc/TiaKhoi")), f);
            tia.SetFloat("_DoDam", DoDamTia);
            EditorUtility.SetDirty(tia);

            UniversalRendererData rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(SinhRa + "/BoVe.asset");
            TiaKhoi k = rd.rendererFeatures.OfType<TiaKhoi>().FirstOrDefault();
            if (!k)
            {
                k = ScriptableObject.CreateInstance<TiaKhoi>();
                k.name = "TiaKhoi";
                ThemTinhNang(rd, k);
            }
            k.vatLieu = tia;
            EditorUtility.SetDirty(k);
            EditorUtility.SetDirty(rd);
            AssetDatabase.SaveAssets();
            Debug.Log("XLuc: gắn xong gạch, gỉ, xước, tia nắng.");
        }
        const float DoDamTia = .3f;
    }
}
