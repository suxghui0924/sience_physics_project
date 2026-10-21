using UnityEngine;

namespace WorkFolder.SUH._Scripts.UserInterface.Story
{
    [UnityEngine.CreateAssetMenu(fileName = "Dialog Data", menuName = "SO/Dialog Data  SO", order = 0)]
    public class DialogStory : UnityEngine.ScriptableObject
    {
        public StoryLine[] lines;
        [Min(1)] public float charactersPerSecond = 32;
    }
    public enum StoryFocus { Turret, Core, Portal }
    [System.Serializable]
    public class StoryLine
    {
        public string speaker;
        [TextArea(2, 5)] public string text;
        public StoryFocus focus;
        public StoryQuiz quiz;
    }
    [System.Serializable]
    public class StoryQuiz
    {
        public string[] answers = new string[3];
        [Range(0, 2)] public int correctAnswer;
        [TextArea(2, 4)] public string hint;
        [TextArea(2, 4)] public string explanation;
        public bool IsValid => answers != null && answers.Length == 3 &&
            System.Array.TrueForAll(answers, answer => !string.IsNullOrWhiteSpace(answer)) &&
            correctAnswer >= 0 && correctAnswer < 3;
    }
}
