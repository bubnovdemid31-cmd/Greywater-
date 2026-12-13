using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Greywater.Demo.Editor
{
    // One source asset per take. Imported clips are standard non-legacy Unity clips.
    [ScriptedImporter(1, "gwanim")]
    public sealed class GreywaterMotionImporter : ScriptedImporter
    {
        static readonly string[] Properties = {
            "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z",
            "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w",
            "m_LocalScale.x", "m_LocalScale.y", "m_LocalScale.z"
        };

        public override void OnImportAsset(AssetImportContext ctx)
        {
            using var reader = new BinaryReader(File.OpenRead(ctx.assetPath));
            if (reader.ReadUInt32() != 0x31415747) throw new InvalidDataException("Invalid Greywater animation");
            int fps = reader.ReadUInt16(), frames = reader.ReadUInt16(), nodes = reader.ReadUInt16();
            if (fps == 0 || frames < 2 || nodes > 256) throw new InvalidDataException("Invalid take header");
            var bindings = new List<EditorCurveBinding>();
            var curves = new List<AnimationCurve>();
            for (int n = 0; n < nodes; n++)
            {
                string path = reader.ReadString();
                int mask = reader.ReadUInt16();
                for (int c = 0; c < Properties.Length; c++)
                {
                    if ((mask & (1 << c)) == 0) continue;
                    var keys = new Keyframe[frames];
                    for (int j = 0; j < frames; j++) keys[j] = new Keyframe((float)j / fps, reader.ReadSingle());
                    // Sampled extrema stay exact, especially the flash scale and the return to idle.
                    for (int j = 1; j < frames - 1; j++)
                    {
                        float a = keys[j].value - keys[j-1].value, b = keys[j+1].value - keys[j].value;
                        float slope = a*b > 0 ? (2*a*b / (a+b)) * fps : 0;
                        keys[j].inTangent = slope;
                        keys[j].outTangent = slope;
                    }
                    bindings.Add(EditorCurveBinding.FloatCurve(path, typeof(Transform), Properties[c]));
                    curves.Add(new AnimationCurve(keys));
                }
            }
            if (reader.BaseStream.Position != reader.BaseStream.Length)
                throw new InvalidDataException("Unexpected end of take");
            var clip = new AnimationClip { name = Path.GetFileNameWithoutExtension(ctx.assetPath), frameRate = fps, legacy = false };
            AnimationUtility.SetEditorCurves(clip, bindings.ToArray(), curves.ToArray());
            clip.EnsureQuaternionContinuity();
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = clip.name == "GW_Walk" || clip.name == "GW_Run" || clip.name == "GW_Idle";
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            ctx.AddObjectToAsset("motion", clip);
            ctx.SetMainObject(clip);
        }
    }
}
