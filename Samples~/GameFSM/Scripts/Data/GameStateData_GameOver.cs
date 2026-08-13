using UnityEngine;

namespace CodeUtils.FiniteStateMachine.Sample
{
    [CreateAssetMenu(fileName = "GameOver_GameState", menuName = "CodeUtils/Samples/GameFSM/GameStateData_GameOver")]
    public sealed class GameStateData_GameOver : BaseGameStateData
    {
        public override GameStateID StateID => GameStateID.GameOver;
        
        public override BaseGameStateSystem CreateSystem()
        {
            return new GameStateSystem_GameOver(this);
        }
    }
}