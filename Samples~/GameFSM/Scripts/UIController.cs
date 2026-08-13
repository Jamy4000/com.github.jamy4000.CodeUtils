using UnityEngine;
using UnityEngine.UI;

namespace CodeUtils.FiniteStateMachine.Sample
{
    /// <summary>
    /// Drives <see cref="GameStateManager"/> from three buttons and mirrors the active state
    /// into a label. Talks to the manager's public surface only; the FSM itself stays private.
    /// </summary>
    public sealed class UIController : MonoBehaviour
    {
        [SerializeField] private GameStateManager _gameStateManager;
        [SerializeField] private Text _currentStateText;
        [SerializeField] private Button _playingButton;
        [SerializeField] private Button _gameOverButton;
        [SerializeField] private Button _pauseButton;

        private void Awake()
        {
            if (_gameStateManager == null || _currentStateText == null ||
                _playingButton == null || _gameOverButton == null || _pauseButton == null)
            {
                Debug.LogError($"{nameof(UIController)} is missing a serialized reference.", this);
                enabled = false;
                return;
            }

            // Method groups rather than lambdas, so each listener can be removed individually
            // instead of clearing listeners the scene may also have assigned.
            _playingButton.onClick.AddListener(OnPlayingClicked);
            _gameOverButton.onClick.AddListener(OnGameOverClicked);
            _pauseButton.onClick.AddListener(OnPauseClicked);
        }

        private void OnEnable()
        {
            _gameStateManager.StateChanged += OnStateChanged;
            RefreshLabel();
        }

        private void OnDisable()
        {
            _gameStateManager.StateChanged -= OnStateChanged;
        }

        private void Start()
        {
            // Depending on scene load order, OnEnable may have run before the manager's Awake
            // built its FSM. By Start every Awake has completed.
            RefreshLabel();
        }

        private void OnDestroy()
        {
            if (_playingButton != null)
                _playingButton.onClick.RemoveListener(OnPlayingClicked);

            if (_gameOverButton != null)
                _gameOverButton.onClick.RemoveListener(OnGameOverClicked);

            if (_pauseButton != null)
                _pauseButton.onClick.RemoveListener(OnPauseClicked);
        }

        private void OnPlayingClicked() => SetCurrentState(GameStateID.Playing);

        private void OnGameOverClicked() => SetCurrentState(GameStateID.GameOver);

        private void OnPauseClicked() => SetCurrentState(GameStateID.Paused);

        private void SetCurrentState(GameStateID newState)
        {
            _gameStateManager.RequestState(newState);
        }

        private void OnStateChanged(GameStateID newState)
        {
            SetLabel(newState);
        }

        private void RefreshLabel()
        {
            if (!_gameStateManager.IsReady)
                return;

            SetLabel(_gameStateManager.CurrentState);
        }

        private void SetLabel(GameStateID state)
        {
            _currentStateText.text = "Current State: " + state.ToString();
        }
    }
}
