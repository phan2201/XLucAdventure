using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace XLuc
{
    /// <summary>Tia lửa, bụi, cát và nước bắn. Hệ hạt dựng bằng mã, chỉ cần hai vật liệu.</summary>
    public class HieuUng : MonoBehaviour
    {
        public Material hatSang, hatMo;      // cộng sáng cho tia lửa, trong suốt cho bụi và nước
        ParticleSystem lua, bui, vun;
        readonly float[] du = new float[2];

        void Awake()
        {
            lua = Tao("TiaLua", hatSang, 400, 1.1f, true, false);
            bui = Tao("Bui", hatMo, 700, -.02f, false, true);
            vun = Tao("Vun", hatMo, 500, .9f, false, false);
        }

        ParticleSystem Tao(string ten, Material m, int nhieu, float nang, bool keo, bool no)
        {
            GameObject g = new GameObject(ten);
            g.transform.SetParent(transform, false);
            ParticleSystem p = g.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule a = p.main;
            a.playOnAwake = false; a.loop = false; a.maxParticles = nhieu; a.gravityModifier = nang;
            a.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule e = p.emission; e.enabled = false;
            ParticleSystem.ShapeModule s = p.shape; s.enabled = false;
            ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime;
            c.enabled = true;
            Gradient gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.75f, .35f), new GradientAlphaKey(0, 1) });
            c.color = gr;
            ParticleSystem.SizeOverLifetimeModule z = p.sizeOverLifetime;
            z.enabled = no;
            z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .35f, 1, 1));
            ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (keo) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .035f; r.lengthScale = 1.2f; }
            return p;
        }

        void Ban(ParticleSystem p, Vector3 cho, Vector3 v, float toe, float doi, float co, Color mau)
        {
            p.Emit(new ParticleSystem.EmitParams
            {
                position = cho + Random.insideUnitSphere * .15f,
                velocity = v + Random.insideUnitSphere * toe,
                startLifetime = doi * Random.Range(.6f, 1.2f),
                startSize = co * Random.Range(.6f, 1.3f),
                startColor = mau
            }, 1);
        }

        public void TiaLua(Vector3 cho, Vector3 v, int n)
        {
            for (int i = 0; i < n; i++) Ban(lua, cho, v * .7f + Vector3.up * 2.2f, 4.2f, .5f, .035f, Color.Lerp(new Color(1f, .45f, .12f), new Color(1f, .85f, .45f), Random.value));
        }

        /// <summary>vunNho: mảnh vụn nhỏ rơi xuống (xốp vỡ), không thì là bụi bay lơ lửng.</summary>
        public void Bui(Vector3 cho, Vector3 v, int n, Color mau, bool vunNho = false)
        {
            for (int i = 0; i < n; i++)
                if (vunNho) Ban(vun, cho, v * .8f + Vector3.up * 2.5f, 3f, 1f, .09f, mau);
                else Ban(bui, cho, v * .5f + Vector3.up * .5f, 1f, .9f, .95f, mau);
        }

        public void Nuoc(Vector3 cho, Vector3 v, int n)
        {
            for (int i = 0; i < n; i++) Ban(vun, cho, v + Vector3.up * 1.9f, .9f, .38f, .11f, new Color(.55f, .60f, .66f, .34f));
        }

        /// <summary>Đổi số hạt mỗi giây ra số hạt của khung hình này.</summary>
        public void TheoNhip(int kenh, float moiGiay, Action<int> ban)
        {
            du[kenh] = Mathf.Min(du[kenh] + moiGiay * Time.deltaTime, 12f);
            int n = (int)du[kenh];
            if (n <= 0) return;
            du[kenh] -= n;
            ban(n);
        }
    }
}
