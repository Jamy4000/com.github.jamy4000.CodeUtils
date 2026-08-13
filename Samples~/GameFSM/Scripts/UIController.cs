using UnityEngine;

namespace CodeUtils.FiniteStateMachine.Sample
{
    public class UIController : MonoBehaviour
    {
        [SerializeField] private GameStateManager _gameStateManager;
        [SerializeField] private UnityEngine.UI.Text _currentStateText;
        [SerializeField] private UnityEngine.UI.Button _playingButton;
        [SerializeField] private UnityEngine.UI.Button _gameOverButton;
        [SerializeField] private UnityEngine.UI.Button _pauseButton;

        private void Awake()
        {
            _playingButton.onClick.AddListener(() => SetCurrentState(GameStateID.Playing));
            _gameOverButton.onClick.AddListener(() => SetCurrentState(GameStateID.GameOver));
            _pauseButton.onClick.AddListener(() => SetCurrentState(GameStateID.Paused));
        }

        private void Start()
        {
            // The manager disables itself when its state data fails validation, in which case
            // there is no FSM to listen to.
            if (_gameStateManager == null || _gameStateManager.FSM == null)
            {
                Debug.LogError($"{nameof(UIController)} has no usable {nameof(GameStateManager)}.", this);
                enabled = false;
                return;
            }

            _gameStateManager.FSM.RegisterStateStartedCallback(OnNewStateStarted);
            OnNewStateStarted(_gameStateManager.CurrentState);
        }

        private void OnDestroy()
        {
            // Destruction order between GameObjects is undefined: the manager may already have
            // been destroyed and cleared its FSM.
            if (_gameStateManager != null && _gameStateManager.FSM != null)
                _gameStateManager.FSM.UnregisterStateStartedCallback(OnNewStateStarted);

            _playingButton.onClick.RemoveAllListeners();
            _gameOverButton.onClick.RemoveAllListeners();
            _pauseButton.onClick.RemoveAllListeners();
        }

        private void SetCurrentState(GameStateID newState)
        {
            _gameStateManager.RequestState(newState);
        }

        private void OnNewStateStarted(GameStateID newState)
        {
            _currentStateText.text = "Current State: " + newState.ToString();
        }
    }
}
