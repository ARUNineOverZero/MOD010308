using System.Collections.Generic;
using EscapeCube.Items;
using EscapeCube.PlayerComponents.Interaction;
using UnityEngine;
using UnityEngine.Animations;

namespace EscapeCube
{
    public class VaccumTrigger : MonoBehaviour
    {
        [SerializeField] private Axis _axis = Axis.X;
        [SerializeField] private bool _invert = false;
        [SerializeField] private float _forceStrength = 1f;

        private readonly Dictionary<Rigidbody, int> _activeBodies = new();
        private Vector3 _lastForceDirection;

        private void OnDisable()
        {
            _activeBodies.Clear();
        }

        private void OnTriggerEnter(Collider other)
        {
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null) return;

            if (_activeBodies.TryGetValue(rb, out int count))
            {
                _activeBodies[rb] = count + 1;
                return;
            }

            IInteractable interactable = other.GetComponentInParent<IInteractable>();

            if (interactable is Book book && book.IsOpen)
                return;

            var hand = GameManager.Instance != null && GameManager.Instance.Player != null
                ? GameManager.Instance.Player.PlayerHand
                : null;

            if (hand != null && hand.IsHoldLocked && hand.InHand == interactable)
                return;

            _activeBodies[rb] = 1;

            if (interactable != null && hand != null)
            {
                hand.Drop(interactable);
                if (GameManager.Instance.Player.InteractionManager != null
                    && GameManager.Instance.Player.InteractionManager.CurrentInteraction == interactable)
                {
                    GameManager.Instance.Player.InteractionManager.EndInteraction();
                }
            }

            Vector3 localPos = transform.InverseTransformPoint(rb.worldCenterOfMass);

            bool isNegativeSide = GetIsNegativeSide(localPos);

            Vector3 localDir = GetAxisDirection();

            if (isNegativeSide == _invert)
                localDir = -localDir;

            Vector3 worldForceDir = transform.TransformDirection(localDir);
            _lastForceDirection = worldForceDir;

            rb.linearVelocity = Vector3.zero;
            rb.AddForce(worldForceDir * _forceStrength, ForceMode.VelocityChange);
        }

        private void OnTriggerExit(Collider other)
        {
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null || !_activeBodies.TryGetValue(rb, out int count))
                return;

            count--;
            if (count <= 0)
                _activeBodies.Remove(rb);
            else
                _activeBodies[rb] = count;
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