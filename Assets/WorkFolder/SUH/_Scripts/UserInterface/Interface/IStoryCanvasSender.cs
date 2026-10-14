using WorkFolder.SUH._Scripts.UserInterface.Story;

namespace WorkFolder.SUH._Scripts.UserInterface.Interface
{
    public interface IStoryCanvasSender
    {
        public void CanvasOpender();
        public void CanvasCloser();

        public void CurrentStory(DialogStory story);
    }
}