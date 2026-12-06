// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace RoboticArmSimulator.Input
{
    public sealed class ArmCommandBuffer : MonoBehaviour
    {
        public Vector3 JointDeltas { get; private set; }
        public float GripperYawCommand { get; private set; }
        public float GripperOpenCloseCommand { get; private set; }
        public bool ReleasePressedThisFrame { get; private set; }
        public bool ResetPressedThisFrame { get; private set; }

        private Vector3 _hardwareDeltas;
        private float _hardwareGripYaw;
        private float _hardwareGripOpenClose;
        private bool _hardwareReleasePending;
        private bool _hardwareResetPending;

        private Vector3 _uiDeltas;
        private float _uiGripYaw;
        private float _uiGripOpenClose;
        private bool _uiReleasePending;
        private bool _uiResetPending;

        private bool _allowHardwareInput = true;
        private bool _allowUiInput = true;

        public void SetSourcesEnabled(bool hardwareEnabled, bool uiEnabled)
        {
            _allowHardwareInput = hardwareEnabled;
            _allowUiInput = uiEnabled;

            if (!hardwareEnabled)
            {
                _hardwareDeltas = Vector3.zero;
                _hardwareGripYaw = 0f;
                _hardwareGripOpenClose = 0f;
                _hardwareReleasePending = false;
                _hardwareResetPending = false;
            }

            if (!uiEnabled)
            {
                _uiDeltas = Vector3.zero;
                _uiGripYaw = 0f;
                _uiGripOpenClose = 0f;
                _uiReleasePending = false;
                _uiResetPending = false;
            }
        }

        public void SetHardwareContinuous(Vector3 deltas, float gripperYaw, float gripperOpenClose)
        {
            if (!_allowHardwareInput) return;
            _hardwareDeltas = new Vector3(
                Mathf.Clamp(deltas.x, -1f, 1f),
                Mathf.Clamp(deltas.y, -1f, 1f),
                Mathf.Clamp(deltas.z, -1f, 1f)
            );
            _hardwareGripYaw = Mathf.Clamp(gripperYaw, -1f, 1f);
            _hardwareGripOpenClose = Mathf.Clamp(gripperOpenClose, -1f, 1f);
        }

        public void QueueHardwareRelease() { if (_allowHardwareInput) _hardwareReleasePending = true; }
        public void QueueHardwareReset() { if (_allowHardwareInput) _hardwareResetPending = true; }

        public void SetUiBase(float v) { if (_allowUiInput) _uiDeltas.x = Mathf.Clamp(v, -1f, 1f); }
        public void SetUiShoulder(float v) { if (_allowUiInput) _uiDeltas.y = Mathf.Clamp(v, -1f, 1f); }
        public void SetUiElbow(float v) { if (_allowUiInput) _uiDeltas.z = Mathf.Clamp(v, -1f, 1f); }
        public void SetUiGripperYaw(float v) { if (_allowUiInput) _uiGripYaw = Mathf.Clamp(v, -1f, 1f); }
        public void SetUiGripOpenClose(float v) { if (_allowUiInput) _uiGripOpenClose = Mathf.Clamp(v, -1f, 1f); }
        public void QueueUiRelease() { if (_allowUiInput) _uiReleasePending = true; }
        public void QueueUiReset() { if (_allowUiInput) _uiResetPending = true; }

        public void ResetUiAxesToZero()
        {
            _uiDeltas = Vector3.zero;
            _uiGripYaw = 0f;
            _uiGripOpenClose = 0f;
        }

        private void LateUpdate()
        {
            Vector3 combinedJoints = _hardwareDeltas + _uiDeltas;
            JointDeltas = new Vector3(
                Mathf.Clamp(combinedJoints.x, -1f, 1f),
                Mathf.Clamp(combinedJoints.y, -1f, 1f),
                Mathf.Clamp(combinedJoints.z, -1f, 1f)
            );

            GripperYawCommand = Mathf.Clamp(_hardwareGripYaw + _uiGripYaw, -1f, 1f);
            GripperOpenCloseCommand = Mathf.Clamp(_hardwareGripOpenClose + _uiGripOpenClose, -1f, 1f);

            ReleasePressedThisFrame = _hardwareReleasePending || _uiReleasePending;
            ResetPressedThisFrame = _hardwareResetPending || _uiResetPending;

            _hardwareReleasePending = false;
            _hardwareResetPending = false;
            _uiReleasePending = false;
            _uiResetPending = false;
        }
    }
}