using UnityEngine;

namespace RoboticArmSimulator.Core
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class GrabbablePiece : MonoBehaviour
    {
        private Rigidbody _rb;
        private Vector3 _initialPosition;
        private Quaternion _initialRotation;
        private Transform _originalParent;

        public bool IsHeld { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _initialPosition = transform.position;
            _initialRotation = transform.rotation;
            _originalParent = transform.parent;
        }

        public void AttachTo(Transform gripAnchor)
        {
            IsHeld = true;
            _rb.isKinematic = true;
            _rb.useGravity = false;
            transform.SetParent(gripAnchor, worldPositionStays: true);
        }

        public void Release()
        {
            if (!IsHeld) return;

            IsHeld = false;
            transform.SetParent(_originalParent, worldPositionStays: true);
            _rb.isKinematic = false;
            _rb.useGravity = true;
        }

        public void ResetPiece()
        {
            IsHeld = false;
            transform.SetParent(_originalParent, worldPositionStays: false);
            _rb.isKinematic = true;
            _rb.useGravity = false;
            transform.SetLocalPositionAndRotation(_initialPosition, _initialRotation);
            _rb.isKinematic = false;
            _rb.useGravity = true;
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }
    }
}