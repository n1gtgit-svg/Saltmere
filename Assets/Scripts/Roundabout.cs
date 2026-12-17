using UnityEngine;
public sealed class Roundabout:MonoBehaviour
{
    void Update(){transform.localRotation=Quaternion.Euler(0,Time.time*12,0);}
}
