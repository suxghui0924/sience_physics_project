using DG.Tweening;
using UnityEngine;

public class RoateSkyBox : MonoBehaviour
{
    [SerializeField] private float duration = 360f;
    void Start()
    {
        DOTween.To(() => RenderSettings.skybox.GetFloat("_Rotation"),
                x => RenderSettings.skybox.SetFloat("_Rotation", x), 360f, duration)
            .SetEase(Ease.OutQuad)
            .SetLoops(-1, LoopType.Restart);
    }
}