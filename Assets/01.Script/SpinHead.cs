using UnityEngine;

public class SpinHead : MonoBehaviour
{
    
    private void Update()
    {
        gameObject.transform.Rotate(new Vector3(Time.time * 100, Time.time * 100,Time.time * 300));
    }
}
