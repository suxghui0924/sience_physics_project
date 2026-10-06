using _01.Script.Tutorial.C_.Struct;
using UnityEngine;

namespace _01.Script.Tutorial.Mono.ScriptableObject
{
    [CreateAssetMenu(fileName = "Tutorial List Data", menuName = "SO/Tutorial", order = 0)]
    public class TutorialListSO : UnityEngine.ScriptableObject
    {
        [field: SerializeField] public TutorialList[] tutorialLists { get; private set; } = new TutorialList[0];
    }
}