using System;
using UnityEngine;

namespace RoboticArmSimulator.Input
{
    public enum ControlMode
    {
        UiPanel = 0,
        KeyboardMouse = 1,
        XboxGamepad = 2
    }

    public sealed class ControlModeSwitcher : MonoBehaviour
    {
        [SerializeField] private ControlMode initialMode = ControlMode.KeyboardMouse;
        [SerializeField] private ArmCommandBuffer commandBuffer;

        public event Action<ControlMode> OnModeChanged;
        public ControlMode CurrentMode { get; private set; }

        private void Start()
        {
            SetMode(initialMode);
        }

        public void SetMode(ControlMode mode)
        {
            CurrentMode = mode;

            if (commandBuffer != null)
            {
                switch (mode)
                {
                    case ControlMode.UiPanel:
                        commandBuffer.SetSourcesEnabled(hardwareEnabled: false, uiEnabled: true);
                        break;
                    case ControlMode.KeyboardMouse:
                    case ControlMode.XboxGamepad:
                        commandBuffer.ResetUiAxesToZero();
                        commandBuffer.SetSourcesEnabled(hardwareEnabled: true, uiEnabled: false);
                        break;
                }
            }

            OnModeChanged?.Invoke(CurrentMode);
        }
    }
}