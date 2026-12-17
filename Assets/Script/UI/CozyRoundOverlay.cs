using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class CozyRoundOverlay
{
    internal static readonly Color Cream = new Color32(255,244,221,255);
    internal static readonly Color Ink = new Color32(66,42,34,255);
    internal static readonly Color Quiet = new Color32(121,87,69,255);
    internal static readonly Color Sage = new Color32(76,110,82,255);
    private static readonly Color Edge = new Color32(218,182,140,255);
    private static readonly Color Inlay = new Color32(255,249,232,255);
    private static readonly Color Oat = new Color32(245,229,198,255);
    private static Sprite round;

    internal sealed class Surface
    {
        internal RectTransform Panel;
        internal TMP_FontAsset Font;
    }

    internal static Surface Make(GameObject legacyRoot, TextMeshProUGUI fontSample, string name, float width, float height)
    {
        if (!(legacyRoot != null && legacyRoot.transform is RectTransform root) || fontSample == null || fontSample.font == null)
            return null;

        // Keep the authored root, sorting, group fade and initialized event listeners.
        // Only hide its old graphic children once a valid font and replacement can be built.
        int oldCount = root.childCount;
        for (int i = 0; i < oldCount; i++)
            root.GetChild(i).gameObject.SetActive(false);

        var scrim = Rect(root, "CozyOverlayScrim", 0, 0, 0, 0);
        scrim.anchorMin = Vector2.zero;
        scrim.anchorMax = Vector2.one;
        scrim.offsetMin = scrim.offsetMax = Vector2.zero;
        var backdrop = scrim.gameObject.AddComponent<Image>();
        backdrop.color = new Color32(39,26,20,162);
        backdrop.raycastTarget = true;

        var panel = Rect(root, name, 0, 0, width, height);
        Rounded(Rect(panel,"PaperShadow",0,-10,width+9,height+10),new Color32(44,27,19,119));
        Rounded(Rect(panel,"PaperRim",0,0,width+4,height+4),Edge);
        Rounded(Rect(panel,"Paper",0,0,width,height),Cream);
        Rounded(Rect(panel,"InsetStroke",0,0,width-21,height-21),new Color32(235,210,174,255));
        Rounded(Rect(panel,"InsetPaper",0,0,width-24,height-24),Cream);
        return new Surface { Panel = panel, Font = fontSample.font };
    }

    internal static TextMeshProUGUI Label(Surface surface, RectTransform parent, string name, string text, float x, float y, float width, float height, float size, Color color, bool bold = false)
    {
        var rect = Rect(parent,name,x,y,width,height);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = surface.Font;
        label.text = text;
        label.fontSize = size;
        label.fontSizeMin = size * .76f;
        label.fontSizeMax = size;
        label.enableAutoSizing = true;
        label.enableWordWrapping = false;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    internal static void Stamp(RectTransform parent, string name, float y, bool finished)
    {
        var oval = Rect(parent,name,0,y,82,82);
        Rounded(oval, finished ? (Color)new Color32(225,233,207,255) : Oat, circle: true);
        if (finished)
        {
            Rounded(Rect(oval,"CheckCircle",0,0,55,55),Sage,circle:true);
            Stroke(oval, "CheckShort", -8,-3,12,5,-43,Cream);
            Stroke(oval, "CheckLong", 4,1,22,5,48,Cream);
        }
        else
        {
            Rounded(Rect(oval,"ClockRing",0,0,52,52),Sage,circle:true);
            Rounded(Rect(oval,"ClockFace",0,0,43,43),Oat,circle:true);
            Stroke(oval,"HandMinute",0,6,4,15,0,Sage);
            Stroke(oval,"HandHour",5,-3,12,4,-23,Sage);
        }
    }

    internal static Button Choice(Surface s, RectTransform p, string name, string label, float x, float y, float w, float h, bool primary)
    {
        var rect = Rect(p,name,x,y,w,h);
        var edge = Rounded(rect,primary ? (Color)new Color32(57,83,62,255) : Edge);
        edge.raycastTarget = true;
        var face = Rounded(Rect(rect,"ButtonFace",0,0,w-4,h-4),primary ? Sage : Inlay);
        var result = rect.gameObject.AddComponent<Button>();
        result.targetGraphic = face;
        var colors = result.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color32(230,244,205,255);
        colors.selectedColor = new Color32(213,230,186,255);
        colors.pressedColor = new Color32(173,193,153,255);
        result.colors = colors;
        Label(s,rect,"Label",label,0,0,w-30,h-8,28,primary?Inlay:Ink,true);
        return result;
    }

    internal static TextMeshProUGUI Stat(Surface s, string label, float x)
    {
        var tile = Rect(s.Panel,label,x,-29,236,125);
        Rounded(tile,Edge);
        Rounded(Rect(tile,"StatInset",0,0,232,121),Oat);
        Label(s,tile,"StatLabel",label,0,-33,205,29,22,Quiet,true);
        return Label(s,tile,"StatValue","–",0,23,205,58,46,Sage,true);
    }

    internal static RectTransform Rect(RectTransform parent, string name, float x, float y, float w, float h)
    {
        var obj = new GameObject(name,typeof(RectTransform));
        obj.layer = parent.gameObject.layer;
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent,false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
        rect.anchoredPosition = new Vector2(x,y);
        rect.sizeDelta = new Vector2(w,h);
        return rect;
    }

    internal static void VerticalNav(Button[] buttons)
    {
        for (int i=0;i<buttons.Length;i++)
        {
            var n = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnUp = buttons[(i+buttons.Length-1)%buttons.Length], selectOnDown = buttons[(i+1)%buttons.Length] };
            buttons[i].navigation=n;
        }
    }

    internal static void PairNav(Button left, Button right)
    {
        left.navigation = new Navigation { mode=Navigation.Mode.Explicit, selectOnRight=right };
        right.navigation = new Navigation { mode=Navigation.Mode.Explicit, selectOnLeft=left };
    }

    private static void Stroke(RectTransform parent,string name,float x,float y,float w,float h,float z,Color color)
    {
        var rect=Rect(parent,name,x,y,w,h);
        rect.localEulerAngles=new Vector3(0,0,z);
        var line=rect.gameObject.AddComponent<Image>();
        line.color=color;
        line.raycastTarget=false;
    }

    private static Image Rounded(RectTransform r, Color color,bool circle=false)
    {
        if (round == null)
        {
            const int n=96;
            const float radius=27f;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
            tex.name="CozyOverlayRoundMask";
            tex.wrapMode=TextureWrapMode.Clamp;
            tex.filterMode=FilterMode.Bilinear;
            var pixels=new Color32[n*n];
            for (int y=0;y<n;y++)
                for (int x=0;x<n;x++)
                {
                    float dx=Mathf.Max(0,Mathf.Abs(x+.5f-n*.5f)-(n*.5f-radius-1));
                    float dy=Mathf.Max(0,Mathf.Abs(y+.5f-n*.5f)-(n*.5f-radius-1));
                    byte a=(byte)Mathf.RoundToInt(255f*Mathf.Clamp01(radius-Mathf.Sqrt(dx*dx+dy*dy)+.5f));
                    pixels[y*n+x]=new Color32(255,255,255,a);
                }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            round=Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(28,28,28,28));
            round.name=tex.name;
        }
        var image=r.gameObject.AddComponent<Image>();
        image.sprite=round;
        image.type=circle ? Image.Type.Simple : Image.Type.Sliced;
        image.color=color;
        image.raycastTarget=false;
        return image;
    }
}
