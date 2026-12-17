using UnityEngine;
public partial class HarbourWorld
{
    public Vector3 VisitPoint(int index,out string name){
        var r=plan.Landmarks[index];name=r.Name+"|"+destinations[r.Type];
        return new Vector3(CityX+r.X,r.Y,r.Z)+Quaternion.Euler(0,90*r.Front,0)*Vector3.back*(r.Length*.5f+.45f);
    }
}
public partial class Saltmere
{
    int stop=-1;
    readonly int[] itinerary={10,7,2,13,3,14,12,8,0,9,6,11,1,4,15,5,16};
    Vector3 tourPin;
    void TourUpdate(){
        if(!state.InCity||!waypoint.HasValue||waypoint.Value!=tourPin)stop=-1;
        if(!state.InCity||chatOpen||inventory||terminal||menu)return;
        if(Input.GetKeyDown(KeyCode.F4)){
            if(stop>=0){stop=-1;waypoint=null;notice=T("Обзор завершён|Огляд завершено|Tour stopped|Koniec trasy");noticeUntil=Time.unscaledTime+3;return;}
            stop=0;
        }else{
            if(stop<0)return;
            var d=hero.position-tourPin;d.y=0;
            if(d.sqrMagnitude>16)return;
            if(++stop==itinerary.Length){
                stop=-1;waypoint=null;notice=T("Все 17 мест посещены|Усі 17 місць відвідано|All 17 stops visited|Odwiedzono 17 miejsc");
                noticeUntil=Time.unscaledTime+5;return;
            }
        }
        tourPin=world.VisitPoint(itinerary[stop],out var label);
        waypoint=tourPin;notice=(stop+1)+" / 17    "+T(label);noticeUntil=Time.unscaledTime+5;
    }
}
