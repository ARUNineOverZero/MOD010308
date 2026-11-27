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

            Vector3 toObject = other.transform.position - transform.position;
            float side = Vector3.Dot(toObject, _direction.normalized);

            Vector3 forceDir = side >= 0f ? _direction.normalized : -_direction.normalized;

            rb.AddForce(forceDir * _forceStrength, ForceMode.VelocityChange);
        }
    }
}