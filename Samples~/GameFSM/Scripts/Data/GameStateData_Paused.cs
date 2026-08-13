using UnityEngine;

namespace CodeUtils.FiniteStateMachine.Sample
{
    [CreateAssetMenu(fileName = "Pause_GameState", menuName = "CodeUtils/Samples/GameFSM/GameStateData_Pause")]
    public sealed class GameStateData_Paused : BaseGameStateData
    {
        public override GameStateID StateID => GameStateID.Paused;
        
        public override BaseGameStateSystem CreateSystem()
        {
            return new GameStateSystem_Paused(this);
        }
    }
}