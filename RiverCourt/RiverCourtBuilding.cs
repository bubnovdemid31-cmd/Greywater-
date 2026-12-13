using UnityEngine;

namespace GreyWater.Architecture
{
    /// <summary>Sets the storey count of the closed River Court exterior.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class RiverCourtBuilding : MonoBehaviour
    {
        public const int MaxFloors = 16;
        public const float StoreyHeight = 3f;
        const float Foundation = .60f;
        const float Bottom = -.38f;
        const float Parapet = .545f;

        [SerializeField, Range(1, MaxFloors)]
        [Tooltip("Число этажей вместе с первым этажом и подъездом.")]
        int floors = 5;

        [SerializeField, HideInInspector] GameObject[] upperLevels = null;
        [SerializeField, HideInInspector] Transform roof = null;
        [SerializeField, HideInInspector] BoxCollider shell = null;
        [System.NonSerialized] int applied;

        /// <summary>Includes the ground floor. Assign on the Unity main thread.</summary>
        public int Floors
        {
            get => floors;
            set
            {
                floors = Mathf.Clamp(value, 1, MaxFloors);
                Apply();
            }
        }

        public float RoofBase => Foundation + StoreyHeight * floors;

        void OnEnable() { applied = 0; }
        void Start() { Apply(); }

#if UNITY_EDITOR
        // OnValidate can run during asset loading. Touch objects only on the main thread.
        void OnValidate()
        {
            floors = Mathf.Clamp(floors, 1, MaxFloors);
            applied = 0;
        }
        void Update()
        {
            if (applied != floors && !UnityEditor.EditorUtility.IsPersistent(this)) Apply();
        }
#endif

        [ContextMenu("Refresh exterior")]
        public void Apply()
        {
            floors = Mathf.Clamp(floors, 1, MaxFloors);
            if (!roof || !shell || upperLevels == null || upperLevels.Length != MaxFloors - 1)
            {
                applied = floors;
                Debug.LogError("Use the complete RiverCourt prefab. Missing building modules.", this);
                return;
            }

            for (int i = 0; i < upperLevels.Length; i++)
            {
                GameObject level = upperLevels[i];
                if (!level) continue;
                bool visible = i + 1 < floors;
                if (level.activeSelf != visible) level.SetActive(visible);
            }

            Vector3 p = roof.localPosition;
            p.y = RoofBase;
            if (roof.localPosition != p) roof.localPosition = p;
            float top = RoofBase + Parapet;
            var size = new Vector3(21f, top - Bottom, 10.8f);
            var centre = new Vector3(0, (top + Bottom) * .5f, 0);
            if (shell.size != size) shell.size = size;
            if (shell.center != centre) shell.center = centre;
            applied = floors;
        }
    }
}
