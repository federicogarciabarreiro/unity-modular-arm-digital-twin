// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;
using RoboticArmSimulator.Core;
using RoboticArmSimulator.Input;

namespace RoboticArmSimulator.UI
{
    public sealed class RoboticArmArBottomOnGuiPanel : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RoboticArmController armController;
        [SerializeField] private ArmCommandBuffer commandBuffer;

        [Header("Android AR Bottom Layout")]
        [SerializeField] private bool showPanel = true;
        [SerializeField] private float margin = 12f;
        [SerializeField] private float panelHeight = 290f;
        [SerializeField, Min(0.5f)] private float uiScale = 1.25f;

        [Header("Quick Labels")]
        [SerializeField] private string infoSummary = "Toca con ambos dedos, cierra sobre umbral y lleva a la zona verde.";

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
        private GUIStyle _infoStyle;
        private GUIStyle _statusStyle;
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
            _panelBgTex = MakeSolidColorTexture(new Color(0.08f, 0.10f, 0.14f, 0.90f));
            _cardBgTex = MakeSolidColorTexture(new Color(0.14f, 0.17f, 0.23f, 0.92f));
            _barTrackTex = MakeSolidColorTexture(new Color(0.24f, 0.28f, 0.36f, 0.95f));
            _barFillTex = MakeSolidColorTexture(new Color(0.35f, 0.65f, 1.00f, 0.95f));
            _barReadyTex = MakeSolidColorTexture(new Color(0.20f, 0.82f, 0.45f, 0.95f));
        }

        private void EnsureGuiStyles()
        {
            if (_guiStylesReady) return;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.96f, 0.98f, 1f, 1f) }
            };

            _infoStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                wordWrap = true,
                normal = { textColor = new Color(0.82f, 0.87f, 0.95f, 1f) }
            };

            _statusStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                normal = { textColor = new Color(0.94f, 0.97f, 1f, 1f) }
            };

            _axisLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.95f, 0.97f, 1f, 1f) }
            };

            _axisBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold
            };

            _actionBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };

            _badgeOkStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.90f, 1f, 0.92f, 1f), background = _barReadyTex }
            };

            _badgeOffStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 12,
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

            float requestedScale = Mathf.Max(0.5f, uiScale);
            float minLogicalWidth = 420f;
            float maxSafeScale = Screen.width / minLogicalWidth;
            float scale = Mathf.Clamp(requestedScale, 0.5f, Mathf.Max(0.5f, maxSafeScale));

            Matrix4x4 prevMatrix = GUI.matrix;
            if (!Mathf.Approximately(scale, 1f))
            {
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            }

            float logicalW = Screen.width / scale;
            float logicalH = Screen.height / scale;

            float width = Mathf.Max(280f, logicalW - margin * 2f);
            float scaledDesiredH = panelHeight * (requestedScale > scale ? requestedScale / scale : 1f);
            float height = Mathf.Clamp(scaledDesiredH, 230f, Mathf.Max(230f, logicalH * 0.52f));
            float topY = Mathf.Max(margin, logicalH - height - margin);

            Rect panelRect = new Rect(margin, topY, width, height);
            GUI.DrawTexture(panelRect, _panelBgTex);

            float x = margin + 10f;
            float y = topY + 8f;
            float innerW = width - 20f;
            float bottomLimit = topY + height - 8f;

            GrabbablePiece target = armController.TargetPiece;
            bool leftTouch = target != null && target.LeftFingerContact;
            bool rightTouch = target != null && target.RightFingerContact;
            string gripText = armController.HeldPiece != null ? $"Pieza: {armController.HeldPiece.name}" : "Pieza: Libre";

            float badgeW = Mathf.Clamp(innerW * 0.16f, 68f, 105f);
            float gripW = Mathf.Clamp(innerW * 0.24f, 90f, 160f);
            float titleW = Mathf.Max(110f, innerW - badgeW * 2f - gripW - 18f);

            GUI.Label(new Rect(x, y, titleW, 22f), "BRAZO AR", _titleStyle);
            GUI.Box(new Rect(x + titleW + 6f, y, badgeW, 22f), leftTouch ? "IZQ: TOCA" : "IZQ: LIBRE", leftTouch ? _badgeOkStyle : _badgeOffStyle);
            GUI.Box(new Rect(x + titleW + badgeW + 12f, y, badgeW, 22f), rightTouch ? "DER: TOCA" : "DER: LIBRE", rightTouch ? _badgeOkStyle : _badgeOffStyle);
            GUI.Label(new Rect(x + titleW + badgeW * 2f + 18f, y, gripW, 22f), gripText, _statusStyle);
            y += 26f;

            float fingerNorm = armController.FingerNormalized;
            float threshold = armController.GrabClosedThreshold;
            const float infoCardH = 44f;

            GUI.DrawTexture(new Rect(x, y, innerW, infoCardH), _cardBgTex);
            float leftInfoW = innerW * 0.55f;
            GUI.Label(new Rect(x + 8f, y + 2f, leftInfoW - 12f, 20f), armController.StatusMessage, _statusStyle);
            GUI.Label(new Rect(x + 8f, y + 22f, leftInfoW - 12f, 20f), infoSummary, _infoStyle);

            float barX = x + leftInfoW + 6f;
            float barW = Mathf.Max(90f, innerW - leftInfoW - 14f);
            GUI.Label(new Rect(barX, y + 2f, barW, 18f), $"Cierre {fingerNorm:0.00} / Umbral {threshold:0.00}", _infoStyle);

            float norm01 = Mathf.InverseLerp(-1f, 1f, fingerNorm);
            float thresh01 = Mathf.InverseLerp(-1f, 1f, threshold);
            bool ready = fingerNorm >= threshold;

            GUI.DrawTexture(new Rect(barX, y + 22f, barW, 15f), _barTrackTex);
            GUI.DrawTexture(new Rect(barX, y + 22f, barW * Mathf.Clamp01(norm01), 15f), ready ? _barReadyTex : _barFillTex);
            GUI.Box(new Rect(barX + barW * Mathf.Clamp01(thresh01) - 2f, y + 19f, 4f, 21f), GUIContent.none);
            y += infoCardH + 6f;

            if (commandBuffer != null)
            {
                _guiBaseVal = 0f;
                _guiShoulderVal = 0f;
                _guiElbowVal = 0f;
                _guiGripYawVal = 0f;
                _guiFingersVal = 0f;

                bool narrowLayout = innerW < 560f;
                float remainingH = Mathf.Max(95f, bottomLimit - y);

                if (narrowLayout)
                {
                    const float topActH = 34f;
                    float halfActW = (innerW - 8f) * 0.5f;

                    if (GUI.Button(new Rect(x, y, halfActW, topActH), "Release (X)", _actionBtnStyle))
                        armController.ReleasePieceAndResetFingers();

                    if (GUI.Button(new Rect(x + halfActW + 8f, y, halfActW, topActH), "Reset (Y)", _actionBtnStyle))
                        armController.ResetSimulation();

                    float axesY = y + topActH + 6f;
                    float axesH = Mathf.Max(64f, bottomLimit - axesY);
                    float colW = innerW / 5f;

                    DrawAxisColumn(x + colW * 0f, axesY, colW - 4f, axesH, "Base", ref _guiBaseVal);
                    DrawAxisColumn(x + colW * 1f, axesY, colW - 4f, axesH, "Shld", ref _guiShoulderVal);
                    DrawAxisColumn(x + colW * 2f, axesY, colW - 4f, axesH, "Elbow", ref _guiElbowVal);
                    DrawAxisColumn(x + colW * 3f, axesY, colW - 4f, axesH, "Grip", ref _guiGripYawVal);
                    DrawAxisColumn(x + colW * 4f, axesY, colW - 4f, axesH, "Fing", ref _guiFingersVal);
                }
                else
                {
                    float actionAreaW = Mathf.Clamp(innerW * 0.20f, 120f, 180f);
                    float axesAreaW = Mathf.Max(240f, innerW - actionAreaW - 10f);
                    float colW = axesAreaW / 5f;

                    DrawAxisColumn(x + colW * 0f, y, colW - 5f, remainingH, "Base", ref _guiBaseVal);
                    DrawAxisColumn(x + colW * 1f, y, colW - 5f, remainingH, "Shoulder", ref _guiShoulderVal);
                    DrawAxisColumn(x + colW * 2f, y, colW - 5f, remainingH, "Elbow", ref _guiElbowVal);
                    DrawAxisColumn(x + colW * 3f, y, colW - 5f, remainingH, "Gripper", ref _guiGripYawVal);
                    DrawAxisColumn(x + colW * 4f, y, colW - 5f, remainingH, "Fingers", ref _guiFingersVal);

                    float actX = x + axesAreaW + 10f;
                    float halfBtnH = (remainingH - 6f) * 0.5f;

                    if (GUI.Button(new Rect(actX, y, actionAreaW, halfBtnH), "Release (X)", _actionBtnStyle))
                        armController.ReleasePieceAndResetFingers();

                    if (GUI.Button(new Rect(actX, y + halfBtnH + 6f, actionAreaW, halfBtnH), "Reset (Y)", _actionBtnStyle))
                        armController.ResetSimulation();
                }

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
            }

            GUI.matrix = prevMatrix;
        }

        private void DrawAxisColumn(float x, float y, float w, float totalH, string label, ref float axisVal)
        {
            const float labelH = 20f;
            float btnH = Mathf.Max(28f, (totalH - labelH - 6f) * 0.5f);

            GUI.Label(new Rect(x, y, w, labelH), label, _axisLabelStyle);

            float btnY = y + labelH + 3f;
            if (GUI.RepeatButton(new Rect(x, btnY, w, btnH), "+", _axisBtnStyle))
                axisVal = 1f;

            if (GUI.RepeatButton(new Rect(x, btnY + btnH + 3f, w, btnH), "-", _axisBtnStyle))
                axisVal = -1f;
        }
    }
}