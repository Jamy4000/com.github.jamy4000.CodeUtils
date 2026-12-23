using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CodeUtils.FiniteStateMachine
{
    [NoAutoStaticsCleanup]
    public abstract class FSM<TState, TStateEnum> : System.IDisposable
        where TState : class, IFSMState<TStateEnum>
        where TStateEnum : struct, System.Enum
    {
        private static readonly EqualityComparer<TStateEnum> StateComparer = EqualityComparer<TStateEnum>.Default;

        public TState ActiveState { get; private set; }

        /// <summary>
        /// True once <see cref="Initialize"/> has started the default state.
        /// </summary>
        public bool IsInitialized { get; private set; }

        private readonly Dictionary<TStateEnum, TState> _states;
        protected IReadOnlyDictionary<TStateEnum, TState> States => _states;

        private readonly List<TStateEnum> _currentStatePotentialTransitions = new(16);
        private readonly HashSet<TStateEnum> _pendingTransitions = new();

        private System.Action<TStateEnum> _stateStartedEvent;
        private System.Action<TStateEnum> _stateEndedEvent;

        private readonly System.Action<TStateEnum> _cachedAddPendingStateCallback;
        private readonly System.Action _cachedExitCurrentStateCallback;

        private readonly TState _defaultState;

        private bool _explicitExitRequestReceived;
        private bool _isTransitioning;
        private bool _isDisposed;

        /// <summary>
        /// Registers every state but does not start any of them. Call <see cref="Initialize"/>
        /// once the owning object is fully constructed.
        /// <para>
        /// The default state is deliberately not started here: doing so would invoke the
        /// virtual <see cref="StartNewState"/> before a derived constructor body has run.
        /// </para>
        /// </summary>
        protected FSM(TState defaultState, List<TState> states)
        {
            _cachedExitCurrentStateCallback = ExitCurrentState;
            _cachedAddPendingStateCallback = AddPendingState;

            _states = new Dictionary<TStateEnum, TState>(states?.Count ?? 0);

            if (states == null || states.Count == 0)
            {
                Debug.LogError("An FSM was created without any state.");
                return;
            }

            for (int stateIndex = 0; stateIndex < states.Count; stateIndex++)
            {
                RegisterNewState(states[stateIndex]);
            }

            if (defaultState == null)
            {
                Debug.LogError("An FSM was created without a default state.");
                return;
            }

            if (!_states.TryGetValue(defaultState.StateEnum, out TState registered) || !ReferenceEquals(registered, defaultState))
            {
                Debug.LogError($"Default state {defaultState.StateEnum} isn't part of the states this FSM was created with.");
                return;
            }

            _defaultState = defaultState;
        }

        /// <summary>
        /// Starts the default state. Safe to call once; further calls are ignored.
        /// </summary>
        public void Initialize()
        {
            if (IsInitialized || _isDisposed)
                return;

            if (_defaultState == null)
            {
                Debug.LogError("This FSM has no valid default state and cannot be initialized.");
                return;
            }

            IsInitialized = true;
            StartNewState(_defaultState, default);
        }

        public virtual void ManualUpdate()
        {
            if (ActiveState == null)
                return;

            ActiveState.UpdateState();
        }

        public virtual void ManualLateUpdate()
        {
            if (ActiveState == null || _isTransitioning)
                return;

            bool exitWasRequested = _explicitExitRequestReceived;
            if (!exitWasRequested && !ActiveState.CanBeExited())
                return;

            TStateEnum previousStateEnum = ActiveState.StateEnum;

            foreach (var stateEnum in _currentStatePotentialTransitions)
            {
                if (_pendingTransitions.Contains(stateEnum))
                {
                    TransitionTo(_states[stateEnum], previousStateEnum);
                    return;
                }
            }

            // No explicit pending request — check if any registered transition state can be entered
            foreach (var stateEnum in _currentStatePotentialTransitions)
            {
                TState state = _states[stateEnum];
                if (state.CanBeEntered())
                {
                    TransitionTo(state, previousStateEnum);
                    return;
                }
            }

            // Nothing accepted the transition. A state that merely reports it *can* be exited is
            // free to stay put; only an explicit exit request that nothing satisfied is an error.
            if (exitWasRequested)
            {
                _explicitExitRequestReceived = false;
                Debug.LogError($"State {previousStateEnum} requested an exit but no transition target accepted entry. Pending transitions: {string.Join(", ", _pendingTransitions)}");
            }
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;

            if (ActiveState != null)
                StopCurrentState();

            ActiveState = null;

            foreach (TState state in _states.Values)
            {
                state.Dispose();
            }

            _states.Clear();
            _currentStatePotentialTransitions.Clear();
            _pendingTransitions.Clear();
        }

        public bool RegisterNewState(TState stateToRegister)
        {
            if (stateToRegister == null)
            {
                Debug.LogError("Tried to register a null state.");
                return false;
            }

            return RegisterNewState(stateToRegister.StateEnum, stateToRegister);
        }

        public bool RegisterNewState(TStateEnum stateEnum, TState state)
        {
            if (state == null)
            {
                Debug.LogError($"Tried to register a null state for {stateEnum}.");
                return false;
            }

            if (!_states.TryAdd(stateEnum, state))
            {
                Debug.LogError($"State {stateEnum} is already registered.");
                return false;
            }

            return true;
        }

        public bool UnregisterState(TState stateToRemove)
        {
            if (stateToRemove == null)
            {
                Debug.LogError("Tried to unregister a null state.");
                return false;
            }

            return UnregisterState(stateToRemove.StateEnum);
        }

        public bool UnregisterState(TStateEnum stateToRemove)
        {
            if (!_states.TryGetValue(stateToRemove, out TState state))
            {
                Debug.LogError($"State {stateToRemove} isn't registered.");
                return false;
            }

            if (ActiveState != null && StateComparer.Equals(ActiveState.StateEnum, stateToRemove))
            {
                Debug.LogError($"State {stateToRemove} can't be unregistered while it is the active state.");
                return false;
            }

            // The active state may be subscribed to this one as a potential transition target;
            // leaving that subscription in place leaks the delegate and breaks StopCurrentState.
            int transitionIndex = _currentStatePotentialTransitions.IndexOf(stateToRemove);
            if (transitionIndex >= 0)
            {
                state.RequestEnterState -= _cachedAddPendingStateCallback;
                _currentStatePotentialTransitions.RemoveAt(transitionIndex);
            }

            _pendingTransitions.Remove(stateToRemove);
            _states.Remove(stateToRemove);
            return true;
        }

        public bool TryGetState(TStateEnum stateEnum, out TState state)
        {
            return _states.TryGetValue(stateEnum, out state);
        }

        protected virtual void StartNewState(TState newState, TStateEnum oldState)
        {
            ActiveState = newState;
            _explicitExitRequestReceived = false;

            ActiveState.StartState(oldState);
            ActiveState.RequestToExitCurrentState += _cachedExitCurrentStateCallback;

            IReadOnlyList<TStateEnum> allTransitions = ActiveState.GetTransitionsStates();
            if (allTransitions != null)
            {
                for (int i = 0; i < allTransitions.Count; i++)
                {
                    TStateEnum stateEnum = allTransitions[i];

                    if (!_states.TryGetValue(stateEnum, out TState state))
                        continue;

                    // A duplicate entry in the authored transition list would subscribe twice.
                    if (_currentStatePotentialTransitions.Contains(stateEnum))
                        continue;

                    _currentStatePotentialTransitions.Add(stateEnum);
                    state.RequestEnterState += _cachedAddPendingStateCallback;
                }
            }

            _pendingTransitions.Clear();
            _stateStartedEvent?.Invoke(ActiveState.StateEnum);
        }

        protected virtual void StopCurrentState()
        {
            ActiveState.EndState();
            ActiveState.RequestToExitCurrentState -= _cachedExitCurrentStateCallback;

            foreach (var stateEnum in _currentStatePotentialTransitions)
            {
                if (_states.TryGetValue(stateEnum, out TState state))
                    state.RequestEnterState -= _cachedAddPendingStateCallback;
            }

            _currentStatePotentialTransitions.Clear();
            _stateEndedEvent?.Invoke(ActiveState.StateEnum);
        }

        protected virtual void AddPendingState(TStateEnum newStateEnum)
        {
            if (ActiveState == null)
                return;

            if (!ActiveState.HasPossibleTransitionsTo(newStateEnum))
            {
                Debug.LogError($"State {newStateEnum} isn't part of the possible transitions for {ActiveState.StateEnum}.");
                return;
            }

            _pendingTransitions.Add(newStateEnum);
        }

        private void TransitionTo(TState newState, TStateEnum previousStateEnum)
        {
            _isTransitioning = true;
            StopCurrentState();
            StartNewState(newState, previousStateEnum);
            _isTransitioning = false;
        }

        private void ExitCurrentState()
        {
            if (ActiveState == null)
                return;

            _explicitExitRequestReceived = true;

            foreach (var stateEnum in _currentStatePotentialTransitions)
            {
                if (_pendingTransitions.Contains(stateEnum))
                    return;

                TState state = _states[stateEnum];
                if (state.CanBeEntered())
                {
                    _pendingTransitions.Add(stateEnum);
                    return;
                }
            }

            _explicitExitRequestReceived = false;
            Debug.LogError($"State {ActiveState.StateEnum} requested an exit but no transition target accepted entry.");
        }

        public void RegisterStateStartedCallback(System.Action<TStateEnum> callback) => _stateStartedEvent += callback;
        public void RegisterStateEndedCallback(System.Action<TStateEnum> callback) => _stateEndedEvent += callback;
        public void UnregisterStateStartedCallback(System.Action<TStateEnum> callback) => _stateStartedEvent -= callback;
        public void UnregisterStateEndedCallback(System.Action<TStateEnum> callback) => _stateEndedEvent -= callback;
    }
}
