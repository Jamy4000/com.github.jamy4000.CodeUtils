using System;
using System.Collections.Generic;

namespace CodeUtils.FiniteStateMachine.Sample
{
    /// <summary>
    /// Runtime half of a game state. Identity and transition graph come from the
    /// <see cref="BaseGameStateData"/> asset that created it; only behaviour lives here.
    /// </summary>
    public abstract class BaseGameStateSystem : IFSMState<GameStateID>
    {
        private readonly BaseGameStateData _data;

        /// <summary>
        /// Gates <see cref="CanBeExited"/>. Reset every time the state is started, so a state
        /// is never considered exitable until something explicitly asks it to leave.
        /// </summary>
        private bool _exitAllowed;

        public event Action RequestToExitCurrentState;
        public event Action<GameStateID> RequestEnterState;

        protected BaseGameStateSystem(BaseGameStateData data)
        {
            _data = data;
        }

        public GameStateID StateEnum => _data.StateID;

        public IReadOnlyList<GameStateID> GetTransitionsStates() => _data.AllowedTransitions;

        public bool HasPossibleTransitionsTo(GameStateID stateEnum)
        {
            IReadOnlyList<GameStateID> transitions = _data.AllowedTransitions;
            for (int i = 0; i < transitions.Count; i++)
            {
                if (transitions[i] == stateEnum)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Override to block entry while some condition isn't met (e.g. GameOver only
        /// enterable once the player is actually dead).
        /// </summary>
        public virtual bool CanBeEntered() => true;

        /// <summary>
        /// Deliberately gated rather than returning a constant: the FSM only walks its
        /// transition lists when this is true, and treats "exitable but nowhere to go"
        /// as an error.
        /// </summary>
        public bool CanBeExited() => _exitAllowed;

        public void StartState(GameStateID previousState)
        {
            _exitAllowed = false;
            OnStateStarted(previousState);
        }

        public void UpdateState() => OnStateUpdate();

        public void EndState() => OnStateEnded();

        public virtual void Dispose()
        {
            RequestToExitCurrentState = null;
            RequestEnterState = null;
        }

        /// <summary>
        /// Asks the FSM to leave this state for the first registered transition that accepts entry.
        /// Use when the state itself decides it is done and does not care which state comes next.
        /// </summary>
        protected void RequestExit()
        {
            _exitAllowed = true;
            RequestToExitCurrentState?.Invoke();
        }

        /// <summary>
        /// Queues this state as the next one. Only has an effect while this state is a
        /// registered transition target of the currently active state.
        /// </summary>
        internal void RaiseRequestEnter() => RequestEnterState?.Invoke(StateEnum);

        /// <summary>
        /// Opens the exit gate so the FSM processes a queued transition on its next late update.
        /// </summary>
        internal void AllowExit() => _exitAllowed = true;

        protected abstract void OnStateStarted(GameStateID previousState);

        protected abstract void OnStateUpdate();

        protected abstract void OnStateEnded();
    }

    public abstract class BaseGameStateSystem<T> : BaseGameStateSystem
        where T : BaseGameStateData
    {
        protected readonly T Data;

        protected BaseGameStateSystem(T data) : base(data)
        {
            Data = data;
        }
    }
}
