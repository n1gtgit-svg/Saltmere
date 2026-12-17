using UnityEngine;

// The avatar and the view share one yaw. Strafing never reverses the selected shoulder.
public sealed class ShoulderCamera
{
    const string Key="saltmere.camera.shoulder";
    readonly Renderer[] body;
    readonly UnityEngine.Rendering.ShadowCastingMode[] modes;
    float offset,velocity,distance;
    bool close;
    public int Side {get; private set;}
    public ShoulderCamera(Transform actor)
    {
        Side=PlayerPrefs.GetInt(Key,1)<0?-1:1;
        offset=Side*.56f;
        body=actor.GetComponentsInChildren<Renderer>(true);
        modes=new UnityEngine.Rendering.ShadowCastingMode[body.Length];
        for(int i=0;i<body.Length;i++)modes[i]=body[i].shadowCastingMode;
    }
    public void Switch()
    {
        Side=-Side;
        PlayerPrefs.SetInt(Key,Side);
        PlayerPrefs.Save();
    }
    public void Follow(Camera camera,HarbourWorld world,Transform actor,float yaw,float pitch,float zoom,bool reset)
    {
        Quaternion heading=Quaternion.Euler(0,yaw,0);
        // Movement controls body facing independently of the aim direction.
        Quaternion view=Quaternion.Euler(pitch,yaw,0);
        Vector3 pivot=actor.position+Vector3.up*1.57f;
        offset=Mathf.SmoothDamp(offset,Side*.56f,ref velocity,.095f);
        // Check the sideways motion separately so a shoulder cannot start beyond a wall.
        Vector3 shoulder=world.CameraPosition(pivot,pivot+heading*Vector3.right*offset);
        Vector3 back=view*Vector3.back;
        Vector3 end=world.CameraPosition(shoulder,shoulder+back*zoom);
        float available=Vector3.Distance(shoulder,end);
        // Retract at once, extend smoothly when an obstacle is cleared.
        if(reset||available<distance)distance=available;
        else distance=Mathf.Lerp(distance,available,1-Mathf.Exp(-9*Time.deltaTime));
        Vector3 position=world.CameraPosition(pivot,shoulder+back*distance);
        if(actor.position.x>=2900)position.y=Mathf.Max(-.32f,position.y);
        camera.transform.SetPositionAndRotation(position,view);
        // When forced into the head, retain the player's shadow. Never touch room renderers.
        float clearance=close ? .56f : .45f;
        bool tight=(position-pivot).sqrMagnitude<clearance*clearance;
        if(tight!=close){
            close=tight;
            for(int i=0;i<body.Length;i++)if(body[i])
                body[i].shadowCastingMode=close?UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly:modes[i];
        }
    }
}
