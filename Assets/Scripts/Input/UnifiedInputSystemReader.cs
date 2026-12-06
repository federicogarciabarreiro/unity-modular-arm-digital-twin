using UnityEngine;
using UnityEngine.InputSystem;

namespace RoboticArmSimulator.Input
{
    public sealed class UnifiedInputSystemReader : MonoBehaviour
    {
        [SerializeField] private ArmCommandBuffer commandBuffer;
        [SerializeField] private InputActionAsset actionsAsset;
        [SerializeField] private string actionMapName = "Arm";
        [SerializeField] private float stickDeadzone = 0.15f;

        private InputAction _moveBase;
        private InputAction _moveShoulder;
        private InputAction _moveElbow;
        private InputAction _gripAxis;
        private InputAction _grabToggle;
        private InputAction _reset;

        private void Awake()
        {
            if (actionsAsset == null) return;
            var map = actionsAsset.FindActionMap(actionMapName, throwIfNotFound: false);
            if (map == null) return;

            _moveBase = map.FindAction("MoveBase", throwIfNotFound: false);
            _moveShoulder = map.FindAction("MoveShoulder", throwIfNotFound: false);
            _moveElbow = map.FindAction("MoveElbow", throwIfNotFound: false);
            _gripAxis = map.FindAction("GripAxis", throwIfNotFound: false);
            _grabToggle = map.FindAction("GrabToggle", throwIfNotFound: false);
            _reset = map.FindAction("Reset", throwIfNotFound: false);
        }

        private void OnEnable()
        {
            actionsAsset?.Enable();
        }

        private void OnDisable()
        {
            actionsAsset?.Disable();
        }

        private void Update()
        {
            if (commandBuffer == null) return;

            float baseVal = ApplyDeadzone(_moveBase?.ReadValue<float>() ?? 0f);
            float shoulderVal = ApplyDeadzone(_moveShoulder?.ReadValue<float>() ?? 0f);
            float elbowVal = ApplyDeadzone(_moveElbow?.ReadValue<float>() ?? 0f);
            float gripVal = _gripAxis?.ReadValue<float>() ?? 0f;

            commandBuffer.SetHardwareContinuous(new Vector3(baseVal, shoulderVal, elbowVal), gripVal);

            if (_grabToggle != null && _grabToggle.WasPressedThisFrame())
                commandBuffer.QueueHardwareGrab();

            if (_reset != null && _reset.WasPressedThisFrame())
                commandBuffer.QueueHardwareReset();
        }

        private float ApplyDeadzone(float value)
        {
            return Mathf.Abs(value) < stickDeadzone ? 0f : value;
        }
    }
}