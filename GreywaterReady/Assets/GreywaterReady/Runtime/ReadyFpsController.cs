using UnityEngine;

namespace Greywater.Ready
{
    [AddComponentMenu("Greywater Ready/FPS Controller")]
    [DisallowMultipleComponent, RequireComponent(typeof(CharacterController))]
    public sealed class ReadyFpsController : MonoBehaviour
    {
        [Header("Camera and hands")]
        public Camera eyes;
        public Transform viewRoot;
        [Range(.1f, 6f)] public float sensitivity = 1.15f;
        [Range(40, 100)] public float fieldOfView = 60;
        public Vector3 handOffset;
        public bool showHud = true;
        [Header("Movement")]
        [Min(.1f)] public float walkSpeed = 4.1f;
        [Min(.1f)] public float sprintSpeed = 6.7f, crouchSpeed = 2.1f;
        [Min(1)] public float acceleration = 32, airAcceleration = 8;
        [Min(1)] public float gravity = 22;
        [Min(.1f)] public float jumpHeight = 1.14f;
        [Min(.8f)] public float standingHeight = 1.82f, crouchHeight = 1.12f;
        [Min(.1f)] public float stanceSpeed = 4.2f;
        public LayerMask ceilingMask = ~0;
        [Header("Slots • number keys or wheel")]
        public Gun[] guns = new Gun[0];
        [Min(0)] public int startSlot;

        public int Slot { get; private set; } = -1;
        public Gun ActiveGun => Slot >= 0 && Slot < guns.Length ? guns[Slot] : null;
        public SlotAmmo Ammo => Slot >= 0 ? counts[Slot] : null;
        public bool IsCrouched => motor && motor.height < standingHeight - .01f;
        public event System.Action<Gun> Fired;

        CharacterController motor;
        SlotAmmo[] counts;
        GameObject[] views;
        Animator animator;
        FieldMotion motion;
        Vector3 velocity;
        float pitch, vertical, groundedAt = -10, jumpAt = -10, landing;
        Vector2 drift;
        bool skipLook;
        readonly Collider[] overhead = new Collider[24];
        static readonly int Walk = Animator.StringToHash("Walking");
        static readonly int Inspect = Animator.StringToHash("Showcase");
        static readonly int Fire = Animator.StringToHash("Fire");
        static readonly int Pace = Animator.StringToHash("Pace");

        void Awake()
        {
            motor = GetComponent<CharacterController>();
            if (!eyes || !viewRoot)
            {
                Debug.LogError("Greywater FPS: assign Eyes and View Root on Player.", this);
                enabled = false;
                return;
            }
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (pipeline && pipeline.GetType().Name.Contains("HDRenderPipeline"))
            {
                var cameraData = pipeline.GetType().Assembly.GetType("UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData");
                if (cameraData != null && !eyes.GetComponent(cameraData))
                    eyes.gameObject.AddComponent(cameraData);
            }
            eyes.nearClipPlane = .015f;
            eyes.fieldOfView = fieldOfView;
            standingHeight = Mathf.Max(standingHeight, 2 * motor.radius + .05f);
            crouchHeight = Mathf.Clamp(crouchHeight, 2 * motor.radius + .02f, standingHeight);
            SetHeight(standingHeight);
            counts = new SlotAmmo[guns.Length];
            views = new GameObject[guns.Length];
            if (!SelectSlot(startSlot)) Cycle(1);
            if (Slot < 0) Debug.LogError("Greywater Ready: no valid slot on Player.", this);
        }

        void OnEnable() { Lock(true); }
        void OnDisable() { Lock(false); }
        void OnApplicationFocus(bool focus) { if (!focus && isActiveAndEnabled) Lock(false); }
        void Lock(bool capture)
        {
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
            skipLook = true;
        }

        public bool SelectSlot(int index)
        {
            if (views == null || index < 0 || index >= guns.Length || index >= views.Length) return false;
            Gun next = guns[index];
            if (!next) return false;
            if (index == Slot) return true;
            if (!views[index])
            {
                GameObject prefab = next.viewPrefab;
                if (!prefab && !string.IsNullOrEmpty(next.modelResource))
                    prefab = Resources.Load<GameObject>(next.modelResource);
                if (!prefab) return false;
                var instance = Instantiate(prefab, viewRoot, false);
                instance.name = "Field";
                if (!next.viewPrefab)
                {
                    var link = instance.AddComponent<FieldMotion>();
                    if (!link.Setup(next))
                    {
                        instance.SetActive(false);
                        Destroy(instance);
                        return false;
                    }
                }
                views[index] = instance;
                counts[index] = new SlotAmmo(next.capacity, next.reserve);
            }
            if (Slot >= 0 && views[Slot]) views[Slot].SetActive(false);
            Slot = index;
            var view = views[index];
            view.SetActive(true);
            animator = view.GetComponent<Animator>();
            motion = view.GetComponent<FieldMotion>();
            if (motion) motion.ResetPose();
            else if (animator && animator.runtimeAnimatorController)
            {
                animator.Rebind();
                animator.Update(0f);
            }
            else animator = null;
            return true;
        }

        void Cycle(int sign)
        {
            for (int step = 1; step <= guns.Length; ++step)
                if (SelectSlot((Slot + sign * step + 2 * guns.Length) % guns.Length)) break;
        }

        void SetHeight(float h)
        {
            motor.height = h;
            motor.center = Vector3.up * (h * .5f);
            eyes.transform.localPosition = Vector3.up * (h - .14f);
        }

