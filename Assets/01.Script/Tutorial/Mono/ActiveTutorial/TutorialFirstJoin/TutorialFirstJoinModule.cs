using _01.Script.Tutorial.C_.IInterface;
using UnityEngine;

namespace _01.Script.Tutorial.Mono.ActiveTutorial
{
    public class TutorialFirstJoinModule : BaseModuleMachine
    {
        protected override void OnInitTutorialModule(object module)
        {
            module = this;
            base.OnInitTutorialModule(module);
        }


        protected override void NextTutorial()
        {
            base.NextTutorial();
        }

        protected override void MustExitTutorial()
        {
            base.MustExitTutorial();
        }
    }
}