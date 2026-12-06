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

    public sealed class RoboticArmController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private ArmCommandBuffer commandBuffer;

        [Header("3-Axis Joints & Gripper")]
        [SerializeField] private Transform baseJoint;
        [SerializeField] private Transform shoulderJoint;
        [SerializeField] private Transform elbowJoint;
        [SerializeField] private Transform leftFinger;
        [SerializeField] private Transform rightFinger;
        [SerializeField] private Transform gripAttachPoint;
        [SerializeField] private float grabRadius = 0.25f;

        [Header("Joint Speeds & Limits (Degrees)")]
        [SerializeField] private float baseSpeed = 65f;
        [SerializeField] private float shoulderSpeed = 50f;
        [SerializeField] private float elbowSpeed = 60f;
        [SerializeField] private Vector2 shoulderAngleRange = new Vector2(-45f, 55f);
        [SerializeField] private Vector2 elbowAngleRange = new Vector2(-65f, 65f);

        [Header("Gripper Visuals")]
        [SerializeField] private float fingerOpenAngle = 25f;
        [SerializeField] private float fingerClosedAngle = -5f;
        [SerializeField] private float fingerLerpSpeed = 10f;
        [SerializeField] private bool invertRightFinger = true;

        private Quaternion _leftInitialRot;
        private Quaternion _rightInitialRot;

        [Header("Simulation & Procedure")]
        [SerializeField] private GrabbablePiece targetPiece;
        [SerializeField] private Transform dropZoneCenter;
        [SerializeField] private float dropZoneRadius = 0.45f;

        private float _baseAngle;
        private float _shoulderAngle;
        private float _elbowAngle;
        private float _gripperClosedAmount;
        private GrabbablePiece _heldPiece;

        private static readonly Collider[] OverlapBuffer = new Collider[8];

        public ProcedureStep CurrentStep { get; private set; } = ProcedureStep.Step1_GrabPiece;
        public bool IsHoldingPiece => _heldPiece != null;
        public string StatusMessage { get; private set; } = "Paso 1/3: Acerca la pinza a la pieza y ciérrala.";

        public event Action<ProcedureStep, string> OnProcedureUpdated;

        private void Start()
        {
            if (leftFinger != null) _leftInitialRot = leftFinger.localRotation;
            if (rightFinger != null) _rightInitialRot = rightFinger.localRotation;

            CacheInitialAngles();
            SetStatus(ProcedureStep.Step1_GrabPiece, "Paso 1/3: Acerca la pinza a la pieza y ciérrala.");
        }

        private void Update()
        {
            if (commandBuffer == null) return;

            if (commandBuffer.ResetPressedThisFrame)
            {
                ResetSimulation();
                return;
            }

            ApplyJointMovement(commandBuffer.JointDeltas, Time.deltaTime);
            ApplyGripperInput(commandBuffer.GripperCommand, commandBuffer.GrabTogglePressedThisFrame, Time.deltaTime);
            EvaluateProcedure();
        }

        private void CacheInitialAngles()
        {
            _baseAngle = baseJoint != null ? NormalizeAngle(baseJoint.localEulerAngles.y) : 0f;
            _shoulderAngle = shoulderJoint != null ? NormalizeAngle(shoulderJoint.localEulerAngles.x) : 0f;
            _elbowAngle = elbowJoint != null ? NormalizeAngle(elbowJoint.localEulerAngles.x) : 0f;
        }

        private void ApplyJointMovement(Vector3 deltas, float dt)
        {
            if (baseJoint != null && Mathf.Abs(deltas.x) > 0.001f)
            {
                _baseAngle += deltas.x * baseSpeed * dt;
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
        }

        private void ApplyGripperInput(float gripAxis, bool togglePressed, float dt)
        {
            if (togglePressed)
            {
                if (_heldPiece != null)
                {
                    ReleasePiece();
                    _gripperClosedAmount = 0f;
                }
                else
                {
                    TryGrabPiece();
                    _gripperClosedAmount = _heldPiece != null ? 1f : (_gripperClosedAmount > 0.5f ? 0f : 1f);
                }
            }
            else if (Mathf.Abs(gripAxis) > 0.01f)
            {
                _gripperClosedAmount = Mathf.Clamp01(_gripperClosedAmount + gripAxis * dt * 2.5f);

                if (_gripperClosedAmount > 0.7f && _heldPiece == null)
                    TryGrabPiece();
                else if (_gripperClosedAmount < 0.2f && _heldPiece != null)
                    ReleasePiece();
            }

            float targetFingerAngle = Mathf.Lerp(fingerOpenAngle, fingerClosedAngle, _gripperClosedAmount);
            float rightAngle = invertRightFinger ? -targetFingerAngle : targetFingerAngle;

            if (leftFinger != null)
            {
                Quaternion targetLeft = _leftInitialRot * Quaternion.Euler(targetFingerAngle, 0f, 0f);
                leftFinger.localRotation = Quaternion.Lerp(leftFinger.localRotation, targetLeft, dt * fingerLerpSpeed);
            }

            if (rightFinger != null)
            {
                Quaternion targetRight = _rightInitialRot * Quaternion.Euler(rightAngle, 0f, 0f);
                rightFinger.localRotation = Quaternion.Lerp(rightFinger.localRotation, targetRight, dt * fingerLerpSpeed);
            }
        }

        private void TryGrabPiece()
        {
            if (gripAttachPoint == null) return;

            int count = Physics.OverlapSphereNonAlloc(gripAttachPoint.position, grabRadius, OverlapBuffer);
            for (int i = 0; i < count; i++)
            {
                if (OverlapBuffer[i].TryGetComponent(out GrabbablePiece piece) && !piece.IsHeld)
                {
                    _heldPiece = piece;
                    piece.AttachTo(gripAttachPoint);
                    break;
                }
            }
        }

        private void ReleasePiece()
        {
            if (_heldPiece == null) return;

            _heldPiece.Release();
            _heldPiece = null;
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
                    SetStatus(ProcedureStep.Step1_GrabPiece, "Pieza soltada antes de tiempo. Vuelve a agarrarla.");
                    return;
                }

                if (dropZoneCenter != null && Vector3.Distance(_heldPiece.transform.position, dropZoneCenter.position) <= dropZoneRadius)
                {
                    SetStatus(ProcedureStep.Step3_PlaceOrVerify, "Paso 3/3: Suelta la pieza dentro de la zona objetivo.");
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
                    SetStatus(ProcedureStep.Step1_GrabPiece, "Pieza soltada fuera de zona (cayó). Recógela para reintentar.");
                }
            }
        }

        public void ResetSimulation()
        {
            ReleasePiece();
            _gripperClosedAmount = 0f;
            if (targetPiece != null)
                targetPiece.ResetPiece();

            SetStatus(ProcedureStep.Step1_GrabPiece, "Simulación reiniciada. Paso 1/3: agarra la pieza.");
        }

        private void SetStatus(ProcedureStep step, string message)
        {
            CurrentStep = step;
            StatusMessage = message;
            OnProcedureUpdated?.Invoke(CurrentStep, StatusMessage);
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
                Gizmos.DrawWireSphere(gripAttachPoint.position, grabRadius);
            }

            if (dropZoneCenter != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(dropZoneCenter.position, dropZoneRadius);
            }
        }
    }
}