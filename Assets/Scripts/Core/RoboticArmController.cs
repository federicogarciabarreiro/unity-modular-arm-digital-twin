// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using UnityEngine;
using RoboticArmSimulator.Input;

namespace RoboticArmSimulator.Core
{
    public enum ProcedureStep
    {
        Step1_GrabPiece = 1,
        Step2_MoveToTarget = 2,
        Step3_PlaceOrVerify = 3,
        Completed = 4
    }

    public enum RotationAxis
    {
        X = 0,
        Y = 1,
        Z = 2
    }

    public sealed class RoboticArmController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private ArmCommandBuffer commandBuffer;

        [Header("Joints & Gripper Hierarchy")]
        [SerializeField] private Transform baseJoint;
        [SerializeField] private Transform shoulderJoint;
        [SerializeField] private Transform elbowJoint;
        [SerializeField] private Transform gripperJoint;
        [SerializeField] private Rigidbody gripperRigidbody;
        [SerializeField] private Transform leftFinger;
        [SerializeField] private Transform rightFinger;
        [SerializeField] private Collider leftFingerCollider;
        [SerializeField] private Collider rightFingerCollider;

        [Header("Physical Grab Settings")]
        [SerializeField] private float releaseCooldownDuration = 0.4f;
        [SerializeField, Range(-1f, 1f)] private float grabClosedThreshold = 0.5f;

        [Header("Joint Speeds, Ranges & Continuous Mode")]
        [SerializeField] private float baseSpeed = 65f;
        [SerializeField] private Vector2 baseAngleRange = new Vector2(-180f, 180f);
        [SerializeField] private bool baseContinuous = true;

        [SerializeField] private float shoulderSpeed = 50f;
        [SerializeField] private Vector2 shoulderAngleRange = new Vector2(-45f, 55f);
        [SerializeField] private bool shoulderContinuous = false;

        [SerializeField] private float elbowSpeed = 60f;
        [SerializeField] private Vector2 elbowAngleRange = new Vector2(-65f, 65f);
        [SerializeField] private bool elbowContinuous = false;

        [SerializeField] private float gripperYawSpeed = 75f;
        [SerializeField] private RotationAxis gripperYawAxis = RotationAxis.Y;
        [SerializeField] private Vector2 gripperYawAngleRange = new Vector2(-90f, 90f);
        [SerializeField] private bool gripperYawContinuous = false;

        [Header("Fingers Open/Close (Axis X)")]
        [SerializeField] private float fingerOpenCloseSpeed = 2.5f;
        [SerializeField] private float fingerLerpSpeed = 12f;
        [SerializeField] private Vector2 fingerAngleRange = new Vector2(-35f, -10f);
        [SerializeField] private bool invertRightFinger = true;

        [Header("Simulation & Procedure")]
        [SerializeField] private GrabbablePiece targetPiece;
        [SerializeField] private GrabbablePiece[] grabbablePieces;
        [SerializeField] private Transform dropZoneCenter;
        [SerializeField] private float dropZoneRadius = 0.45f;

        [Header("Auto Reset On Drop Zone Success")]
        [SerializeField] private bool autoResetOnSuccess = true;
        [SerializeField] private float autoResetDelay = 1.2f;

        [Header("Gizmos")]
        [SerializeField] private bool drawGizmosAlways = true;

        private float _baseAngle;
        private float _shoulderAngle;
        private float _elbowAngle;
        private float _gripperYawAngle;
        private float _fingerNormalized;
        private float _releaseCooldownTimer;
        private float _autoResetTimer;
        private bool _autoResetArmed;

        private GrabbablePiece _heldPiece;
        private Quaternion _leftInitialRot;
        private Quaternion _rightInitialRot;

        public ArmCommandBuffer CommandBuffer => commandBuffer;
        public GrabbablePiece TargetPiece => targetPiece;
        public GrabbablePiece HeldPiece => _heldPiece;
        public float FingerNormalized => _fingerNormalized;
        public float GrabClosedThreshold => grabClosedThreshold;
        public float ReleaseCooldownTimer => _releaseCooldownTimer;
        public ProcedureStep CurrentStep { get; private set; } = ProcedureStep.Step1_GrabPiece;
        public bool IsHoldingPiece => _heldPiece != null;
        public string StatusMessage { get; private set; } = "Paso 1/3: Toca la pieza con ambos dedos y ciérrala.";

        public event Action<ProcedureStep, string> OnProcedureUpdated;

        private void Awake()
        {
            if (leftFinger != null && leftFingerCollider == null)
                leftFingerCollider = leftFinger.GetComponentInChildren<Collider>();

            if (rightFinger != null && rightFingerCollider == null)
                rightFingerCollider = rightFinger.GetComponentInChildren<Collider>();

            RegisterPieces();
        }

