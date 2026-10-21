using System;
using _01.Script;
using Unity.VisualScripting;
using UnityEngine;

namespace _08.Audio
{
    public class InGameSound : MonoBehaviour
    {
        private void Start()
        {
            if(SoundManager.Instance!=null)
                SoundManager.Instance.StopLobbyBGM();
            SoundManager.Instance.StartGameBGM();
        }
    }
}