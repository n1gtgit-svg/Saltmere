using System.Collections.Generic;
using UnityEngine;

public partial class HarbourWorld
{
    sealed class SkylineBlock
    {
        public GameObject detailed,skyline;
        public Bounds bounds;
        public int mode=-1;
    }
    readonly List<SkylineBlock> skylineBlocks=new List<SkylineBlock>();
    readonly List<Mesh> mergedFacades=new List<Mesh>();

    void PackSkyline(List<FacadeSite> houses){
        var tiles=new Dictionary<Vector2Int,List<FacadeSite>>();
        foreach(var site in houses){
            var key=CityCell(site.root.position);
            if(!tiles.TryGetValue(key,out var members))tiles[key]=members=new List<FacadeSite>();
            members.Add(site);
        }
        foreach(var pair in tiles){
            var centre=new Vector3(CityX+(pair.Key.x+.5f)*CellSize,0,(pair.Key.y+.5f)*CellSize);
            var parent=Group("Residential block",centre);
            zoneRoots[parent.gameObject]=CityZone;
            var near=new GameObject("Local LOD");near.transform.SetParent(parent,false);
            var block=new SkylineBlock{detailed=near};
            bool pack=pair.Value.Count>=3;
            var batches=new Dictionary<Material,List<CombineInstance>>();
            bool first=true;
            foreach(var site in pair.Value){
                site.root.SetParent(near.transform,true);
                var model=Model(site.key+"Far");
                RegisterFacade(site,model);
                if(first){block.bounds=site.bounds;first=false;}
                else block.bounds.Encapsulate(site.bounds);
                if(!pack)continue;
                for(int n=0;n<model.mats.Length;n++){
                    var mat=model.mats[n];
                    if(!batches.TryGetValue(mat,out var units))batches[mat]=units=new List<CombineInstance>();
                    units.Add(new CombineInstance{mesh=model.mesh,subMeshIndex=n,
                        transform=parent.worldToLocalMatrix*site.root.localToWorldMatrix});
                }
            }
            skylineBlocks.Add(block);
            if(!pack)continue;
            var far=block.skyline=new GameObject("Distant block");
            far.transform.SetParent(parent,false);
            foreach(var batch in batches){
                var item=new GameObject("Block facade");
                item.transform.SetParent(far.transform,false);
                var combined=new Mesh{name="Skyline",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                combined.CombineMeshes(batch.Value.ToArray(),true,true);
                combined.UploadMeshData(true);
                mergedFacades.Add(combined);
                item.AddComponent<MeshFilter>().sharedMesh=combined;
                var renderer=item.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=batch.Key;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            far.SetActive(false);
        }
        foreach(var pair in models)
            if(pair.Key.StartsWith("Bay")&&pair.Key.EndsWith("Far")&&pair.Value.mesh.isReadable)
                pair.Value.mesh.UploadMeshData(true);
    }
    void SkylineDistance(Vector3 at,float range){
        PackedBlocks=0;
        foreach(var b in skylineBlocks){
            int next=CityRanges.BlockMode(DistanceTo(at,b.bounds),DetailLevel,range,b.mode,b.skyline!=null);
            if(next==1)PackedBlocks++;
            if(next==b.mode)continue;
            b.mode=next;
            b.detailed.SetActive(next==0);
            if(b.skyline)b.skyline.SetActive(next==1);
        }
    }
}
