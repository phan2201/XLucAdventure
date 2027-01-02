using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace XLuc.CaiDat
{
    /// <summary>
    /// Mở dự án lần đầu là tự dựng cảnh từ dữ liệu bản đồ. Làm lại bằng menu XLuc.
    /// </summary>
    [InitializeOnLoad]
    public static partial class DungCanh
    {
        public const string Goc = "Assets/XLuc";
        const string SinhRa = Goc + "/SinhRa", Canh = Goc + "/XLucAdventure.unity";

        [Serializable] public class VatLieu { public string loai, anh; public float r, g, b, nham, kim, cat, gio; public bool alpha, trong, unlit, hai, noi; public int lapU, lapV; }
        [Serializable] public class DsVatLieu { public VatLieu[] vl; }

        class Khoi { public string ten; public int mat; public bool doBong, nhanBong; public Mesh m; }

        static DungCanh()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(Canh)) return;
                Dung();
            };
        }

        [MenuItem("XLuc/Mở cảnh", priority = 0)]
        static void Mo()
        {
            if (!File.Exists(Canh)) { Dung(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Canh);
        }

        [MenuItem("XLuc/Dựng lại cảnh từ dữ liệu", priority = 20)]
        static void DungLai()
        {
            if (File.Exists(Canh) && !EditorUtility.DisplayDialog("Dựng lại cảnh", "Cảnh và vật liệu sinh ra sẽ làm lại từ đầu. Chỗ bạn tự sửa trong cảnh sẽ mất.", "Dựng lại", "Thôi")) return;
            Dung();
        }

        [MenuItem("XLuc/Xuất game Windows (.exe)", priority = 40)]
        public static void XuatWindows()
        {
            if (!File.Exists(Canh)) Dung();
            string thuMuc = Path.GetFullPath("Ban-choi");
            Directory.CreateDirectory(thuMuc);
            BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Canh },
                locationPathName = thuMuc + "/XLucAdventure.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            bool ok = r.summary.result == BuildResult.Succeeded;
            if (ok && File.Exists("GHI-CONG-MODEL.md")) File.Copy("GHI-CONG-MODEL.md", thuMuc + "/GHI-CONG-MODEL.md", true);    // giấy phép CC-BY bắt phải kèm tên tác giả
            Debug.Log(ok ? "XLuc: xuất xong ở " + thuMuc : "XLuc: xuất chưa được, xem lỗi phía trên.");
            if (Application.isBatchMode) { if (!ok) EditorApplication.Exit(1); }
            else if (ok) EditorUtility.RevealInFinder(thuMuc + "/XLucAdventure.exe");
        }

        public static void Dung()
        {
            try
            {
                Buoc("Cài đặt dự án", .05f);
                CaiDuAn();
                if (AssetDatabase.IsValidFolder(SinhRa)) AssetDatabase.DeleteAsset(SinhRa);
                AssetDatabase.CreateFolder(Goc, "SinhRa");
                Buoc("Cài hình ảnh", .12f);
                CaiDoHoa();
                Scene sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                DungTatCa();
                NangHinh();
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, Canh);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Canh, true) };
                AssetDatabase.SaveAssets();
                KiemDoHoa();
                Debug.Log("XLuc: dựng cảnh xong, bấm Play là chơi được.");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        static void Buoc(string chu, float u) { if (!Application.isBatchMode) EditorUtility.DisplayProgressBar("XLuc Adventure", chu, u); }

        static void CaiDuAn()
        {
            PlayerSettings.companyName = "XLuc";
            PlayerSettings.productName = "XLuc Adventure";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.runInBackground = false;
            // game đọc phím theo lối cũ (Input Manager), dự án nào chỉ bật lối mới thì bật cả hai
            UnityEngine.Object cd = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (!cd) return;
            SerializedObject o = new SerializedObject(cd);
            SerializedProperty p = o.FindProperty("activeInputHandler");
            if (p == null || p.intValue != 1) return;
            p.intValue = 2;
            o.ApplyModifiedPropertiesWithoutUndo();
            Debug.LogWarning("XLuc: vừa bật bộ nhận phím. Tắt Unity rồi mở lại dự án một lần để phím hoạt động.");
        }

        static void Dat(SerializedObject o, string ten, object v)
        {
            SerializedProperty p = o.FindProperty(ten);
            if (p == null) { Debug.LogWarning("XLuc: bản URP này không có mục " + ten); return; }
            switch (v)
            {
                case bool b: p.boolValue = b; break;
                case float f: p.floatValue = f; break;
                case int i: p.intValue = i; break;
                case Vector3 w: p.vector3Value = w; break;
            }
        }

        static void CaiDoHoa()
        {
            UniversalRendererData rd = ScriptableObject.CreateInstance<UniversalRendererData>();
            rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            AssetDatabase.CreateAsset(rd, SinhRa + "/BoVe.asset");

            ScreenSpaceAmbientOcclusion ao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
            ao.name = "SSAO";
            ThemTinhNang(rd, ao);
            SerializedObject so = new SerializedObject(ao);
            Dat(so, "m_Settings.Intensity", 2.2f);
            Dat(so, "m_Settings.Radius", .45f);
            Dat(so, "m_Settings.DirectLightingStrength", .2f);
            Dat(so, "m_Settings.Falloff", 120f);
            so.ApplyModifiedPropertiesWithoutUndo();

            Material hk = new Material(Shader.Find("Hidden/XLuc/HauKy"));
            AssetDatabase.CreateAsset(hk, SinhRa + "/HauKy.mat");
            FullScreenPassRendererFeature fs = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            fs.name = "TiaNangVaToc";
            fs.passMaterial = hk;
            fs.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
            fs.fetchColorBuffer = true;
            fs.requirements = ScriptableRenderPassInput.Depth;
            ThemTinhNang(rd, fs);
            EditorUtility.SetDirty(rd);
            AssetDatabase.SaveAssets();

            UniversalRenderPipelineAsset rp = UniversalRenderPipelineAsset.Create(rd);
            AssetDatabase.CreateAsset(rp, SinhRa + "/DoHoaPC.asset");
            SerializedObject s = new SerializedObject(rp);
            Dat(s, "m_RequireDepthTexture", true);
            Dat(s, "m_SupportsHDR", true);
            Dat(s, "m_MSAA", 4);
            Dat(s, "m_MainLightShadowmapResolution", 4096);
            Dat(s, "m_ShadowDistance", 170f);
            Dat(s, "m_ShadowCascadeCount", 4);
            Dat(s, "m_Cascade4Split", new Vector3(.075f, .2f, .48f));
            Dat(s, "m_CascadeBorder", .18f);
            Dat(s, "m_ShadowDepthBias", .5f);
            Dat(s, "m_ShadowNormalBias", .35f);
            Dat(s, "m_SoftShadowsSupported", true);
            Dat(s, "m_SoftShadowQuality", 3);
            Dat(s, "m_ColorGradingMode", 1);
            Dat(s, "m_AdditionalLightsRenderingMode", 0);
            s.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rp);
            AssetDatabase.SaveAssetIfDirty(rp);
            GraphicsSettings.defaultRenderPipeline = rp;
            int cu = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = rp;
                QualitySettings.vSyncCount = 1;
                QualitySettings.realtimeReflectionProbes = true;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            }
            QualitySettings.SetQualityLevel(cu, true);
        }

        /// <summary>Đồ hoạ có lần không lưu được mà rớt về mặc định (bóng cứng, răng cưa), nên dựng xong phải coi lại.</summary>
        static void KiemDoHoa()
        {
            string f = File.ReadAllText(SinhRa + "/DoHoaPC.asset");
            foreach (string can in new[] { "m_MainLightShadowmapResolution: 4096", "m_ShadowCascadeCount: 4", "m_SoftShadowsSupported: 1", "m_MSAA: 4", "m_RequireDepthTexture: 1" })
                if (!f.Contains(can)) throw new Exception("XLuc: cài đặt đồ hoạ chưa lưu được, thiếu " + can);
        }

        static void ThemTinhNang(ScriptableRendererData rd, ScriptableRendererFeature f)
        {
            AssetDatabase.AddObjectToAsset(f, rd);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out string _, out long id);
            SerializedObject s = new SerializedObject(rd);
            SerializedProperty a = s.FindProperty("m_RendererFeatures"), b = s.FindProperty("m_RendererFeatureMap");
            a.arraySize++;
            a.GetArrayElementAtIndex(a.arraySize - 1).objectReferenceValue = f;
            b.arraySize++;
            b.GetArrayElementAtIndex(b.arraySize - 1).longValue = id;
            s.ApplyModifiedPropertiesWithoutUndo();
        }

        static Texture2D Anh(string ten) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Goc}/Anh/{ten}.png");

        // ---------- đọc khối ----------
        static List<Khoi> DocKhoi(string ten, string luu)
        {
            string f = $"{Goc}/DuLieu/{ten}.bytes";
            List<Khoi> ds = new List<Khoi>();
            if (!File.Exists(f)) return ds;
            using (BinaryReader r = new BinaryReader(File.OpenRead(f)))
            {
                if (r.ReadInt32() != 0x584c5543) throw new Exception("Tệp " + f + " hỏng");
                int n = r.ReadInt32();
                for (int k = 0; k < n; k++)
                {
                    Khoi o = new Khoi { ten = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())), mat = r.ReadInt32() };
                    int co = r.ReadInt32(), nv = r.ReadInt32(), ni = r.ReadInt32();
                    o.doBong = (co & 1) != 0; o.nhanBong = (co & 2) != 0;
                    o.m = new Mesh { name = o.ten + "_" + k, indexFormat = nv > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                    o.m.SetVertices(Mang<Vector3>(r, nv, 12));
                    o.m.SetNormals(Mang<Vector3>(r, nv, 12));
                    Vector2[] uv = Mang<Vector2>(r, nv, 8);
                    o.m.SetUVs(0, uv);
                    Vector3[] mau = Mang<Vector3>(r, nv, 12);
                    // đường chính có uv ngang chạy 0..2; alpha 1 để shader biết chỗ kẻ vệt bánh, đường nhánh thì 0
                    float chinh = ten != "canh" || o.mat != 0 || uv.All(c => c.x > -.01f && c.x < 2.01f) ? 1 : 0;
                    o.m.SetColors(mau.Select(c => new Color(c.x, c.y, c.z, chinh)).ToArray());
                    o.m.SetUVs(1, Mang<Vector2>(r, nv, 8));
                    o.m.SetIndices(Mang<int>(r, ni, 4), MeshTopology.Triangles, 0);
                    o.m.RecalculateBounds();
                    o.m.UploadMeshData(false);
                    ds.Add(o);
                }
            }
            string a = $"{SinhRa}/{luu}.asset";
            for (int i = 0; i < ds.Count; i++)
                if (i == 0) AssetDatabase.CreateAsset(ds[i].m, a); else AssetDatabase.AddObjectToAsset(ds[i].m, a);
            return ds;
        }

        static T[] Mang<T>(BinaryReader r, int n, int co) where T : struct
        {
            byte[] b = r.ReadBytes(n * co);
            T[] a = new T[n];
            System.Runtime.InteropServices.GCHandle h = System.Runtime.InteropServices.GCHandle.Alloc(a, System.Runtime.InteropServices.GCHandleType.Pinned);
            try { System.Runtime.InteropServices.Marshal.Copy(b, 0, h.AddrOfPinnedObject(), b.Length); }
            finally { h.Free(); }
            return a;
        }

        // ---------- vật liệu ----------
        static readonly string[] TenLoai = { "thuong", "nhua", "dat", "la", "co" };
        static readonly string[] KhoaLoai = { null, "_NHUA", "_DAT", "_LA", "_CO" };

        static Material TaoVatLieu(VatLieu v, string ten)
        {
            Material m = new Material(Shader.Find("XLuc/Canh")) { name = ten };
            m.SetColor("_BaseColor", new Color(v.r, v.g, v.b, 1).gamma);   // dữ liệu ghi màu tuyến tính
            if (!string.IsNullOrEmpty(v.anh)) m.SetTexture("_BaseMap", Anh(v.anh));
            m.SetFloat("_Nham", v.nham);
            m.SetFloat("_Kim", v.kim);
            m.SetFloat("_Gio", v.gio);
            int l = Mathf.Max(0, Array.IndexOf(TenLoai, v.loai));
            m.SetFloat("_Loai", l);
            if (KhoaLoai[l] != null) m.EnableKeyword(KhoaLoai[l]);
            if (l == 1) m.SetTexture("_ChiTiet", Anh("duong"));
            if (l == 2) m.SetTexture("_ChiTiet", Anh("nendat") ? Anh("nendat") : Anh("duong"));
            m.SetFloat("_Cull", v.hai || l == 3 || l == 4 ? 0 : 2);
            if (v.unlit) m.SetFloat("_Sang", 1f);
            if (v.noi) m.SetFloat("_Lech", -2);
            if (v.trong)
            {
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0);
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetShaderPassEnabled("ShadowCaster", false);
                m.SetShaderPassEnabled("DepthOnly", false);
                m.SetShaderPassEnabled("DepthNormals", false);
            }
            else if (v.cat > 0)
            {
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cat", 1);
                m.SetFloat("_Cutoff", v.cat);
                m.SetOverrideTag("RenderType", "TransparentCutout");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            return m;
        }

        static GameObject TaoVat(string ten, Mesh me, Material ma, Transform cha, bool doBong, bool nhanBong)
        {
            GameObject g = new GameObject(ten);
            if (cha) g.transform.SetParent(cha, false);
            g.AddComponent<MeshFilter>().sharedMesh = me;
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = ma;
            r.shadowCastingMode = doBong ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = nhanBong;
            r.lightProbeUsage = LightProbeUsage.BlendProbes;
            return g;
        }

        static void Luu(UnityEngine.Object o, string ten) => AssetDatabase.CreateAsset(o, $"{SinhRa}/{ten}");

        // ---------- cảnh ----------
        static void DungTatCa()
        {
            Vector3 nang = new Vector3(Mathf.Sin(-.31f), .19f, Mathf.Cos(-.31f)).normalized;

            Buoc("Dựng nhà, cây, đường", .25f);
            Vector3 doi = new Duong(File.ReadAllText(Goc + "/DuLieu/duong.json")).Doi;
            Transform goc = new GameObject("CanhVat").transform, vanh = null;
            goc.position = doi;
            VatLieu[] vl = JsonUtility.FromJson<DsVatLieu>(File.ReadAllText(Goc + "/DuLieu/vatlieu.json")).vl;
            Material[] mats = new Material[vl.Length];
            for (int i = 0; i < vl.Length; i++)
            {
                mats[i] = TaoVatLieu(vl[i], $"{vl[i].loai}_{i}_{vl[i].anh}");
                if (i == 0) Luu(mats[i], "VatLieu.mat"); else AssetDatabase.AddObjectToAsset(mats[i], SinhRa + "/VatLieu.mat");
            }
            foreach (Khoi k in DocKhoi("canh", "Canh"))
            {
                GameObject g = TaoVat(k.ten, k.m, mats[k.mat], goc, k.doBong, k.nhanBong);
                if (k.ten == "vanh") { g.transform.SetParent(null, false); vanh = g.transform; }
                else GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            }

            Buoc("Trời, nước, nắng", .6f);
            Material troi = new Material(Shader.Find("XLuc/Troi"));
            troi.SetTexture("_XLucTroi", Anh("troi"));
            Luu(troi, "Troi.mat");
            RenderSettings.skybox = troi;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.56f, .58f, .68f);
            RenderSettings.ambientEquatorColor = new Color(.62f, .50f, .47f);
            RenderSettings.ambientGroundColor = new Color(.30f, .24f, .20f);
            RenderSettings.fog = false;   // sương tính trong shader

            Light l = new GameObject("Nang").AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = new Color(1f, .74f, .50f);
            l.intensity = 1.55f;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = .93f;
            l.transform.rotation = Quaternion.LookRotation(-nang);
            RenderSettings.sun = l;

            ReflectionProbe rp = new GameObject("PhanChieu").AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Realtime;
            rp.refreshMode = ReflectionProbeRefreshMode.ViaScripting;   // ThoiTiet chụp lại khi đổi trời
            rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            rp.cullingMask = 0;
            rp.clearFlags = ReflectionProbeClearFlags.Skybox;
            rp.resolution = 256;
            rp.hdr = true;
            rp.size = new Vector3(60000, 2000, 60000);
            rp.transform.position = new Vector3(0, 20, 0);

            Mesh mn = new Mesh { name = "MatNuoc" };
            mn.vertices = new[] { new Vector3(-3500, 0, -3500), new Vector3(-3500, 0, 3500), new Vector3(3500, 0, 3500), new Vector3(3500, 0, -3500) };
            mn.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mn.RecalculateNormals(); mn.RecalculateBounds();
            Luu(mn, "MatNuoc.asset");
            Material man = new Material(Shader.Find("XLuc/Nuoc"));
            man.SetTexture("_XLucTroi", Anh("troi"));
            Luu(man, "Nuoc.mat");
            GameObject nuoc = TaoVat("MatNuoc", mn, man, null, false, false);
            nuoc.transform.position = new Vector3(0, -.35f, 0);

            Buoc("Máy quay và hậu kỳ", .7f);
            GameObject cg = new GameObject("MayQuay") { tag = "MainCamera" };
            Camera cam = cg.AddComponent<Camera>();
            cam.nearClipPlane = .25f; cam.farClipPlane = 4200; cam.allowHDR = true; cam.allowMSAA = true;
            cam.clearFlags = CameraClearFlags.Skybox;
            cg.AddComponent<AudioListener>();
            UniversalAdditionalCameraData cd = cam.GetUniversalAdditionalCameraData();
            cd.renderPostProcessing = true;
            cd.dithering = true;
            cd.stopNaN = true;
            DungHauKy();

            Buoc("Xe cộ", .8f);
            TroChoi tc = new GameObject("TroChoi").AddComponent<TroChoi>();
            tc.duongJson = AssetDatabase.LoadAssetAtPath<TextAsset>(Goc + "/DuLieu/duong.json");
            tc.mayQuay = cam; tc.nuoc = nuoc.transform; tc.nang = l; tc.vanh = vanh;
            Dictionary<string, Khoi> xe = DocKhoi("xe", "Xe").ToDictionary(k => k.ten);
            tc.thoiTiet = new GameObject("ThoiTiet").AddComponent<ThoiTiet>();
            tc.thoiTiet.nang = l; tc.thoiTiet.phanChieu = rp; tc.thoiTiet.mua = Mua();
            tc.hieuUng = new GameObject("HieuUng").AddComponent<HieuUng>();
            tc.hieuUng.hatMo = VatLieuHat("HatMo", 10, .95f);
            tc.hieuUng.hatSang = VatLieuHat("HatSang", 1, .5f);
            tc.vatLieuCat = new Material(Shader.Find("XLuc/Cat"));
            tc.vatLieuCat.SetTexture("_ChiTiet", Anh("duong"));
            Luu(tc.vatLieuCat, "Cat.mat");
            tc.loaiXe = new[]
            {
                BaoThu(xe), Thung(),
                CungChieu(xe, "xm", "xn", .36f, 1.9f, 10.5f, new[] { new Color(1, 1, 1), new Color(.62f, .80f, 1f), new Color(1f, .72f, .62f), new Color(.72f, .74f, .78f), new Color(.80f, 1f, .78f) }),
                CungChieu(xe, "oc", "xc", .82f, 4.3f, 12f, new[] { new Color(1, 1, 1), new Color(.55f, .60f, .68f), new Color(1f, .55f, .48f), new Color(.45f, .46f, .50f) }),
                Loai(xe, "xt", .99f, 6.4f, 10.5f, 0), Loai(xe, "xv", .82f, 4.7f, 13f, 0), Loai(xe, "xg", .78f, 1.9f, 8f, 0),
                Loai(xe, "xn", .36f, 1.9f, -11f, 1), Loai(xe, "xc", .82f, 4.3f, -15f, 2), Loai(xe, "ch", .32f, .7f, 0f, 0)
            };
            // xe đứng chờ ở các nút giao
            Transform cho = new GameObject("XeCho").transform;
            foreach (XeCho c in JsonUtility.FromJson<DsXeCho>(tc.duongJson.text).cho ?? new XeCho[0])
            {
                GameObject mau = tc.loaiXe.FirstOrDefault(x => x.ten == c.k)?.mau;
                if (!mau) continue;
                GameObject x1 = (GameObject)PrefabUtility.InstantiatePrefab(mau, cho);
                x1.transform.SetPositionAndRotation(new Vector3(c.x, c.y, c.z) + doi, Quaternion.Euler(0, c.goc, 0));
            }
            Buoc("Dựng đường lên Huế", .85f);
            cho.SetParent(goc, true);
            tc.nap = new GameObject("DuongLenHue").AddComponent<NapKhuc>();
            tc.nap.canhCu = goc.gameObject;
            DungPho(vl, mats, tc, tc.nap);
            Transform minh = new GameObject("XeMinh").transform, than = new GameObject("Than").transform;
            than.SetParent(minh, false);
            if (xe.TryGetValue("nl", out Khoi nl)) TaoVat("NguoiLai", nl.m, VatLieuXe("nl", .5f), than, true, true);
            BongChan(minh, .52f, 2.1f, .2f);
            tc.xeMinh = minh; tc.thanXe = than;
            tc.mauOGa = OGa();
            tc.mauCaPhe = CaPhe(xe);
            tc.amThanh = new GameObject("AmThanh", typeof(AudioSource)).AddComponent<AmThanh>();

            Buoc("Màn hình", .92f);
            PanelSettings ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Goc + "/GiaoDien/XLuc.tss");
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 1;
            Luu(ps, "ManHinh.asset");
            GameObject ui = new GameObject("ManHinh");
            UIDocument doc = ui.AddComponent<UIDocument>();
            doc.panelSettings = ps;
            doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Goc + "/GiaoDien/XLuc.uxml");
            ManHinh mh = ui.AddComponent<ManHinh>();
            mh.troChoi = tc;
            tc.manHinh = mh;
            cam.transform.position = new Vector3(0, 2.15f, -4.7f);
        }

        static void DungHauKy()
        {
            VolumeProfile p = ScriptableObject.CreateInstance<VolumeProfile>();
            Luu(p, "HauKy.asset");
            Tonemapping tm = p.Add<Tonemapping>();
            tm.mode.Override(TonemappingMode.ACES);
            Bloom bl = p.Add<Bloom>();
            bl.threshold.Override(1.05f); bl.intensity.Override(.42f); bl.scatter.Override(.68f);
            bl.tint.Override(new Color(1f, .93f, .86f)); bl.highQualityFiltering.Override(true);
            ColorAdjustments ca = p.Add<ColorAdjustments>();
            ca.postExposure.Override(.35f); ca.contrast.Override(7f); ca.saturation.Override(9f);
            WhiteBalance wb = p.Add<WhiteBalance>();
            wb.temperature.Override(4f);
            Vignette vg = p.Add<Vignette>();
            vg.intensity.Override(.24f); vg.smoothness.Override(.5f);
            FilmGrain fg = p.Add<FilmGrain>();
            fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(.12f);
            foreach (VolumeComponent c in p.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, p); }
            EditorUtility.SetDirty(p);
            Volume v = new GameObject("HauKy").AddComponent<Volume>();
            v.isGlobal = true;
            v.sharedProfile = p;
        }

        [Serializable] class XeCho { public string k; public float x, y, z, goc; }
        [Serializable] class DsXeCho { public XeCho[] cho; }

        static Material VatLieuXe(string k, float nham)
        {
            Material m = TaoVatLieu(new VatLieu { loai = "thuong", anh = "xe_" + k, r = 1, g = 1, b = 1, nham = nham }, "Xe_" + k);
            m.SetFloat("_Sang", .06f);
            Luu(m, $"Xe_{k}.mat");
            return m;
        }

        static TroChoi.LoaiXe Loai(Dictionary<string, Khoi> xe, string k, float nuaRong, float dai, float toc, int den)
        {
            TroChoi.LoaiXe o = new TroChoi.LoaiXe { ten = k, nuaRong = nuaRong, dai = dai, tocDo = toc };
            if (!xe.TryGetValue(k, out Khoi kh)) { Debug.LogWarning("XLuc: thiếu mô hình " + k); return o; }
            GameObject g = new GameObject(k);
            TaoVat("Than", kh.m, VatLieuXe(k, k == "xc" || k == "xv" ? .38f : .6f), g.transform, true, true);
            if (den > 0)
            {
                Bounds b = kh.m.bounds;
                for (int i = 0; i < den; i++)
                {
                    GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    UnityEngine.Object.DestroyImmediate(s.GetComponent<Collider>());
                    s.name = "Den";
                    s.transform.SetParent(g.transform, false);
                    s.transform.localPosition = new Vector3(den == 1 ? 0 : (i * 2 - 1) * b.extents.x * .68f, b.size.y * (den == 1 ? .55f : .46f), .1f);
                    s.transform.localScale = new Vector3(.17f, .13f, .1f);
                    MeshRenderer r = s.GetComponent<MeshRenderer>();
                    r.sharedMaterial = Den();
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            BongChan(g.transform, nuaRong * 2.5f, dai * 1.18f, dai * .5f);
            o.mau = ThanhMau(g, k);
            return o;
        }

        // xe chạy cùng chiều: quay đuôi về phía mình, mỗi màu một kiểu
        static TroChoi.LoaiXe CungChieu(Dictionary<string, Khoi> xe, string ten, string khoi, float nuaRong, float dai, float toc, Color[] son)
        {
            TroChoi.LoaiXe o = new TroChoi.LoaiXe { ten = ten, nuaRong = nuaRong, dai = dai, tocDo = toc };
            if (!xe.TryGetValue(khoi, out Khoi kh)) return o;
            o.mauKhac = new GameObject[son.Length];
            for (int i = 0; i < son.Length; i++)
            {
                Material m = TaoVatLieu(new VatLieu { loai = "thuong", anh = "xe_" + khoi, r = 1, g = 1, b = 1, nham = .5f }, "Xe_" + ten + i);
                m.SetColor("_BaseColor", son[i]);
                m.SetFloat("_Sang", .06f);
                Luu(m, $"Xe_{ten}{i}.mat");
                GameObject g = new GameObject(ten + i);
                Transform than = TaoVat("Than", kh.m, m, g.transform, true, true).transform;
                than.localRotation = Quaternion.Euler(0, 180, 0);
                than.localPosition = new Vector3(0, 0, dai);
                BongChan(g.transform, nuaRong * 2.5f, dai * 1.18f, dai * .5f);
                o.mauKhac[i] = ThanhMau(g, ten + i);
            }
            o.mau = o.mauKhac[0];
            return o;
        }

        // báo thủ: cùng khối xe máy ngược chiều nhưng sơn màu khác, đèn sáng hơn
        static TroChoi.LoaiXe BaoThu(Dictionary<string, Khoi> xe)
        {
            TroChoi.LoaiXe o = new TroChoi.LoaiXe { ten = "bt", nuaRong = .34f, dai = 1.9f, tocDo = -19f };
            if (!xe.TryGetValue("xn", out Khoi kh)) return o;
            Color[] son = { new Color(1.0f, .42f, .36f), new Color(.45f, .75f, 1.0f), new Color(.95f, .9f, .35f) };
            o.mauKhac = new GameObject[son.Length];
            for (int i = 0; i < son.Length; i++)
            {
                Material m = TaoVatLieu(new VatLieu { loai = "thuong", anh = "xe_xn", r = 1, g = 1, b = 1, nham = .42f }, "Xe_bt" + i);
                m.SetColor("_BaseColor", son[i]);
                m.SetFloat("_Sang", .10f);
                Luu(m, $"Xe_bt{i}.mat");
                GameObject g = new GameObject("bt" + i), s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                TaoVat("Than", kh.m, m, g.transform, true, true);
                UnityEngine.Object.DestroyImmediate(s.GetComponent<Collider>());
                s.name = "Den";
                s.transform.SetParent(g.transform, false);
                s.transform.localPosition = new Vector3(0, kh.m.bounds.size.y * .55f, .1f);
                s.transform.localScale = new Vector3(.24f, .18f, .12f);
                s.GetComponent<MeshRenderer>().sharedMaterial = Den();
                s.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                BongChan(g.transform, .8f, 2.2f, .95f);
                o.mauKhac[i] = ThanhMau(g, "bt" + i);
            }
            o.mau = o.mauKhac[0];
            return o;
        }

        static TroChoi.LoaiXe Thung()
        {
            // thùng xốp trắng có nắp và hai đường băng keo
            GameObject g = new GameObject("tx");
            Material x = TaoVatLieu(new VatLieu { loai = "thuong", r = .86f, g = .86f, b = .83f, nham = .9f }, "Xop"), k = TaoVatLieu(new VatLieu { loai = "thuong", r = .42f, g = .27f, b = .12f, nham = .35f }, "BangKeo");
            Luu(x, "Xop.mat"); Luu(k, "BangKeo.mat");
            Mesh m = HopMau("Hop");
            TaoVat("Than", m, x, g.transform, true, true).transform.localScale = new Vector3(.66f, .38f, .46f);
            Transform nap = TaoVat("Nap", m, x, g.transform, true, true).transform;
            nap.localScale = new Vector3(.71f, .09f, .51f); nap.localPosition = new Vector3(0, .2f, 0);
            for (int i = -1; i <= 1; i += 2)
            {
                Transform b = TaoVat("Keo", m, k, g.transform, false, true).transform;
                b.localScale = new Vector3(.05f, .49f, .52f); b.localPosition = new Vector3(i * .2f, .006f, 0);
            }
            BongChan(g.transform, .95f, .8f, 0);
            return new TroChoi.LoaiXe { ten = "tx", nuaRong = .36f, dai = .7f, tocDo = 0, mau = ThanhMau(g, "tx") };
        }

        /// <summary>Khối hộp có màu đỉnh trắng, vì shader cảnh nhân với màu đỉnh.</summary>
        static Mesh HopMau(string ten)
        {
            GameObject t = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh m = UnityEngine.Object.Instantiate(t.GetComponent<MeshFilter>().sharedMesh);
            UnityEngine.Object.DestroyImmediate(t);
            m.name = ten;
            m.colors = Enumerable.Repeat(Color.white, m.vertexCount).ToArray();
            Luu(m, ten + ".asset");
            return m;
        }

        static Material vlBong;
        static Mesh luoiBong;
        /// <summary>Vệt tối mềm dưới gầm: trong bóng râm không có bóng nắng thì xe vẫn dính xuống đường.</summary>
        static void BongChan(Transform cha, float rong, float dai, float z)
        {
            if (!vlBong)
            {
                vlBong = VatLieuHat("BongChan", 10, .55f);
                vlBong.renderQueue = (int)RenderQueue.Transparent - 40;
                luoiBong = new Mesh { name = "BongChan" };
                luoiBong.vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) };
                luoiBong.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
                luoiBong.colors = Enumerable.Repeat(new Color(.012f, .009f, .008f, .62f), 4).ToArray();
                luoiBong.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                luoiBong.RecalculateBounds();
                Luu(luoiBong, "BongChan.asset");
            }
            Transform g = new GameObject("BongChan").transform;
            g.SetParent(cha, false);
            g.localPosition = new Vector3(0, .02f, 0);
            Transform t = TaoVat("Vet", luoiBong, vlBong, g, false, false).transform;
            t.localPosition = new Vector3(0, 0, z);
            t.localScale = new Vector3(rong, 1, dai);
        }

        static Material VatLieuHat(string ten, float dst, float mem)
        {
            Material m = new Material(Shader.Find("XLuc/Hat"));
            m.SetFloat("_DstBlend", dst); m.SetFloat("_Mem", mem);
            Luu(m, ten + ".mat");
            return m;
        }

        static MeshRenderer Mua()
        {
            const int n = 7000;
            System.Random r = new System.Random(7);
            Vector3[] v = new Vector3[n * 4];
            Vector2[] uv = new Vector2[n * 4], u1 = new Vector2[n * 4];
            int[] t = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                Vector3 p = new Vector3((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble());
                Vector2 q = new Vector2((float)r.NextDouble(), (float)r.NextDouble());
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = p; u1[i * 4 + k] = q; uv[i * 4 + k] = new Vector2(k % 2 * 2 - 1, k / 2); }
                new[] { i * 4, i * 4 + 2, i * 4 + 1, i * 4 + 1, i * 4 + 2, i * 4 + 3 }.CopyTo(t, i * 6);
            }
            Mesh m = new Mesh { name = "Mua", vertices = v, uv = uv, uv2 = u1, triangles = t };
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 20000);
            Luu(m, "Mua.asset");
            Material vm = new Material(Shader.Find("XLuc/Mua"));
            Luu(vm, "Mua.mat");
            MeshRenderer mr = TaoVat("Mua", m, vm, null, false, false).GetComponent<MeshRenderer>();
            mr.enabled = false;
            return mr;
        }

        static Material den;
        static Material Den()
        {
            if (den) return den;
            den = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            den.SetColor("_BaseColor", new Color(7f, 5.6f, 3.8f));
            Luu(den, "Den.mat");
            return den;
        }

        static GameObject ThanhMau(GameObject g, string ten)
        {
            GameObject p = PrefabUtility.SaveAsPrefabAsset(g, $"{SinhRa}/{ten}.prefab");
            UnityEngine.Object.DestroyImmediate(g);
            return p;
        }

        static GameObject OGa()
        {
            // tấm phẳng chỉ để shader dò tia vào lòng hố, đá dăm quanh miệng và cành báo là khối thật
            Mesh m = new Mesh { name = "OGa" };
            m.vertices = new[] { new Vector3(-1.3f, 0, -1.9f), new Vector3(-1.3f, 0, 1.9f), new Vector3(1.3f, 0, 1.9f), new Vector3(1.3f, 0, -1.9f) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateNormals(); m.RecalculateBounds();
            Luu(m, "OGa.asset");
            Material v = new Material(Shader.Find("XLuc/OGa"));
            v.SetTexture("_XLucTroi", Anh("troi"));
            v.SetTexture("_ChiTiet", Anh("duong"));
            Luu(v, "OGa.mat");
            GameObject g = TaoVat("OGa", m, v, null, false, true);

            Material da = TaoVatLieu(new VatLieu { loai = "thuong", r = .34f, g = .285f, b = .225f, nham = .92f }, "DaDam");
            Luu(da, "DaDam.mat");
            TaoVat("DaDam", DaDam(), da, g.transform, true, true);

            Transform bao = new GameObject("CoBao").transform;
            bao.SetParent(g.transform, false);
            bao.localPosition = new Vector3(.25f, -.05f, .35f);
            bao.localRotation = Quaternion.Euler(7, 0, -9);
            Material go = TaoVatLieu(new VatLieu { loai = "thuong", r = .13f, g = .08f, b = .045f, nham = .9f }, "Cay"), vai = TaoVatLieu(new VatLieu { loai = "thuong", r = .72f, g = .03f, b = .02f, nham = .85f, hai = true }, "VaiDo");
            vai.SetFloat("_Sang", .12f);
            Luu(go, "CanhCay.mat"); Luu(vai, "VaiDo.mat");
            Mesh hop = HopMau("Que");
            Transform que = TaoVat("Que", hop, go, bao, true, true).transform;
            que.localScale = new Vector3(.035f, 1.25f, .035f); que.localPosition = new Vector3(0, .62f, 0);
            for (int i = 0; i < 4; i++)
            {
                Transform n = TaoVat("Nhanh", hop, go, bao, true, true).transform;
                float cao = .55f + i * .17f;
                n.localRotation = Quaternion.Euler(0, i * 100f, 48f);
                n.localScale = new Vector3(.018f, .42f, .018f);
                n.localPosition = new Vector3(0, cao, 0) + n.localRotation * new Vector3(0, .2f, 0);
            }
            Transform co = TaoVat("Vai", VaiDo(), vai, bao, true, true).transform;
            co.localPosition = new Vector3(0, .98f, 0);
            return ThanhMau(g, "OGa");
        }

        static Mesh VaiDo()
        {
            const int n = 8;
            Vector3[] v = new Vector3[(n + 1) * 2];
            int[] t = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, x = u * .42f, z = Mathf.Sin(u * 7f) * .05f;
                v[i * 2] = new Vector3(x, .1f - u * .03f, z); v[i * 2 + 1] = new Vector3(x, -.13f - u * .09f, z + .02f);
                if (i < n) new[] { i * 2, i * 2 + 2, i * 2 + 1, i * 2 + 1, i * 2 + 2, i * 2 + 3 }.CopyTo(t, i * 6);
            }
            Mesh m = new Mesh { name = "VaiDo", vertices = v, triangles = t, uv = new Vector2[v.Length], colors = Enumerable.Repeat(Color.white, v.Length).ToArray() };
            m.RecalculateNormals(); m.RecalculateBounds();
            Luu(m, "VaiDo.asset");
            return m;
        }

        /// <summary>Đá dăm văng quanh miệng hố: mỗi viên là khối tám mặt méo.</summary>
        static Mesh DaDam()
        {
            System.Random r = new System.Random(11);
            float N(float a, float b) => a + (b - a) * (float)r.NextDouble();
            List<Vector3> v = new List<Vector3>();
            List<Color> c = new List<Color>();
            int[] mat = { 0, 2, 4, 2, 1, 4, 1, 3, 4, 3, 0, 4, 2, 0, 5, 1, 2, 5, 3, 1, 5, 0, 3, 5 };
            for (int i = 0; i < 64; i++)
            {
                float g = N(0, Mathf.PI * 2), xa = N(1.0f, 1.62f), co = i < 14 ? N(.05f, .085f) : N(.018f, .045f);
                Vector3 tam = new Vector3(Mathf.Cos(g) * .70f * xa, co * .35f, Mathf.Sin(g) * 1.02f * xa);
                Quaternion q = Quaternion.Euler(N(0, 360), N(0, 360), N(0, 360));
                Vector3[] d = { Vector3.left, Vector3.right, Vector3.back, Vector3.forward, Vector3.up, Vector3.down };
                for (int k = 0; k < 6; k++) { d[k] = tam + q * (d[k] * co * N(.65f, 1.2f)); d[k].y = Mathf.Max(d[k].y, -.01f); }
                Color m1 = Color.white * N(.65f, 1.25f); m1.a = 1;
                foreach (int k in mat) { v.Add(d[k]); c.Add(m1); }
            }
            Mesh m = new Mesh { name = "DaDam" };
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, new Vector2[v.Count]);
            m.SetTriangles(Enumerable.Range(0, v.Count).ToArray(), 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            Luu(m, "DaDam.asset");
            return m;
        }
        static GameObject CaPhe(Dictionary<string, Khoi> xe)
        {
            GameObject g = new GameObject("CaPhe");
            if (xe.TryGetValue("cf", out Khoi k))
                TaoVat("Ly", k.m, VatLieuXe("cf", .3f), g.transform, true, true).transform.localPosition = new Vector3(0, .35f, 0);
            const int n = 40;
            Mesh m = new Mesh { name = "Vong" };
            Vector3[] v = new Vector3[n * 2];
            int[] t = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v[i * 2] = d * .5f; v[i * 2 + 1] = d * .6f;
                int j = (i + 1) % n * 2;
                int[] q = { i * 2, j, i * 2 + 1, i * 2 + 1, j, j + 1 };
                q.CopyTo(t, i * 6);
            }
            m.vertices = v; m.triangles = t;
            m.RecalculateNormals(); m.RecalculateBounds();
            Luu(m, "Vong.asset");
            Material vm = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            vm.SetColor("_BaseColor", new Color(2.6f, 1.75f, .25f));
            vm.SetFloat("_Cull", 0);
            Luu(vm, "Vong.mat");
            TaoVat("Vong", m, vm, g.transform, false, false).transform.localPosition = new Vector3(0, .06f, 0);
            return ThanhMau(g, "CaPhe");
        }
    }
}
