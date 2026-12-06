// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace RoboticArmSimulator.Core
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class GrabbablePiece : MonoBehaviour
    {
        [SerializeField] private LayerMask groundLayer;

        private Rigidbody _rb;
        private FixedJoint _activeJoint;
        private Vector3 _initialLocalPosition;
        private Quaternion _initialLocalRotation;
        private Transform _originalParent;

        private bool _leftFingerContact;
        private bool _rightFingerContact;
        private Collider _leftFingerCollider;
        private Collider _rightFingerCollider;

        public bool IsHeld => _activeJoint != null;
        public bool LeftFingerContact => _leftFingerContact;
        public bool RightFingerContact => _rightFingerContact;
        public bool IsTouchedByBothFingers => _leftFingerContact && _rightFingerContact;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _initialLocalPosition = transform.localPosition;
            _initialLocalRotation = transform.localRotation;
            _originalParent = transform.parent;
        }

        public void RegisterFingerColliders(Collider leftCollider, Collider rightCollider)
        {
            _leftFingerCollider = leftCollider;
            _rightFingerCollider = rightCollider;
        }

        public void ClearFingerContacts()
        {
            _leftFingerContact = false;
            _rightFingerContact = false;
        }

        public void SetFingerCollisionsIgnored(Collider leftFinger, Collider rightFinger, bool ignore)
        {
            var myColliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < myColliders.Length; i++)
            {
                var c = myColliders[i];
                if (c == null) continue;
                if (leftFinger != null) Physics.IgnoreCollision(c, leftFinger, ignore);
                if (rightFinger != null) Physics.IgnoreCollision(c, rightFinger, ignore);
            }
        }

        public void SetGroundCollisionIgnored(bool ignore)
        {
            if (groundLayer.value == 0) return;

            var myColliders = GetComponentsInChildren<Collider>();
            var allColliders = FindObjectsByType<Collider>(FindObjectsSortMode.None);

            for (int i = 0; i < myColliders.Length; i++)
            {
                var mine = myColliders[i];
                if (mine == null) continue;

                for (int j = 0; j < allColliders.Length; j++)
                {
                    var other = allColliders[j];
                    if (other == null || other.gameObject == gameObject) continue;
                    if (((1 << other.gameObject.layer) & groundLayer.value) != 0)
                    {
                        Physics.IgnoreCollision(mine, other, ignore);
                    }
                }
            }
        }

        private void OnCollisionEnter(Collision collision) => UpdateFingerContact(collision.collider, true);
        private void OnCollisionStay(Collision collision) => UpdateFingerContact(collision.collider, true);
        private void OnCollisionExit(Collision collision) => UpdateFingerContact(collision.collider, false);

        private void UpdateFingerContact(Collider other, bool isTouching)
        {
            if (other == null) return;

            if (_leftFingerCollider != null && (other == _leftFingerCollider || other.transform.IsChildOf(_leftFingerCollider.transform)))
            {
                _leftFingerContact = isTouching;
            }
            else if (_rightFingerCollider != null && (other == _rightFingerCollider || other.transform.IsChildOf(_rightFingerCollider.transform)))
            {
                _rightFingerContact = isTouching;
            }
        }

        public void AttachWithJoint(Rigidbody gripperBody)
        {
            if (IsHeld || gripperBody == null) return;

            SetGroundCollisionIgnored(true);

            _rb.isKinematic = false;
            _rb.useGravity = true;

            _activeJoint = gameObject.AddComponent<FixedJoint>();
            _activeJoint.connectedBody = gripperBody;
            _activeJoint.breakForce = Mathf.Infinity;
            _activeJoint.breakTorque = Mathf.Infinity;
        }

        public void Release()
        {
            if (_activeJoint != null)
            {
                Destroy(_activeJoint);
                _activeJoint = null;
            }

            SetGroundCollisionIgnored(false);
            ClearFingerContacts();
            _rb.isKinematic = false;
            _rb.useGravity = true;
            _rb.WakeUp();
        }

        public void ResetPiece()
        {
            Release();
            transform.SetParent(_originalParent, worldPositionStays: false);
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            transform.SetLocalPositionAndRotation(_initialLocalPosition, _initialLocalRotation);
            _rb.WakeUp();
        }
    }
}