// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;
using RoboticArmSimulator.Core;
using RoboticArmSimulator.Input;

namespace RoboticArmSimulator.UI
{
    public sealed class RoboticArmOnGuiPanel : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RoboticArmController armController;
        [SerializeField] private ArmCommandBuffer commandBuffer;

        [Header("Panel Visibility & Full-Height Layout")]
        [SerializeField] private bool showPanel = true;
        [SerializeField] private bool showInfoBlock = true;
        [SerializeField] private bool showAxisButtons = true;
        [SerializeField] private bool showQuickActionButtons = true;
        [SerializeField] private float margin = 16f;
        [SerializeField] private float panelWidth = 450f;
        [SerializeField, Min(0.5f)] private float uiScale = 1f;

        [Header("Control Hints Shown Per Row")]
        [SerializeField] private string baseHint = "KB: A/D · Xbox: L-Stick X · GUI: -/+";
        [SerializeField] private string shoulderHint = "KB: S/W · Xbox: L-Stick Y · GUI: -/+";
        [SerializeField] private string elbowHint = "KB: Q/E · Xbox: R-Stick Y · GUI: -/+";
        [SerializeField] private string gripperHint = "KB: Z/X · Xbox: R-Stick X · GUI: -/+";
        [SerializeField] private string fingersHint = "KB: C/V · Xbox: LT/RT · GUI: -/+";
        [SerializeField] private string releaseHint = "KB: Space · Xbox: X/Y · GUI";
        [SerializeField] private string resetHint = "KB: R · Xbox: X/Y · GUI";

        private float _guiBaseVal;
        private float _guiShoulderVal;
        private float _guiElbowVal;
        private float _guiGripYawVal;
        private float _guiFingersVal;
        private bool _anyGuiAxisHeldPrevFrame;

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;
        private Texture2D _barTrackTex;
        private Texture2D _barFillTex;
        private Texture2D _barReadyTex;

        private GUIStyle _titleStyle;
        private GUIStyle _sectionStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _hintStyle;
        private GUIStyle _axisLabelStyle;
        private GUIStyle _axisBtnStyle;
        private GUIStyle _actionBtnStyle;
        private GUIStyle _badgeOkStyle;
        private GUIStyle _badgeOffStyle;
        private bool _guiStylesReady;

        private void Awake()
        {
            if (armController == null)
                armController = FindFirstObjectByType<RoboticArmController>();

            if (commandBuffer == null && armController != null)
                commandBuffer = armController.CommandBuffer;

            if (commandBuffer == null)
                commandBuffer = FindFirstObjectByType<ArmCommandBuffer>();

            InitGuiTextures();
        }

        private void OnDestroy()
        {
            ReleaseGuiAxisInputsIfNeeded();
            DestroyGuiTexture(ref _panelBgTex);
            DestroyGuiTexture(ref _cardBgTex);
            DestroyGuiTexture(ref _barTrackTex);
            DestroyGuiTexture(ref _barFillTex);
            DestroyGuiTexture(ref _barReadyTex);
        }

        private void OnDisable()
        {
            ReleaseGuiAxisInputsIfNeeded();
        }

        private void ReleaseGuiAxisInputsIfNeeded()
        {
            if (!_anyGuiAxisHeldPrevFrame || commandBuffer == null) return;

            commandBuffer.SetUiBase(0f);
            commandBuffer.SetUiShoulder(0f);
            commandBuffer.SetUiElbow(0f);
            commandBuffer.SetUiGripperYaw(0f);
            commandBuffer.SetUiGripOpenClose(0f);
            _anyGuiAxisHeldPrevFrame = false;
        }

        private void InitGuiTextures()
        {
            _panelBgTex = MakeSolidColorTexture(new Color(0.08f, 0.10f, 0.14f, 0.92f));
            _cardBgTex = MakeSolidColorTexture(new Color(0.14f, 0.17f, 0.23f, 0.94f));
            _barTrackTex = MakeSolidColorTexture(new Color(0.24f, 0.28f, 0.36f, 0.96f));
            _barFillTex = MakeSolidColorTexture(new Color(0.35f, 0.65f, 1.00f, 0.96f));
            _barReadyTex = MakeSolidColorTexture(new Color(0.20f, 0.82f, 0.45f, 0.96f));
        }

