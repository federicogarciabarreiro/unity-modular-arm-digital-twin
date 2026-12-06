using UnityEngine;
using UnityEngine.EventSystems;
using RoboticArmSimulator.Input;

namespace RoboticArmSimulator.UI
{
    public enum ArmAxisTarget
    {
        Base = 0,
        Shoulder = 1,
        Elbow = 2,
        GripperYaw = 3,
        GripperOpenClose = 4
    }

    public sealed class HoldAxisButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private ArmCommandBuffer commandBuffer;
        [SerializeField] private ArmAxisTarget targetAxis = ArmAxisTarget.Base;
        [SerializeField, Range(-1f, 1f)] private float direction = 1f;

        private bool _isHeld;

        public void OnPointerDown(PointerEventData eventData)
        {
            _isHeld = true;
            ApplyValue(direction);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_isHeld)
                Release();
        }

        private void OnDisable()
        {
            Release();
        }

        private void Release()
        {
            _isHeld = false;
            ApplyValue(0f);
        }

        private void ApplyValue(float value)
        {
            if (commandBuffer == null) return;

            switch (targetAxis)
            {
                case ArmAxisTarget.Base:
                    commandBuffer.SetUiBase(value);
                    break;
                case ArmAxisTarget.Shoulder:
                    commandBuffer.SetUiShoulder(value);
                    break;
                case ArmAxisTarget.Elbow:
                    commandBuffer.SetUiElbow(value);
                    break;
                case ArmAxisTarget.GripperYaw:
                    commandBuffer.SetUiGripperYaw(value);
                    break;
                case ArmAxisTarget.GripperOpenClose:
                    commandBuffer.SetUiGripOpenClose(value);
                    break;
            }
        }
    }
}