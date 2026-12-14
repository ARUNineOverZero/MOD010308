using EscapeCube.PlayerComponents.Interaction;
using UnityEngine;

namespace EscapeCube.Items
{
    public class PhysicalItem : MonoBehaviour, IInteractable
    {
        [SerializeField] protected Rigidbody _rigidbody;
        public Rigidbody Rigidbody => _rigidbody;
        protected InteractionState _state = InteractionState.None;
        public InteractionState State => _state;

        private Vector3 _returnPosition;
        private Transform _returnParent;

        protected virtual void Awake()
        {
            if (_rigidbody == null)
                _rigidbody = GetComponent<Rigidbody>();

            _returnParent = transform.parent;
            _returnPosition = transform.localPosition;
        }

        public virtual void BeginInteract()
        {
        }

        public virtual void BeginInteract(Vector3 screenPosition, float radius)
        {
            _state = InteractionState.Began;
            GameManager.Instance.Player.PlayerHand.SetInHand(this, screenPosition, radius);
        }

        public virtual void MoveInteract(Vector3 screenPosition, float radius)
        {
        }

        public virtual void EndInteraction()
        {
            if (_state == InteractionState.None || _state == InteractionState.Ended)
                return;

            _state = InteractionState.None;
            GameManager.Instance.Player.PlayerHand.Drop(this);
        }

        public void DisableRigidBody()
        {
            _rigidbody.interpolation = RigidbodyInterpolation.None;
            _rigidbody.isKinematic = true;
            _rigidbody.detectCollisions = false;
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
        }

        public void EnableRigidbody()
        {
            _rigidbody.isKinematic = false;
            _rigidbody.detectCollisions = true;
            _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rigidbody.WakeUp();
        }

        public virtual void ReturnToStart()
        {
            transform.parent = _returnParent;
            transform.localPosition = _returnPosition;
        }
    }
}
