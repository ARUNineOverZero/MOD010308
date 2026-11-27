using EscapeWall.PlayerComponents.Interaction;
using UnityEngine;
using UnityEngine.Animations;

namespace EscapeWall
{
    public class VaccumTrigger : MonoBehaviour
    {
        [SerializeField] private Axis _axis = Axis.X;
        [SerializeField] private bool _invert = false;
        [SerializeField] private float _forceStrength = 1f;

        private Vector3 _lastForceDirection;

        private void OnTriggerEnter(Collider other)
        {
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null) return;

            if (other.TryGetComponent(out IInteractable interactable))
                GameManager.Instance.Player.PlayerHand.Drop(interactable);

            Vector3 localPos = transform.InverseTransformPoint(other.transform.position);

            bool isNegativeSide = GetIsNegativeSide(localPos);

            Vector3 localDir = GetAxisDirection();

            if (isNegativeSide == _invert)
                localDir = -localDir;

            Vector3 worldForceDir = transform.TransformDirection(localDir);
            _lastForceDirection = worldForceDir;
            rb.AddForce(worldForceDir * _forceStrength, ForceMode.VelocityChange);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 localDir = GetAxisDirection();
            var direction = transform.TransformDirection(localDir);

            switch (_axis)
            {
                case Axis.X:
                    Gizmos.color = Color.red;
                    break;
                case Axis.Y:
                    Gizmos.color = Color.green;
                    break;
                case Axis.Z:
                    Gizmos.color = Color.blue;
                    break;
                default:
                    break;
            }

            Gizmos.DrawRay(transform.position, direction * 2);
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(transform.position, _lastForceDirection * 2);
            
        }

        private bool GetIsNegativeSide(Vector3 localPosition)
        {
            switch (_axis)
            {
                case Axis.X:
                    return localPosition.x < 0f;
                case Axis.Y:
                    return localPosition.y < 0f;
                case Axis.Z:
                    return localPosition.z < 0f;
                default:
                    return false;
            }
        }

        private Vector3 GetAxisDirection()
        {
            switch (_axis)
            {
                case Axis.X: return Vector3.right;
                case Axis.Y: return Vector3.up;
                case Axis.Z: return Vector3.forward;
                default: return Vector3.forward;
            }
        }
    }
}