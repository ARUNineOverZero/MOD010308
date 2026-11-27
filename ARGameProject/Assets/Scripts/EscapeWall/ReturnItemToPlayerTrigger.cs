using EscapeWall.PlayerComponents.Interaction;
using UnityEngine;

namespace EscapeWall
{
    public class ReturnItemToPlayerTrigger : MonoBehaviour
    {
        public void OnTriggerExit(Collider other)
        {
            Rigidbody attachedRigidbody;
            var interactable = other.GetComponentInParent<IInteractable>();

            if(interactable != null)
            {
                //attachedRigidbody = ((Component)interactable).GetComponent<Rigidbody>();
                GameManager.Instance.Player.PlayerHand.Drop(interactable);
                interactable.ReturnToStart();
            }
            else
                other.transform.position = GameManager.Instance.Player.transform.position;
            
            attachedRigidbody = other.attachedRigidbody;
            if (attachedRigidbody != null)
            {
                attachedRigidbody.linearVelocity = Vector3.zero;
                attachedRigidbody.angularVelocity = Vector3.zero;
            }
        }
    }
}