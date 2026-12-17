using UnityEngine;

public partial class Saltmere
{
    static readonly Color Tide = new Color(.30f,.88f,.84f);
    static readonly Color Alert = new Color(1f,.49f,.36f);
    static readonly Color Slate = new Color(.034f,.084f,.119f,.9f);
    static readonly Color RuleLine = new Color(.61f,.84f,.90f,.25f);
    Vector3? waypoint;
    void Glass(Rect r,Color edge){
        ui.RectFill(new Rect(r.x+1,r.y+3,r.width,r.height),new Color(0,0,0,.19f));
        ui.RectFill(r,Slate);
        ui.RectFill(new Rect(r.x,r.y,r.width,1),RuleLine);
        ui.RectFill(new Rect(r.x,r.y,34,2),edge);
    }
    void Meter(Rect r,float value,Color color,int sections=1){
        ui.RectFill(r,RuleLine);
        ui.RectFill(new Rect(r.x,r.y,r.width*Mathf.Clamp01(value),r.height),color);
        for(int i=1;i<sections;i++)ui.RectFill(new Rect(r.x+r.width*i/sections,r.y,1,r.height),Ink);
    }
    bool HudKey(Rect r,string key,string text,string icon){
        bool over=!aiming&&r.Contains(Event.current.mousePosition);
        Glass(r,over?Citrus:Tide);
        if(over)ui.RectFill(r,RuleLine);
        ui.Image(new Rect(r.x+10,r.y+13,22,22),icon,over?Citrus:Tide);
        ui.Text(new Rect(r.x+39,r.y,r.width-78,r.height),text,13,TextAnchor.MiddleLeft,ui.White,true);
        Rect cap=new Rect(r.xMax-35,r.y+13,27,22);
        ui.RectFill(cap,over?Citrus:RuleLine);
        ui.Text(cap,key,11,TextAnchor.MiddleCenter,over?Ink:ui.White,true);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    string CurrentArea(Vector3 p){
        if(!state.InCity)return HarbourWorld.ZoneName(state.Zone);
        string island=world.IslandName(p);if(island.Length>0)return world.DistrictAt(p,lang);
        return T("Мосты бухты|Мости затоки|Bay crossings|Mosty zatoki");
    }
    Vector3 Destination(Vector3 p){
        if(waypoint.HasValue)return waypoint.Value;
        Vector3 result=p;float closest=float.PositiveInfinity;
        foreach(var gate in world.ExitMarkers()){
            var offset=gate-p; float dist=offset.sqrMagnitude;
            if(dist<closest){closest=dist;result=gate;}
        }
        return result;
    }
    void Radar(Vector3 pos){
        var box=new Rect(20,18,206,244);
        Glass(box,Tide);
        ui.Text(new Rect(31,21,159,26),CurrentArea(pos),14,TextAnchor.MiddleLeft,ui.White,true);
        ui.Text(new Rect(190,21,25,26),"N",13,TextAnchor.MiddleCenter,Tide,true);
        GUI.BeginGroup(new Rect(26,48,194,176));
        // Crop a square map to preserve distances along both axes.
        var local=new Rect(0,-9,194,194);
        ChartBase(local,pos);
        LocalOverlay(local,pos,LocalMapExtent(),false);
        GUI.EndGroup();
        miniZoom=GUI.HorizontalSlider(new Rect(34,237,112,20),miniZoom,1,8);
        ui.Text(new Rect(151,229,66,28),Mathf.RoundToInt(LocalMapExtent())+" m",12,TextAnchor.MiddleCenter,Tide,true);
    }
    void Heading(float w,Vector3 pos){
        float x=w*.5f,heading=Mathf.Repeat(yaw,360);
        var r=new Rect(x-207,18,414,49);
        Glass(r,Tide);
        string[] dirs={"N","NE","E","SE","S","SW","W","NW"};
        for(int i=-15;i<=15;i++){
            int angle=(Mathf.FloorToInt(heading/5)+i)*5;
            float dx=Mathf.DeltaAngle(heading,angle)*2.65f;
            if(Mathf.Abs(dx)>192||Mathf.Abs(dx)<28)continue;
            int deg=(angle+360)%360;
            ui.RectFill(new Rect(x+dx,r.y+7,1,deg%15==0?10:4),deg%45==0?Tide:ui.Muted);
            if(deg%15==0)ui.Text(new Rect(x+dx-18,r.y+18,36,23),deg%45==0?dirs[deg/45]:deg.ToString(),deg%45==0?14:11,TextAnchor.MiddleCenter,deg%45==0?ui.White:ui.Muted,true);
        }
        Rect badge=new Rect(x-25,24,50,32);
        ui.RectFill(badge,Tide);
        ui.Text(badge,(Mathf.RoundToInt(heading)%360).ToString("000")+"°",15,TextAnchor.MiddleCenter,Ink,true);
        if(!state.InCity)return;
        var target=Destination(pos);
        var delta=target-pos;
        float turn=Mathf.DeltaAngle(heading,Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg);
        Color color=waypoint.HasValue?ui.Warm:Citrus;
        float marker=x+Mathf.Clamp(turn*2.65f,-195,195);
        ui.RectFill(new Rect(marker-4,61,8,5),color);
        var row=new Rect(x-123,71,246,29);
        ui.RectFill(row,Slate);
        string name=waypoint.HasValue?T("Метка|Мітка|Pin|Punkt"):"EXIT";
        if(state.Crossing>=0){
            name="EXIT   "+Mathf.Max(0,Mathf.CeilToInt(58-state.Crossing))+" m";
            Meter(new Rect(row.x,row.yMax-3,row.width,3),state.Crossing/58,Citrus);
        }else name=(turn< -6?"‹  ":"")+name+"   "+Bearing(pos,target)+"   "+Mathf.RoundToInt(delta.magnitude)+" m"+(turn>6?"  ›":"");
        ui.Text(row,name,13,TextAnchor.MiddleCenter,state.Crossing>=0?Citrus:color,true);
    }
    void VitalPanel(float h){
        int hp=Mathf.Clamp(state.HP,0,100),used=BagCount();
        float y=h-126;
        Glass(new Rect(20,y,279,106),hp<=25?Alert:Tide);
        ui.Image(new Rect(34,y+12,21,21),"cash",Citrus);
        ui.Text(new Rect(63,y+5,158,35),"$ "+state.Me.Cash.ToString("N0"),21,TextAnchor.MiddleLeft,ui.White,true);
        if(state.Marked>0)ui.Text(new Rect(179,y+10,107,24),"+ $"+state.Marked,12,TextAnchor.MiddleRight,ui.Warm,true);
        ui.RectFill(new Rect(34,y+42,250,1),RuleLine);
        ui.Text(new Rect(34,y+47,96,23),"HP  "+hp,14,TextAnchor.MiddleLeft,hp<=25?Alert:ui.White,true);
        ui.Image(new Rect(169,y+49,17,17),"bag",ui.Muted);
        ui.Text(new Rect(191,y+47,93,22),used+" / "+state.Capacity,13,TextAnchor.MiddleRight,used>=state.Capacity?Alert:ui.White,true);
        Meter(new Rect(34,y+76,120,8),hp*.01f,hp<=25?Alert:Tide,4);
        Meter(new Rect(169,y+76,115,8),used/(float)Mathf.Max(state.Capacity,1),used>=state.Capacity?Alert:ui.Warm,8);
        if(state.Equipped==null)return;
        for(int i=0;i<Mathf.Min(5,state.Equipped.Length);i++){
            int item=state.Equipped[i];
            var slot=new Rect(307+i*39,h-62,37,42);
            Glass(slot,item>=0?Tide:RuleLine);
            if(item>=0&&item<lootIcons.Length)ui.Image(new Rect(slot.x+9,slot.y+9,23,23),lootIcons[item],Tide);
            else ui.Text(slot,"–",16,TextAnchor.MiddleCenter,ui.Muted);
        }
    }
    float atlasZoom=1;
    Vector3 atlasOffset;
    bool mapHeld,mapMoved;
    Vector2 mapStart;
    void OpenAtlas(){
        worldMapMode=false;atlasZoom=1;atlasOffset=Vector3.zero;mapHeld=false;
    }
    void ClampAtlas(){
        float bound=(state.InCity?1040:state.Zone==16?92:state.Zone==17?64:100)*.5f*(1-1/atlasZoom);
        atlasOffset.x=Mathf.Clamp(atlasOffset.x,-bound,bound);
        atlasOffset.z=Mathf.Clamp(atlasOffset.z,-bound,bound);
    }
    void MapPin(Rect area,Vector3 pos){
        var e=Event.current;
        bool inside=area.Contains(e.mousePosition);
        Vector2 delta=e.mousePosition-area.center;
        Vector3 cursor=new Vector3(delta.x,0,-delta.y)/area.width;
        if(inside&&e.type==EventType.ScrollWheel){
            float old=LocalMapExtent();
            atlasZoom=Mathf.Clamp(atlasZoom*Mathf.Pow(1.12f,-e.delta.y),1,12);
            atlasOffset+=cursor*(old-LocalMapExtent());
            e.Use();
        }else if(inside&&e.type==EventType.MouseDown){
            if(e.button==0){mapStart=e.mousePosition;mapHeld=true;mapMoved=false;}
            if(e.button==1)waypoint=null;
            e.Use();
        }else if(mapHeld&&e.type==EventType.MouseDrag){
            if((e.mousePosition-mapStart).sqrMagnitude>16)mapMoved=true;
            if(mapMoved)atlasOffset+=new Vector3(-e.delta.x,0,e.delta.y)*(LocalMapExtent()/area.width);
            e.Use();
        }else if(mapHeld&&e.type==EventType.MouseUp){
            mapHeld=false;
            if(state.InCity&&inside&&!mapMoved&&e.button==0){
                Vector3 p=MapCentre(pos)+cursor*LocalMapExtent();
                if(HarbourWorld.OnChart(p))waypoint=p;
                foreach(var exit in world.ExitMarkers()){
                    var point=MapPoint(area,MapCentre(pos),exit,LocalMapExtent(),LocalMapExtent());
                    if(Mathf.Abs(point.x-e.mousePosition.x)<19&&Mathf.Abs(point.y-e.mousePosition.y)<10)waypoint=exit;
                }
            }
            e.Use();
        }
        ClampAtlas();
        if(!state.InCity)return;
        if(area.x>=279){
            var panel=new Rect(area.xMax+17,area.y,252,262);
            Glass(panel,ui.Warm);
            ui.Text(new Rect(panel.x+14,panel.y+125,230,25),T("ЛКМ + движение · сдвиг|ЛКМ + рух · зсув|Drag to pan|Przeciągnij mapę"),14,TextAnchor.MiddleLeft,Tide);
            if(GUI.Button(new Rect(panel.x+14,panel.y+163,224,34),T("Показать меня|Показати мене|Locate me|Moja pozycja"))){
                atlasZoom=Mathf.Max(5,atlasZoom);atlasOffset=pos-HarbourWorld.City(0,-120);ClampAtlas();
            }
            if(GUI.Button(new Rect(panel.x+14,panel.y+208,224,34),T("Все острова|Усі острови|All islands|Wszystkie wyspy")))OpenAtlas();
            var target=Destination(pos);
            ui.Text(new Rect(panel.x+14,panel.y+10,222,22),waypoint.HasValue?T("Моя метка|Моя мітка|My pin|Mój punkt"):T("Ближайший выход|Найближчий вихід|Nearest exit|Najbliższy wyjazd"),15,TextAnchor.MiddleLeft,ui.White,true);
            ui.Text(new Rect(panel.x+14,panel.y+33,222,32),Bearing(pos,target)+"    "+Mathf.RoundToInt(Vector3.Distance(pos,target))+" m",21,TextAnchor.MiddleLeft,waypoint.HasValue?ui.Warm:Citrus,true);
            ui.Text(new Rect(panel.x+14,panel.y+73,228,21),T("ЛКМ   Поставить метку|ЛКМ   Поставити мітку|LMB   Place pin|LPM   Ustaw punkt"),13,TextAnchor.MiddleLeft,ui.Muted);
            ui.Text(new Rect(panel.x+14,panel.y+95,228,21),T("ПКМ   Снять метку|ПКМ   Зняти мітку|RMB   Remove pin|PPM   Usuń punkt"),13,TextAnchor.MiddleLeft,ui.Muted);
        }
    }

}
