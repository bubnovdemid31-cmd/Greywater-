using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Greywater.FPS.Editor
{
    internal static class TestRoom
    {
        public static void Open(GameObject prefab, string folder)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            player.transform.position = new Vector3(0,.035f,-6);
            var sun = new GameObject("Afternoon").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.transform.rotation = Quaternion.Euler(48, -32, 0);
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.63f,.68f,.72f);
            var eyes = player.GetComponentInChildren<Camera>();
            eyes.clearFlags = CameraClearFlags.SolidColor;
            eyes.backgroundColor = new Color(.35f,.48f,.56f);
            var group = new GameObject("Movement test").transform;
            var ground = Paint(folder, "Asphalt", new Color(.18f,.24f,.27f));
            var block = Paint(folder, "Concrete", new Color(.46f,.55f,.52f));
            var accent = Paint(folder, "Tangerine", new Color(.95f,.38f,.085f));
            var line = Paint(folder, "Chalk", new Color(.83f,.83f,.69f));
            void Box(string id, Material mat, float x,float y,float z,float w,float h,float d,bool solid=true)
            {
                var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                obj.name = id;
                obj.transform.SetParent(group, false);
                obj.transform.localPosition = new Vector3(x,y,z);
                obj.transform.localScale = new Vector3(w,h,d);
                obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
                if (!solid) UnityEngine.Object.DestroyImmediate(obj.GetComponent<BoxCollider>());
            }
            Box("Floor",ground,0,-.15f,0,20,.3f,24);
            foreach (int side in new[] {-1,1})
            {
                Box("Boundary",block,side*10,1,0,.25f,2,24);
                Box("Boundary",block,0,1,side*12,20,2,.25f);
                Box("Tunnel wall",block,-3+side*1.35f,.65f,1,.28f,1.3f,4);
                Box("Lane",line,side*1.12f,.002f,0,.045f,.004f,22,false);
            }
            Box("Low clearance",block,-3,1.56f,1,3,.52f,4);
            Box("Low header",accent,-3,1.47f,-1.02f,3,.22f,.04f,false);
            for (int i=0; i<3; i++)
            {
                float height = .55f + i*.35f;
                Box("Jump "+i,block,3,height*.5f, i*3,2,height,2);
                Box("Edge",accent,3,height-.07f,i*3-1.01f,2,.12f,.02f,false);
            }
            for (int i=0; i<10; i++) Box("Mark",line,0,.002f,-9+i*2,.09f,.004f,.7f,false);
            for (int i=0; i<5; i++) Box("Step",block,-5,.1f*(i+1),6+i*.6f,3,.2f*(i+1),.6f);
            Box("Landing",block,-5,.5f,9.7f,3,1,2);
            if (!EditorSceneManager.SaveScene(scene, folder + "/Demo.unity"))
                throw new System.InvalidOperationException("Could not save demo.");
            Selection.activeGameObject = player;
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.FrameSelected();
        }

        static Material Paint(string folder, string id, Color color)
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            var shader = Shader.Find(!pipeline ? "Standard" :
                pipeline.GetType().Name.Contains("HDRenderPipeline") ? "HDRP/Lit" : "Universal Render Pipeline/Lit");
            var mat = new Material(shader);
            mat.SetColor(mat.HasProperty("_BaseColor") ? "_BaseColor" : "_Color", color);
            mat.SetFloat(mat.HasProperty("_Smoothness") ? "_Smoothness" : "_Glossiness", .15f);
            AssetDatabase.CreateAsset(mat, folder + "/" + id + ".mat");
            return mat;
        }
    }
}
