using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

internal static class CityRanges
{
    internal static float DistanceSquared(float x,float z,float cx,float cz,float ex,float ez){
        float dx=System.Math.Max(0,System.Math.Abs(cx-x)-ex);
        float dz=System.Math.Max(0,System.Math.Abs(cz-z)-ez);
        return dx*dx+dz*dz;
    }
    internal static bool Within(float d2,float range,bool retained){
        float r=range+(retained?12:0);
        return d2<=r*r;
    }
    internal static int BlockMode(float d2,int level,float range,int previous,bool packed){
        if(!Within(d2,range,previous==0||previous==1))return 2;
        return !packed||Within(d2,112+level*25,previous==0)?0:1;
    }
    internal static bool WantsFacade(float d2,int level,bool retained){
        return Within(d2,76+level*28,retained);
    }
}

public partial class HarbourWorld
{
    public const string Release="2.1.0";
    const int CellSize=64;
    static readonly ProfilerMarker batchMarker=new ProfilerMarker("Saltmere.BatchStatic");
    static readonly ProfilerMarker modelMarker=new ProfilerMarker("Saltmere.CoastModels");
    static readonly ProfilerMarker visibilityMarker=new ProfilerMarker("Saltmere.Visibility");
    static readonly ProfilerMarker streamMarker=new ProfilerMarker("Saltmere.Facades");
    static readonly ProfilerMarker uploadMarker=new ProfilerMarker("Saltmere.UploadFacade");

    sealed class SceneryCell
    {
        public GameObject root;
        public Bounds bounds;
        public bool visible=true;
    }
    readonly Dictionary<Vector2Int,SceneryCell> cellIndex=new Dictionary<Vector2Int,SceneryCell>();
    readonly List<SceneryCell> scenery=new List<SceneryCell>();
    bool visibilityDirty=true;
    Vector3 checkedAt;
    float nextReview;
    public int VisibleCells{get;private set;}
    public int TotalCells=>scenery.Count;
    public int PackedBlocks{get;private set;}

    static Vector2Int CityCell(Vector3 p)=>new Vector2Int(
        Mathf.FloorToInt((p.x-CityX)/CellSize),Mathf.FloorToInt(p.z/CellSize));

    static float DistanceTo(Vector3 eye,Bounds b)=>CityRanges.DistanceSquared(
        eye.x,eye.z,b.center.x,b.center.z,b.extents.x,b.extents.z);

    void TrackProp(Transform item){
        if(ZoneOf(item.position)!=CityZone)return;
        var bounds=item.GetChild(0).GetComponent<Renderer>().bounds;
        bounds.Encapsulate(item.GetChild(1).GetComponent<Renderer>().bounds);
        TrackScenery(item.gameObject,bounds);
    }
    // Only immutable visual objects are parented here. Keep bridges and other
    // spanning meshes independent so they cannot keep a whole cell visible.
    void TrackScenery(GameObject item,Bounds bounds){
        if(bounds.size.x>CellSize*1.6f||bounds.size.z>CellSize*1.6f)return;
        var key=CityCell(bounds.center);
        if(!cellIndex.TryGetValue(key,out var cell)){
            var root=Group("Scenery "+key.x+" / "+key.y,Vector3.zero).gameObject;
            cell=new SceneryCell{root=root,bounds=bounds};
            cellIndex.Add(key,cell);
        }else cell.bounds.Encapsulate(bounds);
        zoneRoots.Remove(item);
        item.transform.SetParent(cell.root.transform,true);
    }
    void SealScenery(){
        // A zone switch should not re-enable every distant tile on arrival.
        var parent=Group("City scenery",Vector3.zero);
        zoneRoots.Add(parent.gameObject,CityZone);
        scenery.AddRange(cellIndex.Values);
        foreach(var cell in scenery)cell.root.transform.SetParent(parent,false);
        cellIndex.Clear();
    }
    void RefreshBlocks(Vector3 at,bool playing){
        float range=viewer.farClipPlane+20;
        VisibleCells=0;
        foreach(var cell in scenery){
            bool show=CityRanges.Within(DistanceTo(at,cell.bounds),range,cell.visible);
            if(show)VisibleCells++;
            if(cell.visible!=show)cell.root.SetActive(show);
            cell.visible=show;
        }
        SkylineDistance(at,range);
        PlanFacades(at,playing);
    }
    bool wasPlaying;
    void LateUpdate(){
        if(!viewer||!sun)return;
        bool city=visibleZone==CityZone;
        bool playing=city&&OutsideCityMenu;
        Vector3 eye=viewer.transform.position;
        float now=Time.unscaledTime;
        float moved=(eye-checkedAt).sqrMagnitude;
        if(visibilityDirty||playing!=wasPlaying||(city&&(moved>144f||(moved>=9f&&now>=nextReview)))){
            visibilityDirty=false;
            wasPlaying=playing;
            checkedAt=eye;
            nextReview=now+.15f;
            using(visibilityMarker.Auto()){
                if(city)RefreshBlocks(eye,playing);
                else{
                    VisibleCells=PackedBlocks=0;
                    PlanFacades(eye,false);
                }
            }
        }
        using(streamMarker.Auto())PumpFacades(now);
    }
}
