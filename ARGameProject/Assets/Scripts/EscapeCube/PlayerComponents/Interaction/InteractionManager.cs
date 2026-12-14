using System;
using TMPro;
using UnityEngine;

namespace EscapeCube.PlayerComponents.Interaction
{
    public class InteractionManager : MonoBehaviour
    {
        private IInteractable _currentInteraction;
        public IInteractable CurrentInteraction => _currentInteraction;

        private IButtonInteractable _buttonInteract;
        public IButtonInteractable ButtonInteract => _buttonInteract;

        [SerializeField] private GameObject _button;

        [SerializeField] private TextMeshProUGUI _buttonText;

        public void HoverInteract(IButtonInteractable buttonInteract)
        {
            if (buttonInteract != null && !buttonInteract.CanButtonInteract) buttonInteract = null;
            if (buttonInteract == _buttonInteract)
            {
                if (_buttonInteract != null && _buttonText != null)
                    _buttonText.text = _buttonInteract.ButtonText;
                return;
            }

            _buttonInteract = buttonInteract;

            if (_buttonInteract == null)
                _button.SetActive(false);
            else
            {
                _buttonText.text = _buttonInteract.ButtonText;
                _button.SetActive(true);
            }
        }

        private void RemoveButtonAndUnhookEvent()
        {
            _button.SetActive(false);

        }

        public void InteractButtonPressed() => _buttonInteract?.Interact();

        public void BeginInteraction(IInteractable interactable, Vector3 screenPosition, float radius)
        {
            if (interactable == null) return;

            interactable.BeginInteract(screenPosition, radius);
            _currentInteraction = interactable;
        }

        public void EndInteraction()
        {
            if (_currentInteraction == null || _currentInteraction.State == InteractionState.Ended) return;

            _currentInteraction.EndInteraction();
            _currentInteraction = null;
        }

        public void MoveInteraction()
        {

        }

        public void MoveInteraction(Vector3 screenPosition, float radius)
        {
            if (_currentInteraction == null || _currentInteraction.State == InteractionState.Ended) return;

            _currentInteraction.MoveInteract(screenPosition, radius);
        }
    }
}