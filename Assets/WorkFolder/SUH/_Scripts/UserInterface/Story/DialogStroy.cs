using UnityEngine;

namespace WorkFolder.SUH._Scripts.UserInterface.Story
{
    [UnityEngine.CreateAssetMenu(fileName = "Dialog Data", menuName = "SO/Dialog Data  SO", order = 0)]
    public class DialogStory : UnityEngine.ScriptableObject
    {
        [TextArea] public string[] dialog;
    }
}