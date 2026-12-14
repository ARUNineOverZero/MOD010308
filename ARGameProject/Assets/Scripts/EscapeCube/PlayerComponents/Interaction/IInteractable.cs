using UnityEngine;
using UnityEngine.Events;

namespace EscapeCube.PlayerComponents.Interaction
{
    public interface IInteractable 
    {
        public InteractionState State {get;}
        void BeginInteract();
        void BeginInteract(Vector3 screenPosition, float radius);
        void MoveInteract(Vector3 screenPosition, float radius) { }
        void EndInteraction();

        void ReturnToStart();
    }
    public interface IButtonInteractable 
    {
        string ButtonText {get;}

        bool CanButtonInteract {get; }
        void Interact();
    }

    public enum InteractionState
    {
        None, 
        Began,
        Ended
    }
}