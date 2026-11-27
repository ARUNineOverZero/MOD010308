using UnityEngine;

namespace EscapeWall
{
    public class VaccumTrigger : MonoBehaviour
    {
        [SerializeField] private Vector3 _direction = Vector3.forward;
        [SerializeField] private float _forceStrength = 10f;

        private void OnTriggerEnter(Collider other)
        {
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null) return;

            var localPosition = transform.InverseTransformPoint(other.transform.position);

            Vector3 toObject = localPosition;
            float side = Vector3.Dot(toObject, _direction.normalized);

            var direction = transform.TransformDirection(_direction);

            Vector3 forceDir = side >= 0f ? direction.normalized : -direction.normalized;

            rb.AddForce(forceDir * _forceStrength, ForceMode.VelocityChange);
        }
    }
}