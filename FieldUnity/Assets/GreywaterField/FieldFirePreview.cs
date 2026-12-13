using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Greywater
{
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class FieldFirePreview : MonoBehaviour
    {
        [Tooltip("Turn off to drive Fire exclusively from your own input code.")]
        public bool previewOnLeftClick = true;

        static readonly int FireId = Animator.StringToHash("Fire");
        Animator field;

        void Awake() { field = GetComponent<Animator>(); }

        void Update()
        {
            if (!previewOnLeftClick) return;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) PlayFire();
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButtonDown(0)) PlayFire();
#endif
        }

        public void PlayFire()
        {
            if (!field || !field.isActiveAndEnabled || !field.runtimeAnimatorController) return;
            var state = field.IsInTransition(0)
                ? field.GetNextAnimatorStateInfo(0) : field.GetCurrentAnimatorStateInfo(0);
            if (state.IsName("Base Layer.GW_Showcase")) return;
            if (state.IsName("Base Layer.GW_Fire") && state.normalizedTime < .45f) return;
            field.SetTrigger(FireId);
        }

        void OnDisable()
        {
            if (field && field.isActiveAndEnabled && field.runtimeAnimatorController)
                field.ResetTrigger(FireId);
        }
    }
}
