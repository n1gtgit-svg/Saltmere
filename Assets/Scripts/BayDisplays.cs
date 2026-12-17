using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class DisplayState
{
    public int Id,Cycle,Taken;
    public string Name;
    public int[] Items;
    public bool Broken;
}

public partial class HarbourWorld
{
    sealed class Showcase
    {
        public Shop shop;
        public DisplayState state;
        public bool visible;
        public GameObject glass;
        public readonly Transform[] goods=new Transform[3];
    }
    readonly Dictionary<string,Showcase> cases=new Dictionary<string,Showcase>();
    static readonly string[] TierPaint={"FFFFFF","9BDBBE","65B8F4","F6BA54"};
    public static string TierColor(int tier){return TierPaint[tier];}
    public IEnumerable<KeyValuePair<string,Vector3>> BaySites()
    {
        foreach(var shop in shops)if(shop.spec.Tier>0)
            yield return new KeyValuePair<string,Vector3>(shop.spec.Name,shop.root.TransformPoint(Vector3.forward*shop.spec.Depth*.60f));
    }
    public bool IsVilla(string name)
    {
        foreach(var shop in shops)if(shop.spec.Name==name)return shop.spec.Style=="House";
        return false;
    }
    public int RoomTier(string name)
    {
        foreach(var shop in shops)if(shop.spec.Name==name)return shop.spec.Tier;
        return 0;
    }
    static Vector3 ShelfPoint(StoreSpec s,int slot)
    {
        float side=slot==2?1:-1;
        float frac=slot==0?.27f:slot==1?.73f:.5f;
        return new Vector3(side*(s.Width/2-.41f),s.Style=="House"?1.07f:.995f,.70f+(s.Desk-.9f)*frac);
    }
    void ShowItem(Transform t,int item)
    {
        if(item>=8&&item<=11){
            RetailObject(t,0,0,item==8?0:item-7,2,1,item==10?"D6A073":"506A80",0);
        }else if(item==0||item==2){
            DisplayProp(t,item==0?"Phone":"Laptop",Vector3.zero,item==0?.153f:.335f);
        }else if(item==5){
            DisplayJewellery(t);
        }else if(item==7){
            var pouch=new GameObject("First aid pouch").transform;
            pouch.SetParent(t,false);pouch.localScale=Vector3.one*.64f;t=pouch;
            Box(t,0,.12f,0,.31f,.24f,.15f,"CE4745","SM_Canvas");
            Box(t,0,.12f,-.08f,.16f,.046f,.01f,Ivory);
            Box(t,0,.12f,-.087f,.046f,.16f,.01f,Ivory);
            Box(t,0,.26f,0,.125f,.04f,.04f,ShopMetal);
        }else if(item==1){
            DisplayAudio(t);
        }else{
            Box(t,0,.15f,0,.295f,.30f,.16f,item==6?"D98B45":"394E68","SM_Canvas");
            Box(t,0,.094f,-.10f,.22f,.13f,.04f,ShopMetal);
            for(int k=-1;k<=1;k+=2)Box(t,.09f*k,.22f,-.093f,.028f,.16f,.025f,Ivory);
            Box(t,0,.325f,0,.11f,.05f,.06f,ShopMetal);
        }
    }
    void Shatter(Transform pane)
    {
        for(int i=0;i<12;i++){
            var shard=Box(pane.parent,pane.localPosition.x,1.20f+.055f*(i%5),pane.localPosition.z+(i/11f-.5f)*pane.localScale.z,.018f,.06f,.04f,"B5E4E6");
            shard.transform.localRotation=Quaternion.Euler(i*15,18,i*31);
            shard.AddComponent<BayGlassChip>().drift=new Vector3(.35f+.05f*i,.42f+.08f*(i%4),.09f*(i-6));
            Destroy(shard,.46f);
        }
    }
    public void SyncDisplays(DisplayState[] states)
    {
        foreach(var room in cases.Values)room.visible=false;
        if(states!=null)foreach(var state in states){
            Showcase c;
            if(!cases.TryGetValue(state.Name,out c)){
                var shop=shops.Find(a=>a.spec.Name==state.Name);
                if(shop==null)continue;
                c=new Showcase{shop=shop};
                cases.Add(state.Name,c);
            }
            c.visible=true;
            var old=c.state;
            c.state=state;
            if(old==null||old.Cycle!=state.Cycle||old.Taken!=state.Taken||old.Broken!=state.Broken)RefreshDisplay(c);
        }
        foreach(var c in cases.Values)if(!c.visible&&c.state!=null){c.state=null;RefreshDisplay(c);}
    }
    void RefreshDisplay(Showcase c)
    {
        var data=c.state;
        var s=c.shop.spec;
        int previous;
        bool known=cycles.TryGetValue(s.Name,out previous);
        if(data==null||!known||previous!=data.Cycle){
            foreach(var good in c.goods)if(good)Destroy(good.gameObject);
            System.Array.Clear(c.goods,0,3);
            if(c.glass)Destroy(c.glass);
            c.glass=null;
            cycles.Remove(s.Name);
            if(data==null)return;
            cycles[s.Name]=data.Cycle;
        }
        if(!data.Broken&&!c.glass){
            c.glass=Box(c.shop.root,-s.Width/2+plan.Rack+.015f,1.33f,.7f+(s.Desk-.9f)/2,.022f,.52f,s.Desk-.90f,"FFFFFF");
            if(s.Style!="House"){
                var panel=c.glass.transform;
                panel.localPosition+=Vector3.down*.07f;
                float width=plan.Rack-plan.Wall;
                var lid=Box(c.shop.root,-s.Width/2+plan.Wall+width/2,1.52f,panel.localPosition.z,width,.016f,s.Desk-.9f,"FFFFFF");
                var lidRenderer=lid.GetComponent<Renderer>();
                lidRenderer.sharedMaterial=windowGlass;
                lidRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                lid.transform.SetParent(panel,true);
            }
            var renderer=c.glass.GetComponent<Renderer>();
            renderer.sharedMaterial=windowGlass;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }else if(data.Broken&&c.glass){
            Shatter(c.glass.transform);
            Destroy(c.glass);c.glass=null;
        }
        for(int i=0;i<3;i++){
            if((data.Taken&(1<<i))!=0){
                if(c.goods[i])Destroy(c.goods[i].gameObject);
                c.goods[i]=null;continue;
            }
            if(c.goods[i])continue;
            var t=new GameObject("Display item "+i).transform;
            t.SetParent(c.shop.root,false);
            t.localPosition=ShelfPoint(s,i);
            t.localRotation=Quaternion.Euler(0,i==2?90:-90,0);
            Box(t,0,-.009f,0,data.Items[i]==5?.115f:.375f,.018f,data.Items[i]==5?.115f:.29f,"EBE3D7","SM_Velour");
            t.localPosition+=Vector3.up*.018f;
            if(data.Items[i]==5 && (data.Cycle+data.Id+i)%2==0){
                t.GetChild(0).localScale=new Vector3(.115f,.018f,.207f);
                Wristwatch(t,0,0,0,"98583D");
            }else ShowItem(t,data.Items[i]);
            c.goods[i]=t;
        }
    }
    readonly Dictionary<string,int> cycles=new Dictionary<string,int>();
    public bool FocusItem(Vector3 pos,Camera cam,float reach,out DisplayState data,out int slot,out Vector3 anchor)
    {
        data=null;slot=-1;anchor=Vector3.zero;
        Showcase c;
        if(!cases.TryGetValue(IndoorShop(pos),out c)||c.state==null)return false;
        float best=10;
        for(int i=0;i<3;i++){
            if(!c.goods[i])continue;
            var target=c.goods[i].position+Vector3.up*.14f;
            var delta=target-pos;delta.y=0;
            if(delta.sqrMagnitude>reach*reach||Vector3.Dot(delta,cam.transform.forward)<0)continue;
            var screen=cam.WorldToViewportPoint(target);
            if(screen.z<=0||screen.x<0||screen.x>1||screen.y<0||screen.y>1)continue;
            float score=Mathf.Pow(screen.x-.5f,2)+Mathf.Pow(screen.y-.5f,2)+delta.sqrMagnitude*.004f;
            if(score>=best)continue;
            best=score;data=c.state;slot=i;anchor=target;
        }
        return slot>=0;
    }
}
