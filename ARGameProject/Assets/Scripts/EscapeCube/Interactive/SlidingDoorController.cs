using UnityEngine;
using UnityEngine.Events;

namespace EscapeWall.Interactive
{
    public class SlidingDoorController : MonoBehaviour
    {
        [Header("Door & Side")]
        [SerializeField] private SlidingDoor _slidingDoor;
        [Tooltip("Which side of the wall the player must be on (Back = Player A, Front = Player B, None = either side).")]
        [SerializeField] private Side _requiredSide = Side.None;

        [Header("Conditions")]
        [Tooltip("All assigned hatches must be closed for this door to open.")]
        [SerializeField] private WallHatch[] _hatches;
        [Tooltip("Optional: if assigned, this key socket must be activated.")]
        [SerializeField] private WallKeySocket _keySocket;
        [Tooltip("Optional: if assigned, this weighted table must reach its target mass.")]
        [SerializeField] private WeightedTable _weightedTable;

        [Header("Events")]
        public UnityEvent OnConditionsMet;
        public UnityEvent OnConditionsLost;
        public UnityEvent OnFirstUnlocked;

        private TheWall _theWall;
        private bool _lastShouldOpen;
        private bool _hasEvaluated;
        private bool _firstUnlockedFired;

        private Side ActiveSide =>
            _theWall != null
                ? _theWall.ActivePlayerSide
                : GameManager.Instance != null
                    ? GameManager.Instance.ActivePlayerSide
                    : Side.None;

        public bool IsHatchClosed
        {
            get
            {
                if (_hatches == null || _hatches.Length == 0)
                    return true;

                foreach (WallHatch hatch in _hatches)
                {
                    if (hatch != null && (hatch.IsOpen || !hatch.IsFullyClosed))
                        return false;
                }

                return true;
            }
        }

        public bool AreConditionsMet
        {
            get
            {
                if (_keySocket == null && _weightedTable == null)
                    return false;

                if (_requiredSide != Side.None && ActiveSide != _requiredSide)
                {
                    return false;
                }

                if (!IsHatchClosed)
                    return false;

                if (_keySocket != null && !_keySocket.IsActivated)
                    return false;

                if (_weightedTable != null && !_weightedTable.IsTriggered)
                    return false;

                return true;
            }
        }

        private void Awake()
        {
            if (_slidingDoor == null)
                _slidingDoor = GetComponent<SlidingDoor>();

            _theWall = GetComponentInParent<TheWall>();
        }

        private void Update()
        {
            EvaluateDoorState();
        }

        public void EvaluateDoorState()
        {
            if (_slidingDoor == null || !_slidingDoor.gameObject.activeInHierarchy)
                return;

            if (_requiredSide != Side.None && ActiveSide != _requiredSide)
            {
                return;
            }

            bool shouldOpen = AreConditionsMet;

            if (shouldOpen)
            {
                _slidingDoor.Open();

                if (!_firstUnlockedFired)
                {
                    _firstUnlockedFired = true;
                    OnFirstUnlocked?.Invoke();
                }
            }
            else
            {
                _slidingDoor.Close();
            }

            if (!_hasEvaluated || shouldOpen != _lastShouldOpen)
            {
                _hasEvaluated = true;
                _lastShouldOpen = shouldOpen;

                if (shouldOpen)
                    OnConditionsMet?.Invoke();
                else
                    OnConditionsLost?.Invoke();
            }
        }
    }
}