        private void EnsureGuiStyles()
        {
            if (_guiStylesReady) return;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 23,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.96f, 0.98f, 1f, 1f) }
            };

            _sectionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.75f, 0.85f, 0.98f, 1f) }
            };

            _bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 19,
                wordWrap = true,
                normal = { textColor = new Color(0.92f, 0.95f, 0.99f, 1f) }
            };

            _hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                wordWrap = true,
                normal = { textColor = new Color(0.84f, 0.88f, 0.95f, 1f) }
            };

            _axisLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 21,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.96f, 0.98f, 1f, 1f) }
            };

            _axisBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 26,
                fontStyle = FontStyle.Bold
            };

            _actionBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 19,
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };

            _badgeOkStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.90f, 1f, 0.92f, 1f), background = _barReadyTex }
            };

            _badgeOffStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.80f, 0.84f, 0.90f, 1f), background = _barTrackTex }
            };

            _guiStylesReady = true;
        }

        private static Texture2D MakeSolidColorTexture(Color col)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, col);
            tex.Apply();
            return tex;
        }

        private static void DestroyGuiTexture(ref Texture2D tex)
        {
            if (tex != null)
            {
                Destroy(tex);
                tex = null;
            }
        }

        private void OnGUI()
        {
            if (!showPanel || armController == null) return;

            EnsureGuiStyles();

            Matrix4x4 prevMatrix = GUI.matrix;
            float scale = Mathf.Max(0.5f, uiScale);
            if (!Mathf.Approximately(scale, 1f))
            {
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            }

            float logicalScreenH = Screen.height / scale;
            float height = Mathf.Max(620f, logicalScreenH - margin * 2f);
            float effectiveWidth = Mathf.Max(420f, panelWidth);

            Rect panelRect = new Rect(margin, margin, effectiveWidth, height);
            GUI.DrawTexture(panelRect, _panelBgTex);

            float x = margin + 16f;
            float y = margin + 14f;
            float innerW = effectiveWidth - 32f;
            float halfW = (innerW - 12f) * 0.5f;

            GUI.Label(new Rect(x, y, innerW, 32f), "ROBÓTICA XR · CONTROL", _titleStyle);
            y += 36f;

            if (showInfoBlock)
            {
                const float infoH = 136f;
                GUI.DrawTexture(new Rect(x, y, innerW, infoH), _cardBgTex);
                GUI.Label(
                    new Rect(x + 12f, y + 8f, innerW - 24f, infoH - 16f),
                    "Objetivo: tocar la pieza con ambos dedos, cerrar sobre el umbral y llevarla a la zona verde.\nSistemas juntos: Teclado + Xbox + GUI vía CommandBuffer.",
                    _hintStyle
                );
                y += infoH + 10f;
            }

            const float statusH = 68f;
            GUI.DrawTexture(new Rect(x, y, innerW, statusH), _cardBgTex);
            GUI.Label(new Rect(x + 12f, y + 8f, innerW - 24f, statusH - 16f), armController.StatusMessage, _bodyStyle);
            y += statusH + 10f;

            float fingerNorm = armController.FingerNormalized;
            float threshold = armController.GrabClosedThreshold;

            GUI.Label(new Rect(x, y, innerW, 24f), $"CIERRE: {fingerNorm:0.00}   |   UMBRAL: {threshold:0.00}", _sectionStyle);
            y += 28f;

            float norm01 = Mathf.InverseLerp(-1f, 1f, fingerNorm);
            float thresh01 = Mathf.InverseLerp(-1f, 1f, threshold);
            bool aboveThreshold = fingerNorm >= threshold;

            GUI.DrawTexture(new Rect(x, y, innerW, 20f), _barTrackTex);
            GUI.DrawTexture(new Rect(x, y, innerW * Mathf.Clamp01(norm01), 20f), aboveThreshold ? _barReadyTex : _barFillTex);

            float markerX = x + innerW * Mathf.Clamp01(thresh01);
            GUI.Box(new Rect(markerX - 2.5f, y - 3f, 5f, 26f), GUIContent.none);
            y += 28f;

            GrabbablePiece target = armController.TargetPiece;
            bool leftTouch = target != null && target.LeftFingerContact;
            bool rightTouch = target != null && target.RightFingerContact;

            GUI.Box(new Rect(x, y, halfW, 34f), leftTouch ? "DEDO IZQ: TOCA" : "DEDO IZQ: LIBRE", leftTouch ? _badgeOkStyle : _badgeOffStyle);
            GUI.Box(new Rect(x + halfW + 12f, y, halfW, 34f), rightTouch ? "DEDO DER: TOCA" : "DEDO DER: LIBRE", rightTouch ? _badgeOkStyle : _badgeOffStyle);
            y += 40f;

            string gripState = armController.HeldPiece != null ? $"AGARRADO: {armController.HeldPiece.name}" : "AGARRADO: Ninguno";
            string cdState = armController.ReleaseCooldownTimer > 0f ? $"CD: {armController.ReleaseCooldownTimer:0.0}s" : "Listo";
            GUI.Label(new Rect(x, y, innerW * 0.72f, 26f), gripState, _bodyStyle);
            GUI.Label(new Rect(x + innerW * 0.72f, y, innerW * 0.28f, 26f), cdState, _sectionStyle);
            y += 30f;

            if (showAxisButtons && commandBuffer != null)
            {
                _guiBaseVal = 0f;
                _guiShoulderVal = 0f;
                _guiElbowVal = 0f;
                _guiGripYawVal = 0f;
                _guiFingersVal = 0f;

                y = DrawAxisRow(x, y, innerW, "Base", baseHint, ref _guiBaseVal);
                y = DrawAxisRow(x, y, innerW, "Shoulder", shoulderHint, ref _guiShoulderVal);
                y = DrawAxisRow(x, y, innerW, "Elbow", elbowHint, ref _guiElbowVal);
                y = DrawAxisRow(x, y, innerW, "Gripper", gripperHint, ref _guiGripYawVal);
                y = DrawAxisRow(x, y, innerW, "Fingers", fingersHint, ref _guiFingersVal);

                bool anyHeldNow = Mathf.Abs(_guiBaseVal) > 0.01f ||
                                  Mathf.Abs(_guiShoulderVal) > 0.01f ||
                                  Mathf.Abs(_guiElbowVal) > 0.01f ||
                                  Mathf.Abs(_guiGripYawVal) > 0.01f ||
                                  Mathf.Abs(_guiFingersVal) > 0.01f;

                if (anyHeldNow || _anyGuiAxisHeldPrevFrame)
                {
                    commandBuffer.SetUiBase(_guiBaseVal);
                    commandBuffer.SetUiShoulder(_guiShoulderVal);
                    commandBuffer.SetUiElbow(_guiElbowVal);
                    commandBuffer.SetUiGripperYaw(_guiGripYawVal);
                    commandBuffer.SetUiGripOpenClose(_guiFingersVal);
                }

                _anyGuiAxisHeldPrevFrame = anyHeldNow;
                y += 6f;
            }

            if (showQuickActionButtons)
            {
                const float btnH = 56f;
                const float hintH = 24f;
                float totalActionBlockH = btnH + hintH + 4f;
                float maxAllowedY = margin + height - totalActionBlockH - 14f;
                float actionY = Mathf.Clamp(y + 4f, y, maxAllowedY);

                if (GUI.Button(new Rect(x, actionY, halfW, btnH), "Release", _actionBtnStyle))
                {
                    armController.ReleasePieceAndResetFingers();
                }

                if (GUI.Button(new Rect(x + halfW + 12f, actionY, halfW, btnH), "Reset", _actionBtnStyle))
                {
                    armController.ResetSimulation();
                }

                GUI.Label(new Rect(x, actionY + btnH + 4f, halfW, hintH), releaseHint, _hintStyle);
                GUI.Label(new Rect(x + halfW + 12f, actionY + btnH + 4f, halfW, hintH), resetHint, _hintStyle);
            }

            GUI.matrix = prevMatrix;
        }

        private float DrawAxisRow(float x, float y, float width, string label, string hint, ref float axisValue)
        {
            const float btnH = 54f;
            const float btnW = 68f;
            const float gap = 8f;
            float buttonsTotalW = btnW * 2f + gap + 12f;
            float infoW = Mathf.Max(160f, width - buttonsTotalW);

            GUI.Label(new Rect(x, y + 1f, infoW, 24f), label, _axisLabelStyle);
            GUI.Label(new Rect(x, y + 25f, infoW, 38f), hint, _hintStyle);

            float minusX = x + infoW + 12f;
            float plusX = minusX + btnW + gap;

            if (GUI.RepeatButton(new Rect(minusX, y, btnW, btnH), "-", _axisBtnStyle))
                axisValue = -1f;

            if (GUI.RepeatButton(new Rect(plusX, y, btnW, btnH), "+", _axisBtnStyle))
                axisValue = 1f;

            return y + 66f;
        }
    }
}