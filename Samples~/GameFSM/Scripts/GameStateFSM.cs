using System.Collections.Generic;

namespace CodeUtils.FiniteStateMachine.Sample
{
    /// <summary>
    /// Concrete state machine for the game state sample.
    /// </summary>
    public sealed class GameStateFSM : FSM<BaseGameStateSystem, GameStateID>
    {
        public GameStateFSM(BaseGameStateSystem defaultState, List<BaseGameStateSystem> states)
            : base(defaultState, states)
        {
        }
    }
}