        private void Start()
        {
            CacheInitialTransforms();
            SetStatus(ProcedureStep.Step1_GrabPiece, "Paso 1/3: Toca la pieza con ambos dedos y ciérrala.");
        }

        private void Update()
        {
            if (commandBuffer == null) return;

            if (commandBuffer.ResetPressedThisFrame)
            {
                ResetSimulation();
                return;
            }

            if (_autoResetArmed)
            {
                _autoResetTimer -= Time.deltaTime;
                if (_autoResetTimer <= 0f)
                {
                    _autoResetArmed = false;
                    ResetSimulation();
                    return;
                }
            }

            if (_releaseCooldownTimer > 0f)
                _releaseCooldownTimer -= Time.deltaTime;

            if (commandBuffer.ReleasePressedThisFrame)
                ReleasePieceAndResetFingers();

            float dt = Time.deltaTime;
            ApplyJointRotations(commandBuffer.JointDeltas, commandBuffer.GripperYawCommand, dt);
            ApplyFingersMovement(commandBuffer.GripperOpenCloseCommand, dt);
            CheckPhysicalDualFingerGrab();
            EvaluateProcedure();
        }

        private void RegisterPieces()
        {
            if (targetPiece != null)
                targetPiece.RegisterFingerColliders(leftFingerCollider, rightFingerCollider);

            if (grabbablePieces == null) return;
            for (int i = 0; i < grabbablePieces.Length; i++)
            {
                if (grabbablePieces[i] != null)
                    grabbablePieces[i].RegisterFingerColliders(leftFingerCollider, rightFingerCollider);
            }
        }

        private void CacheInitialTransforms()
        {
            if (baseJoint != null)
                _baseAngle = ApplyAngleMode(NormalizeAngle(baseJoint.localEulerAngles.y), baseAngleRange, baseContinuous);

            if (shoulderJoint != null)
                _shoulderAngle = ApplyAngleMode(NormalizeAngle(shoulderJoint.localEulerAngles.x), shoulderAngleRange, shoulderContinuous);

            if (elbowJoint != null)
                _elbowAngle = ApplyAngleMode(NormalizeAngle(elbowJoint.localEulerAngles.x), elbowAngleRange, elbowContinuous);

            if (gripperJoint != null)
            {
                float rawAxisAngle = gripperYawAxis switch
                {
                    RotationAxis.X => gripperJoint.localEulerAngles.x,
                    RotationAxis.Y => gripperJoint.localEulerAngles.y,
                    RotationAxis.Z => gripperJoint.localEulerAngles.z,
                    _ => gripperJoint.localEulerAngles.y
                };
                _gripperYawAngle = ApplyAngleMode(NormalizeAngle(rawAxisAngle), gripperYawAngleRange, gripperYawContinuous);
            }

            if (leftFinger != null) _leftInitialRot = leftFinger.localRotation;
            if (rightFinger != null) _rightInitialRot = rightFinger.localRotation;
        }

        private void ApplyJointRotations(Vector3 deltas, float gripperYawDelta, float dt)
        {
            if (baseJoint != null && Mathf.Abs(deltas.x) > 0.001f)
            {
                _baseAngle = ApplyAngleMode(_baseAngle + deltas.x * baseSpeed * dt, baseAngleRange, baseContinuous);
                baseJoint.localRotation = Quaternion.Euler(0f, _baseAngle, 0f);
            }

            if (shoulderJoint != null && Mathf.Abs(deltas.y) > 0.001f)
            {
                _shoulderAngle = ApplyAngleMode(_shoulderAngle + deltas.y * shoulderSpeed * dt, shoulderAngleRange, shoulderContinuous);
                shoulderJoint.localRotation = Quaternion.Euler(_shoulderAngle, 0f, 0f);
            }

            if (elbowJoint != null && Mathf.Abs(deltas.z) > 0.001f)
            {
                _elbowAngle = ApplyAngleMode(_elbowAngle + deltas.z * elbowSpeed * dt, elbowAngleRange, elbowContinuous);
                elbowJoint.localRotation = Quaternion.Euler(_elbowAngle, 0f, 0f);
            }

            if (gripperJoint != null && Mathf.Abs(gripperYawDelta) > 0.001f)
            {
                _gripperYawAngle = ApplyAngleMode(_gripperYawAngle + gripperYawDelta * gripperYawSpeed * dt, gripperYawAngleRange, gripperYawContinuous);
                gripperJoint.localRotation = BuildAxisRotation(gripperYawAxis, _gripperYawAngle);
            }
        }

