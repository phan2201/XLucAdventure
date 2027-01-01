using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace XLuc.CaiDat
{
    /// <summary>Tự đặt thông số nhập cho ảnh trong Assets/XLuc/Anh.</summary>
    class NhapAnh : AssetPostprocessor
    {
        static HashSet<string> lap;

        static bool CoLap(string ten)
        {
            if (lap == null)
            {
                lap = new HashSet<string> { "duong", "nendat", "caotang" };
                string f = DungCanh.Goc + "/DuLieu/vatlieu.json";
                if (File.Exists(f))
                    foreach (DungCanh.VatLieu v in JsonUtility.FromJson<DungCanh.DsVatLieu>(File.ReadAllText(f)).vl)
                        if (v.lapU == 1 || v.lapV == 1) lap.Add(v.anh);
            }
            return lap.Contains(ten);
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(DungCanh.Goc + "/Anh/")) return;
            TextureImporter t = (TextureImporter)assetImporter;
            string ten = Path.GetFileNameWithoutExtension(assetPath);
            bool troi = ten == "troi", logo = ten == "logo", ui = logo || ten == "donghoxe" || ten == "kim";
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = true;
            t.npotScale = troi || ui ? TextureImporterNPOTScale.None : TextureImporterNPOTScale.ToNearest;   // để nén BC7 được
            t.maxTextureSize = 4096;
            t.mipmapEnabled = !troi && !logo;
            t.anisoLevel = 8;
            t.filterMode = FilterMode.Trilinear;
            t.wrapMode = CoLap(ten) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.textureCompression = troi || ui ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            if (t.DoesSourceTextureHaveAlpha())
            {
                t.alphaIsTransparency = true;
                t.mipMapsPreserveCoverage = !ui;
                t.alphaTestReferenceValue = .45f;
            }
        }
    }
}
