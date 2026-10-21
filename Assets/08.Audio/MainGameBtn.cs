using System;
using _01.Script;
using UnityEngine;

public class MainGameBtn : MonoBehaviour
{
    public void OnBtnClick()
    {
        SoundManager.Instance.PlayUIClick();
    }

    public void OnCharge()
    {
        SoundManager.Instance.StartCharge();
    }
    public void OnChargeEnd()
    {
        SoundManager.Instance.StopCharge();
    }
}
