using System;
using _01.Script;
using UnityEngine;

namespace _08.Audio
{
    public class LobbySound : MonoBehaviour
    {
        private void Start()
        {
            if(SoundManager.Instance!=null)
            SoundManager.Instance.StartLobbyBGM();
        }
    }
}
