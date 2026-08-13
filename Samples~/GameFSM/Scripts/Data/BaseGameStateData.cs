using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodeUtils.FiniteStateMachine.Sample
{
    public enum GameStateID
    {
        Playing,
        GameOver,
        Paused
    }

    /// <summary>
    /// Authoring half of a game state: identity, transition graph, and any tuning data
    /// a concrete state needs. The runtime half is produced by <see cref="CreateSystem"/>.
    /// <para>
    /// Treat instances as read-only at runtime: this is a ScriptableObject, so any write
    /// performed in Play mode is persisted into the asset in the Editor.
    /// </para>
    /// </summary>
    public abstract class BaseGameStateData : ScriptableObject
    {
        [Tooltip("States this state is allowed to transition to. Any transition not listed here is rejected.")]
        [SerializeField] private GameStateID[] _allowedTransitions = Array.Empty<GameStateID>();

        public abstract GameStateID StateID { get; }

        /// <summary>
        /// Transition graph for this state, authored in the Inspector.
        /// Consumed by <c>IFSMState&lt;GameStateID&gt;.GetTransitionsStates</c>.
        /// </summary>
        public IReadOnlyList<GameStateID> AllowedTransitions => _allowedTransitions;

        public abstract BaseGameStateSystem CreateSystem();
    }
}
