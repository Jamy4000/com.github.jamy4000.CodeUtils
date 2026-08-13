using UnityEngine;

namespace CodeUtils.FiniteStateMachine.Sample
{
    public sealed class GameStateSystem_Paused : BaseGameStateSystem<GameStateData_Paused>
    {
        public GameStateSystem_Paused(GameStateData_Paused data) : base(data)
        {
        }

        protected override void OnStateStarted(GameStateID previousState)
        {
            Debug.Log($"[GameFSM] Entered Paused (from {previousState}).");
        }

        protected override void OnStateUpdate()
        {
        }

        protected override void OnStateEnded()
        {
            Debug.Log("[GameFSM] Left Paused.");
        }
    }
}
