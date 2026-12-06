// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace RoboticArmSimulator.AR
{
    public sealed class ArArmPlacement : MonoBehaviour
    {
        [Header("AR References")]
        [SerializeField] private ARRaycastManager raycastManager;
        [SerializeField] private Transform armSimulationRoot;

        [Header("Placement Settings")]
        [SerializeField] private bool hideUntilPlaced = true;
        [SerializeField] private bool placeOnlyOnce = false;
        [SerializeField] private bool faceCameraYaw = true;
        [SerializeField] private Camera referenceCamera;
        [SerializeField] private float sidePanelGuardWidth = 480f;

        private readonly List<ARRaycastHit> _hits = new List<ARRaycastHit>();
        private bool _hasPlaced;

        private void Awake()
        {
            if (raycastManager == null)
                raycastManager = FindFirstObjectByType<ARRaycastManager>();

            if (referenceCamera == null)
                referenceCamera = Camera.main;

            if (hideUntilPlaced && armSimulationRoot != null)
                armSimulationRoot.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (placeOnlyOnce && _hasPlaced) return;
            if (raycastManager == null || armSimulationRoot == null) return;

            if (!TryGetTapPosition(out Vector2 screenPos))
                return;

            if (IsOverSidePanels(screenPos))
                return;

            if (raycastManager.Raycast(screenPos, _hits, TrackableType.PlaneWithinPolygon))
            {
                Pose hitPose = _hits[0].pose;
                armSimulationRoot.position = hitPose.position;

                if (faceCameraYaw && referenceCamera != null)
                {
                    Vector3 flatDir = referenceCamera.transform.position - hitPose.position;
                    flatDir.y = 0f;
                    if (flatDir.sqrMagnitude > 0.0001f)
                        armSimulationRoot.rotation = Quaternion.LookRotation(-flatDir.normalized, Vector3.up);
                }
                else
                {
                    armSimulationRoot.rotation = Quaternion.Euler(0f, hitPose.rotation.eulerAngles.y, 0f);
                }

                if (!armSimulationRoot.gameObject.activeSelf)
                    armSimulationRoot.gameObject.SetActive(true);

                _hasPlaced = true;
            }
        }

        private static bool TryGetTapPosition(out Vector2 position)
        {
            position = default;

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                position = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                position = Mouse.current.position.ReadValue();
                return true;
            }

            return false;
        }

        private bool IsOverSidePanels(Vector2 screenPos)
        {
            return screenPos.x <= sidePanelGuardWidth || screenPos.x >= Screen.width - sidePanelGuardWidth;
        }
    }
}