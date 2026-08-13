using UnityEngine;

namespace CodeUtils.FiniteStateMachine.Sample
{
    public sealed class GameStateSystem_GameOver : BaseGameStateSystem<GameStateData_GameOver>
    {
        public GameStateSystem_GameOver(GameStateData_GameOver data) : base(data)
        {
        }

        protected override void OnStateStarted(GameStateID previousState)
        {
            Debug.Log($"[GameFSM] Entered GameOver (from {previousState}).");
        }

        protected override void OnStateUpdate()
        {
        }

        protected override void OnStateEnded()
        {
            Debug.Log("[GameFSM] Left GameOver.");
        }
    }
}
