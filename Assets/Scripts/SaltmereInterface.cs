using System.Collections.Generic;
using UnityEngine;

// Runtime IMGUI skin and original raster icons. No additional Unity package dependency.
public sealed class SaltmereInterface
{
    public readonly Color Accent = HarbourWorld.Hex("D7EF9C");
    public readonly Color Warm = HarbourWorld.Hex("F1D39B");
    public readonly Color Muted = HarbourWorld.Hex("B7CBCD");
    public readonly Color White = HarbourWorld.Hex("F7F9F4");
    readonly Dictionary<string, Texture2D> assets = new Dictionary<string, Texture2D>();
    readonly Dictionary<string, GUIStyle> labels = new Dictionary<string, GUIStyle>();
    GUISkin skin;
    public Texture2D Asset(string name)
    {
        Texture2D t;
        if (!assets.TryGetValue(name, out t)) {
            t = Resources.Load<Texture2D>("SaltmereVisuals/UI/" + name);
            assets[name] = t;
        }
        return t;
    }
    void State(GUIStyleState s, string asset, Color color) { s.background = Asset(asset); s.textColor = color; }
    void SetBox(GUIStyle s, string name, Color color)
    {
        State(s.normal, name, color); State(s.hover, name, color); State(s.active, name, color); State(s.focused, name, color);
        State(s.onNormal, name, color); State(s.onHover, name, color); State(s.onActive, name, color); State(s.onFocused, name, color);
        s.border = new RectOffset(8,8,8,8); s.padding = new RectOffset(10,10,7,7);
    }
    public void Use()
    {
        if (skin == null) {
            skin = Object.Instantiate(GUI.skin);
            SetBox(skin.box, "panel", White); skin.box.padding = new RectOffset(14,14,12,12);
            SetBox(skin.button, "button", White);
            State(skin.button.hover, "hover", Accent); State(skin.button.active, "pressed", Color.white);
            State(skin.button.onNormal, "hover", Accent); State(skin.button.onHover, "hover", Accent);
            State(skin.button.onActive, "pressed", White); skin.button.fontSize = 14; skin.button.wordWrap = true;
            SetBox(skin.textField, "field", White); skin.textField.fontSize = 14;
            SetBox(skin.textArea, "field", White); skin.textArea.fontSize = 14;
            skin.label.normal.textColor = White; skin.label.fontSize = 14; skin.label.richText = true; skin.label.wordWrap = true;
            skin.label.padding = new RectOffset(3,3,3,3);
        }
        GUI.skin = skin;
    }
    public void Panel(Rect r) { GUI.Box(r, GUIContent.none, skin.box); }
    public void RectFill(Rect r, Color c) { Color before=GUI.color; GUI.color=c; GUI.DrawTexture(r,Texture2D.whiteTexture); GUI.color=before; }
    public void Text(Rect r, string value, int size=14, TextAnchor anchor=TextAnchor.MiddleLeft, Color? color=null, bool bold=false)
    {
        Color c = color ?? White;
        string key = size+":"+(int)anchor+":"+ColorUtility.ToHtmlStringRGBA(c)+":"+bold;
        GUIStyle style;
        if (!labels.TryGetValue(key,out style)) {
            style = new GUIStyle(skin.label) {fontSize=size,alignment=anchor,wordWrap=false,richText=false,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,clipping=TextClipping.Clip};
            style.normal.textColor=c; style.padding=new RectOffset(0,0,0,0); labels[key]=style;
        }
        GUI.Label(r,value,style);
    }
    public void Image(Rect r, string name, Color? tint=null, ScaleMode mode=ScaleMode.ScaleToFit)
    {
        Texture2D t=Asset(name); if (!t) return;
        var before=GUI.color; GUI.color=tint??Color.white; GUI.DrawTexture(r,t,mode,true); GUI.color=before;
    }
    public bool Card(Rect r, string icon, string label, string sub, bool selected=false)
    {
        bool clicked=GUI.Button(r,GUIContent.none,skin.button);
        if (selected) RectFill(new Rect(r.x+5,r.y+5,3,r.height-10),Accent);
        Image(new Rect(r.x+12,r.y+10,27,r.height-20),icon,selected?Accent:Warm);
        Text(new Rect(r.x+47,r.y+6,r.width-53,(r.height-10)*.55f),label,14,TextAnchor.MiddleLeft,White,true);
        Text(new Rect(r.x+47,r.center.y,r.width-53,r.height*.42f),sub,11,TextAnchor.MiddleLeft,Muted);
        return clicked;
    }
    public void Marker(Vector2 point, string icon, Color color, float size=20)
    {
        var r=new Rect(point.x-size/2,point.y-size/2,size,size);
        RectFill(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),new Color(.12f,.18f,.19f,.86f));
        Image(r,icon,color);
    }
}
