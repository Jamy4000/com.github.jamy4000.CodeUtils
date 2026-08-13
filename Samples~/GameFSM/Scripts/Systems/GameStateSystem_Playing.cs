using UnityEngine;

namespace CodeUtils.FiniteStateMachine.Sample
{
    public sealed class GameStateSystem_Playing : BaseGameStateSystem<GameStateData_Playing>
    {
        public GameStateSystem_Playing(GameStateData_Playing data) : base(data)
        {
        }

        protected override void OnStateStarted(GameStateID previousState)
        {
            Debug.Log($"[GameFSM] Entered Playing (from {previousState}).");
        }

        protected override void OnStateUpdate()
        {
            // Gameplay tick. To let the state decide on its own that it is done,
            // call RequestExit() here and the FSM will move to the first transition
            // target that accepts entry.
        }

        protected override void OnStateEnded()
        {
            Debug.Log("[GameFSM] Left Playing.");
        }
    }
}
