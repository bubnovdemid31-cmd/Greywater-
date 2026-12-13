using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Greywater.Demo
{
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class FieldMotion : MonoBehaviour
    {
        public Renderer[] tintedParts;
        public string clipFolder = "GreywaterDemo";
        const int Idle = 0, Walk = 1, Run = 2, Inspect = 3, Fire = 4, Reload = 5;
        static readonly string[] Names = { "GW_Idle", "GW_Walk", "GW_Run", "GW_Showcase", "GW_Fire", "GW_Reload" };
        readonly AnimationClipPlayable[] tracks = new AnimationClipPlayable[Names.Length];
        readonly float[] lengths = new float[Names.Length];
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        float idleTime, stride, moving, running, actionTime, pace;
        int action = -1;
        MaterialPropertyBlock block;

        public bool Busy => action == Inspect || action == Reload;
        public bool Reloading => action == Reload;
        public float ReloadProgress => Reloading ? Mathf.Clamp01(actionTime / lengths[Reload]) : 0;
        public bool CanStartAction => action < 0 || (action == Fire && actionTime >= .24f);

        public bool Setup(Color tint)
        {
            if (!graph.IsValid())
            {
                var animator = GetComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                graph = PlayableGraph.Create("Greywater • Field");
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                mixer = AnimationMixerPlayable.Create(graph, Names.Length);
                var output = AnimationPlayableOutput.Create(graph, "Field", animator);
                output.SetSourcePlayable(mixer);
                for (int i = 0; i < Names.Length; i++)
                {
                    string path = clipFolder + "/" + Names[i];
                    var clip = Resources.Load<AnimationClip>(path);
                    if (!clip || clip.legacy || clip.length <= 0)
                    {
                        Debug.LogError("Greywater Demo • Missing clip in Resources/" + path, this);
                        graph.Destroy();
                        return false;
                    }
                    lengths[i] = clip.length;
                    tracks[i] = AnimationClipPlayable.Create(graph, clip);
                    tracks[i].SetSpeed(0);
                    graph.Connect(tracks[i], 0, mixer, i);
                }
                graph.Play();
            }
            block ??= new MaterialPropertyBlock();
            block.SetColor("_BaseColor", tint);
            foreach (var part in tintedParts) if (part) part.SetPropertyBlock(block);
            action = -1;
            actionTime = 0;
            Tick(0, false, 1, 0);
            return true;
        }

        public void Pulse() => StartTake(Fire);
        public void Showcase() => StartTake(Inspect);
        public void Refill() => StartTake(Reload);
        void StartTake(int next)
        {
            if (Busy || !graph.IsValid()) return;
            actionTime = 0;
            action = next;
        }
        // Returns true only on the frame where a complete reload is committed.
        public bool Tick(float move, bool sprint, float speed, float dt)
        {
            if (!graph.IsValid()) return false;
            idleTime = (idleTime + dt) % lengths[Idle];
            float follow = 1f - Mathf.Exp(-15f * dt);
            moving = Mathf.Lerp(moving, move, follow);
            running = Mathf.Lerp(running, sprint ? 1f : 0f, follow);
            pace = Mathf.Lerp(pace, speed, follow);
            // Both tracks share foot phase while crossfading.
            stride = (stride + dt * pace / Mathf.Lerp(lengths[Walk], lengths[Run], running)) % 1;
            tracks[Idle].SetTime(idleTime);
            tracks[Walk].SetTime(stride * lengths[Walk]);
            tracks[Run].SetTime(stride * lengths[Run]);
            float weight = 0;
            bool refill = false;
            if (action >= 0)
            {
                actionTime += dt;
                if (actionTime >= lengths[action])
                {
                    refill = Reloading;
                    action = -1;
                }
                else
                {
                    tracks[action].SetTime(actionTime);
                    float fade = action == Fire ? .035f : .155f;
                    float mix = Mathf.Min(actionTime / fade, (lengths[action] - actionTime) / (action == Fire ? .18f : .21f));
                    weight = Mathf.SmoothStep(0f, 1f, mix);
                }
            }
            mixer.SetInputWeight(Idle, (1 - weight) * (1 - moving));
            mixer.SetInputWeight(Walk, (1 - weight) * moving * (1 - running));
            mixer.SetInputWeight(Run, (1 - weight) * moving * running);
            for (int i = Inspect; i < Names.Length; i++) mixer.SetInputWeight(i, i == action ? weight : 0f);
            graph.Evaluate(0);
            return refill;
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
    }
}
