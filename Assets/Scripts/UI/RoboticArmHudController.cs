using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using RoboticArmSimulator.Core;
using RoboticArmSimulator.Input;

namespace RoboticArmSimulator.UI
{
    public sealed class RoboticArmHudController : MonoBehaviour
    {
        [Header("Simulation & Input References")]
        [SerializeField] private ControlModeSwitcher modeSwitcher;
        [SerializeField] private ArmCommandBuffer commandBuffer;
        [SerializeField] private RoboticArmController armController;

        [Header("Mode Buttons")]
        [SerializeField] private Button uiModeButton;
        [SerializeField] private Button keyboardMouseModeButton;
        [SerializeField] private Button xboxModeButton;
        [SerializeField] private TMP_Text activeModeLabel;
        [SerializeField] private TMP_Text xboxStatusLabel;

        [Header("UI Controls Panel")]
        [SerializeField] private GameObject uiButtonsContainer;
        [SerializeField] private Button releaseButton;
        [SerializeField] private Button resetButton;

        [Header("Procedure & Telemetry")]
        [SerializeField] private TMP_Text stepStatusLabel;
        [SerializeField] private TMP_Text controlsHintLabel;
        [SerializeField] private TMP_Text fpsLabel;
        [SerializeField] private float fpsUpdateInterval = 0.25f;

        private float _fpsTimer;
        private int _frameCount;
        private string _lastStatusText;

        private void Awake()
        {
            if (uiModeButton != null)
                uiModeButton.onClick.AddListener(() => modeSwitcher?.SetMode(ControlMode.UiPanel));

            if (keyboardMouseModeButton != null)
                keyboardMouseModeButton.onClick.AddListener(() => modeSwitcher?.SetMode(ControlMode.KeyboardMouse));

            if (xboxModeButton != null)
                xboxModeButton.onClick.AddListener(() => modeSwitcher?.SetMode(ControlMode.XboxGamepad));

            if (releaseButton != null && commandBuffer != null)
                releaseButton.onClick.AddListener(commandBuffer.QueueUiRelease);

            if (resetButton != null && commandBuffer != null)
                resetButton.onClick.AddListener(commandBuffer.QueueUiReset);
        }

        private void OnEnable()
        {
            if (modeSwitcher != null)
                modeSwitcher.OnModeChanged += HandleModeChanged;

            if (armController != null)
                armController.OnProcedureUpdated += HandleProcedureUpdated;

            RefreshAllUi();
        }

        private void OnDisable()
        {
            if (modeSwitcher != null)
                modeSwitcher.OnModeChanged -= HandleModeChanged;

            if (armController != null)
                armController.OnProcedureUpdated -= HandleProcedureUpdated;
        }

        private void Update()
        {
            UpdateFpsCounter(Time.unscaledDeltaTime);
            RefreshXboxConnectionLabel();
        }

        private void HandleModeChanged(ControlMode mode)
        {
            commandBuffer?.ResetUiAxesToZero();
            RefreshModeVisuals(mode);
        }

        private void HandleProcedureUpdated(ProcedureStep step, string message)
        {
            if (stepStatusLabel != null && message != _lastStatusText)
            {
                _lastStatusText = message;
                stepStatusLabel.text = message;
            }
        }

        private void RefreshAllUi()
        {
            if (modeSwitcher != null)
                RefreshModeVisuals(modeSwitcher.CurrentMode);

            if (armController != null)
                HandleProcedureUpdated(armController.CurrentStep, armController.StatusMessage);

            RefreshXboxConnectionLabel();
        }

        private void RefreshModeVisuals(ControlMode mode)
        {
            if (uiButtonsContainer != null)
                uiButtonsContainer.SetActive(mode == ControlMode.UiPanel);

            if (activeModeLabel != null)
            {
                activeModeLabel.text = mode switch
                {
                    ControlMode.UiPanel => "Modo: Interfaz (UI)",
                    ControlMode.KeyboardMouse => "Modo: Teclado + Ratón",
                    ControlMode.XboxGamepad => "Modo: Mando Xbox",
                    _ => "Modo: Desconocido"
                };
            }

            if (controlsHintLabel != null)
            {
                controlsHintLabel.text = mode switch
                {
                    ControlMode.UiPanel => "Mantén botones - / + para mover ejes/pinza; toca ambos dedos en la pieza para agarrar; usa Release para soltar.",
                    ControlMode.KeyboardMouse => "A/D: Base | W/S: Hombro | Q/E: Codo | Z/X: Giro Pinza | C/V: Dedos | F: Release | R: Reset",
                    ControlMode.XboxGamepad => "Stick Izq: Base/Hombro | Stick Der Y: Codo | D-Pad Izq/Der: Giro Pinza | RT/LT: Dedos | B/X: Release | Start: Reset",
                    _ => string.Empty
                };
            }
        }

        private void RefreshXboxConnectionLabel()
        {
            if (xboxStatusLabel == null) return;
            bool connected = Gamepad.current != null;
            xboxStatusLabel.text = connected ? "Xbox: Conectado" : "Xbox: No detectado";
        }

        private void UpdateFpsCounter(float unscaledDt)
        {
            if (fpsLabel == null) return;

            _frameCount++;
            _fpsTimer += unscaledDt;

            if (_fpsTimer >= fpsUpdateInterval)
            {
                int fps = Mathf.RoundToInt(_frameCount / _fpsTimer);
                fpsLabel.text = $"FPS: {fps}";
                _frameCount = 0;
                _fpsTimer = 0f;
            }
        }
    }
}