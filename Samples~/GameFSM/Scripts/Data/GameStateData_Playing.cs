using UnityEngine;

namespace CodeUtils.FiniteStateMachine.Sample
{
    [CreateAssetMenu(fileName = "Playing_GameState", menuName = "CodeUtils/Samples/GameFSM/GameStateData_Playing")]
    public sealed class GameStateData_Playing : BaseGameStateData
    {
        public override GameStateID StateID => GameStateID.Playing;
        
        public override BaseGameStateSystem CreateSystem()
        {
            return new GameStateSystem_Playing(this);
        }
    }
}