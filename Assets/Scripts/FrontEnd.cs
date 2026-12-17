using UnityEngine;

public partial class Saltmere
{
    Texture2D titleImage;
    bool serverSelect,network;
    string networkAddress="127.0.0.1:7790";
    static readonly Color Ink=new Color(.033f,.081f,.105f,.94f);
    static readonly Color Citrus=new Color(.81f,.97f,.38f);
    void PreviewTab(Rect r,string icon,string label){
        ui.RectFill(r,new Color(.03f,.085f,.11f,.86f));
        ui.Image(new Rect(r.x+15,r.y+15,24,24),icon,ui.Muted);
        ui.Text(new Rect(r.x+53,r.y,r.width-120,r.height),label,16,TextAnchor.MiddleLeft,ui.White,true);
        ui.Text(new Rect(r.xMax-70,r.y,60,r.height),T("СКОРО|СКОРО|SOON|WKRÓTCE"),11,TextAnchor.MiddleRight,ui.Muted,true);
    }
    bool Primary(Rect r,string text){
        bool over=r.Contains(Event.current.mousePosition);
        ui.RectFill(r,busy?ui.Muted:over?Color.white:Citrus);
        ui.Text(new Rect(r.x+24,r.y,r.width-68,r.height),text,23,TextAnchor.MiddleLeft,Ink,true);
        ui.Text(new Rect(r.xMax-50,r.y,38,r.height),"→",29,TextAnchor.MiddleCenter,Ink,true);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    void FrontEnd(float w,float h){
        if(!titleImage)titleImage=Resources.Load<Texture2D>("SaltmereTitle");
        if(titleImage)GUI.DrawTexture(new Rect(0,0,w,h),titleImage,ScaleMode.ScaleAndCrop,false);
        ui.RectFill(new Rect(0,0,w,h),new Color(.01f,.06f,.09f,.12f));
        for(int i=0;i<64;i++){
            float u=i/64f;
            ui.RectFill(new Rect(i*w/128,0,w/128+.5f,h),new Color(.02f,.06f,.082f,.88f*(1-u)*(1-u)));
        }
        ui.RectFill(new Rect(52,54,41,4),Citrus);
        ui.Text(new Rect(105,43,470,26),"S A L T M E R E    /    " + HarbourWorld.Release + "    CITY FOUNDATION",14,TextAnchor.MiddleLeft,ui.White,true);
        ui.Text(new Rect(48,93,600,108),"SALTMERE",84,TextAnchor.MiddleLeft,ui.White,true);
        ui.Text(new Rect(54,199,560,26),"CEDAR KEYS    /    MARKET ISLE    /    CIVIC ISLE",15,TextAnchor.MiddleLeft,Citrus,true);
        PreviewTab(new Rect(52,h*.5f,288,54),"shop",T("Магазин|Магазин|Store|Sklep"));
        PreviewTab(new Rect(52,h*.5f+62,288,54),"person",T("Кастомизация|Кастомізація|Customization|Personalizacja"));
        PreviewTab(new Rect(w-308,40,256,54),"shield",T("Настройки|Налаштування|Settings|Ustawienia"));
        if(!serverSelect){
            if(Primary(new Rect(w-364,h-123,312,76),T("СТАРТ|СТАРТ|START|START"))){serverSelect=true;notice="";}
            return;
        }
        float x=w-536,y=h-570;
        ui.RectFill(new Rect(x,y,484,524),Ink);
        ui.RectFill(new Rect(x,y,484,3),Citrus);
        x+=24;y+=20;
        ui.Text(new Rect(x,y,388,36),T("Выбор сервера|Вибір сервера|Choose a server|Wybierz serwer"),26,TextAnchor.MiddleLeft,ui.White,true);
        GUI.enabled=!busy;
        if(GUI.Button(new Rect(x+394,y,42,36),"×")||(!busy&&Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Escape)){serverSelect=false;GUI.enabled=true;return;}
        string[] languageNames={"Русский","Українська","English","Polski"};
        int selected=GUI.SelectionGrid(new Rect(x,y+57,436,38),lang,languageNames,4);
        if(selected!=lang){lang=selected;PlayerPrefs.SetInt("language",lang);PlayerPrefs.Save();}
        bool local=ui.Card(new Rect(x,y+114,436,61),"home",T("Локальная игра|Локальна гра|Local game|Gra lokalna"),T("Мир на этом ПК|Світ на цьому ПК|World on this PC|Świat na tym PC"),!network);
        bool lan=ui.Card(new Rect(x,y+181,436,61),"city",T("Сетевой сервер|Мережевий сервер|Network server|Serwer sieciowy"),"LAN   /   IP : PORT",network);
        if(local||lan){network=lan;notice="";badIdentity=false;GUI.FocusControl(null);}
        if(network){
            string address=GUI.TextField(new Rect(x,y+256,436,39),networkAddress,100);
            if(address!=networkAddress){networkAddress=address;badIdentity=false;notice="";}
        }else ui.Text(new Rect(x,y+256,436,39),"Python 3    /    localhost    /    7791",14,TextAnchor.MiddleLeft,ui.Muted);
        GUI.Label(new Rect(x,y+303,436,60),busy?T("Подключение…|Підключення…|Connecting…|Łączenie…"):notice);
        if(badIdentity&&!busy&&GUI.Button(new Rect(x,y+364,436,36),T("Создать нового персонажа|Створити нового персонажа|Create new character|Utwórz nową postać")))Connect(lastLocal,true);
        if(Primary(new Rect(x,y+411,436,65),busy?"…":T("ИГРАТЬ|ГРАТИ|PLAY|GRAJ"))){
            if(network)endpoint=networkAddress.Trim();
            System.Uri uri;
            if(network&&(!System.Uri.TryCreate("http://"+endpoint,System.UriKind.Absolute,out uri)||uri.AbsolutePath!="/"||uri.Query!=""||uri.Fragment!=""||uri.UserInfo!=""||uri.Port<=0))
                notice=T("Введите адрес и порт|Введіть адресу й порт|Enter address and port|Wpisz adres i port");
            else Connect(!network);
        }
        GUI.enabled=true;
    }
}
