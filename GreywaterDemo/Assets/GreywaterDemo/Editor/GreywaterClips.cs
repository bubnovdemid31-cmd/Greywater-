using System;
using UnityEditor;
using UnityEngine;

namespace Greywater.Demo.Editor
{
    // Optional copies for the Animation window. The packaged player still uses the original takes.
    public static class GreywaterClips
    {
        [MenuItem("Tools/Greywater Demo/Export editable clips")]
        public static void Export()
        {
            var names = new[] { "GW_Idle", "GW_Walk", "GW_Run", "GW_Showcase", "GW_Fire", "GW_Reload" };
            var clips = new AnimationClip[names.Length];
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i] = Resources.Load<AnimationClip>("GreywaterDemo/" + names[i]);
                if (!clips[i] || clips[i].length <= 0)
                    throw new InvalidOperationException("Greywater Demo • Missing clip " + names[i]);
            }
            var directory = AssetDatabase.GenerateUniqueAssetPath("Assets/GreywaterEditableClips");
            var folder = AssetDatabase.CreateFolder("Assets", System.IO.Path.GetFileName(directory));
            directory = AssetDatabase.GUIDToAssetPath(folder);
            if (string.IsNullOrEmpty(directory)) throw new InvalidOperationException("Unable to create the clip folder");
            for (int i = 0; i < clips.Length; i++)
            {
                var clip = UnityEngine.Object.Instantiate(clips[i]);
                clip.name = names[i];
                clip.hideFlags = HideFlags.None;
                AssetDatabase.CreateAsset(clip, directory + "/" + names[i] + ".anim");
            }
            AssetDatabase.SaveAssets();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<DefaultAsset>(directory);
            EditorGUIUtility.PingObject(Selection.activeObject);
        }
    }
}
