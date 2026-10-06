using _01.Script.Tutorial.Mono.ActiveTutorial;
using UnityEngine;

namespace _01.Script.Tutorial
{
    public class BaseModuleMachine : BaseTutorialModule
    {
        protected virtual void OnInitTutorialModule(object module)
        {
            foreach (object activeTutorialModule in activeTutorialModules)
            {
                if (activeTutorialModule == module) continue;
                Debug.Log("Module Found");
                break;
            }
        }
        
        protected virtual void NextTutorial()
        {
            
        }
        
        protected virtual void MustExitTutorial()
        {
            
        }
    }
}