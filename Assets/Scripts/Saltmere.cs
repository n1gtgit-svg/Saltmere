using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

[Serializable] public class Citizen { public string ID; public float X,Z,Yaw; public bool Riding,Swimming,Car; public float Lift,Pitch; public int Cash,Job,Completed,Plot,Stock,Shop,Seq,Role; public int[] Equipped; }
[Serializable] public class Home {
    public string ID; public long Ends;
    public int Plot,House,Fence,Paint,Gate,Garage,Warehouse,Lamp,Generator,Farm,Decor,Foundation,Facade,Roof,Entrance,Windows;
    public const int SlotCount=14;
    public int Level(int k){return new[]{House,Fence,Gate,Garage,Warehouse,Lamp,Generator,Farm,Decor,Foundation,Facade,Roof,Entrance,Windows}[k];}
    public string Signature(){return JsonUtility.ToJson(this);}
}
[Serializable] public class ChatLine { public string ID,Text; }
[Serializable] public class GearEntry { public int Item,Cost; }
[Serializable] public class BagStack { public int Item,At,W,H,Qty,Limit; }
[Serializable] public class Packet {
    public BagStack[] Grid; public int Used; public bool[] CanFit;
    public GearEntry[] GearCatalog; public int[] Stash,Equipped; public int StashCapacity;
    public bool GearShop,MotelShopTerminal,StashAccess,HasGearPoint; public float GearX,GearZ;
    public ChatLine[] Chat;
    public Citizen Me; public Citizen[] People; public Home[] Homes;public string[] Owners;
    public DisplayState[] Displays; public string Store; public int BayLayout,HP; public float Crossing; public bool Extracted,Defeated;
    public int Zone,Marked,Net,Capacity,Protocol,Grade,Role,Spot,Remaining,Officers,Seats;public int[] Prices,Ranks,Loot,Modules,Documents,Balances;
    public bool Terminal,InCity,AtVan;public string Msg,Token;
}
[Serializable] public class WorldInfo { public string WorldID; public int Protocol; }
[Serializable] public class Command {public string Token,Op,Choice; public int Seq,Plot,Kind,Rank;public float X,Z,Yaw;}
public partial class Saltmere : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){if(!FindObjectOfType<Saltmere>())new GameObject("Saltmere").AddComponent<Saltmere>();}
    HarbourWorld world; Camera cam, localMapCamera; RenderTexture localMapTexture; Transform hero; Packet state;
    readonly Dictionary<string,Transform> peers=new Dictionary<string,Transform>();
    readonly Dictionary<string,Vector3> peerTargets=new Dictionary<string,Vector3>();
    readonly Dictionary<int,GameObject> estates=new Dictionary<int,GameObject>();
    readonly Dictionary<int,string> signatures=new Dictionary<int,string>();
    string endpoint="127.0.0.1:7790",url,token,identityKey,notice="",recipient="";
    bool badIdentity,forceNew,lastLocal,inventory,chatOpen,focusChat; string chatText=""; int lastZone=-1;
    readonly Queue<string> legacyTokens=new Queue<string>();
    int lang,page,branch,selectedDistrict; Vector2 scroll,sidebarScroll; float yaw=155,zoom=3.15f,miniZoom=1f; Vector2 move;  bool disconnect;
    bool running,busy,terminal,map,menu,worldMapMode; Command pending;
    readonly SaltmereInterface ui=new SaltmereInterface();
    ShoulderCamera shoulder; float cameraPitch=10f;  bool cameraReset=true; float noticeUntil;
    System.Diagnostics.Process localServer;
    string T(string all){return all.Split('|')[lang];}
    void Start()
    {
        lang=Mathf.Clamp(PlayerPrefs.GetInt("language",0),0,3);
        world=new GameObject("Harbour").AddComponent<HarbourWorld>();world.Generate();
        cam=Camera.main;if(!cam){cam=new GameObject("Camera").AddComponent<Camera>();cam.tag="MainCamera";}
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=HarbourWorld.Hex("B3CDD0");cam.farClipPlane=235;cam.fieldOfView=58;cam.nearClipPlane=.14f;
        if(!cam.GetComponent<CoastalLight>())cam.gameObject.AddComponent<CoastalLight>();
        world.InitClimate(cam);
        hero=world.Avatar("Resident",HarbourWorld.Hex("DA835D"),true);hero.gameObject.SetActive(false);
        shoulder=new ShoulderCamera(hero);
        // Independent, real top-down view. It renders the same active zone as the 3D world.
        localMapTexture=new RenderTexture(512,512,16,RenderTextureFormat.ARGB32);
        localMapTexture.name="SaltmereLiveLocalMap";
        localMapTexture.Create();
        localMapCamera=new GameObject("Saltmere Live Map Camera").AddComponent<Camera>();
        localMapCamera.orthographic=true;
        localMapCamera.aspect=1f;
        localMapCamera.clearFlags=CameraClearFlags.SolidColor;
        localMapCamera.backgroundColor=HarbourWorld.Hex("B0A68C");
        localMapCamera.nearClipPlane=.1f;
        localMapCamera.farClipPlane=350f;
        localMapCamera.targetTexture=localMapTexture;
        localMapCamera.depth=-10f;
        localMapCamera.transform.rotation=Quaternion.Euler(90f,0f,0f);
        localMapCamera.enabled=false;

        Application.runInBackground=true;Application.targetFrameRate=60;
    }
    void Connect(bool local,bool newIdentity=false)
    {
        if(busy||running)return;notice="";badIdentity=false;forceNew=newIdentity;lastLocal=local;
        if(local){endpoint="127.0.0.1:7791";
            try{if(localServer==null||localServer.HasExited){
                string python;
                var lookup=new System.Diagnostics.ProcessStartInfo("py","-3 -c \"import sys; print(sys.executable)\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
                using(var probe=System.Diagnostics.Process.Start(lookup)){python=probe.StandardOutput.ReadToEnd().Trim();probe.WaitForExit();if(probe.ExitCode!=0||!File.Exists(python))throw new IOException();}
                var info=new System.Diagnostics.ProcessStartInfo(python,"\""+Path.Combine(Application.streamingAssetsPath,"server.py")+"\" --port 7791 --save \""+Path.Combine(Application.persistentDataPath,"saltmere.sqlite")+"\"");
                info.UseShellExecute=false;info.CreateNoWindow=true;localServer=System.Diagnostics.Process.Start(info);}}
            catch(Exception){notice=T("Для локального мира нужен Python 3 и команда py.|Для локального світу потрібні Python 3 і команда py.|Install Python 3 with the py launcher.|Zainstaluj Python 3 z poleceniem py.");return;}}
        url="http://"+endpoint.Trim()+"/play";StartCoroutine(Session(local));
    }
    IEnumerator Session(bool local)
    {
        busy=true;if(local)yield return new WaitForSecondsRealtime(.9f);
        if(local&&(localServer==null||localServer.HasExited)){notice="Local server did not start (port 7791).";busy=false;yield break;}
        using(var handshake=UnityWebRequest.Get(url.Substring(0,url.Length-5)+"/world")){
            handshake.timeout=4;yield return handshake.SendWebRequest();
            if(handshake.result!=UnityWebRequest.Result.Success){notice="Server unavailable / incompatible ("+handshake.error+")";busy=false;yield break;}
            WorldInfo info=null;try{info=JsonUtility.FromJson<WorldInfo>(handshake.downloadHandler.text);}catch(ArgumentException){}
            if(info==null||info.Protocol!=5||string.IsNullOrEmpty(info.WorldID)){notice="Protocol error: version 5 required";busy=false;yield break;}
            identityKey="identity:world:"+info.WorldID;
            legacyTokens.Clear();
            if(!forceNew){
                var candidates=new List<string>();
                candidates.Add(PlayerPrefs.GetString(identityKey,""));
                candidates.Add(PlayerPrefs.GetString("identity:"+url,""));
                // Only try old local aliases on a loopback connection, never on a remote server.
                string host=endpoint.Trim().ToLowerInvariant();
                if(local||host.StartsWith("127.0.0.1:")||host.StartsWith("localhost:")){
                    foreach(string address in new[]{"127.0.0.1:7790","localhost:7790","127.0.0.1:7791","localhost:7791"})
                        candidates.Add(PlayerPrefs.GetString("identity:http://"+address+"/play",""));
                }
                var unique=new HashSet<string>();foreach(string candidate in candidates)if(!string.IsNullOrEmpty(candidate)&&unique.Add(candidate))legacyTokens.Enqueue(candidate);
            }
            token=legacyTokens.Count>0?legacyTokens.Dequeue():"";
        }
        Command req=new Command{Op="join"};
        while(true){
            if(disconnect){req=new Command{Op="leave",Seq=state.Me.Seq+1};}req.Token=token;
            using(var h=new UnityWebRequest(url,"POST")){
                h.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(req)));h.downloadHandler=new DownloadHandlerBuffer();
                h.SetRequestHeader("Content-Type","application/json");h.timeout=4;yield return h.SendWebRequest();
                if(h.result!=UnityWebRequest.Result.Success){
                    if(req.Op=="join"&&h.responseCode==403){if(legacyTokens.Count>0){token=legacyTokens.Dequeue();continue;}badIdentity=true;notice=T("Ключ персонажа не подходит этому миру. Старый персонаж не удалён.|Ключ не підходить цьому світу.|Character key does not match this world.|Klucz postaci nie pasuje do świata.");break;}
                    notice=T("Нет связи с сервером|Немає зв’язку із сервером|Server unavailable|Brak połączenia")+ " ("+h.error+")";break;}
                Packet next=null;try{next=JsonUtility.FromJson<Packet>(h.downloadHandler.text);}catch(ArgumentException){}
                if(next==null||next.Me==null||next.Protocol!=5){notice="Protocol error";break;}
                if(!string.IsNullOrEmpty(next.Token)){token=next.Token;PlayerPrefs.Save();}
                if(req.Op=="join"){PlayerPrefs.SetString(identityKey,token);PlayerPrefs.Save();}
                if(next.BayLayout!=200){notice=T("Обновите сервер до 2.0.0|Оновіть сервер до 2.0.0|Update server to 2.0.0|Zaktualizuj serwer do 2.0.0");break;}
                if(req.Op!="move"&&req.Op!="join"){notice=Response(next.Msg);noticeUntil=Time.unscaledTime+5f;}
                if((req.Op=="take_display"||req.Op=="buy_gear")&&next.Msg=="ok"&&state!=null){
                    var finds=new List<string>();
                    for(int i=0;i<next.Loot.Length;i++)if(next.Loot[i]>state.Loot[i])finds.Add(LootName(i)+" ×"+(next.Loot[i]-state.Loot[i]));
                    for(int i=0;i<6;i++)if(next.Documents[i]>state.Documents[i])finds.Add(DocName(i/3)+" T"+(i%3+1));
                    notice=string.Join(", ",finds);
                }
                if(req.Op=="leave")break;
                if(next.Defeated&&(state==null||!state.Defeated)){
                    notice=T("Поражение. Добыча и экипировка потеряны|Поразка. Здобич і спорядження втрачено|Defeat. Loot and equipment lost|Porażka. Utracono łup i wyposażenie");noticeUntil=Time.unscaledTime+8;
                    map=menu=inventory=terminal=chatOpen=false;pending=null;
                }
                state=next;Apply();running=true;busy=false;
                if(req.Op=="travel"&&next.Msg=="ok"){map=false;inventory=false;}
                if(req.Op=="surrender"&&next.Msg=="ok"){disconnect=true;busy=true;}
            }
            yield return new WaitForSecondsRealtime(.08f);
            if(!running)break;
            req=pending??new Command{Op="move",X=move.x,Z=move.y,Yaw=hero.eulerAngles.y};pending=null;req.Seq=state.Me.Seq+1;
        }
        waypoint=null;serverSelect=true;Capture(false);running=false;move=Vector2.zero;disconnect=false;busy=false;terminal=false;map=false;menu=false;inventory=false;chatOpen=false;chatText="";lastZone=-1;pending=null;state=null;hero.gameObject.SetActive(false);world.ShowZone(HarbourWorld.CityZone);
        foreach(var t in peers.Values)Destroy(t.gameObject);peers.Clear();peerTargets.Clear();
        foreach(var b in estates.Values)Destroy(b);estates.Clear();signatures.Clear();world.SyncDisplays(null);targetDisplay=null;
    }
    string Response(string code){
        switch(code){
            case "swimming":return T("Сначала выйдите на берег|Спершу вийдіть на берег|Return to shore first|Wróć na brzeg");
            case "exit_bridge":return T("Пройдите мост EXIT|Пройдіть міст EXIT|Cross an EXIT bridge|Przejdź most EXIT");
            case "glass":return T("Витрина закрыта|Вітрина закрита|Case closed|Gablota zamknięta");
            case "open":return T("Стекло уже разбито|Скло вже розбито|Already open|Już otwarte");
            case "stale":return T("Предметы обновились|Предмети оновлено|Items refreshed|Towar uzupełniony");
            case "dock":return T("Прокат у отметки V|Прокат біля позначки V|Rental at V marker|Wypożyczalnia przy V");
            case "riding":return T("Сначала сойдите [V]|Спочатку зійдіть [V]|Dismount first [V]|Najpierw zsiądź [V]");
            case "busy":return T("Сначала завершите текущую игровую цель|Спочатку завершіть ціль|Finish the current objective first|Zakończ bieżący cel");
            case "ok":return T("Готово|Готово|Done|Gotowe");
            case "loot_empty":return T("Предмет уже забрали|Предмет вже забрали|Item already collected|Przedmiot już zabrany");
            case "gear_shop":return T("Подойдите к магазину|Підійдіть до магазину|Approach the shop|Podejdź do sklepu");
            case "stash_home":return T("Склад доступен в своём доме|Склад доступний у своєму домі|Storage is available at your home|Magazyn dostępny we własnym domu");
            case "equipped":return T("Слот уже занят|Слот уже зайнятий|Slot already occupied|Slot zajęty");
            case "not_equipped":return T("Слот пуст|Слот порожній|Slot is empty|Slot pusty");
            case "stash_full":return T("Склад заполнен|Склад заповнений|Storage full|Magazyn pełny");
            case "full_bag":return T("Освободи место у скупщика|Звільни місце у скупника|Sell loot to free bag space|Sprzedaj łup, aby zwolnić miejsce");
            case "full":return T("В полиции нет мест|У поліції немає місць|Police roster full|Brak miejsc w policji");
            case "wait":return T("Подожди восстановления точки|Зачекай відновлення точки|Wait for the objective|Poczekaj na odnowienie punktu");
            case "role":return T("Роль пока недоступна|Роль поки недоступна|Role unavailable|Rola niedostępna");
            case "funds":return T("Недостаточно денег|Недостатньо грошей|Insufficient funds|Brak środków");
            case "taken":return T("Уже занято|Уже зайнято|Already occupied|Już zajęte");
            default:return T("Действие недоступно|Дія недоступна|Action unavailable|Akcja niedostępna")+" ("+code+")";
        }
    }

    Vector3 ActorPoint(float x,float z){
        return new Vector3(x,state.InCity?HarbourWorld.PavementHeight(x-HarbourWorld.CityX,z):0,z);
    }
    void Apply(){
        var p=state.Me;Vector3 destination=ActorPoint(p.X,p.Z);
        if(!hero.gameObject.activeSelf||lastZone!=state.Zone||Vector3.Distance(hero.position,destination)>20){hero.position=destination;hero.gameObject.SetActive(true);}
        if(lastZone!=state.Zone){move=Vector2.zero;world.ShowZone(state.Zone);cameraReset=true;chatOpen=false;chatText="";lastZone=state.Zone;foreach(var t in peers.Values)Destroy(t.gameObject);peers.Clear();peerTargets.Clear();}
        world.RoleBadge(hero,state.Role);world.SyncDisplays(state.Displays);
        var active=new HashSet<string>();
        foreach(var a in state.People??new Citizen[0]){
            active.Add(a.ID);Transform peer;
            Vector3 next=ActorPoint(a.X,a.Z);
            if(!peers.TryGetValue(a.ID,out peer)){
                peer=world.Avatar(a.ID,HarbourWorld.Hex("548F9F"),true);peer.position=next;peers[a.ID]=peer;
            }
            peerTargets[a.ID]=next;world.RoleBadge(peer,a.Role);
        }
        foreach(var id in new List<string>(peers.Keys))if(!active.Contains(id)){Destroy(peers[id].gameObject);peers.Remove(id);peerTargets.Remove(id);}
        bool homeGeometryChanged=false;
        foreach(var h in state.Homes){
            string signature=h.Signature();string old;
            if(signatures.TryGetValue(h.Plot,out old)&&old==signature){if(estates.ContainsKey(h.Plot))estates[h.Plot].SetActive(h.Plot%15==state.Zone);continue;}
            if(estates.ContainsKey(h.Plot))Destroy(estates[h.Plot]);
            estates[h.Plot]=world.Estate(h);estates[h.Plot].SetActive(h.Plot%15==state.Zone);signatures[h.Plot]=signature;homeGeometryChanged=true;
        }
        foreach(int key in new List<int>(estates.Keys)){
            if(!Array.Exists(state.Homes,x=>x.Plot==key)){Destroy(estates[key]);estates.Remove(key);signatures.Remove(key);homeGeometryChanged=true;}
        }
        if(homeGeometryChanged||cameraReset)world.SyncHomeCameraBounds(state.Homes);
        if(!state.Terminal)terminal=false;
    }
    DisplayState targetDisplay;
    int targetSlot;
    Vector3 targetPoint;
    bool BehindGlass(){return targetSlot<2&&!targetDisplay.Broken;}
    void DisplayInput(Vector3 pos){
        targetDisplay=null;
        if(!aiming||!state.InCity||state.Me.Riding||state.Me.Swimming)return;
        float reach=2.1f+.1f*state.Ranks[4];
        if(!world.FocusItem(pos,cam,reach,out targetDisplay,out targetSlot,out targetPoint)||state.Role!=1)return;
        bool closed=BehindGlass();
        if(closed?Input.GetKeyDown(KeyCode.F):interact){
            var gesture=hero.GetComponent<SaltmereAvatarMotion>();
            if(gesture&&!closed)gesture.Reach(targetPoint);
            Send(closed?"smash":"take_display",targetDisplay.Id,targetDisplay.Cycle,targetSlot);
        }
    }
    void Update(){
        if(!cam)return;
        world.OutsideCityMenu=running&&state!=null;
        UpdatePerformance();
        if(world.OutsideCityMenu)CityOptions();
        if(world.OutsideCityMenu)TourUpdate();
        if(!running||state==null){world.SwimWake(Vector3.zero,false);Capture(false);cam.transform.position=HarbourWorld.City(45,28)+Vector3.up*10;cam.transform.LookAt(HarbourWorld.City(-38,24)+Vector3.up*4);return;}
        var p=state.Me;Vector3 pos=ActorPoint(p.X,p.Z);pos.y=hero.position.y;hero.position=Vector3.Lerp(hero.position,pos,1-Mathf.Exp(-16*Time.deltaTime));
        foreach(var pair in peers){Vector3 goal;if(!peerTargets.TryGetValue(pair.Key,out goal))continue;
            goal.y=pair.Value.position.y;var delta=goal-pair.Value.position;if(delta.sqrMagnitude>100)pair.Value.position=goal;
            else if(delta.sqrMagnitude>.0001f){pair.Value.position=Vector3.Lerp(pair.Value.position,goal,1-Mathf.Exp(-13*Time.deltaTime));}}
        if(Input.GetKeyDown(KeyCode.Return)&&!map&&!menu&&!terminal&&!inventory){if(chatOpen){if(!string.IsNullOrWhiteSpace(chatText))Send("chat",target:chatText.Trim());chatText="";chatOpen=false;}else{chatOpen=true;focusChat=true;}}
        if(Input.GetKeyDown(KeyCode.Escape)){if(chatOpen)chatOpen=false;else if(terminal)terminal=false;else if(map)map=false;else if(inventory)inventory=false;else menu=!menu;}
        if(Input.GetKeyDown(KeyCode.I)&&!map&&!menu&&!terminal&&!chatOpen)inventory=!inventory;
        if(Input.GetKeyDown(KeyCode.M)&&!menu&&!chatOpen){map=!map;if(map)OpenAtlas();terminal=false;inventory=false;chatOpen=false;}
        if(state.Terminal&&!map&&!menu&&!chatOpen&&Input.GetKeyDown(KeyCode.Tab)){terminal=!terminal;inventory=false;}
        if(state.Extracted){map=worldMapMode=true;inventory=terminal=chatOpen=false;}
        ReadControls();
        PlaceOnSurface(hero,p);
        world.SwimWake(hero.position,p.Swimming);
        foreach(var citizen in state.People??System.Array.Empty<Citizen>()){
            Transform peer;
            if(!peers.TryGetValue(citizen.ID,out peer))continue;
            PlaceOnSurface(peer,citizen);
            peer.rotation=Quaternion.Slerp(peer.rotation,Quaternion.Euler(0,citizen.Yaw,0),1-Mathf.Exp(-16*Time.deltaTime));
        }
        if(state.Zone==HarbourWorld.CityZone)world.UpdateDoors(hero.position,peers);
        shoulder.Follow(cam,world,hero,yaw,cameraPitch,p.Car?Mathf.Max(zoom,5.4f):zoom,cameraReset);
        cameraReset=false;
        DisplayInput(pos);
        if(!state.Me.Riding&&targetDisplay==null&&interact&&state.Grade>=0&&BagCount()>0)Send("sell_all");
    }
    Texture2D chart;
    void ChartBase(Rect area,Vector3 position){
        if(state.InCity){
            if(!chart){chart=Resources.Load<Texture2D>("BayChart");if(chart)chart.wrapMode=TextureWrapMode.Clamp;}
            if(chart){
                var c=MapCentre(position);
                float span=LocalMapExtent()/1040f;
                GUI.DrawTextureWithTexCoords(area,chart,new Rect(.5f+(c.x-HarbourWorld.CityX)/1040f-span/2,.5f+(c.z+120)/1040f-span/2,span,span),false);
                return;
            }
        }
        if(localMapTexture!=null)GUI.DrawTexture(area,localMapTexture,ScaleMode.StretchToFill,false);
    }
    void LateUpdate()
    {
        if(localMapCamera==null)return;
        bool visible=running&&state!=null&&!menu&&(!terminal||map);
        localMapCamera.enabled=visible&&(!state.InCity||!chart);
        if(!visible)return;
        Vector3 position=new Vector3(state.Me.X,0f,state.Me.Z);
        // North-up overview of the islands, player-centred when zoomed.
        localMapCamera.transform.position=MapCentre(position)+Vector3.up*160f;
        localMapCamera.transform.rotation=Quaternion.Euler(90f,0f,0f);
        float extent=LocalMapExtent();
        localMapCamera.orthographicSize=extent*.5f;
    }
    bool Overview(){return state.Zone==15&&map&&!worldMapMode&&atlasZoom<=1.01f;}
    Vector3 MapCentre(Vector3 p){return map&&!worldMapMode?(state.InCity?HarbourWorld.City(0,-120):p)+atlasOffset:p;}
    float LocalMapExtent()
    {
        if(Overview())return 1040f;
        float baseExtent=state.Zone==15?(map?1040f:202f):state.Zone==16?92f:state.Zone==17?64f:100f;
        return baseExtent/(map?atlasZoom:miniZoom);
    }
    string PlayerDirection()
    {
        // Avoid GUIUtility.RotateAroundPivot: it transforms the entire GUI matrix,
        // which shifted the marker away from the character at non-native resolutions.
        float h=Mathf.Repeat(hero.eulerAngles.y,360f);
        string[] directions={"▲","↗","▶","↘","▼","↙","◀","↖"};
        return directions[Mathf.RoundToInt(h/45f)%8];
    }
    static readonly Color ShopTagBackground=new Color(.05f,.12f,.15f,.95f);
    void LocalOverlay(Rect panel,Vector3 position,float extent,bool extended)
    {
        if(state==null)return;
        // World-space indicators use precisely the same projection as the camera.
        Vector3 centre=MapCentre(position);
        if(!state.InCity&&state.HasGearPoint)
            MiniMarker(panel,centre,extent,extent,new Vector3(state.GearX,0,state.GearZ),"shop",ui.Warm,extended?27:18);
        if(state.InCity){
            foreach(var gate in world.ExitMarkers()){
                Vector2 marker=MapPoint(panel,centre,gate,extent,extent);
                if(MiniVisible(panel,marker,19)){
                    var badge=new Rect(marker.x-19,marker.y-10,38,20);
                    ui.RectFill(badge,Citrus);ui.Text(badge,"EXIT",12,TextAnchor.MiddleCenter,Ink,true);
                }
            }
            if(extended){
                void Place(float east,float north,string label){
                    Vector2 loc=MapPoint(panel,centre,new Vector3(HarbourWorld.CityX+east,0,north),extent,extent);
                    if(!MiniVisible(panel,loc,5))return;
                    ui.Image(new Rect(loc.x-5,loc.y-5,10,10),"disc",ui.Warm);
                    if(atlasZoom<3.6f&&(loc-Event.current.mousePosition).sqrMagnitude>196)return;
                    Rect plate=new Rect(Mathf.Clamp(loc.x-69,0,panel.width-138),loc.y>29?loc.y-28:loc.y+6,138,21);
                    ui.RectFill(plate,Ink);ui.Text(plate,T(label),12,TextAnchor.MiddleCenter,ui.Warm,true);
                }
                world.AtlasPlaces(Place,atlasZoom);
                Place(-20,171.5f,"Морской переулок|Морський провулок|Marine Lane|Morski Zaułek");
                Place(-389,-346,"Кедровые дворы|Кедрові двори|Cedar Courts|Cedrowe Podwórza");
                Place(-5,175,"Пляжная терраса|Пляжна тераса|Beach terrace|Taras plażowy");
                Place(-60,258,"Морской рынок|Морський ринок|Pier market|Targ na molo");
                Place(0,213,"Карусель|Карусель|Carousel|Karuzela");
                Place(80,179,"Смотровая|Оглядовий майданчик|Lookout|Punkt widokowy");
                Place(-21,-188.5f,"Ротонда|Ротонда|Rotunda|Rotunda");
                Place(-45,147.5f,"Розарий|Розарій|Rose garden|Ogród różany");
                Place(-428.5f,-330,"Скульптурный сад|Сад скульптур|Sculpture garden|Ogród rzeźb");
                Place(278.5f,-293,"Шашечный сквер|Сквер шашок|Checkers square|Skwer warcabów");
            }
            foreach(float dock in HarbourWorld.DockX){
                if(Overview())continue;
                Vector2 at=MapPoint(panel,centre,HarbourWorld.City(dock,0),extent,extent);
                if(MiniVisible(panel,at,9))ui.Text(new Rect(at.x-9,at.y-9,18,18),"V",14,TextAnchor.MiddleCenter,ui.Warm,true);
            }
            {
                foreach(var site in world.BaySites()){
                    var at=MapPoint(panel,centre,site.Value,extent,extent);
                    if(!MiniVisible(panel,at,9))continue;
                    if(Overview()){
                        // Offset crowded markers while keeping a short leader to each roof.
                        Vector2 shift=Vector2.zero;
                        switch(site.Key){
                            case "GEAR":shift=new Vector2(10,-11);break;
                            case "MOBILE":shift=new Vector2(-4,12);break;
                            case "CEDAR":shift=new Vector2(6,-6);break;
                            case "REED":shift=new Vector2(6,7);break;
                        }
                        if(shift.sqrMagnitude>0){
                            for(int i=0;i<8;i++){
                                Vector2 q=at+shift*(i/8f);
                                ui.RectFill(new Rect(q.x-1,q.y-1,2,2),Ink);
                            }
                            at+=shift;
                        }
                    }
                    int tier=world.RoomTier(site.Key);
                    var ink=HarbourWorld.Hex(HarbourWorld.TierColor(tier));
                    float r=extended?(Overview()?7:10):8;
                    var tag=new Rect(at.x-r,at.y-r,2*r,2*r);
                    if(extended&&(atlasZoom>5||(at-Event.current.mousePosition).sqrMagnitude<144)){
                        var label=new Rect(Mathf.Clamp(at.x-48,0,panel.width-96),at.y-32,96,19);
                        ui.RectFill(label,ShopTagBackground);ui.Text(label,site.Key,12,TextAnchor.MiddleCenter,ui.White,true);
                    }
                    ui.RectFill(tag,ink);
                    ui.RectFill(new Rect(tag.x+1,tag.y+1,2*r-2,2*r-2),ShopTagBackground);
                    ui.Text(tag,tier.ToString(),extended&&!Overview()?14:11,TextAnchor.MiddleCenter,ink,true);
                }
            }
        }
        foreach(var other in state.People??Array.Empty<Citizen>()){
            var point=MapPoint(panel,centre,new Vector3(other.X,0,other.Z),extent,extent);
            if(!MiniVisible(panel,point,8))continue;
            float size=extended?22:14;
            ui.Image(new Rect(point.x-size/2,point.y-size/2,size,size),"disc",Ink);
            ui.Image(new Rect(point.x-size*.36f,point.y-size*.36f,size*.72f,size*.72f),"person",Tide);
            if(extended&&(point-Event.current.mousePosition).sqrMagnitude<160){
                Rect name=new Rect(Mathf.Clamp(point.x-65,0,panel.width-130),Mathf.Max(0,point.y-37),130,22);
                ui.RectFill(name,Ink);ui.Text(name,other.ID,12,TextAnchor.MiddleCenter,Tide,true);
            }
        }
        if(state.InCity&&waypoint.HasValue){
            Vector2 pin=MapPoint(panel,centre,waypoint.Value,extent,extent);
            if(MiniVisible(panel,pin,10)){
                ui.Image(new Rect(pin.x-15,pin.y-15,30,30),"disc",Ink);
                ui.Image(new Rect(pin.x-11,pin.y-11,22,22),"pin",ui.Warm);
            }
        }
        Vector2 centrePoint=MapPoint(panel,centre,position,extent,extent);
        float radius=extended?14:11;
        ui.Image(new Rect(centrePoint.x-radius-2,centrePoint.y-radius-2,2*radius+4,2*radius+4),"disc",Tide);
        ui.Image(new Rect(centrePoint.x-radius,centrePoint.y-radius,2*radius,2*radius),"disc",Ink);
        ui.Text(new Rect(centrePoint.x-14,centrePoint.y-16,28,30),PlayerDirection(),extended?20:16,TextAnchor.MiddleCenter,ui.Accent,true);
    }
    void DrawLocalMap(float w,float h)
    {
        ui.RectFill(new Rect(0,0,w,h),new Color(.03f,.05f,.06f,.94f));
        ui.Text(new Rect(35,20,w-300,35),T("КАРТА МЕСТНОСТИ|МАПА МІСЦЕВОСТІ|LOCAL MAP|MAPA OKOLICY"),26,TextAnchor.MiddleLeft,ui.White,true);
        if(state.InCity)ui.Text(new Rect(w-520,25,395,35),T("Выход через мост EXIT · 58 м|Вихід через міст EXIT · 58 м|Cross an EXIT bridge · 58 m|Most EXIT · 58 m"),16,TextAnchor.MiddleRight,Citrus,true);
        else if(GUI.Button(new Rect(w-340,25,205,35),T("Глобальная карта|Глобальна мапа|World map|Mapa świata")))worldMapMode=true;
        if(GUI.Button(new Rect(w-118,25,82,35),"M  ×"))map=false;
        float side=Mathf.Min(w-(state.InCity?620:90),h-165);
        Rect area=new Rect((w-side)*.5f,77,side,side);
        ui.Panel(new Rect(area.x-6,area.y-6,area.width+12,area.height+12));
        Vector3 position=new Vector3(state.Me.X,0,state.Me.Z);
        MapPin(area,position);
        ChartBase(area,position);
        GUI.BeginGroup(area);
        LocalOverlay(new Rect(0,0,area.width,area.height),position,LocalMapExtent(),true);
        GUI.EndGroup();
        if(state.InCity){
            Glass(new Rect(18,area.y,274,493),Tide);
            ui.Text(new Rect(30,460,290,24),T("Без цифры — без лута|Без цифри — без здобичі|No number, no loot|Bez numeru — bez łupu"),14,TextAnchor.MiddleLeft,ui.White);
            ui.Text(new Rect(30,492,290,24),T("V · Самокат   C · Авто|V · Самокат   C · Авто|V · Scooter   C · Car|V · Hulajnoga   C · Auto"),14,TextAnchor.MiddleLeft,ui.Warm,true);
            ui.Text(new Rect(30,522,290,24),T("P1 · Север Civic Isle|P1 · Північ Civic Isle|P1 · North Civic Isle|P1 · Północ Civic Isle"),14,TextAnchor.MiddleLeft,ui.White);
            ui.Text(new Rect(30,124,290,24),"CEDAR KEYS  ·  W",18,TextAnchor.MiddleLeft,ui.Warm,true);
            ui.Text(new Rect(30,151,290,24),T("6 домов для ограбления|6 будинків для пограбування|6 homes to loot|6 domów do obrabowania"),14,TextAnchor.MiddleLeft,ui.White);
            ui.Text(new Rect(30,200,290,24),"MARKET ISLE",18,TextAnchor.MiddleLeft,ui.Warm,true);
            ui.Text(new Rect(30,227,290,24),"BAY MALL · GEAR · ARMS",14,TextAnchor.MiddleLeft,ui.White);
            ui.Text(new Rect(30,276,290,24),"CIVIC ISLE  ·  E",18,TextAnchor.MiddleLeft,ui.Warm,true);
            ui.Text(new Rect(30,303,290,24),"POLICE · HOTEL · GALLERY",14,TextAnchor.MiddleLeft,ui.White);
            string[] tiers=T("Хороший,Отличный,Редкий|Хороший,Відмінний,Рідкісний|Good,Excellent,Rare|Dobry,Świetny,Rzadki").Split(',');
            for(int i=1;i<=3;i++)ui.Text(new Rect(30,358+i*25,290,22),"T"+i+"  "+tiers[i-1],15,TextAnchor.MiddleLeft,HarbourWorld.Hex(HarbourWorld.TierColor(i)),true);
        }
        float controlsY=Mathf.Min(h-53,area.yMax+14);
        atlasZoom=GUI.HorizontalSlider(new Rect(w/2-180,controlsY+9,300,21),atlasZoom,1,12);
        ClampAtlas();
        ui.Text(new Rect(w/2+131,controlsY,92,30),atlasZoom.ToString("0.0")+"×",16,TextAnchor.MiddleLeft,Tide,true);
    }
    void Send(string op,int kind=0,int rank=0,int plot=0,string target=""){
        if(pending==null)pending=new Command{Op=op,Kind=kind,Rank=rank,Plot=plot,Choice=target};
    }
    void Actions(Vector3 pos)
    {
        Citizen p=state.Me;
        EconomyActions(pos);
        if(state.Grade>=0 && state.Marked>0 && GUILayout.Button(T("Обменять меченые купюры|Обміняти мічені купюри|Exchange marked credits|Wymień oznaczone banknoty")+"  +$"+state.Net))Send("exchange");
        for(int n=0;n<15;n++)if(state.Owners[n]==p.ID){
            Vector3 counter=HarbourWorld.Centre(n)+new Vector3(3,0,4);
            if(Vector3.Distance(pos,counter)<=3 && BuyButton(T("Забрать налоги|Забрати податки|Collect taxes|Odbierz podatki")+"  $"+state.Balances[n],state.Balances[n]>0))Send("collect",0,0,n);
        }
        if(state.Grade>=0 && BagCount()>0){
            int total=0;for(int i=0;i<state.Loot.Length;i++)total+=state.Prices[i]*state.Loot[i];
            if(GUILayout.Button(T("[E] Продать всё|[E] Продати все|[E] Sell all|[E] Sprzedaj wszystko")+"  $"+total))Send("sell_all");
        }
        for(int i=0;i<state.Loot.Length;i++){
            if(state.Grade>=0&&state.Loot[i]>0&&GUILayout.Button(T("Продать|Продати|Sell|Sprzedaj")+" · "+LootName(i)+"  $"+state.Prices[i]))Send("sell",i);
        }
        if(Vector3.Distance(pos,HarbourWorld.Motel(0,-6))<12&&!state.Terminal)GUILayout.Label(T("Покупки — внутри мотеля. Вход со стороны дороги.|Покупки — всередині мотелю. Вхід із боку дороги.|Shop inside the motel. Enter from the road.|Zakupy w motelu. Wejście od ulicy."));
        if(state.Terminal&&GUILayout.Button(T("Открыть терминал|Відкрити термінал|Open terminal|Otwórz terminal")))terminal=!terminal;
        if(p.Plot>=0&&Vector3.Distance(pos,HarbourWorld.Plot(p.Plot)+new Vector3(4,0,-3))<=1.9f){
            GUILayout.Label(T("Монтажный стол|Монтажний стіл|Module workbench|Stół montażowy"));
            for(int k=0;k<Home.SlotCount;k++)for(int r=1;r<=3;r++)
                if(state.Modules[k*3+r-1]>0&&GUILayout.Button(T("Установить|Встановити|Install|Zainstaluj")+" · "+ModuleName(k,r)))Send("install",k,r);
            GUILayout.Label(T("Цвет базы|Колір бази|Base colour|Kolor bazy"));
            GUILayout.BeginHorizontal();for(int i=0;i<6;i++){GUI.backgroundColor=HarbourWorld.Hex(HarbourWorld.Paints[i]);if(GUILayout.Button("■"))Send("paint",i);}GUI.backgroundColor=Color.white;GUILayout.EndHorizontal();
        }
    }
    readonly string[] lootIcons={"phone","headphones","laptop","box","shield","gem","bag","medicine","camera","radio","perfume","shades","plate"};
    void EconomyActions(Vector3 pos){
        if(state.GearShop&&!state.MotelShopTerminal){
            GUILayout.Label("<b>GEAR · "+T("МАГАЗИН СНАРЯЖЕНИЯ|МАГАЗИН СПОРЯДЖЕННЯ|EQUIPMENT STORE|SKLEP Z WYPOSAŻENIEM")+"</b>");
            DrawGearCatalog();
        }else if(state.MotelShopTerminal){
            if(GUILayout.Button(T("Магазин GEAR · открыть терминал [Tab]|Магазин GEAR · відкрити термінал [Tab]|GEAR Shop · open terminal [Tab]|GEAR · otwórz terminal [Tab]"))){terminal=true;page=4;inventory=false;}
        }else if(state.HasGearPoint){
            var destination=new Vector3(state.GearX,0,state.GearZ);
            GUILayout.Label("GEAR · "+Bearing(pos,destination)+"  "+Mathf.RoundToInt(Vector3.Distance(pos,destination))+" m");
        }
        if(state.StashAccess&&GUILayout.Button(T("Открыть личный склад [I]|Відкрити особистий склад [I]|Open private storage [I]|Otwórz prywatny magazyn [I]"))){inventory=true;terminal=false;}
    }
    void DrawGearCatalog(){
        if(state.GearCatalog==null||state.Me==null||state.Loot==null)return;
        bool free=Array.Exists(state.CanFit,fit=>fit);
        if(!free)GUILayout.Label(T("Рюкзак заполнен: сначала освободите место.|Рюкзак заповнений: звільніть місце.|Backpack full: free a slot first.|Plecak pełny: zwolnij miejsce."));
        for(int i=0;i<state.GearCatalog.Length;i++){
            var entry=state.GearCatalog[i];if(entry.Item<0||entry.Item>=lootIcons.Length)continue;
            free=FitsBag(entry.Item);string reason=!free?T(" (нет места)|(немає місця)|(bag full)|(brak miejsca)"):state.Me.Cash<entry.Cost?" (−$"+(entry.Cost-state.Me.Cash)+")":"";
            if(BuyButton(LootName(entry.Item)+"   $"+entry.Cost+reason,free&&state.Me.Cash>=entry.Cost))Send("buy_gear",i);
        }
    }
    int BagCount(){return state.Used;}
    string LootName(int i){return T("Смартфон,Наушники,Ноутбук,Оружие,Броня,Драгоценности,Подсумок,Лекарства,Фотоаппарат,Радио,Духи,Очки,Пластина|Смартфон,Навушники,Ноутбук,Зброя,Броня,Коштовності,Підсумок,Ліки,Фотоапарат,Радіо,Парфуми,Окуляри,Пластина|Phone,Headphones,Laptop,Weapon,Armour,Jewellery,Pouch,Medicine,Camera,Radio,Perfume,Shades,Plate|Smartfon,Słuchawki,Laptop,Broń,Pancerz,Biżuteria,Ładownica,Leki,Aparat,Radio,Perfumy,Okulary,Płyta").Split(',')[i];}
    string ModuleName(int k,int rank){return T("Дом,Забор,Ворота,Гараж,Склад,Освещение,Генератор,Ферма,Декор,Фундамент,Стены,Крыша,Вход,Окна|Будинок,Паркан,Ворота,Гараж,Склад,Освітлення,Генератор,Ферма,Декор,Фундамент,Стіни,Дах,Вхід,Вікна|House,Fence,Gate,Garage,Warehouse,Lighting,Generator,Farm,Decor,Foundation,Walls,Roof,Entrance,Windows|Dom,Ogrodzenie,Brama,Garaż,Magazyn,Oświetlenie,Generator,Farma,Dekoracje,Fundament,Ściany,Dach,Wejście,Okna").Split(',')[k]+" Lv "+(rank+(k==0?1:0));}
    void City(Vector3 pos){
        if(!state.InCity)return;
        if(state.Role!=0){
            foreach(var rival in state.People)if(rival.Role==3-state.Role&&Vector2.Distance(new Vector2(state.Me.X,state.Me.Z),new Vector2(rival.X,rival.Z))<=2.4f)
                if(GUILayout.Button(T("Поединок|Поєдинок|Duel|Pojedynek")+" · "+rival.ID))Send("duel",target:rival.ID);
        }
        string[] roles=T("Мирный,Грабитель,Полиция|Мирний,Грабіжник,Поліція|Civilian,Robber,Police|Cywil,Rabuś,Policja").Split(',');
        GUILayout.Label(roles[state.Role]+"   ·   "+roles[2]+" "+state.Officers+"/"+state.Seats);
        if(state.Role==0){
            if(GUILayout.Button(T("Стать грабителем|Стати грабіжником|Become a robber|Zostań rabusiem")))Send("robber");
            if(Vector3.Distance(pos,HarbourWorld.City(10,-8))<=3||state.Store=="POLICE"){
                if(BuyButton(T("Вступить в полицию|Вступити до поліції|Join police|Dołącz do policji"),state.Officers<state.Seats))Send("police");
            }else GUILayout.Label(T("Участок|Відділок|Police station|Komisariat")+"   "+Bearing(pos,HarbourWorld.City(10,-8))+" "+Mathf.RoundToInt(Vector3.Distance(pos,HarbourWorld.City(10,-8)))+" m");
        }else if(state.Role==1){
            GUILayout.Label(T("Подойдите к полке и направьте камеру на предмет. F — разбить стекло, E — взять.|Підійдіть до полиці й наведіть камеру на предмет. F — розбити скло, E — взяти.|Face an item on a nearby shelf. F breaks glass, E takes one item.|Podejdź do półki. F rozbija szybę, E zabiera przedmiot."));
        }else foreach(var a in state.People)if(a.Role==1){
            Vector3 target=new Vector3(a.X,0,a.Z);
            if(BuyButton(T("Задержать|Затримати|Arrest|Zatrzymaj")+" "+a.ID+"   "+Bearing(pos,target)+" "+Mathf.RoundToInt(Vector3.Distance(pos,target))+" m",Vector3.Distance(pos,target)<=3))Send("catch",0,0,0,a.ID);
        }
    }
    string DocName(int k){return k==0?T("Документ на территорию|Документ на територію|Territory deed|Akt własności terenu"):T("Аренда дома · 7 дней|Оренда будинку · 7 днів|House lease · 7 days|Najem domu · 7 dni");}
    int Cap(){return state.Me.Plot<0?1:HarbourWorld.Tier(state.Me.Plot);}
    bool BuyButton(string label,bool allowed){GUI.enabled=allowed;bool pressed=GUILayout.Button(label);GUI.enabled=true;return pressed;}
    void Terminal(float w,float panelHeight)
    {
        ui.RectFill(new Rect(0,0,w,panelHeight),new Color(.03f,.05f,.06f,.62f));
        GUILayout.BeginArea(new Rect(w*.12f,36,w*.76f,panelHeight-72),GUI.skin.box);
        string[] tabs=T("Районы,Исследования,Модули,Фирма,Магазин|Райони,Дослідження,Модулі,Фірма,Магазин|Districts,Research,Modules,Company,Shop|Dzielnice,Badania,Moduły,Firma,Sklep").Split(',');
        page=GUILayout.Toolbar(page,tabs);if(page<0||page>=tabs.Length)page=0;scroll=GUILayout.BeginScrollView(scroll);
        Citizen p=state.Me;
        if(page==0){
            selectedDistrict=GUILayout.SelectionGrid(selectedDistrict,HarbourWorld.Names,3);
            int n=selectedDistrict,t=HarbourWorld.Tier(n);
            GUILayout.Label(HarbourWorld.Names[n]+" · T"+t+"    "+T("Владелец|Власник|Owner|Właściciel")+" "+(state.Owners[n]==""?"—":state.Owners[n]));
            for(int kind=0;kind<2;kind++){
                int cost=(kind==0?new[]{320,850,1800}:new[]{80,200,420})[t-1];
                int count=state.Documents[kind*3+t-1];
                if(BuyButton(T("Купить|Купити|Buy|Kup")+" · "+DocName(kind)+" T"+t+"    $"+cost+"   (×"+count+")",p.Cash>=cost))Send("document",kind,t);
            }
            bool owner=state.Owners[n]==p.ID;
            GUILayout.Label("ID: "+p.ID);
            if(GUILayout.Button(T("Скопировать мой ID|Скопіювати мій ID|Copy my ID|Kopiuj moje ID")))GUIUtility.systemCopyBuffer=p.ID;
            if(owner){
                GUILayout.Label(T("Получатель дома · ID игрока|Одержувач будинку · ID гравця|House recipient · player ID|Odbiorca domu · ID gracza"));
                recipient=GUILayout.TextField(recipient,12).Trim();
                foreach(var other in state.People)if(GUILayout.Button(other.ID))recipient=other.ID;
                GUILayout.Label(T("Казна у сборщика в центре|Скарбниця у збирача в центрі|Treasury at the central collector|Skarbiec u poborcy w centrum")+"  $"+state.Balances[n]);
            }
            for(int slot=0;slot<10;slot++){
                int key=n+15*slot;int kind=slot==0?0:1;
                Home h=Array.Find(state.Homes,x=>x.Plot==key);
                string name="#"+(slot+1)+"   "+(slot>0&&h!=null&&h.Ends==0?T("Бесплатный дом|Безкоштовний будинок|Free home|Bezpłatny dom"):DocName(kind));
                if(h==null){
                    if(BuyButton(name+" · "+T("Оформить|Оформити|Register|Zarejestruj"),state.Documents[kind*3+t-1]>0))Send("register",kind,0,key);
                    if(owner&&slot>0&&BuyButton(T("Выдать бесплатно|Видати безкоштовно|Grant free lease|Przyznaj bezpłatny najem")+" #"+(slot+1),recipient.Length==12&&recipient!=p.ID))Send("grant",0,0,key,recipient);
                }else if(h.ID==p.ID){
                    if(h.Ends>0&&BuyButton(T("Продлить на 7 дней|Продовжити на 7 днів|Extend by 7 days|Przedłuż o 7 dni")+" #"+(slot+1),state.Documents[3+t-1]>0))Send("renew",0,0,key);
                    if(h.Ends>0)name+=" · "+DateTimeOffset.FromUnixTimeSeconds(h.Ends).ToLocalTime().ToString("dd.MM HH:mm");
                    if(BuyButton(name+(p.Plot==key?" ✓":" · "+T("Выбрать|Обрати|Select|Wybierz")),p.Plot!=key))Send("select",0,0,key);
                }else GUILayout.Label(name+" · "+T("Занят|Зайнято|Occupied|Zajęty"));
            }
        }else if(page==1){
            string[] branches=T("Оружие,Броня,Постройки,Лекарства,Инструменты взлома|Зброя,Броня,Будівлі,Ліки,Інструменти злому|Weapons,Armour,Buildings,Medicine,Bypass tools|Broń,Pancerz,Budynki,Leki,Narzędzia włamania").Split(',');
            branch=GUILayout.SelectionGrid(branch,branches,3);
            GUILayout.Label(branches[branch]+"   ·   "+T("Класс района|Клас району|District tier|Klasa dzielnicy")+" T"+Cap());
            for(int r=1;r<=3;r++){
                int cost=new[]{60,140,300}[r-1];
                string title=branch==2?T("Комплект построек|Набір будівель|Building set|Zestaw budowli")+" "+r:branches[branch]+" "+r;
                if(BuyButton((state.Ranks[branch]>=r?"✓ ":"")+title+"   ·   T"+r+"   $"+cost,r==state.Ranks[branch]+1&&r<=Cap()&&p.Cash>=cost))Send("research",branch,r);
            }
        }else if(page==2){
            for(int k=0;k<Home.SlotCount;k++)for(int r=1;r<=3;r++){
                int cost=new[]{40,100,220}[r-1];int bag=state.Modules[k*3+r-1];Home home=Array.Find(state.Homes,a=>a.Plot==p.Plot);
                bool upgrade=home!=null&&(home.Level(k)-(k==0?1:0))<r;
                if(BuyButton(ModuleName(k,r)+"   ·   T"+r+"   $"+cost+(bag>0?"   ×1":""),upgrade&&r<=Cap()&&r<=state.Ranks[2]&&bag==0&&p.Cash>=cost))Send("module",k,r);
            }
            GUILayout.Label(T("После покупки отнеси модуль к столу во дворе выбранного дома.|Після купівлі віднеси модуль до столу у дворі обраного будинку.|Take purchased modules to the workbench outside the selected home.|Zanieś moduł do stołu obok wybranego domu."));
        }else if(page==3){
            if(p.Shop==0){if(BuyButton(T("Открыть фирму · сумка на 24 ячейки|Відкрити фірму · сумка на 24 комірки|Start company · 24-slot bag|Załóż firmę · torba na 24 pola")+"  $200",p.Plot>=0&&p.Cash>=200))Send("shop");}
            else GUILayout.Label(T("Фирменная сумка · 24 ячейки|Фірмова сумка · 24 комірки|Company bag · 24 cells|Torba firmowa · 24 pola"));
        }
        if(page==4){
            GUILayout.Label("<b>GEAR · "+T("МАГАЗИН СНАРЯЖЕНИЯ|МАГАЗИН СПОРЯДЖЕННЯ|EQUIPMENT STORE|SKLEP Z WYPOSAŻENIEM")+"</b>");
            GUILayout.Label(T("Баланс|Баланс|Balance|Saldo")+" $"+p.Cash+"    ·    "+T("Рюкзак|Рюкзак|Backpack|Plecak")+" "+BagCount()+" / "+state.Capacity);
            if(!state.MotelShopTerminal){
                GUILayout.Label(T("Покупки через терминал доступны только в лобби Wayfarer Motel. В Saltmere Bay подойдите к стойке GEAR (значок магазина на карте).|Покупки через термінал доступні тільки у мотелі. У місті підійдіть до GEAR.|Terminal purchases are available in the Wayfarer Motel lobby. In the city, visit the GEAR counter.|Zakupy przez terminal są dostępne w motelu. W mieście podejdź do GEAR."));
            }else DrawGearCatalog();
            if(GUILayout.Button(T("Открыть рюкзак [I]|Відкрити рюкзак [I]|Open inventory [I]|Otwórz plecak [I]"))){terminal=false;inventory=true;}
        }
        GUILayout.EndScrollView();if(GUILayout.Button(T("Закрыть|Закрити|Close|Zamknij")))terminal=false;
        GUILayout.EndArea();
    }
    string Bearing(Vector3 from,Vector3 to)
    {
        Vector3 delta=to-from;
        string[] labels=T("С,СВ,В,ЮВ,Ю,ЮЗ,З,СЗ|Пн,ПнСх,Сх,ПдСх,Пд,ПдЗх,Зх,ПнЗх|N,NE,E,SE,S,SW,W,NW|N,NE,E,SE,S,SW,W,NW").Split(',');
        return labels[(Mathf.RoundToInt(Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg/45)+8)%8];
    }
    void Language(){string[] langs={"Русский","Українська","English","Polski"};int n=GUILayout.SelectionGrid(lang,langs,4);if(n!=lang){lang=n;PlayerPrefs.SetInt("language",n);PlayerPrefs.Save();}}
    // HUD and world selection use logical zones; all game operations remain server-authoritative.
    // Mini-map geometry uses the same world coordinates as HarbourWorld; no hand-painted
    // background with mismatched road positions and no clamping distant markers to an edge.
    Vector2 MapPoint(Rect r, Vector3 centre, Vector3 worldPoint, float width, float depth)
    {
        return new Vector2(r.center.x+(worldPoint.x-centre.x)*r.width/width,
                           r.center.y-(worldPoint.z-centre.z)*r.height/depth);
    }
    void MiniArea(Rect panel, Vector3 centre, float width, float depth, Vector3 worldCentre,
                  float worldWidth, float worldDepth, Color color)
    {
        Vector2 p=MapPoint(panel,centre,worldCentre,width,depth);
        ui.RectFill(new Rect(p.x-worldWidth*panel.width/width*.5f,
                             p.y-worldDepth*panel.height/depth*.5f,
                             worldWidth*panel.width/width,
                             worldDepth*panel.height/depth),color);
    }
    bool MiniVisible(Rect panel, Vector2 p, float inset=7f)
    {
        return p.x>=panel.x+inset && p.x<=panel.xMax-inset &&
               p.y>=panel.y+inset && p.y<=panel.yMax-inset;
    }
    void MiniMarker(Rect panel, Vector3 centre, float width, float depth,
                    Vector3 position, string icon, Color color, float size)
    {
        Vector2 p=MapPoint(panel,centre,position,width,depth);
        if(MiniVisible(panel,p,size*.5f))ui.Marker(p,icon,color,size);
    }
    void DrawHud(float w,float h,Vector3 pos)
    {
        DrawAim(w,h);
        if(targetDisplay!=null&&!chatOpen){
            var v=cam.WorldToViewportPoint(targetPoint);
            float x=v.x*w,y=(1-v.y)*h;
            ui.RectFill(new Rect(x-3,y-3,6,6),ui.Warm);
            var prompt=new Rect(Mathf.Clamp(x-142,5,w-289),Mathf.Clamp(y-51,112,h-192),284,37);
            Glass(prompt,ui.Warm);
            string action=state.Role!=1?T("Нужна роль грабителя|Потрібна роль грабіжника|Robber role required|Wymagana rola złodzieja"):BehindGlass()?T("[F] Разбить|[F] Розбити|[F] Break|[F] Rozbij"):T("[E] Взять|[E] Взяти|[E] Take|[E] Weź");
            int id=targetDisplay.Items[targetSlot];
            string item=id==5&&(targetDisplay.Cycle+targetDisplay.Id+targetSlot)%2==0?T("Часы|Годинник|Watch|Zegarek"):id==5?T("Кольцо|Каблучка|Ring|Pierścionek"):id==7?T("Аптечка|Аптечка|Medkit|Apteczka"):LootName(id);
            ui.Text(prompt,action+" · "+item,14,TextAnchor.MiddleCenter,ui.Warm,true);
        }
        Radar(pos);
        Heading(w,pos);
        Rect objective=new Rect(w-296,18,276,88);
        Glass(objective,Tide);
        ui.Image(new Rect(objective.x+12,objective.y+13,24,24),state.Zone<15?"home":state.InCity?"city":state.Zone==16?"motel":"prison",Tide);
        string role=state.Role==1?T("Грабитель|Грабіжник|Robber|Złodziej"):state.Role==2?T("Полиция|Поліція|Police|Policja"):T("Гражданин|Цивільний|Civilian|Cywil");
        ui.Text(new Rect(objective.x+45,objective.y+8,218,25),state.InCity?role:HarbourWorld.ZoneName(state.Zone)+(state.Zone<15?" · T"+HarbourWorld.Tier(state.Zone):""),16,TextAnchor.MiddleLeft,ui.White,true);
        string hint=state.Spot>=0?T("Осталось: |Залишилось: |Time remaining: |Pozostało: ")+state.Remaining+" s":state.Terminal?T("Терминал доступен|Термінал доступний|Terminal available|Terminal dostępny"):T("Исследуйте локацию|Досліджуйте локацію|Explore the location|Zwiedzaj lokację");
        string room=state.Zone==HarbourWorld.CityZone?world.IndoorShop(pos):"";
        if(state.AtVan){
            int offer=0;for(int i=0;i<state.Loot.Length;i++)offer+=state.Prices[i]*state.Loot[i];
            hint=state.Me.Riding?T("V  Выйти из транспорта|V  Вийти з транспорту|V  Dismount|V  Zsiądź"):offer>0?T("E  Продать всё  $|E  Продати все  $|E  Sell all  $|E  Sprzedaj wszystko  $")+offer:T("Скупщик · нет товаров|Скупник · немає товарів|Buyer · no goods|Skup · brak towaru");
        }
        if(room!=""&&world.AtStockDoor(pos))hint=T("Кладовая · нужен спецключ|Комора · потрібен спецключ|Stockroom · special key required|Magazyn · wymagany klucz");
        else if(room!=""&&world.RoomTier(room)>0&&state.Role==1)hint=room+" · T"+world.RoomTier(room)+"  F / E";
        else if(room!=""&&world.IsVilla(room))hint=room+" · T"+world.RoomTier(room);
        else if(room!=""&&world.RoomTier(room)==0&&room!="BUYER")hint=room;
        else if(room!=""&&state.Spot<0)hint=room+" · "+(state.Store==room?T("У кассы|Біля каси|At counter|Przy kasie"):T("Подойдите к кассе|Підійдіть до каси|Approach counter|Podejdź do kasy"));
        ui.Text(new Rect(objective.x+45,objective.y+33,222,21),hint,12,TextAnchor.MiddleLeft,ui.Muted);
        ui.RectFill(new Rect(objective.x+13,objective.y+58,250,1),RuleLine);
        ui.Text(new Rect(objective.x+14,objective.y+60,250,24),"X    "+(shoulder.Side>0?T("Правое плечо|Праве плече|Right shoulder|Prawe ramię"):T("Левое плечо|Ліве плече|Left shoulder|Lewe ramię")),12,TextAnchor.MiddleLeft,Tide,true);
        VitalPanel(h);
        if(state.Me.Swimming){
            var warning=new Rect(w/2-172,109,344,39);
            Glass(warning,Alert);
            ui.Text(warning,T("В воде   −5 HP/с   •   На берег!|У воді   −5 HP/с   •   На берег!|Swimming   −5 HP/s   •   Reach shore!|Woda   −5 HP/s   •   Na brzeg!"),15,TextAnchor.MiddleCenter,Alert,true);
        }
        var messages=state.Chat??new ChatLine[0];int count=Mathf.Min(3,messages.Length);
        if(count>0||chatOpen){
            Rect chat=new Rect(20,h-260,325,124);Glass(chat,Tide);
            ui.Image(new Rect(chat.x+10,chat.y+8,17,17),"chat",ui.Warm);ui.Text(new Rect(chat.x+35,chat.y+5,280,24),T("Чат района|Чат району|Area chat|Czat dzielnicy"),13,TextAnchor.MiddleLeft,ui.White,true);
            for(int i=0;i<count;i++){var line=messages[messages.Length-count+i];string id=line.ID??"";if(id.Length>6)id=id.Substring(0,6);ui.Text(new Rect(chat.x+12,chat.y+29+i*21,chat.width-24,20),id+": "+line.Text,12,TextAnchor.MiddleLeft,ui.Warm);}
            if(chatOpen){GUI.SetNextControlName("SaltChat");chatText=GUI.TextField(new Rect(chat.x+10,chat.yMax-27,chat.width-20,23),chatText,120);if(focusChat){GUI.FocusControl("SaltChat");focusChat=false;}}
        }else{ui.Image(new Rect(22,h-154,19,19),"chat",ui.Warm);ui.Text(new Rect(48,h-157,180,24),"Enter · "+T("Чат|Чат|Chat|Czat"),12,TextAnchor.MiddleLeft,ui.Muted);}
        if(!string.IsNullOrEmpty(notice)&&Time.unscaledTime<noticeUntil){Rect toast=new Rect(w/2-205,h-153,410,40);Glass(toast,ui.Warm);ui.Text(new Rect(toast.x+12,toast.y,toast.width-24,toast.height),notice,13,TextAnchor.MiddleCenter,ui.Warm);}
        if(HudKey(new Rect(w-165,h-68,145,48),"M",T("Карта|Мапа|Map|Mapa"),"map")&&!menu){map=!map;if(map)OpenAtlas();terminal=false;inventory=false;chatOpen=false;}
        if(HudKey(new Rect(w-333,h-68,160,48),"I",T("Рюкзак|Рюкзак|Inventory|Plecak"),"bag")&&!menu&&!map){inventory=!inventory;terminal=false;chatOpen=false;}
        if(state.Terminal&&HudKey(new Rect(w/2-94,h-104,188,48),"TAB",T("Терминал|Термінал|Terminal|Terminal"),"laptop")&&!menu&&!map){terminal=!terminal;inventory=false;}
    }
    Vector2 gridScroll;
    static readonly int[] wearIds={3,4,6,7,12};
    bool FitsBag(int id){return state.CanFit!=null&&id>=0&&id<state.CanFit.Length&&state.CanFit[id];}
    void DrawInventory(float w,float h){
        bool storage=state.StashAccess&&state.Stash!=null&&state.Stash.Length==lootIcons.Length;
        Rect r=new Rect((w-(storage?1116:760))/2,(h-600)/2,760,600);
        ui.RectFill(new Rect(0,0,w,h),new Color(.012f,.026f,.044f,.76f));
        Glass(r,Tide);
        float x=r.x+24,y=r.y+20;
        ui.Image(new Rect(x,y,34,34),"bag",Tide);
        ui.Text(new Rect(x+48,y,228,34),T("РЮКЗАК|РЮКЗАК|INVENTORY|PLECAK"),23,TextAnchor.MiddleLeft,ui.White,true);
        ui.Text(new Rect(x+240,y,100,34),state.Used+" / "+state.Capacity,18,TextAnchor.MiddleRight,state.Used>state.Capacity?Alert:Tide,true);
        Meter(new Rect(x,y+47,336,4),state.Used/(float)state.Capacity,Tide,state.Capacity);
        if(GUI.Button(new Rect(r.xMax-52,y,32,31),"×"))inventory=false;
        int hover=-1;
        string detail="";
        int rows=(Mathf.Max(state.Capacity,state.Used)+3)/4;
        float pitch=rows<=4?84:70;
        Rect view=new Rect(x,y+66,360,422);
        gridScroll=GUI.BeginScrollView(view,gridScroll,new Rect(0,0,338,rows*pitch));
        for(int i=0;i<rows*4;i++){
            Rect cell=new Rect(i%4*84,i/4*pitch,79,pitch-5);
            ui.RectFill(cell,i>=state.Capacity?new Color(.44f,.13f,.09f,.64f):RuleLine);
            ui.RectFill(new Rect(cell.x+1,cell.y+1,77,pitch-7),Ink);
        }
        foreach(var stack in state.Grid??Array.Empty<BagStack>()){
            int id=stack.Item,slot=Array.IndexOf(wearIds,id);
            Rect a=new Rect(stack.At%4*84,stack.At/4*pitch,stack.W*84-5,stack.H*pitch-5);
            bool over=a.Contains(Event.current.mousePosition);
            Color tint=slot>=0?Tide:ui.Warm;
            ui.RectFill(a,over?HarbourWorld.Hex("325360"):HarbourWorld.Hex("18303F"));
            ui.RectFill(new Rect(a.x,a.y,3,a.height),tint);
            float size=Mathf.Min(a.height-23,a.width-34,66);
            ui.Image(new Rect(a.center.x-size/2,a.center.y-size/2-6,size,size),lootIcons[id],over?ui.White:tint);
            if(stack.Limit>1)ui.Text(new Rect(a.xMax-34,a.y+2,29,18),"×"+stack.Qty,12,TextAnchor.MiddleRight,ui.White,true);
            ui.Text(new Rect(a.x+2,a.yMax-21,a.width-4,19),LootName(id),id==8?10:11,TextAnchor.MiddleCenter,ui.White);
            if(slot>=0&&state.Equipped[slot]<0&&GUI.Button(a,GUIContent.none,GUIStyle.none))Send("equip",slot);
            if(over){
                hover=id;
                detail=stack.W+"×"+stack.H+"    ·    "+stack.Qty+" / "+stack.Limit;
            }
        }
        GUI.EndScrollView();
        if(!view.Contains(Event.current.mousePosition))hover=-1;
        float sx=x+380;
        ui.Text(new Rect(sx,y,270,34),T("СНАРЯЖЕНИЕ|СПОРЯДЖЕННЯ|LOADOUT|EKWIPUNEK"),18,TextAnchor.MiddleLeft,ui.White,true);
        for(int i=0;i<5;i++){
            int id=wearIds[i];
            bool worn=state.Equipped[i]==id;
            Rect a=new Rect(sx,y+60+i*62,330,55);
            ui.RectFill(a,worn?HarbourWorld.Hex("1F454A"):Ink);
            ui.Image(new Rect(sx+11,a.y+11,32,32),lootIcons[id],worn?Tide:ui.Muted);
            ui.Text(new Rect(sx+54,a.y,157,55),LootName(id),15,TextAnchor.MiddleLeft,worn?Tide:ui.White,true);
            GUI.enabled=worn?FitsBag(id):state.Loot[id]>0;
            if(GUI.Button(new Rect(sx+220,a.y+12,100,31),worn?T("Снять|Зняти|Remove|Zdejmij"):T("Надеть|Одягти|Equip|Załóż")))Send(worn?"unequip":"equip",i);
            GUI.enabled=true;
        }
        for(int i=0;i<6;i++)ui.Text(new Rect(sx+i%2*165,y+375+i/2*24,164,23),
            (i%2==0?T("Владение|Власність|Deed|Akt"):T("Аренда|Оренда|Lease|Najem"))+" T"+(1+i/2)+"   ×"+state.Documents[i/2+i%2*3],13,TextAnchor.MiddleLeft,ui.Muted);
        ui.Text(new Rect(sx,y+453,325,30),"$ "+state.Me.Cash+"     ·     "+T("Меченые|Мічені|Marked|Znaczone")+"  "+state.Marked,15,TextAnchor.MiddleLeft,ui.Warm,true);
        ui.RectFill(new Rect(x,y+504,710,1),RuleLine);
        ui.Text(new Rect(x,y+516,710,38),hover>=0?LootName(hover)+"     "+detail:state.Used>state.Capacity?T("Перегруз · освободите место|Перевантаження|Over capacity|Przeciążenie"):T("Стопки объединяются автоматически|Стоси об’єднуються автоматично|Stacks merge automatically|Automatyczne łączenie stosów"),15,TextAnchor.MiddleLeft,Tide,true);
        if(storage)DrawStorage(new Rect(r.xMax+16,r.y,340,r.height));
    }
    void DrawStorage(Rect r){
        ui.Panel(r);int total=0;foreach(int count in state.Stash)total+=count;
        ui.Image(new Rect(r.x+18,r.y+20,32,32),"box",ui.Accent);
        ui.Text(new Rect(r.x+60,r.y+18,260,27),T("ЛИЧНЫЙ СКЛАД|ОСОБИСТИЙ СКЛАД|PRIVATE STORAGE|MAGAZYN"),20,TextAnchor.MiddleLeft,ui.White,true);
        ui.Text(new Rect(r.x+60,r.y+49,260,20),total+" / "+state.StashCapacity,14,TextAnchor.MiddleLeft,ui.Muted);
        ui.Text(new Rect(r.x+18,r.y+80,182,21),T("Предмет · на складе|Предмет · на складі|Item · stored|Przedmiot · stan"),12,TextAnchor.MiddleLeft,ui.Muted);
        for(int i=0;i<lootIcons.Length;i++){
            float y=r.y+103+i*32;
            ui.Image(new Rect(r.x+16,y+5,28,28),lootIcons[i],ui.Warm);
            ui.Text(new Rect(r.x+50,y,143,40),LootName(i)+"  ×"+state.Stash[i],12,TextAnchor.MiddleLeft,ui.White);
            GUI.enabled=state.Loot[i]>0&&total<state.StashCapacity;
            if(GUI.Button(new Rect(r.x+199,y+3,58,27),"+ 1"))Send("stash_put",i);
            GUI.enabled=state.Stash[i]>0&&FitsBag(i);
            if(GUI.Button(new Rect(r.x+263,y+3,58,27),"− 1"))Send("stash_take",i);
            GUI.enabled=true;
        }
        ui.Text(new Rect(r.x+18,r.yMax-28,305,20),T("+ положить  ·  − забрать|+ покласти  ·  − забрати|+ deposit  ·  − take|+ odłóż  ·  − zabierz"),12,TextAnchor.MiddleCenter,ui.Muted);
    }
    float globeZoom=1;
    Vector2 globePan,globeStart;
    bool globeHeld,globeDragged;
    void DrawWorldMap(float w,float h)
    {
        ui.RectFill(new Rect(0,0,w,h),new Color(.035f,.055f,.065f,.94f));
        ui.Text(new Rect(34,24,w-100,38),"SALTMERE  /  "+T("МИР|СВІТ|WORLD|ŚWIAT"),30,TextAnchor.MiddleLeft,ui.White,true);
        ui.Text(new Rect(36,65,w-100,22),T("Выберите локацию на карте|Оберіть локацію|Choose your destination|Wybierz lokację"),14,TextAnchor.MiddleLeft,ui.Muted);
        if(!state.Extracted&&GUI.Button(new Rect(w-340,30,230,36),T("Карта местности|Мапа місцевості|Local map|Mapa okolicy")))worldMapMode=false;
        if(!state.Extracted&&GUI.Button(new Rect(w-86,30,52,36),"M  ×"))map=false;
        float size=Mathf.Min(w-355,h-190);Rect viewport=new Rect(30+(w-320-size)/2,100,size,size);
        globeZoom=GUI.HorizontalSlider(new Rect(viewport.center.x-128,viewport.yMax+20,211,20),globeZoom,1,3);
        ui.Text(new Rect(viewport.center.x+94,viewport.yMax+9,76,30),globeZoom.ToString("0.0")+"×",15,TextAnchor.MiddleLeft,Tide,true);
        Event ev=Event.current;
        bool inside=viewport.Contains(ev.mousePosition);
        bool choose=false;
        if(inside&&ev.type==EventType.ScrollWheel){
            float next=Mathf.Clamp(globeZoom*Mathf.Pow(1.11f,-ev.delta.y),1,3);
            globePan+=(ev.mousePosition-viewport.center-globePan)*(1-next/globeZoom);
            globeZoom=next;ev.Use();
        }else if(inside&&ev.type==EventType.MouseDown&&ev.button==0){
            globeHeld=true;globeDragged=false;globeStart=ev.mousePosition;ev.Use();
        }else if(globeHeld&&ev.type==EventType.MouseDrag){
            if((ev.mousePosition-globeStart).sqrMagnitude>16)globeDragged=true;
            if(globeDragged)globePan+=ev.delta;
            ev.Use();
        }else if(globeHeld&&ev.type==EventType.MouseUp){
            choose=inside&&!globeDragged;globeHeld=false;ev.Use();
        }
        float limit=size*(globeZoom-1)*.5f;
        globePan.x=Mathf.Clamp(globePan.x,-limit,limit);globePan.y=Mathf.Clamp(globePan.y,-limit,limit);
        GUI.BeginGroup(viewport);
        Rect land=new Rect(globePan.x-limit,globePan.y-limit,size*globeZoom,size*globeZoom);
        ui.Image(land,"world",null,ScaleMode.StretchToFill);
        Vector2 center=land.center;float rx=land.width*.34f,ry=land.height*.34f;
        for(int tier=1;tier<=3;tier++){
            var ids=new List<int>();for(int n=0;n<15;n++)if(HarbourWorld.Tier(n)==tier)ids.Add(n);
            for(int i=0;i<ids.Count;i++){
                int n=ids[i];float angle=i*2*Mathf.PI/ids.Count-Mathf.PI/2;float rad=tier==3?0:tier==2?.54f:1f;
                Vector2 pos=center+new Vector2(Mathf.Cos(angle)*rx,Mathf.Sin(angle)*ry)*rad;
                float bw=Mathf.Min(95,size*.17f),bh=Mathf.Min(54,size*.105f);Rect rect=new Rect(pos.x-bw/2,pos.y-bh/2,bw,bh);
                bool selected=state.Zone==n;Color tint=selected?ui.Accent:tier==3?ui.Warm:tier==2?HarbourWorld.Hex("B3D4C0"):ui.White;
                bool over=rect.Contains(ev.mousePosition);
                Glass(rect,over?Tide:tint);
                if(over&&choose)Send("travel",n);
                ui.Image(new Rect(rect.center.x-9,rect.y+4,18,18),"home",tint);
                ui.Text(new Rect(rect.x+3,rect.y+22,rect.width-6,16),HarbourWorld.Names[n],11,TextAnchor.MiddleCenter,tint,true);
                ui.Text(new Rect(rect.x+3,rect.yMax-15,rect.width-6,13),"T"+tier+(state.Owners[n]!=""?" · "+T("занят|зайнятий|owned|zajęty"):""),10,TextAnchor.MiddleCenter,tint);
            }
        }
        GUI.EndGroup();
        float cx=w-290;string[] labels={"Wayfarer Motel","Saltmere Bay","Greywatch",T("Мой дом|Мій дім|My home|Mój dom")};string[] icons={"motel","city","prison","home"};string[] sub={T("Стартовая локация|Стартова локація|Starting location|Lokacja startowa"),T("Город|Місто|City|Miasto"),T("Смена сервера|Зміна сервера|Server transfer|Zmiana serwera"),state.Me.Plot<0?T("Нет дома|Немає дому|No home|Brak domu"):HarbourWorld.Names[state.Me.Plot%15]};int[] zones={16,15,17,18};
        ui.Text(new Rect(cx,104,254,26),T("ЛОКАЦИИ|ЛОКАЦІЇ|LOCATIONS|LOKACJE"),16,TextAnchor.MiddleLeft,ui.Warm,true);
        for(int i=0;i<4;i++){GUI.enabled=i!=3||state.Me.Plot>=0;if(ui.Card(new Rect(cx,143+i*78,254,66),icons[i],labels[i],sub[i],state.Zone==zones[i]))Send("travel",zones[i]);GUI.enabled=true;}
        ui.Text(new Rect(cx,475,254,24),T("T1 · окраины|T1 · околиці|T1 · outskirts|T1 · obrzeża"),13,TextAnchor.MiddleLeft,ui.White);
        ui.Text(new Rect(cx,503,254,24),T("T2 · среднее кольцо|T2 · середнє кільце|T2 · inner ring|T2 · środkowy pierścień"),13,TextAnchor.MiddleLeft,HarbourWorld.Hex("B3D4C0"));
        ui.Text(new Rect(cx,531,254,24),T("T3 · центр|T3 · центр|T3 · centre|T3 · centrum"),13,TextAnchor.MiddleLeft,ui.Warm);
        ui.Text(new Rect(36,h-49,w-72,24),T("Зелёный значок — текущая локация · M — закрыть|Зелений значок — поточна локація · M — закрити|Green marker — current location · M — close|Zielony znacznik — obecna lokacja · M — zamknij"),13,TextAnchor.MiddleLeft,ui.Muted);
    }
    void OnGUI(){
        float scale=Mathf.Max(.1f,Mathf.Min(Screen.width/1280f,Screen.height/720f));
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));float w=Screen.width/scale,h=Screen.height/scale;
        ui.Use();
        if(!running||state==null){
            FrontEnd(w,h);return;
        }
        var p=state.Me;var pos=new Vector3(p.X,0,p.Z);
        if(!map&&!menu&&!terminal&&!inventory){
            DrawHud(w,h,pos);
            DrawPerformance();
        }
        if(!aiming&&!map&&!menu&&!terminal&&!inventory&&!chatOpen){
            bool taxNear=state.Zone<15&&state.Owners[state.Zone]==p.ID&&Vector3.Distance(pos,HarbourWorld.Centre(state.Zone)+new Vector3(3,0,4))<=3;
            bool tradeNear=state.Grade>=0&&(BagCount()>0||state.Marked>0);
            bool workbenchNear=p.Plot>=0&&Vector3.Distance(pos,HarbourWorld.Plot(p.Plot)+new Vector3(4,0,-3))<=1.9f;
            if(state.Terminal||state.GearShop||state.StashAccess||tradeNear||state.InCity||state.Zone==HarbourWorld.PrisonZone||workbenchNear||taxNear||state.Zone==HarbourWorld.MotelZone&&Vector3.Distance(pos,HarbourWorld.Motel(0,-6))<12){
                GUILayout.BeginArea(new Rect(w-310,110,288,Mathf.Min(350,h-235)),GUI.skin.box);
                GUILayout.Label("<b>"+T("Действия|Дії|Actions|Akcje")+"</b>");sidebarScroll=GUILayout.BeginScrollView(sidebarScroll);Actions(pos);City(pos);
                if(state.Zone==HarbourWorld.PrisonZone&&GUILayout.Button(T("Сдаться и выйти к выбору сервера|Здатися та вийти|Surrender and choose server|Poddaj się i wybierz serwer")))Send("surrender");
                GUILayout.EndScrollView();GUILayout.EndArea();
            }
        }
        if(terminal&&!menu&&!map)Terminal(w,h);
        if(inventory&&!menu&&!map)DrawInventory(w,h);
        if(map&&!menu){if(worldMapMode)DrawWorldMap(w,h);else DrawLocalMap(w,h);}
        if(menu){ui.RectFill(new Rect(0,0,w,h),new Color(.03f,.05f,.06f,.65f));GUILayout.BeginArea(new Rect(w/2-210,h/2-100,420,210),GUI.skin.box);Language();
            if(GUILayout.Button(T("Продолжить|Продовжити|Resume|Wznów")))menu=false;
            if(GUILayout.Button(T("Выйти в меню|Вийти в меню|Disconnect|Rozłącz"))){disconnect=true;menu=false;busy=true;}
            GUILayout.EndArea();}
    }
    void OnApplicationQuit(){if(localMapCamera)localMapCamera.targetTexture=null;if(localMapTexture){localMapTexture.Release();Destroy(localMapTexture);}if(localServer!=null){try{if(!localServer.HasExited)localServer.Kill();}catch(InvalidOperationException){}}}
}
