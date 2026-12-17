using UnityEngine;
public sealed class HarbourWheel:MonoBehaviour
{
    Transform[] pods;
    Camera eye;
    void Start(){
        var seats=new System.Collections.Generic.List<Transform>();
        foreach(Transform t in transform)if(t.name=="Cabin")seats.Add(t);
        pods=seats.ToArray();eye=Camera.main;
    }
    void LateUpdate(){
        if(eye&&(eye.transform.position-transform.position).sqrMagnitude>50000)return;
        transform.localRotation=Quaternion.Euler(0,0,Time.time*4.5f);
        foreach(var seat in pods)seat.localRotation=Quaternion.Inverse(transform.localRotation);
    }
}