        bool CanStand()
        {
            float radius = motor.radius;
            Vector3 feet = transform.position;
            int n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (motor.height - radius),
                feet + Vector3.up * (standingHeight - radius + .015f), radius - .005f,
                overhead, ceilingMask, QueryTriggerInteraction.Ignore);
            if (n == overhead.Length) return false;
            for (int i = 0; i < n; i++)
                if (overhead[i] != motor && !overhead[i].transform.IsChildOf(transform)) return false;
            return true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !motor.enabled) return;
            FpsInput input = FpsInput.Read();
            if (input.escape) Lock(false);
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (input.click) Lock(true);
                input = new FpsInput { slot = -1 };
            }
            if (skipLook) { input.look = Vector2.zero; skipLook = false; }
            Vector2 look = input.look * sensitivity;
            transform.Rotate(0, look.x, 0);
            pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
            eyes.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            eyes.fieldOfView = fieldOfView;

            if (input.slot >= 0) SelectSlot(input.slot);
            else if (input.cycle != 0) Cycle(input.cycle);
            bool ground = motor.isGrounded;
            float now = Time.time;
            if (ground && vertical <= 0f) { groundedAt = now; vertical = -2f; }
            if (input.jump) jumpAt = now;
            bool low = input.crouch || (motor.height < standingHeight && !CanStand());
            float height = Mathf.MoveTowards(motor.height, low ? crouchHeight : standingHeight, stanceSpeed * dt);
            if (!Mathf.Approximately(height, motor.height)) SetHeight(height);
            bool crouching = low || IsCrouched;
            bool fast = input.run && !crouching && input.move.y > 0;
            float speed = crouching ? crouchSpeed : fast ? sprintSpeed : walkSpeed;
            Vector3 desired = transform.TransformDirection(new Vector3(input.move.x, 0, input.move.y)) * speed;
            velocity = Vector3.MoveTowards(velocity, desired, (ground ? acceleration : airAcceleration) * dt);
            if (now - groundedAt <= .095f && now - jumpAt <= .14f && !crouching)
            {
                vertical = Mathf.Sqrt(2 * gravity * jumpHeight);
                groundedAt = jumpAt = -10f;
            }
            float next = Mathf.Max(-48f, vertical - gravity * dt);
            var flags = motor.Move((velocity + Vector3.up * ((vertical + next) * .5f)) * dt);
            vertical = next;
            if ((flags & CollisionFlags.Above) != 0 && vertical > 0) vertical = 0;
            if ((flags & CollisionFlags.Below) != 0 && vertical < 0)
            {
                if (!ground && vertical < -3f) landing = -.012f;
                vertical = -2f;
            }
            if (animator)
            {
                bool moving = motor.isGrounded && input.move.sqrMagnitude > .01f && motor.velocity.sqrMagnitude > .02f;
                float pace = fast ? 1.38f : crouching ? .68f : 1f;
                bool busy;
                if (motion) busy = motion.Inspecting;
                else
                {
                    var state = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
                    busy = state.IsName("Base Layer.GW_Showcase");
                    animator.SetBool(Walk, moving);
                    animator.SetFloat(Pace, pace, .09f, dt);
                }
                if (!busy && input.refill) Ammo.Refill();
                else if (!busy && input.inspect)
                {
                    if (motion) motion.Showcase(); else animator.SetTrigger(Inspect);
                }
                else if (!busy && input.click && Ammo.Spend(now, ActiveGun.cooldown))
                {
                    if (motion) motion.Pulse(); else animator.SetTrigger(Fire);
                    Fired?.Invoke(ActiveGun);
                }
                if (motion) motion.Tick(moving, pace, dt);
            }

            float weight = 1 - Mathf.Exp(-14 * dt);
            drift = Vector2.Lerp(drift, Vector2.ClampMagnitude(look / Mathf.Max(dt, .001f), 260) * -.000017f, weight);
            landing = Mathf.Lerp(landing, 0f, 1f - Mathf.Exp(-10f * dt));
            Vector3 offset = ActiveGun ? ActiveGun.viewOffset : Vector3.zero;
            Vector3 angles = ActiveGun ? ActiveGun.viewAngles : Vector3.zero;
            float lift = Mathf.Clamp(-vertical * .00065f, -.005f, .005f);
            viewRoot.localPosition = handOffset + offset + new Vector3(drift.x, drift.y + landing + (motor.isGrounded ? 0f : lift), 0);
            viewRoot.localRotation = Quaternion.Euler(angles);
        }

        GUIStyle label;
        void OnGUI()
        {
            if (!showHud || !ActiveGun || Ammo == null || Event.current.type != EventType.Repaint) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            float u = Mathf.Clamp(Screen.height / 900f, .8f, 1.6f);
            label.fontSize = Mathf.RoundToInt(15*u);
            Rect rect = new Rect(Screen.width - 253*u, Screen.height - 65*u, 225*u, 37*u);
            var prev = GUI.color;
            GUI.color = new Color(.06f,.09f,.10f,.85f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = new Color(1f,.49f,.2f);
            GUI.DrawTexture(new Rect(rect.x, rect.y, 3*u, rect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            label.normal.textColor = Color.white;
            GUI.Label(rect, $"{Slot+1}   {ActiveGun.displayName}       {Ammo.Current}  /  {Ammo.Reserve}", label);
            GUI.DrawTexture(new Rect(Screen.width*.5f-1.5f*u, Screen.height*.5f-1.5f*u, 3*u, 3*u), Texture2D.whiteTexture);
            GUI.color = prev;
        }
    }
}
