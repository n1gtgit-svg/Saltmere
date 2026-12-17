using UnityEngine;

public sealed class BayGlassChip : MonoBehaviour
{
    public Vector3 drift;
    void Update()
    {
        drift.y-=9.81f*Time.deltaTime;
        transform.localPosition+=drift*Time.deltaTime;
        transform.Rotate(180*Time.deltaTime,310*Time.deltaTime,0);
    }
}
