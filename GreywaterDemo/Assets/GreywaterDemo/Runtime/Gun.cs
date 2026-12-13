using UnityEngine;

namespace Greywater.Demo
{
    // Configuration assets are never mutated at runtime.
    [CreateAssetMenu(fileName = "Gun", menuName = "Greywater Demo/Gun")]
    public sealed class Gun : ScriptableObject
    {
        public string displayName = "GW-07";
        [Tooltip("Leave empty to use the Field rig inside Player. Other prefabs need a FieldMotion component.")]
        public FieldMotion viewPrefab;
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