        private static float ApplyAngleMode(float angle, Vector2 range, bool isContinuous)
        {
            if (isContinuous)
                return WrapToRange(angle, -180f, 180f);

            return Mathf.Clamp(angle, range.x, range.y);
        }

        private static float WrapToRange(float value, float min, float max)
        {
            float span = max - min;
            if (span <= 0f) return min;

            float wrapped = (value - min) % span;
            if (wrapped < 0f) wrapped += span;
            return wrapped + min;
        }

        private void ApplyFingersMovement(float openCloseAxis, float dt)
        {
            if (Mathf.Abs(openCloseAxis) > 0.001f)
            {
                float nextNormalized = Mathf.Clamp(_fingerNormalized + openCloseAxis * fingerOpenCloseSpeed * dt, -1f, 1f);

                if (openCloseAxis > 0f && _heldPiece == null && HasAnyPieceTouchedByFingers())
                {
                    float softCap = Mathf.Clamp(grabClosedThreshold + 0.15f, grabClosedThreshold, 1f);
                    if (_fingerNormalized >= softCap && nextNormalized > _fingerNormalized)
                    {
                        nextNormalized = _fingerNormalized;
                    }
                }

                _fingerNormalized = nextNormalized;
            }

            float t = Mathf.InverseLerp(-1f, 1f, _fingerNormalized);
            float angle = Mathf.Lerp(fingerAngleRange.x, fingerAngleRange.y, t);
            float rightAngle = invertRightFinger ? -angle : angle;

            if (leftFinger != null)
            {
                Quaternion targetLeft = _leftInitialRot * Quaternion.Euler(angle, 0f, 0f);
                leftFinger.localRotation = Quaternion.Lerp(leftFinger.localRotation, targetLeft, dt * fingerLerpSpeed);
            }

            if (rightFinger != null)
            {
                Quaternion targetRight = _rightInitialRot * Quaternion.Euler(rightAngle, 0f, 0f);
                rightFinger.localRotation = Quaternion.Lerp(rightFinger.localRotation, targetRight, dt * fingerLerpSpeed);
            }
        }

        private bool HasAnyPieceTouchedByFingers()
        {
            if (targetPiece != null && targetPiece.IsTouchedByBothFingers)
                return true;

            if (grabbablePieces == null) return false;
            for (int i = 0; i < grabbablePieces.Length; i++)
            {
                if (grabbablePieces[i] != null && grabbablePieces[i].IsTouchedByBothFingers)
                    return true;
            }
            return false;
        }

        private void CheckPhysicalDualFingerGrab()
        {
            if (_heldPiece != null)
            {
                if (_fingerNormalized < grabClosedThreshold)
                    ReleasePieceWithoutForcingMinAngle();
                return;
            }

            if (_releaseCooldownTimer > 0f) return;
            if (_fingerNormalized < grabClosedThreshold) return;
            if (gripperRigidbody == null) return;

            if (targetPiece != null && !targetPiece.IsHeld && targetPiece.IsTouchedByBothFingers)
            {
                AttachPiece(targetPiece);
                return;
            }

            if (grabbablePieces == null) return;
            for (int i = 0; i < grabbablePieces.Length; i++)
            {
                var piece = grabbablePieces[i];
                if (piece != null && !piece.IsHeld && piece.IsTouchedByBothFingers)
                {
                    AttachPiece(piece);
                    break;
                }
            }
        }

        private void AttachPiece(GrabbablePiece piece)
        {
            _heldPiece = piece;
            _heldPiece.SetFingerCollisionsIgnored(leftFingerCollider, rightFingerCollider, true);
            _heldPiece.AttachWithJoint(gripperRigidbody);
        }

        private void ReleasePieceWithoutForcingMinAngle()
        {
            _releaseCooldownTimer = releaseCooldownDuration;

            if (_heldPiece != null)
            {
                _heldPiece.SetFingerCollisionsIgnored(leftFingerCollider, rightFingerCollider, false);
                _heldPiece.Release();
                _heldPiece = null;
            }
        }

        public void ReleasePieceAndResetFingers()
        {
            _releaseCooldownTimer = releaseCooldownDuration;

            if (_heldPiece != null)
            {
                _heldPiece.SetFingerCollisionsIgnored(leftFingerCollider, rightFingerCollider, false);
                _heldPiece.Release();
                _heldPiece = null;
            }

            _fingerNormalized = -1f;

            float openAngle = fingerAngleRange.x;
            float rightOpenAngle = invertRightFinger ? -openAngle : openAngle;

            if (leftFinger != null)
                leftFinger.localRotation = _leftInitialRot * Quaternion.Euler(openAngle, 0f, 0f);

            if (rightFinger != null)
                rightFinger.localRotation = _rightInitialRot * Quaternion.Euler(rightOpenAngle, 0f, 0f);
        }

