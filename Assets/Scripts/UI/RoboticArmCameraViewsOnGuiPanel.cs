// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace RoboticArmSimulator.UI
{
    public sealed class RoboticArmCameraViewsOnGuiPanel : MonoBehaviour
    {
        [Header("Panel Visibility & Full-Height Layout")]
        [SerializeField] private bool showPanel = true;
        [SerializeField] private float margin = 16f;
        [SerializeField] private float panelWidth = 450f;
        [SerializeField, Min(0.5f)] private float uiScale = 1f;

        [Header("Camera RenderTextures (3 Views)")]
        [SerializeField] private string view1Title = "VISTA 1 · PINZA / GRAB";
        [SerializeField] private RenderTexture view1Texture;

        [SerializeField] private string view2Title = "VISTA 2 · PERFIL DEL BRAZO";
        [SerializeField] private RenderTexture view2Texture;

        [SerializeField] private string view3Title = "VISTA 3 · ZONA OBJETIVO";
        [SerializeField] private RenderTexture view3Texture;

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;
        private Texture2D _emptyViewTex;
        private GUIStyle _titleStyle;
        private GUIStyle _viewTitleStyle;
        private GUIStyle _emptyStyle;
        private bool _guiStylesReady;

        private void Awake()
        {
            _panelBgTex = MakeSolidColorTexture(new Color(0.08f, 0.10f, 0.14f, 0.92f));
            _cardBgTex = MakeSolidColorTexture(new Color(0.14f, 0.17f, 0.23f, 0.94f));
            _emptyViewTex = MakeSolidColorTexture(new Color(0.05f, 0.06f, 0.09f, 0.96f));
        }

        private void OnDestroy()
        {
            DestroyGuiTexture(ref _panelBgTex);
            DestroyGuiTexture(ref _cardBgTex);
            DestroyGuiTexture(ref _emptyViewTex);
        }

        private void EnsureGuiStyles()
        {
            if (_guiStylesReady) return;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 21,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.96f, 0.98f, 1f, 1f) }
            };

            _viewTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.75f, 0.85f, 0.98f, 1f) }
            };

            _emptyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { textColor = new Color(0.68f, 0.74f, 0.84f, 1f) }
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
            if (!showPanel) return;

            EnsureGuiStyles();

            Matrix4x4 prevMatrix = GUI.matrix;
            float scale = Mathf.Max(0.5f, uiScale);
            if (!Mathf.Approximately(scale, 1f))
            {
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            }

            float logicalScreenW = Screen.width / scale;
            float logicalScreenH = Screen.height / scale;

            float effectiveWidth = Mathf.Max(380f, panelWidth);
            float height = Mathf.Max(560f, logicalScreenH - margin * 2f);
            float panelX = Mathf.Max(margin, logicalScreenW - effectiveWidth - margin);

            Rect panelRect = new Rect(panelX, margin, effectiveWidth, height);
            GUI.DrawTexture(panelRect, _panelBgTex);

            float x = panelX + 16f;
            float y = margin + 14f;
            float innerW = effectiveWidth - 32f;

            GUI.Label(new Rect(x, y, innerW, 30f), "VISTAS DE CÁMARA · GRÚA", _titleStyle);
            y += 40f;

            const float slotGap = 12f;
            const float cardPad = 10f;
            const float headerH = 24f;
            const float bottomPad = 14f;

            float bottomLimit = margin + height - bottomPad;
            float totalAvail = Mathf.Max(270f, bottomLimit - y - slotGap * 2f);
            float cardTotalH = totalAvail / 3f;
            float rtH = Mathf.Max(60f, cardTotalH - cardPad * 2f - headerH - 6f);

            y = DrawCameraSlot(x, y, innerW, cardPad, headerH, rtH, view1Title, view1Texture) + slotGap;
            y = DrawCameraSlot(x, y, innerW, cardPad, headerH, rtH, view2Title, view2Texture) + slotGap;
            DrawCameraSlot(x, y, innerW, cardPad, headerH, rtH, view3Title, view3Texture);

            GUI.matrix = prevMatrix;
        }

        private float DrawCameraSlot(float x, float y, float width, float pad, float headerH, float rtH, string title, RenderTexture rt)
        {
            float cardH = pad * 2f + headerH + 6f + rtH;
            GUI.DrawTexture(new Rect(x, y, width, cardH), _cardBgTex);

            GUI.Label(new Rect(x + pad, y + pad, width - pad * 2f, headerH), title, _viewTitleStyle);

            Rect rtRect = new Rect(x + pad, y + pad + headerH + 6f, width - pad * 2f, rtH);
            if (rt != null)
            {
                GUI.DrawTexture(rtRect, rt, ScaleMode.ScaleToFit, alphaBlend: false);
            }
            else
            {
                GUI.DrawTexture(rtRect, _emptyViewTex);
                GUI.Label(rtRect, "Asigna RenderTexture en Inspector", _emptyStyle);
            }

            return y + cardH;
        }
    }
}