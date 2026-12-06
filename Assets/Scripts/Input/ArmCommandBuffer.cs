using UnityEngine;

namespace RoboticArmSimulator.Input
{
    public sealed class ArmCommandBuffer : MonoBehaviour
    {
        public Vector3 JointDeltas { get; private set; }
        public float GripperCommand { get; private set; }
        public bool GrabTogglePressedThisFrame { get; private set; }
        public bool ResetPressedThisFrame { get; private set; }

        private Vector3 _hardwareDeltas;
        private float _hardwareGrip;
        private bool _hardwareGrabPending;
        private bool _hardwareResetPending;

        private Vector3 _uiDeltas;
        private float _uiGrip;
        private bool _uiGrabPending;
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
                _hardwareGrip = 0f;
                _hardwareGrabPending = false;
                _hardwareResetPending = false;
            }

            if (!uiEnabled)
            {
                _uiDeltas = Vector3.zero;
                _uiGrip = 0f;
                _uiGrabPending = false;
                _uiResetPending = false;
            }
        }

        public void SetHardwareContinuous(Vector3 deltas, float grip)
        {
            if (!_allowHardwareInput) return;
            _hardwareDeltas = deltas;
            _hardwareGrip = Mathf.Clamp(grip, -1f, 1f);
        }

        public void QueueHardwareGrab() { if (_allowHardwareInput) _hardwareGrabPending = true; }
        public void QueueHardwareReset() { if (_allowHardwareInput) _hardwareResetPending = true; }

        public void SetUiBase(float v) { if (_allowUiInput) _uiDeltas.x = Mathf.Clamp(v, -1f, 1f); }
        public void SetUiShoulder(float v) { if (_allowUiInput) _uiDeltas.y = Mathf.Clamp(v, -1f, 1f); }
        public void SetUiElbow(float v) { if (_allowUiInput) _uiDeltas.z = Mathf.Clamp(v, -1f, 1f); }
        public void SetUiGrip(float v) { if (_allowUiInput) _uiGrip = Mathf.Clamp(v, -1f, 1f); }
        public void QueueUiGrab() { if (_allowUiInput) _uiGrabPending = true; }
        public void QueueUiReset() { if (_allowUiInput) _uiResetPending = true; }

        public void ResetUiAxesToZero()
        {
            _uiDeltas = Vector3.zero;
            _uiGrip = 0f;
        }

        private void LateUpdate()
        {
            JointDeltas = Vector3.ClampMagnitude(_hardwareDeltas + _uiDeltas, 1f);
            GripperCommand = Mathf.Clamp(_hardwareGrip + _uiGrip, -1f, 1f);

            GrabTogglePressedThisFrame = _hardwareGrabPending || _uiGrabPending;
            ResetPressedThisFrame = _hardwareResetPending || _uiResetPending;

            _hardwareGrabPending = false;
            _hardwareResetPending = false;
            _uiGrabPending = false;
            _uiResetPending = false;
        }
    }
}