        private void EvaluateProcedure()
        {
            if (CurrentStep == ProcedureStep.Step1_GrabPiece && _heldPiece != null)
            {
                SetStatus(ProcedureStep.Step2_MoveToTarget, "Paso 2/3: Lleva la pieza hasta la zona objetivo.");
            }
            else if (CurrentStep == ProcedureStep.Step2_MoveToTarget)
            {
                if (_heldPiece == null)
                {
                    SetStatus(ProcedureStep.Step1_GrabPiece, "Pieza soltada antes de tiempo. Toca con ambos dedos para reintentar.");
                    return;
                }

                if (dropZoneCenter != null && Vector3.Distance(_heldPiece.transform.position, dropZoneCenter.position) <= dropZoneRadius)
                {
                    SetStatus(ProcedureStep.Step3_PlaceOrVerify, "Paso 3/3: Suelta la pieza dentro de la zona.");
                }
            }
            else if (CurrentStep == ProcedureStep.Step3_PlaceOrVerify && _heldPiece == null && targetPiece != null && dropZoneCenter != null)
            {
                float dist = Vector3.Distance(targetPiece.transform.position, dropZoneCenter.position);
                if (dist <= dropZoneRadius)
                {
                    SetStatus(ProcedureStep.Completed, "Completado: pieza depositada. Reiniciando caja...");
                    if (autoResetOnSuccess && !_autoResetArmed)
                    {
                        _autoResetArmed = true;
                        _autoResetTimer = autoResetDelay;
                    }
                }
                else
                {
                    SetStatus(ProcedureStep.Step1_GrabPiece, "Pieza soltada fuera de zona. Vuelve a intentarlo.");
                }
            }
        }

        public void ResetSimulation()
        {
            _autoResetArmed = false;
            _autoResetTimer = 0f;
            _releaseCooldownTimer = 0f;

            if (_heldPiece != null)
            {
                _heldPiece.SetFingerCollisionsIgnored(leftFingerCollider, rightFingerCollider, false);
                _heldPiece.Release();
                _heldPiece = null;
            }

            if (targetPiece != null)
                targetPiece.ResetPiece();

            if (grabbablePieces != null)
            {
                for (int i = 0; i < grabbablePieces.Length; i++)
                {
                    if (grabbablePieces[i] != null && grabbablePieces[i] != targetPiece)
                        grabbablePieces[i].ResetPiece();
                }
            }

            SetStatus(ProcedureStep.Step1_GrabPiece, "Simulación reiniciada. Paso 1/3: toca con ambos dedos.");
        }

        private void SetStatus(ProcedureStep step, string message)
        {
            CurrentStep = step;
            StatusMessage = message;
            OnProcedureUpdated?.Invoke(CurrentStep, StatusMessage);
        }

        private static Quaternion BuildAxisRotation(RotationAxis axis, float angle)
        {
            return axis switch
            {
                RotationAxis.X => Quaternion.Euler(angle, 0f, 0f),
                RotationAxis.Y => Quaternion.Euler(0f, angle, 0f),
                RotationAxis.Z => Quaternion.Euler(0f, 0f, angle),
                _ => Quaternion.Euler(0f, angle, 0f)
            };
        }

        private static float NormalizeAngle(float angle)
        {
            angle %= 360f;
            if (angle > 180f) angle -= 360f;
            return angle;
        }

        private void OnDrawGizmos()
        {
            if (drawGizmosAlways)
                DrawDebugGizmos();
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawGizmosAlways)
                DrawDebugGizmos();
        }

        private void DrawDebugGizmos()
        {
            bool leftTouch = targetPiece != null && targetPiece.LeftFingerContact;
            bool rightTouch = targetPiece != null && targetPiece.RightFingerContact;

            if (leftFingerCollider != null)
            {
                Gizmos.color = leftTouch ? Color.green : Color.red;
                Gizmos.DrawWireSphere(leftFingerCollider.bounds.center, 0.03f);
                if (leftTouch && targetPiece != null)
                    Gizmos.DrawLine(leftFingerCollider.bounds.center, targetPiece.transform.position);
            }

            if (rightFingerCollider != null)
            {
                Gizmos.color = rightTouch ? Color.green : Color.cyan;
                Gizmos.DrawWireSphere(rightFingerCollider.bounds.center, 0.03f);
                if (rightTouch && targetPiece != null)
                    Gizmos.DrawLine(rightFingerCollider.bounds.center, targetPiece.transform.position);
            }

            if (dropZoneCenter != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(dropZoneCenter.position, dropZoneRadius);
            }
        }
    }
}