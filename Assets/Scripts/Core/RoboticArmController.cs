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
        [SerializeField] private Transform leftFinger;
        [SerializeField] private Transform rightFinger;
        [SerializeField] private Transform gripAttachPoint;

        [Header("Finger Tip Contact Sensors")]
        [SerializeField] private FingerTipSensor leftFingerTip;
        [SerializeField] private FingerTipSensor rightFingerTip;

        [Header("Joint Speeds & Angle Ranges (Min, Max)")]
        [SerializeField] private float baseSpeed = 65f;
        [SerializeField] private Vector2 baseAngleRange = new Vector2(-180f, 180f);

        [SerializeField] private float shoulderSpeed = 50f;
        [SerializeField] private Vector2 shoulderAngleRange = new Vector2(-45f, 55f);

        [SerializeField] private float elbowSpeed = 60f;
        [SerializeField] private Vector2 elbowAngleRange = new Vector2(-65f, 65f);

        [SerializeField] private float gripperYawSpeed = 75f;
        [SerializeField] private RotationAxis gripperYawAxis = RotationAxis.Y;
        [SerializeField] private Vector2 gripperYawAngleRange = new Vector2(-90f, 90f);

        [Header("Fingers Open/Close (Axis X)")]
        [SerializeField] private float fingerOpenCloseSpeed = 2.5f;
        [SerializeField] private float fingerLerpSpeed = 12f;
        [SerializeField] private Vector2 fingerAngleRange = new Vector2(-5f, 25f);
        [SerializeField] private bool invertRightFinger = true;

        [Header("Simulation & Procedure")]
        [SerializeField] private GrabbablePiece targetPiece;
        [SerializeField] private Transform dropZoneCenter;
        [SerializeField] private float dropZoneRadius = 0.45f;

        private float _baseAngle;
        private float _shoulderAngle;
        private float _elbowAngle;
        private float _gripperYawAngle;
        private float _fingerNormalized; // 0 = neutral (0 deg), 1 = cerrado al máximo del rango
        private GrabbablePiece _heldPiece;

        private Quaternion _leftInitialRot;
        private Quaternion _rightInitialRot;

        public ProcedureStep CurrentStep { get; private set; } = ProcedureStep.Step1_GrabPiece;
        public bool IsHoldingPiece => _heldPiece != null;
        public string StatusMessage { get; private set; } = "Paso 1/3: Toca la pieza con ambos dedos para agarrarla.";

        public event Action<ProcedureStep, string> OnProcedureUpdated;

        private void Start()
        {
            CacheInitialTransforms();
            SetStatus(ProcedureStep.Step1_GrabPiece, "Paso 1/3: Toca la pieza con ambos dedos para agarrarla.");
        }

        private void Update()
        {
            if (commandBuffer == null) return;

            if (commandBuffer.ResetPressedThisFrame)
            {
                ResetSimulation();
                return;
            }

            if (commandBuffer.ReleasePressedThisFrame)
            {
                ReleasePieceAndResetFingers();
            }

            float dt = Time.deltaTime;
            ApplyJointRotations(commandBuffer.JointDeltas, commandBuffer.GripperYawCommand, dt);
            ApplyFingersMovement(commandBuffer.GripperOpenCloseCommand, dt);
            CheckDualFingerGrab();
            EvaluateProcedure();
        }

        private void CacheInitialTransforms()
        {
            if (baseJoint != null) _baseAngle = Mathf.Clamp(NormalizeAngle(baseJoint.localEulerAngles.y), baseAngleRange.x, baseAngleRange.y);
            if (shoulderJoint != null) _shoulderAngle = Mathf.Clamp(NormalizeAngle(shoulderJoint.localEulerAngles.x), shoulderAngleRange.x, shoulderAngleRange.y);
            if (elbowJoint != null) _elbowAngle = Mathf.Clamp(NormalizeAngle(elbowJoint.localEulerAngles.x), elbowAngleRange.x, elbowAngleRange.y);

            if (gripperJoint != null)
            {
                float rawAxisAngle = gripperYawAxis switch
                {
                    RotationAxis.X => gripperJoint.localEulerAngles.x,
                    RotationAxis.Y => gripperJoint.localEulerAngles.y,
                    RotationAxis.Z => gripperJoint.localEulerAngles.z,
                    _ => gripperJoint.localEulerAngles.y
                };
                _gripperYawAngle = Mathf.Clamp(NormalizeAngle(rawAxisAngle), gripperYawAngleRange.x, gripperYawAngleRange.y);
            }

            if (leftFinger != null) _leftInitialRot = leftFinger.localRotation;
            if (rightFinger != null) _rightInitialRot = rightFinger.localRotation;
        }

        private void ApplyJointRotations(Vector3 deltas, float gripperYawDelta, float dt)
        {
            if (baseJoint != null && Mathf.Abs(deltas.x) > 0.001f)
            {
                _baseAngle = Mathf.Clamp(_baseAngle + deltas.x * baseSpeed * dt, baseAngleRange.x, baseAngleRange.y);
                baseJoint.localRotation = Quaternion.Euler(0f, _baseAngle, 0f);
            }

            if (shoulderJoint != null && Mathf.Abs(deltas.y) > 0.001f)
            {
                _shoulderAngle = Mathf.Clamp(_shoulderAngle - deltas.y * shoulderSpeed * dt, shoulderAngleRange.x, shoulderAngleRange.y);
                shoulderJoint.localRotation = Quaternion.Euler(_shoulderAngle, 0f, 0f);
            }

            if (elbowJoint != null && Mathf.Abs(deltas.z) > 0.001f)
            {
                _elbowAngle = Mathf.Clamp(_elbowAngle - deltas.z * elbowSpeed * dt, elbowAngleRange.x, elbowAngleRange.y);
                elbowJoint.localRotation = Quaternion.Euler(_elbowAngle, 0f, 0f);
            }

            if (gripperJoint != null && Mathf.Abs(gripperYawDelta) > 0.001f)
            {
                _gripperYawAngle = Mathf.Clamp(_gripperYawAngle + gripperYawDelta * gripperYawSpeed * dt, gripperYawAngleRange.x, gripperYawAngleRange.y);
                gripperJoint.localRotation = BuildAxisRotation(gripperYawAxis, _gripperYawAngle);
            }
        }

       

        private void CheckDualFingerGrab()
        {
            if (_heldPiece != null) return;
            if (leftFingerTip == null || rightFingerTip == null || gripAttachPoint == null) return;

            if (leftFingerTip.IsTouchingPiece && rightFingerTip.IsTouchingPiece &&
                leftFingerTip.TouchedPiece == rightFingerTip.TouchedPiece)
            {
                _heldPiece = leftFingerTip.TouchedPiece;
                _heldPiece.AttachTo(gripAttachPoint);
            }
        }

        private void ApplyFingersMovement(float openCloseAxis, float dt)
        {
            if (Mathf.Abs(openCloseAxis) > 0.001f)
            {
                _fingerNormalized = Mathf.Clamp(_fingerNormalized + openCloseAxis * fingerOpenCloseSpeed * dt, -1f, 1f);
            }

            float angle;
            if (_fingerNormalized >= 0f)
            {
                angle = Mathf.Lerp(0f, fingerAngleRange.y, _fingerNormalized);
            }
            else
            {
                angle = Mathf.Lerp(0f, fingerAngleRange.x, -_fingerNormalized);
            }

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

        public void ReleasePieceAndResetFingers()
        {
            if (_heldPiece != null)
            {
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
                    SetStatus(ProcedureStep.Step3_PlaceOrVerify, "Paso 3/3: Pulsa Release para soltar dentro de la zona.");
                }
            }
            else if (CurrentStep == ProcedureStep.Step3_PlaceOrVerify && _heldPiece == null && targetPiece != null && dropZoneCenter != null)
            {
                float dist = Vector3.Distance(targetPiece.transform.position, dropZoneCenter.position);
                if (dist <= dropZoneRadius)
                {
                    SetStatus(ProcedureStep.Completed, "Procedimiento completado: pieza depositada en zona válida.");
                }
                else
                {
                    SetStatus(ProcedureStep.Step1_GrabPiece, "Pieza soltada fuera de zona (cayó). Vuelve a intentarlo.");
                }
            }
        }

        public void ResetSimulation()
        {
            ReleasePieceAndResetFingers();
            if (targetPiece != null)
                targetPiece.ResetPiece();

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

        private void OnDrawGizmosSelected()
        {
            if (gripAttachPoint != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(gripAttachPoint.position, 0.08f);
            }

            if (dropZoneCenter != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(dropZoneCenter.position, dropZoneRadius);
            }
        }
    }
}