using UnityEngine;

public partial class Saltmere
{
    bool aiming,interact,eTap,eChord;
    void Capture(bool on)
    {
        aiming=on;
        var mode=on?CursorLockMode.Locked:CursorLockMode.None;
        if(Cursor.lockState!=mode)Cursor.lockState=mode;
        if(Cursor.visible==on)Cursor.visible=!on;
        if(!on){eTap=false;eChord=false;move=Vector2.zero;interact=false;targetDisplay=null;}
    }
    void OnApplicationFocus(bool focus){if(!focus)Capture(false);}
    void OnDisable(){Capture(false);}
    public static Vector3 MovementAxis(bool forward,bool back,bool left,bool right)
    {
        return new Vector3((right?1:0)-(left?1:0),0,(forward?1:0)-(back?1:0)).normalized;
    }
    void ReadControls()
    {
        bool wasLocked=aiming&&Cursor.lockState==CursorLockMode.Locked;
        Capture(Application.isFocused&&!map&&!menu&&!terminal&&!inventory&&!chatOpen&&
            !Input.GetKey(KeyCode.LeftAlt)&&!Input.GetKey(KeyCode.RightAlt));
        if(!aiming)return;
        if(wasLocked){
            yaw=Mathf.Repeat(yaw+Input.GetAxisRaw("Mouse X")*2.15f,360);
            cameraPitch=Mathf.Clamp(cameraPitch-Input.GetAxisRaw("Mouse Y")*1.85f,-68,72);
        }
        if(Input.GetKeyDown(KeyCode.X))shoulder.Switch();
        if(Input.GetKeyDown(KeyCode.C)&&state.InCity&&!state.Me.Riding)Send("ride",1);
        if(Input.GetKeyDown(KeyCode.V)&&state.InCity)Send("ride");
        zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.42f,1.15f,6f);
        bool w=Input.GetKey(KeyCode.W),s=Input.GetKey(KeyCode.S);
        bool e=Input.GetKey(KeyCode.E);
        if(Input.GetKeyDown(KeyCode.E)){eTap=true;eChord=false;}
        if(e&&(w||s))eChord=true;
        interact=Input.GetKeyUp(KeyCode.E)&&eTap&&!eChord&&!w&&!s;
        if(Input.GetKeyUp(KeyCode.E)){eTap=false;eChord=false;}
        bool right=Input.GetKey(KeyCode.D)||(e&&(w||s));
        bool left=Input.GetKey(KeyCode.A)||(Input.GetKey(KeyCode.Q)&&(w||s));
        var axis=MovementAxis(w,s,left,right);
        Vector3 input=Quaternion.Euler(0,yaw,0)*axis;
        float gait=state.Me.Swimming||state.Me.Riding||Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)?1f:.38f;
        move=new Vector2(input.x,input.z)*gait;
        var facing=state.Me.Car?Quaternion.Euler(0,state.Me.Yaw,0):axis.sqrMagnitude>0?Quaternion.LookRotation(input):Quaternion.Euler(0,yaw,0);
        hero.rotation=cameraReset?facing:Quaternion.Slerp(hero.rotation,facing,1-Mathf.Exp(-(state.Me.Riding?8f:state.Me.Swimming?6f:15f)*Time.deltaTime));
    }
    void DrawAim(float w,float h)
    {
        if(!aiming)return;
        float x=w*.5f,y=h*.5f;
        var ink=targetDisplay==null?Color.white:Citrus;
        ui.RectFill(new Rect(x-2,y-2,4,4),new Color(0,0,0,.75f));
        ui.RectFill(new Rect(x-1,y-1,2,2),ink);
        foreach(int sign in new[]{-1,1}){
            ui.RectFill(new Rect(x+sign*7-2,y-1,4,2),ink);
            ui.RectFill(new Rect(x-1,y+sign*7-2,2,4),ink);
        }
        string msg=T("Alt · курсор и действия|Alt · курсор і дії|Alt · cursor and actions|Alt · kursor i akcje");
        if(state.Me.Riding)msg+="   [V] "+T("Сойти|Зійти|Dismount|Zsiądź");
        else if(state.InCity)foreach(float dock in HarbourWorld.DockX)
            if(Vector3.Distance(hero.position,HarbourWorld.City(dock,0))<=3f){msg+="   [V] "+T("Самокат · C Машина|Самокат · C Авто|Scooter · C Car|Hulajnoga · C Auto");break;}
        var hint=new Rect(w/2-182,h-46,364,29);
        Glass(hint,Tide);ui.Text(hint,msg,13,TextAnchor.MiddleCenter,ui.White,true);
    }
    void PlaceOnSurface(Transform actor,Citizen person)
    {
        bool swimming=person.Swimming,riding=person.Riding&&!person.Car;
        var rental=actor.Find("Bay rental");
        if(person.Car&&!rental)rental=world.Hatchback(actor).transform;
        if(rental&&rental.gameObject.activeSelf!=person.Car)rental.gameObject.SetActive(person.Car);
        if(rental){
            foreach(Transform child in actor)
                if(child!=rental&&child.name!="City badge"&&child.name!="Marina scooter"&&child.gameObject.activeSelf==person.Car)
                    child.gameObject.SetActive(!person.Car);

        }
        var p=actor.position;
        p.y=state.InCity?HarbourWorld.PavementHeight(p.x-HarbourWorld.CityX,p.z):0;

        var motion=actor.GetComponent<SaltmereAvatarMotion>();
        if(motion){
            motion.Swimming=swimming;motion.Riding=riding;
            float rise=state.InCity&&!person.Car?HarbourWorld.SwellHeight(p.x-HarbourWorld.CityX,p.z):0;
            p.y=motion.Surface(p.y,rise,swimming,riding);
        }else if(swimming)p.y=-1.98f;
        if(person.Car){
            p.y=rental.GetComponent<BayRental>().FollowRoad(world,person,actor.position);
        }
        p.y+=riding?.12f:0;
        actor.position=p;
        var board=actor.Find("Marina scooter");
        if(riding&&!board)board=world.Scooter(actor);
        if(board&&board.gameObject.activeSelf!=riding)board.gameObject.SetActive(riding);
    }
}
