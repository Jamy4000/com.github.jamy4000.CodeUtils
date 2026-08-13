using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodeUtils.FiniteStateMachine.Sample
{
    /// <summary>
    /// Thin MonoBehaviour adapter over <see cref="GameStateFSM"/>.
    /// <para>
    /// Builds one runtime state per authored <see cref="BaseGameStateData"/> asset, hands the
    /// list to the FSM, and pumps its manual update loops.
    /// </para>
    /// </summary>
    public sealed class GameStateManager : MonoBehaviour
    {
        [SerializeField] private BaseGameStateData[] _gameStateDatas;
        [SerializeField] private GameStateID _defaultState;

        private GameStateFSM _fsm;

        /// <summary>
        /// Raised every time a new state starts, including the default state on startup.
        /// </summary>
        public event Action<GameStateID> StateChanged;

        /// <summary>
        /// False when the assigned state data failed validation and no FSM could be built.
        /// </summary>
        public bool IsReady => _fsm != null;

        public GameStateID CurrentState => _fsm?.ActiveState != null ? _fsm.ActiveState.StateEnum : _defaultState;

        private void Awake()
        {
            if (!TryBuildStates(out List<BaseGameStateSystem> states, out BaseGameStateSystem defaultState))
            {
                enabled = false;
                return;
            }

            _fsm = new GameStateFSM(defaultState, states);
            _fsm.RegisterStateStartedCallback(OnStateStarted);
            _fsm.Initialize();
        }

        private void Update()
        {
            _fsm.ManualUpdate();
        }

        private void LateUpdate()
        {
            _fsm.ManualLateUpdate();
        }

        private void OnDestroy()
        {
            if (_fsm != null)
            {
                _fsm.UnregisterStateStartedCallback(OnStateStarted);
                _fsm.Dispose();
                _fsm = null;
            }

            StateChanged = null;
        }

        private void OnStateStarted(GameStateID newState)
        {
            StateChanged?.Invoke(newState);
        }

        /// <summary>
        /// Queues a transition to <paramref name="newState"/>. The FSM applies it on the next
        /// late update, so the current state still receives the rest of this frame.
        /// </summary>
        public void RequestState(GameStateID newState)
        {
            if (_fsm == null)
                return;

            BaseGameStateSystem activeState = _fsm.ActiveState;
            if (activeState.StateEnum == newState)
                return;

            // Pre-validated so an illegal request is a logged error rather than an exception
            // thrown out of the FSM's AddPendingState.
            if (!activeState.HasPossibleTransitionsTo(newState))
            {
                Debug.LogError($"State {activeState.StateEnum} has no authored transition to {newState}.", this);
                return;
            }

            if (!_fsm.TryGetState(newState, out BaseGameStateSystem targetState))
            {
                Debug.LogError($"No state registered for {newState}.", this);
                return;
            }

            if (!targetState.CanBeEntered())
            {
                Debug.LogWarning($"State {newState} refused entry; staying in {activeState.StateEnum}.", this);
                return;
            }

            targetState.RaiseRequestEnter();
            activeState.AllowExit();
        }

        private bool TryBuildStates(out List<BaseGameStateSystem> states, out BaseGameStateSystem defaultState)
        {
            states = null;
            defaultState = null;

            if (_gameStateDatas == null || _gameStateDatas.Length == 0)
            {
                Debug.LogError($"{nameof(GameStateManager)} has no game state data assigned.", this);
                return false;
            }

            states = new List<BaseGameStateSystem>(_gameStateDatas.Length);
            HashSet<GameStateID> registeredIds = new HashSet<GameStateID>(_gameStateDatas.Length);

            for (int i = 0; i < _gameStateDatas.Length; i++)
            {
                BaseGameStateData data = _gameStateDatas[i];

                if (data == null)
                {
                    Debug.LogError($"{nameof(GameStateManager)} has a null game state data at index {i}.", this);
                    return false;
                }

                if (!registeredIds.Add(data.StateID))
                {
                    Debug.LogError($"Duplicate game state {data.StateID} (asset '{data.name}').", this);
                    return false;
                }

                if (data.AllowedTransitions.Count == 0)
                    Debug.LogWarning($"State {data.StateID} (asset '{data.name}') has no allowed transitions and is a dead end.", this);

                BaseGameStateSystem system = data.CreateSystem();
                states.Add(system);

                if (data.StateID == _defaultState)
                    defaultState = system;
            }

            if (defaultState == null)
            {
                defaultState = states[0];
                Debug.LogWarning($"Default game state {_defaultState} not found, using first entry instead: {defaultState.StateEnum}.", this);
            }

            return true;
        }
    }
}
