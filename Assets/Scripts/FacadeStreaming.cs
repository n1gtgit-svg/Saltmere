using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

public partial class HarbourWorld
{
    // One resident mesh per skin, irrespective of how many parcels share it.
    const int MaxJobs=3;
    const float RetentionSeconds=8;
    static string FacadeKey(Parcel parcel)=>"Bay"+(parcel.Skin>0?parcel.Skin:parcel.Type).ToString("00");

    sealed class FacadeSite
    {
        public string key;
        public Transform root;
        public Bounds bounds;
        public LODGroup group;
        public MeshFilter detail;
        public MeshRenderer renderer;
        public LOD[] fallback,full;

        public void Bind(CoastModel model){
            if(model==null){
                group.SetLODs(fallback);
                renderer.gameObject.SetActive(false);
                detail.sharedMesh=null;
            }else{
                detail.sharedMesh=model.mesh;
                renderer.sharedMaterials=model.mats;
                renderer.gameObject.SetActive(true);
                group.SetLODs(full);
            }
            group.RecalculateBounds();
        }
    }
    sealed class FacadeRecord
    {
        public string key;
        public readonly List<FacadeSite> sites=new List<FacadeSite>();
        public CoastModel loaded;
        public ResourceRequest request;
        public Task<CoastGeometry> decode;
        public float distance,releaseAt;
        public bool wanted,failed;
        public bool Busy=>request!=null||decode!=null;
    }
    readonly Dictionary<string,FacadeRecord> facades=new Dictionary<string,FacadeRecord>();
    readonly List<FacadeRecord> pendingFacades=new List<FacadeRecord>(100);
    readonly List<FacadeRecord> activeFacades=new List<FacadeRecord>(MaxJobs);
    readonly List<FacadeRecord> retiredFacades=new List<FacadeRecord>(100);
    public int ResidentFacades{get;private set;}
    public int PendingFacades=>pendingFacades.Count+activeFacades.Count;
    public int TotalFacades=>facades.Count;

    void RegisterFacade(FacadeSite site,CoastModel far){
        var simple=new GameObject(site.key+"Far");
        simple.transform.SetParent(site.root,false);
        simple.AddComponent<MeshFilter>().sharedMesh=far.mesh;
        var renderer=simple.AddComponent<MeshRenderer>();
        renderer.sharedMaterials=far.mats;
        site.bounds=renderer.bounds;
        var detail=new GameObject(site.key);
        detail.transform.SetParent(site.root,false);
        detail.SetActive(false);
        site.detail=detail.AddComponent<MeshFilter>();
        site.renderer=detail.AddComponent<MeshRenderer>();
        site.group=site.root.gameObject.AddComponent<LODGroup>();
        var low=new LOD(.012f,new Renderer[]{renderer});
        site.fallback=new[]{low};
        site.full=new[]{new LOD(.38f,new Renderer[]{site.renderer}),low};
        site.group.SetLODs(site.fallback);
        site.group.RecalculateBounds();
        if(!facades.TryGetValue(site.key,out var entry))
            facades.Add(site.key,entry=new FacadeRecord{key=site.key});
        entry.sites.Add(site);
    }
    static int FarthestFirst(FacadeRecord a,FacadeRecord b)=>b.distance.CompareTo(a.distance);
    static readonly System.Comparison<FacadeRecord> ByDistance=FarthestFirst;
    void PlanFacades(Vector3 at,bool playing){
        pendingFacades.Clear();
        foreach(var entry in facades.Values){
            float d=float.PositiveInfinity;
            if(playing)foreach(var site in entry.sites)d=Mathf.Min(d,DistanceTo(at,site.bounds));
            entry.distance=d;
            bool next=playing&&CityRanges.WantsFacade(d,DetailLevel,entry.wanted);
            if(!next&&entry.wanted&&entry.loaded!=null){
                entry.releaseAt=Time.unscaledTime+RetentionSeconds;
                retiredFacades.Add(entry);
            }
            if(next&&!entry.wanted&&entry.loaded!=null)retiredFacades.Remove(entry);
            entry.wanted=next;
            if(next&&entry.loaded==null&&!entry.Busy&&!entry.failed)pendingFacades.Add(entry);
        }
        pendingFacades.Sort(ByDistance);
    }

    static Task<CoastGeometry> DecodeAsync(byte[] bytes){
        return Task.Run(()=>CoastGeometry.Decode(bytes,tones.Length));
    }
    // ResourceRequest cannot be cancelled. Drain obsolete jobs without uploading
    // them after travel. A failed high LOD always leaves the lower LOD in place.
    bool AdvanceFacade(FacadeRecord entry){
        if(entry.request!=null){
            if(!entry.request.isDone)return false;
            var asset=entry.request.asset as TextAsset;
            entry.request=null;
            if(!asset)throw new FileNotFoundException("Missing Coast/"+entry.key);
            try{
                if(!entry.wanted)return true;
                entry.decode=DecodeAsync(asset.bytes);
            }finally{Resources.UnloadAsset(asset);}
            return false;
        }
        if(!entry.decode.IsCompleted)return false;
        var data=entry.decode.GetAwaiter().GetResult();
        entry.decode=null;
        if(!entry.wanted)return true;
        using(uploadMarker.Auto()){
            var model=UploadCoast(entry.key,data);
            foreach(var site in entry.sites)site.Bind(model);
            entry.loaded=model;
            ResidentFacades++;
        }
        return true;
    }
    void PumpFacades(float now){
        // Retire one shared mesh per frame, oldest first.
        if(retiredFacades.Count>0&&now>=retiredFacades[0].releaseAt){
            var old=retiredFacades[0];
            retiredFacades.RemoveAt(0);
            foreach(var site in old.sites)site.Bind(null);
            Destroy(old.loaded.mesh);
            old.loaded=null;
            ResidentFacades--;
        }
        for(int i=0;i<activeFacades.Count;i++){
            var entry=activeFacades[i];
            try{
                if(!AdvanceFacade(entry))continue;
            }catch(System.Exception ex){
                entry.failed=true;
                entry.decode=null;
                entry.request=null;
                Debug.LogWarning("Saltmere / "+entry.key+" / keeping distant facade. "+ex.Message);
            }
            activeFacades.RemoveAt(i);
            break; // At most one mesh upload per frame.
        }
        while(activeFacades.Count<MaxJobs&&pendingFacades.Count>0){
            int last=pendingFacades.Count-1;
            var entry=pendingFacades[last];
            pendingFacades.RemoveAt(last);
            entry.request=Resources.LoadAsync<TextAsset>("Coast/"+entry.key);
            activeFacades.Add(entry);
        }
    }
    void OnDestroy(){
        foreach(var record in facades.Values)
            if(record.loaded!=null&&record.loaded.mesh)Destroy(record.loaded.mesh);
        foreach(var model in models.Values)if(model.mesh)Destroy(model.mesh);
        foreach(var mesh in mergedFacades)if(mesh)Destroy(mesh);
    }
}
