using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace Greywater.FPS.Editor
{
    internal static class BuildFps
    {
        const string Dir = "Assets/GreywaterFPS/Art/";
        const string Model = Dir + "Field.fbx";
        static readonly string[] Names = { "GW_Idle", "GW_Walk", "GW_Showcase", "GW_Fire" };

        const string Base = "Assets/GreywaterFPS";
        [MenuItem("Tools/Greywater FPS/Create Demo")]
        static void Demo()
        {
            if (Application.isPlaying) { Debug.LogWarning("Exit Play Mode first."); return; }
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string folder = NewFolder();
            var player = Build(folder);
            TestRoom.Open(player, folder);
        }

        [MenuItem("Tools/Greywater FPS/Build Player Prefab")]
        static void BuildOnly()
        {
            if (Application.isPlaying) { Debug.LogWarning("Exit Play Mode first."); return; }
            var player = Build(NewFolder());
            Selection.activeObject = player;
            EditorGUIUtility.PingObject(player);
        }

        static string NewFolder()
        {
            string guid = AssetDatabase.CreateFolder(Base, "Generated");
            if (string.IsNullOrEmpty(guid)) throw new InvalidOperationException("Cannot create output folder.");
            return AssetDatabase.GUIDToAssetPath(guid);
        }

        static GameObject Build(string folder)
        {
            var importer = AssetImporter.GetAtPath(Model) as ModelImporter;
            if (importer == null) throw new InvalidOperationException("Missing " + Model);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.optimizeGameObjects = false;
            importer.importAnimation = true;
            importer.preserveHierarchy = true;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.SaveAndReimport();
            importer = (ModelImporter)AssetImporter.GetAtPath(Model);
            var takes = importer.defaultClipAnimations;
            foreach (var t in takes)
            {
                string key = Names.FirstOrDefault(n => t.name.EndsWith(n) || (t.takeName ?? "").EndsWith(n));
                if (key == null) continue;
                t.name = key;
                t.loopTime = key == "GW_Idle" || key == "GW_Walk";
            }
            importer.clipAnimations = takes;
            importer.SaveAndReimport();

            var clips = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().ToArray();
            var motions = Names.Select(n => clips.FirstOrDefault(c => !c.name.StartsWith("__preview__") && c.name.EndsWith(n))).ToArray();
            if (motions.Any(c => c == null))
                throw new InvalidOperationException("Expected GW_Idle, GW_Walk, GW_Fire and GW_Showcase in " + Model);
            var normal = (TextureImporter)AssetImporter.GetAtPath(Dir + "GW07_Normal.png");
            normal.textureType = TextureImporterType.NormalMap;
            normal.convertToNormalmap = false;
            normal.SaveAndReimport();
            var arms = Surface(folder, "Field", false);
            var prop = Surface(folder, "GW07_BaseColor", true);

            var amber = Pulse(folder, "PulseAmber", new Color(1f, .52f, .09f, 1f));
            var core = Pulse(folder, "PulseCore", new Color(1f, .97f, .77f, 1f));
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Field.controller");
            ctrl.AddParameter("Pace", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Walking", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Showcase", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Fire", AnimatorControllerParameterType.Trigger);
            var sm = ctrl.layers[0].stateMachine;
            var idle = sm.AddState(Names[0], new Vector3(270, 50, 0));
            var walk = sm.AddState(Names[1], new Vector3(550, 50, 0));
            var show = sm.AddState(Names[2], new Vector3(400, 200, 0));
            idle.motion = motions[0]; walk.motion = motions[1]; show.motion = motions[2];
            walk.speedParameter = "Pace";
            walk.speedParameterActive = true;
            sm.defaultState = idle;
            var fire = sm.AddState(Names[3], new Vector3(410, -100, 0));
            fire.motion = motions[3];
            foreach (var source in new[] { idle, walk, fire })
            {
                var enter = source.AddTransition(fire);
                enter.hasExitTime = false;
                enter.hasFixedDuration = true;
                enter.duration = .025f;
                enter.canTransitionToSelf = true;
                enter.AddCondition(AnimatorConditionMode.If, 0, "Fire");
            }
            foreach (var target in new[] { idle, walk })
            {
                var exit = fire.AddTransition(target);
                exit.hasExitTime = true;
                exit.exitTime = .8f;
                exit.hasFixedDuration = true;
                exit.duration = .08f;
                exit.AddCondition(target == walk ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, "Walking");
            }
            Connect(idle, show, "Showcase", true);
            Connect(walk, show, "Showcase", true);
            Connect(idle, walk, "Walking", true);
            Connect(walk, idle, "Walking", false);
            Connect(show, walk, "Walking", true, true);
            Connect(show, idle, "Walking", false, true);
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();

            GameObject field, frost;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            var instance = UnityEngine.Object.Instantiate(model);
            try
            {

                instance.name = "Field";
                var animator = instance.GetComponent<Animator>() ?? instance.AddComponent<Animator>();
                animator.applyRootMotion = false;

                animator.runtimeAnimatorController = ctrl;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                foreach (var rend in instance.GetComponentsInChildren<Renderer>(true))
                {
                    rend.sharedMaterial = rend.name == "Gloves" ? arms :
                        rend.name == "PulseAmber" ? amber :
                        rend.name == "PulseCore" ? core : prop;
                    if (rend is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
                    rend.shadowCastingMode = ShadowCastingMode.Off;
                    rend.receiveShadows = false;
                }
                var socket = instance.GetComponentsInChildren<Transform>(true).Single(t => t.name == "GW07_Socket");
                if (!socket.Find("GW-07/Magazine")) throw new InvalidOperationException("Missing GW-07 hierarchy");
                motions[0].SampleAnimation(instance, 0);
                if (socket.position.z < instance.transform.position.z)
                    instance.transform.localRotation = Quaternion.Euler(0, 180, 0) * instance.transform.localRotation;
                // The authored pose sits in the lower right at vertical FOV 60.
                if (socket.position.z < .06f || socket.position.z > 1f)
                    Debug.LogWarning("Check Field import scale and Generic avatar. Socket " + socket.position);
                field = PrefabUtility.SaveAsPrefabAsset(instance, folder + "/Field.prefab");
                var blue = new Material(prop);
                string tint = blue.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
                blue.SetColor(tint, new Color(.36f,.74f,1f));
                AssetDatabase.CreateAsset(blue, folder + "/Glacier.mat");
                foreach (var rend in instance.GetComponentsInChildren<Renderer>(true))
                    if (rend.sharedMaterial == prop) rend.sharedMaterial = blue;
                frost = PrefabUtility.SaveAsPrefabAsset(instance, folder + "/FieldGlacier.prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
            if (!field || !frost) throw new InvalidOperationException("Field prefab creation failed.");
            var gunA = MakeGun(folder, "GW-07", field, 12, 48, 20, .24f);
            var gunB = MakeGun(folder, "Glacier", frost, 8, 24, 30, .36f);
            var root = new GameObject("Greywater Player");
            try
            {
                var motor = root.AddComponent<CharacterController>();
                motor.radius = .34f;
                motor.height = 1.82f;
                motor.center = new Vector3(0, .91f, 0);
                motor.stepOffset = .3f;
                motor.slopeLimit = 48;
                motor.skinWidth = .035f;
                motor.minMoveDistance = 0;
                var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
                cam.tag = "MainCamera";
                cam.transform.SetParent(root.transform, false);
                cam.transform.localPosition = Vector3.up * 1.68f;
                cam.nearClipPlane = .015f;
                cam.farClipPlane = 1000;
                cam.fieldOfView = 60;
                cam.useOcclusionCulling = false;
                var socket = new GameObject("ViewRoot").transform;
                socket.SetParent(cam.transform, false);
                // Uniform scale keeps screen framing but reduces wall intersections.
                socket.localScale = Vector3.one * .59f;
                var fps = root.AddComponent<FpsController>();
                fps.eyes = cam;
                fps.viewRoot = socket;
                fps.guns = new[] { gunA, gunB };
                var preview = (GameObject)PrefabUtility.InstantiatePrefab(field);
                preview.transform.SetParent(socket, false);
                fps.initialView = preview;
                fps.initialGun = gunA;
                var result = PrefabUtility.SaveAsPrefabAsset(root, folder + "/Player.prefab");
                if (!result) throw new InvalidOperationException("Player prefab creation failed.");
                AssetDatabase.SaveAssets();
                Debug.Log("Greywater FPS • " + folder + "/Player.prefab", result);
                return result;
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static Gun MakeGun(string folder, string id, GameObject view, int capacity, int reserve, int damage, float delay)
        {
            var asset = ScriptableObject.CreateInstance<Gun>();
            asset.displayName = id;
            asset.viewPrefab = view;
            asset.capacity = capacity;
            asset.reserve = reserve;
            asset.damage = damage;
            asset.cooldown = delay;
            AssetDatabase.CreateAsset(asset, folder + "/" + id + ".asset");
            return asset;
        }

        static void Connect(AnimatorState from, AnimatorState to, string parameter, bool positive, bool finish = false)
        {
            var link = from.AddTransition(to);
            link.hasExitTime = finish;
            link.exitTime = 0.94f;
            link.hasFixedDuration = true;
            link.duration = 0.18f;
            link.AddCondition(positive ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, parameter);
        }

        static Material Pulse(string folder, string id, Color color)
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            string shaderName = pipeline == null ? "Unlit/Color" :
                pipeline.GetType().Name.Contains("HDRenderPipeline") ? "HDRP/Unlit" : "Universal Render Pipeline/Unlit";
            var shader = Shader.Find(shaderName);
            if (!shader) throw new InvalidOperationException("Shader missing: " + shaderName);
            var mat = new Material(shader);
            string slot = mat.HasProperty("_UnlitColor") ? "_UnlitColor" :
                mat.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
            mat.SetColor(slot, color);
            AssetDatabase.CreateAsset(mat, folder + "/" + id + ".mat");
            return mat;
        }

        static Material Surface(string folder, string id, bool bump)
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            string shaderName = pipeline == null ? "Standard" :
                pipeline.GetType().Name.Contains("HDRenderPipeline") ? "HDRP/Lit" : "Universal Render Pipeline/Lit";
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("Shader missing: " + shaderName);
            var mat = new Material(shader);
            string baseSlot = mat.HasProperty("_BaseColorMap") ? "_BaseColorMap" : mat.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            mat.SetTexture(baseSlot, AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + id + ".png"));
            if (bump)
            {
                mat.SetTexture(mat.HasProperty("_BumpMap") ? "_BumpMap" : "_NormalMap",
                    AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "GW07_Normal.png"));
                mat.EnableKeyword("_NORMALMAP");
                if (shaderName == "HDRP/Lit") mat.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
            }
            mat.SetFloat(mat.HasProperty("_Smoothness") ? "_Smoothness" : "_Glossiness", bump ? .34f : .12f);
            AssetDatabase.CreateAsset(mat, folder + "/" + id + ".mat");
            return mat;
        }
    }
}
