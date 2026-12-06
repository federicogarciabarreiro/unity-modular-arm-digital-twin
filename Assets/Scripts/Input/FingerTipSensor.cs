using UnityEngine;

namespace RoboticArmSimulator.Core
{
    public sealed class FingerTipSensor : MonoBehaviour
    {
        public GrabbablePiece TouchedPiece { get; private set; }
        public bool IsTouchingPiece => TouchedPiece != null;

        private void OnTriggerEnter(Collider other)
        {
            TryRegisterPiece(other);
        }

        private void OnTriggerStay(Collider other)
        {
            if (TouchedPiece == null)
            {
                TryRegisterPiece(other);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (TouchedPiece == null) return;

            if (other.gameObject == TouchedPiece.gameObject ||
                (other.attachedRigidbody != null && other.attachedRigidbody.gameObject == TouchedPiece.gameObject))
            {
                TouchedPiece = null;
            }
        }

        private void TryRegisterPiece(Collider other)
        {
            if (other.TryGetComponent(out GrabbablePiece piece))
            {
                TouchedPiece = piece;
            }
            else if (other.attachedRigidbody != null && other.attachedRigidbody.TryGetComponent(out GrabbablePiece rbPiece))
            {
                TouchedPiece = rbPiece;
            }
        }
    }
}