using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

namespace Greywater.Ready
{
    // The clips live in the FBX. No editor generator or clip file IDs required.
    [DisallowMultipleComponent]
    public sealed class FieldMotion : MonoBehaviour
    {
        static readonly string[] Names = { "GW_Idle", "GW_Walk", "GW_Showcase", "GW_Fire" };
        readonly AnimationClipPlayable[] tracks = new AnimationClipPlayable[4];
        readonly float[] lengths = new float[4];
        readonly List<Material> owned = new List<Material>();
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        float idleTime, walkTime, blend, actionTime;
        int action = -1;
        public bool Inspecting => action == 2;

        public bool Setup(Gun gun)
        {
            var clips = Resources.LoadAll<AnimationClip>(gun.modelResource);
            var anim = GetComponent<Animator>() ?? gameObject.AddComponent<Animator>();
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Greywater Ready");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph, "Field", anim);
            mixer = AnimationMixerPlayable.Create(graph, 4);
            output.SetSourcePlayable(mixer);
            for (int i = 0; i < 4; i++)
            {
                var clip = clips.FirstOrDefault(c => !c.name.StartsWith("__preview__") &&
                    c.name.EndsWith(Names[i], StringComparison.Ordinal));
                if (!clip || clip.legacy || clip.length <= 0)
                {
                    Debug.LogError("Greywater Ready: missing Generic clip " + Names[i] + " in " + gun.modelResource, this);
                    return false;
                }
                lengths[i] = clip.length;
                tracks[i] = AnimationClipPlayable.Create(graph, clip);
                tracks[i].SetSpeed(0);
                graph.Connect(tracks[i], 0, mixer, i);
            }
            ApplyMaterials(gun.tint);
            graph.Play();
            ResetPose();
            // Derive the facing direction from the imported idle pose, in camera space.
            var anchor = GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GW07_Socket");
            if (anchor && transform.parent)
            {
                var local = transform.parent.InverseTransformPoint(anchor.position);
                if (local.z < 0) transform.localRotation = Quaternion.Euler(0, 180, 0) * transform.localRotation;
                if (Mathf.Abs(local.z) > .001f && (Mathf.Abs(local.z) < .05f || Mathf.Abs(local.z) > 1f))
                    transform.localScale *= .304f / Mathf.Abs(local.z);
            }
            return true;
        }

        public void ResetPose()
        {
            action = -1;
            idleTime = walkTime = blend = actionTime = 0;
            Tick(false, 1, 0);
        }

        public void Pulse() { action = 3; actionTime = 0; }
        public void Showcase() { action = 2; actionTime = 0; }

        public void Tick(bool walking, float pace, float dt)
        {
            if (!graph.IsValid()) return;
            idleTime = (idleTime + dt) % lengths[0];
            walkTime = (walkTime + pace * dt) % lengths[1];
            blend = Mathf.MoveTowards(blend, walking ? 1f : 0f, dt / .14f);
            tracks[0].SetTime(idleTime);
            tracks[1].SetTime(walkTime);
            float weight = 0;
            if (action >= 0)
            {
                actionTime += dt;
                if (actionTime >= lengths[action]) action = -1;
                else
                {
                    tracks[action].SetTime(actionTime);
                    float fade = action == 3 ? .025f : .14f;
                    weight = Mathf.Clamp01(Mathf.Min(actionTime / fade, (lengths[action] - actionTime) / (fade * 1.4f)));
                }
            }
            mixer.SetInputWeight(0, (1f - weight) * (1f - blend));
            mixer.SetInputWeight(1, (1f - weight) * blend);
            mixer.SetInputWeight(2, action == 2 ? weight : 0f);
            mixer.SetInputWeight(3, action == 3 ? weight : 0f);
            graph.Evaluate(0);
        }

        void ApplyMaterials(Color tint)
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            bool hd = pipeline && pipeline.GetType().Name.Contains("HDRenderPipeline");
            string lit = !pipeline ? "Standard" : hd ? "HDRP/Lit" : "Universal Render Pipeline/Lit";
            string unlit = !pipeline ? "Unlit/Color" : hd ? "HDRP/Unlit" : "Universal Render Pipeline/Unlit";
            var solid = Shader.Find(lit);
            var glow = Shader.Find(unlit);
            if (!solid) { Debug.LogError("Greywater Ready: missing " + lit, this); return; }
            var gloves = Make(solid, "Gloves", Color.white, .12f);
            var body = Make(solid, "GW07_BaseColor", tint, .34f);
            var map = Resources.Load<Texture2D>("GreywaterReady/GW07_Normal");
            if (map)
            {
                string key = hd ? "_NormalMap" : "_BumpMap";
                if (body.HasProperty(key)) body.SetTexture(key, map);
                body.EnableKeyword("_NORMALMAP");
                if (hd) body.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
            }
            var amber = Make(glow ? glow : solid, null, new Color(1f, .52f, .09f), 0);
            var core = Make(glow ? glow : solid, null, new Color(1f, .97f, .77f), 0);
            foreach (var rend in GetComponentsInChildren<Renderer>(true))
            {
                rend.sharedMaterial = rend.name == "Gloves" ? gloves : rend.name == "PulseAmber" ? amber :
                    rend.name == "PulseCore" ? core : body;
                if (rend is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
                rend.shadowCastingMode = ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }
        }

        Material Make(Shader shader, string image, Color tint, float smooth)
        {
            var mat = new Material(shader);
            owned.Add(mat);
            string color = mat.HasProperty("_UnlitColor") ? "_UnlitColor" : mat.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
            if (mat.HasProperty(color)) mat.SetColor(color, tint);
            if (image != null)
            {
                string tex = mat.HasProperty("_BaseColorMap") ? "_BaseColorMap" : mat.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
                mat.SetTexture(tex, Resources.Load<Texture2D>("GreywaterReady/" + image));
                mat.SetFloat(mat.HasProperty("_Smoothness") ? "_Smoothness" : "_Glossiness", smooth);
            }
            return mat;
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
            foreach (var mat in owned) if (mat) Destroy(mat);
        }
    }
}
