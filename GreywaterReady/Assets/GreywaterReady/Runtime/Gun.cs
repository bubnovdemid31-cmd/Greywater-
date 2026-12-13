using UnityEngine;

namespace Greywater.Ready
{
    // Configuration assets are never mutated at runtime.
    [CreateAssetMenu(fileName = "Gun", menuName = "Greywater Ready/Gun")]
    public sealed class Gun : ScriptableObject
    {
        public string displayName = "GW-07";
        [Tooltip("Complete first-person prefab with its own gloves and root Animator.")]
        public GameObject viewPrefab;
        [Tooltip("Used when the custom prefab above is empty.")]
        public string modelResource = "GreywaterReady/Field";
        public Color tint = Color.white;
        [Min(1)] public int capacity = 12;
        [Min(0)] public int reserve = 48;
        [Min(0)] public int damage = 20;
        [Min(.05f)] public float cooldown = .24f;
        public Vector3 viewOffset;
        public Vector3 viewAngles;
    }

    // One instance per slot, including when two slots use the same asset.
    public sealed class SlotAmmo
    {
        public int Current { get; private set; }
        public int Reserve { get; private set; }
        public readonly int Capacity;
        float readyAt;
        public SlotAmmo(int capacity, int reserve)
        {
            Current = Capacity = System.Math.Max(1, capacity);
            Reserve = System.Math.Max(0, reserve);
        }
        public bool Spend(float now, float delay)
        {
            if (Current == 0 || now < readyAt) return false;
            Current--;
            readyAt = now + System.Math.Max(.05f, delay);
            return true;
        }
        public void Refill()
        {
            int amount = System.Math.Min(Reserve, Capacity - Current);
            Current += amount;
            Reserve -= amount;
        }
    }
}
