// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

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
        private InputAction _moveGripperYaw;
        private InputAction _gripAxis;
        private InputAction _release;
        private InputAction _reset;

        private void Awake()
        {
            if (actionsAsset == null) return;
            var map = actionsAsset.FindActionMap(actionMapName, throwIfNotFound: false);
            if (map == null) return;

            _moveBase = map.FindAction("MoveBase", throwIfNotFound: false);
            _moveShoulder = map.FindAction("MoveShoulder", throwIfNotFound: false);
            _moveElbow = map.FindAction("MoveElbow", throwIfNotFound: false);
            _moveGripperYaw = map.FindAction("MoveGripperYaw", throwIfNotFound: false);
            _gripAxis = map.FindAction("GripAxis", throwIfNotFound: false);
            _release = map.FindAction("Release", throwIfNotFound: false);
            _reset = map.FindAction("Reset", throwIfNotFound: false);
        }

        private void OnEnable()
        {
            actionsAsset?.Enable();
        }

        private void OnDisable()
        {
            actionsAsset?.Disable();
            commandBuffer?.SetHardwareContinuous(Vector3.zero, 0f, 0f);
        }

        private void Update()
        {
            if (commandBuffer == null) return;

            float baseVal = ApplyDeadzone(_moveBase?.ReadValue<float>() ?? 0f);
            float shoulderVal = ApplyDeadzone(_moveShoulder?.ReadValue<float>() ?? 0f);
            float elbowVal = ApplyDeadzone(_moveElbow?.ReadValue<float>() ?? 0f);
            float gripperYawVal = ApplyDeadzone(_moveGripperYaw?.ReadValue<float>() ?? 0f);
            float gripOpenCloseVal = ApplyDeadzone(_gripAxis?.ReadValue<float>() ?? 0f);

            commandBuffer.SetHardwareContinuous(
                new Vector3(baseVal, shoulderVal, elbowVal),
                gripperYawVal,
                gripOpenCloseVal
            );

            if (_release != null && _release.WasPressedThisFrame())
                commandBuffer.QueueHardwareRelease();

            if (_reset != null && _reset.WasPressedThisFrame())
                commandBuffer.QueueHardwareReset();
        }

        private float ApplyDeadzone(float value)
        {
            return Mathf.Abs(value) < stickDeadzone ? 0f : value;
        }
    }
}