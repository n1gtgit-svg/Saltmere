using UnityEditor;
using UnityEngine;

// Read-only Play Mode sweep. No teleportation, identity, server or save changes.
public static class BayCameraCheck
{
    [MenuItem("Saltmere/Check shop camera (Play Mode)")]
    static void Check()
    {
        var world=Object.FindObjectOfType<HarbourWorld>();
        if(!Application.isPlaying||!world){
            Debug.LogError("Saltmere: start Play Mode first.");return;
        }
        int count=0,errors=0;
        foreach(var pivot in world.EntrySamples()){
            float level=pivot.y-1.57f;
            string room=world.IndoorShop(pivot);
            if(room==""){Debug.LogError("Missing shop at "+pivot);errors++;continue;}
            for(int yaw=0;yaw<360;yaw+=15)
            for(int side=-1;side<=1;side+=2)
            foreach(float pitch in new[]{-68f,-30f,0f,30f,72f}){
                Vector3 shoulder=world.CameraPosition(pivot,pivot+Quaternion.Euler(0,yaw,0)*Vector3.right*(.56f*side));
                Vector3 end=world.CameraPosition(shoulder,shoulder+Quaternion.Euler(pitch,yaw,0)*Vector3.back*6);
                Vector3 eye=world.CameraPosition(pivot,end);
                count++;
                if(world.IndoorShop(eye)!=room||eye.y-level<.22f||eye.y-level>3.01f||float.IsNaN(eye.y)){
                    if(errors++<8)Debug.LogError(room+" camera outside room at "+eye+" yaw "+yaw+" pitch "+pitch);
                }
            }
        }
        if(errors==0&&count==24*240)Debug.Log("Saltmere: 5760 camera samples across the 24 interiors.");
        else Debug.LogError("Saltmere: "+errors+" camera failures in "+count+" samples.");
    }
}
