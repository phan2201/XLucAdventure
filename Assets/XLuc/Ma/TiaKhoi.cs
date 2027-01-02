using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace XLuc
{
    /// <summary>
    /// Tia nắng khối (TiaKhoi.shader): chạy trước lớp HauKy. Viết riêng chứ không dùng FullScreenPassRendererFeature
    /// vì cần khai báo có đọc bóng đổ, không thì Render Graph coi bản đồ bóng là hết việc và lấy lại bộ nhớ.
    /// </summary>
    public class TiaKhoi : ScriptableRendererFeature
    {
        public Material vatLieu;
        public static bool Bat = true;
        Lop lop;

        public override void Create() => lop = new Lop { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing - 1 };

        public override void AddRenderPasses(ScriptableRenderer r, ref RenderingData rd)
        {
            // gương nước vẽ vào ảnh riêng, khỏi tốn công tính tia ở đó
            if (!Bat || !vatLieu || rd.cameraData.cameraType != CameraType.Game || rd.cameraData.camera.targetTexture) return;
            lop.vl = vatLieu;
            lop.ConfigureInput(ScriptableRenderPassInput.Depth);
            r.EnqueuePass(lop);
        }

        class Lop : ScriptableRenderPass
        {
            public Material vl;
            class DuLieu { public TextureHandle hinh; public Material vl; }

            public override void RecordRenderGraph(RenderGraph g, ContextContainer khung)
            {
                UniversalResourceData tn = khung.Get<UniversalResourceData>();
                if (tn.isActiveTargetBackBuffer) return;
                TextureHandle hinh = tn.activeColorTexture;
                TextureDesc ta = g.GetTextureDesc(hinh);
                ta.name = "_XLucTiaKhoi"; ta.clearBuffer = false; ta.msaaSamples = MSAASamples.None; ta.depthBufferBits = DepthBits.None;
                TextureHandle ra = g.CreateTexture(ta);
                using (IRasterRenderGraphBuilder b = g.AddRasterRenderPass<DuLieu>("XLuc tia khối", out DuLieu dl))
                {
                    dl.hinh = hinh; dl.vl = vl;
                    b.UseTexture(hinh);
                    if (tn.cameraDepthTexture.IsValid()) b.UseTexture(tn.cameraDepthTexture);
                    if (tn.mainShadowsTexture.IsValid()) b.UseTexture(tn.mainShadowsTexture);
                    b.SetRenderAttachment(ra, 0);
                    b.SetRenderFunc((DuLieu d, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, d.hinh, new Vector4(1, 1, 0, 0), d.vl, 0));
                }
                tn.cameraColor = ra;
            }
        }
    }
}
