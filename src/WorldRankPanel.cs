
using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class WorldRankPanel : MonoBehaviour
{
    const float W=1340, H=844, RowH=42;
    static WorldRankPanel live;
    static readonly Color Ink = new Color32(29,21,23,255), Paper = new Color32(57,39,38,255),
        Dark = new Color32(42,29,30,255), Wood = new Color32(103,66,45,255),
        Brass = new Color32(218,176,112,255), Cream = new Color32(252,237,209,255),
        Muted = new Color32(192,169,151,255), Green = new Color32(139,194,145,255),
        Blue = new Color32(136,180,208,255), Rust = new Color32(198,132,97,255);
    static readonly Color[] TierColors = {new Color32(174,154,140,255), Rust, Blue, Brass};
    static readonly Color[] MetricColors = {Brass, new Color32(206,118,95,255), Green, Blue};
    static readonly string[] MetricNames={"经济实力","军事力量","国土与城市","属国贡献"};
    static readonly string[] Titles={"弱小政权","次要政权","主要政权","列强"};
    static Sprite frameSprite;
    TMP_FontAsset font; Material fontMaterial;
    RectTransform panel, content;
    ScrollRect scroll;
    TMP_Text footerLabel, titleLabel, columnScore, dossierTitle, scoreCaption, breakdownTitle, thresholdTitle;
    readonly TMP_Text[] metricNames=new TMP_Text[4], modeLabels=new TMP_Text[3];
    readonly Image[] modeImages=new Image[3];
    readonly Dictionary<Nation,int> positions=new Dictionary<Nation,int>();
    int mode=0;
    int builtLanguage;
    TMP_Text totalLabel, nameLabel, rankLabel, tierLabel, scoreLabel, compareLabel, noteLabel, noRows;
    TMP_Text[] counts = new TMP_Text[4], metrics = new TMP_Text[4], metricPercent = new TMP_Text[4], thresholdLabels=new TMP_Text[3], thresholdNames=new TMP_Text[3];
    Image[] fills=new Image[4], tierMarks=new Image[3], filterImages=new Image[5];
    TMP_Text[] filterLabels=new TMP_Text[5];
    RawImage detailFlag;
    readonly List<Row> pool = new List<Row>();
    List<Nation> ordered=new List<Nation>(), visible=new List<Nation>();
    Nation selected;
    int filter=-1, lastFirst=-1;
    float nextRefresh;
    SimpleGrid<LandTile> currentWorld;
    Inputs inputOwner;

    public static bool IsOpen(){return live!=null && live.gameObject.activeInHierarchy;}
    public static bool TryClose(){if(!IsOpen())return false;live.ClosePanel();return true;}
    public static bool HandleChoice(StatsManager manager,int choice)
    {
        if(choice!=Prestige.Graph)return false;
        try {
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var dropdown=(TMP_Dropdown)typeof(StatsManager).GetField("dropdown",flags).GetValue(manager);
            int old=Convert.ToInt32(typeof(StatsManager).GetField("activeGraph",flags).GetValue(manager));
            dropdown.SetValueWithoutNotify(old>=0 && old<Prestige.Graph?old:0);
            if(IsOpen())return true;
            var root=new GameObject("WorldRankModal",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var ui=root.AddComponent<WorldRankPanel>();
            live=ui;
            ui.Build(dropdown.captionText);
            return true;
        } catch(Exception e) {
            Debug.LogError("WorldRank UI could not open: "+e);
            if(live!=null)live.ClosePanel();
            var menu=manager.GetComponentInChildren<TMP_Dropdown>();if(menu!=null)menu.SetValueWithoutNotify(choice);
            return false;
        }
    }
    static RectTransform Box(Transform parent,string name,float x,float y,float w,float h)
    {
        var go=new GameObject(name,typeof(RectTransform)); var r=(RectTransform)go.transform;
        r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);
        r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
    }
    static Image Surface(Transform p,string name,float x,float y,float w,float h,Color c,bool ray=false)
    {
        var o=Box(p,name,x,y,w,h);var i=o.gameObject.AddComponent<Image>();i.color=c;i.raycastTarget=ray;return i;
    }
    TextMeshProUGUI Text(Transform p,string name,string value,float x,float y,float w,float h,float size,Color color,TextAlignmentOptions align=TextAlignmentOptions.MidlineLeft,bool bold=false)
    {
        var o=Box(p,name,x,y,w,h);var t=o.gameObject.AddComponent<TextMeshProUGUI>();
        t.font=font;if(fontMaterial!=null)t.fontSharedMaterial=fontMaterial;
        t.text=value;t.color=color;t.fontSize=size;t.fontSizeMax=size;t.fontSizeMin=Mathf.Max(11,size*.58f);t.enableAutoSizing=true;
        t.textWrappingMode=TextWrappingModes.NoWrap;t.overflowMode=TextOverflowModes.Ellipsis;
        t.alignment=align;t.richText=false;t.raycastTarget=false;
        t.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;return t;
    }
    static Sprite Frame()
    {
        if(frameSprite!=null)return frameSprite;
        const int d=24;
        var pix=new Color32[d*d];
        Color32[] bands={new Color32(28,20,20,255),new Color32(160,109,70,255),new Color32(107,68,47,255),new Color32(87,51,37,255),
            new Color32(158,102,58,255),new Color32(54,31,28,255),new Color32(197,146,86,255),new Color32(39,27,27,255)};
        for(int y=0;y<d;y++)for(int x=0;x<d;x++){
            int dx=Math.Min(x,d-1-x),dy=Math.Min(y,d-1-y),e=Math.Min(dx,dy);
            Color32 c=e<8?bands[e]:new Color32(57,39,38,255);
            if(e==2 && (x+y)%4==0)c=bands[3];
            if(dx<6 && dy<6 && dx>0 && dy>0)c=(dx==2||dy==2)?bands[6]:bands[2];
            pix[y*d+x]=c;
        }
        var tex=new Texture2D(d,d,TextureFormat.RGBA32,false);tex.filterMode=FilterMode.Point;tex.wrapMode=TextureWrapMode.Clamp;
        tex.SetPixels32(pix);tex.Apply();
        frameSprite=Sprite.Create(tex,new Rect(0,0,d,d),new Vector2(.5f,.5f),50,0,SpriteMeshType.FullRect,new Vector4(8,8,8,8));
        return frameSprite;
    }
    Image FrameBox(Transform p,string n,float x,float y,float w,float h)
    {
        var im=Surface(p,n,x,y,w,h,Color.white);
        im.sprite=Frame();im.type=Image.Type.Sliced;im.pixelsPerUnitMultiplier=.55f;return im;
    }
    Button ButtonAt(Transform p,string name,string title,float x,float y,float w,float h,Color c,Action action,out TextMeshProUGUI label)
    {
        var im=Surface(p,name,x,y,w,h,c,true);var b=im.gameObject.AddComponent<Button>();
        b.targetGraphic=im;
        var colors=b.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color32(232,221,205,255);
        colors.pressedColor=new Color32(191,164,135,255);colors.selectedColor=Color.white;colors.colorMultiplier=1;b.colors=colors;
        var nav=b.navigation;nav.mode=Navigation.Mode.None;b.navigation=nav;
        Surface(im.transform,"Top trim",0,0,w,2,Brass);
        Surface(im.transform,"Bottom trim",0,h-2,w,2,Ink);
        label=Text(im.transform,"Label",title,6,0,w-12,h,17,Cream,TextAlignmentOptions.Center,true);
        b.onClick.AddListener(()=>action());return b;
    }
    RawImage Flag(Transform p,string name,float x,float y,float w,float h)
    {
        Surface(p,name+" border",x-2,y-2,w+4,h+4,Ink);
        var r=Box(p,name,x,y,w,h);var f=r.gameObject.AddComponent<RawImage>();f.raycastTarget=false;return f;
    }
    static void SetFlag(RawImage r,Nation n)
    {
        if(n==null){r.texture=null;r.color=Dark;return;}
        r.texture=n.flag;r.color=n.flag!=null?Color.white:n.color;
    }
    void Build(TMP_Text template)
    {
        currentWorld=Map.grid; builtLanguage=ModLoc.Language; font=template.font;fontMaterial=template.fontSharedMaterial;
        var canvas=GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=300;
        var scaler=GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var scrim=Surface(transform,"Modal scrim",0,0,100,100,new Color32(10,7,10,195),true);
        var sr=scrim.rectTransform;sr.anchorMin=Vector2.zero;sr.anchorMax=Vector2.one;sr.offsetMin=sr.offsetMax=Vector2.zero;
        panel=FrameBox(transform,"World rankings wood frame",0,0,W,H).rectTransform;
        panel.anchorMin=panel.anchorMax=new Vector2(.5f,.5f);panel.pivot=new Vector2(.5f,.5f);panel.anchoredPosition=Vector2.zero;
        Surface(panel,"Header",22,20,W-44,82,new Color32(76,48,39,255));
        Surface(panel,"Header gold edge",22,100,W-44,3,Brass);
        titleLabel=Text(panel,"Title",ModLoc.T("世界综合国力排名"),42,25,710,43,33,Cream,TextAlignmentOptions.MidlineLeft,true);
        totalLabel=Text(panel,"World summary","",44,69,715,26,18,Muted);
        TextMeshProUGUI ignore;
        var names=new[]{ModLoc.T("综合国力"),ModLoc.T("GDP 总量"),ModLoc.T("人均 GDP")};
        for(int i=0;i<3;i++){int v=i;var b=ButtonAt(panel,"Ranking mode "+i,names[i],770+i*137,38,128,42,Paper,()=>ChangeMode(v),out ignore);modeImages[i]=b.targetGraphic as Image;modeLabels[i]=ignore;}
        ButtonAt(panel,"Close",ModLoc.T("关闭  ×"),W-154,38,110,42,Wood,ClosePanel,out ignore);
        float left=34,right=852;
        for(int i=0;i<4;i++){
            float x=left+i*198;
            var card=Surface(panel,"Tier total "+i,x,116,185,55,Dark);
            Surface(card.transform,"Tier marker",0,0,5,55,TierColors[3-i]);
            Text(card.transform,"Tier name",ModLoc.T(Titles[3-i]),12,4,164,20,16,TierColors[3-i],TextAlignmentOptions.MidlineLeft,true);
            counts[3-i]=Text(card.transform,"Tier count","0",12,24,164,28,25,Cream,TextAlignmentOptions.MidlineRight,true);
        }
        var side=Surface(panel,"National dossier",right,116,454,656,Dark);
        Surface(side.transform,"Dossier header",0,0,454,44,Wood);
        dossierTitle=Text(side.transform,"Dossier title",ModLoc.T("国家国力档案"),16,0,425,44,22,Cream,TextAlignmentOptions.MidlineLeft,true);
        detailFlag=Flag(side.transform,"Selected flag",19,64,100,60);
        nameLabel=Text(side.transform,"Selected name","",137,57,302,39,28,Cream,TextAlignmentOptions.MidlineLeft,true);
        rankLabel=Text(side.transform,"World position","",137,97,300,25,17,Muted);
        Surface(side.transform,"Selected tier badge",20,140,150,35,Paper);
        tierLabel=Text(side.transform,"Tier badge","",20,140,150,35,19,Brass,TextAlignmentOptions.Center,true);
        Surface(side.transform,"Score underline",20,222,414,2,Wood);
        scoreCaption=Text(side.transform,"Prestige caption",ModLoc.T("综合威望"),185,138,249,26,17,Muted,TextAlignmentOptions.MidlineRight);
        scoreLabel=Text(side.transform,"National prestige","",173,164,259,53,40,Brass,TextAlignmentOptions.MidlineRight,true);
        compareLabel=Text(side.transform,"Comparison","",20,230,414,26,17,Muted);
        breakdownTitle=Text(side.transform,"Breakdown title",ModLoc.T("威望构成"),20,262,414,27,20,Cream,TextAlignmentOptions.MidlineLeft,true);
        for(int i=0;i<4;i++){
            float y=300+i*49;
            Surface(side.transform,"Metric key "+i,20,y+4,5,20,MetricColors[i]);
            metricNames[i]=Text(side.transform,"Metric name "+i,ModLoc.T(MetricNames[i]),31,y,171,27,17,Cream);
            metrics[i]=Text(side.transform,"Metric score "+i,"",215,y,105,27,19,MetricColors[i],TextAlignmentOptions.MidlineRight,true);
            metricPercent[i]=Text(side.transform,"Metric percent "+i,"",326,y,108,27,15,Muted,TextAlignmentOptions.MidlineRight);
            Surface(side.transform,"Metric track "+i,20,y+29,414,10,Ink);
            fills[i]=Surface(side.transform,"Metric fill "+i,20,y+29,414,10,MetricColors[i]);
        }
        Surface(side.transform,"Threshold separator",20,500,414,2,Wood);
        thresholdTitle=Text(side.transform,"Threshold heading",ModLoc.T("国家等级门槛"),20,509,414,30,19,Cream,TextAlignmentOptions.MidlineLeft,true);
        for(int i=0;i<3;i++){
            float x=20+i*140;
            tierMarks[i]=Surface(side.transform,"Threshold "+i,x,543,132,42,Paper);
            Surface(tierMarks[i].transform,"Tier color",0,0,132,2,TierColors[3-i]);
            thresholdNames[i]=Text(tierMarks[i].transform,"Threshold name","",4,3,124,17,14,Muted,TextAlignmentOptions.Center);
            thresholdLabels[i]=Text(tierMarks[i].transform,"Threshold value","",4,20,124,21,17,TierColors[3-i],TextAlignmentOptions.Center,true);
        }
        noteLabel=Text(side.transform,"Rank note","",20,592,414,24,15,Muted);
        ButtonAt(side.transform,"Locate nation",ModLoc.T("在地图上定位"),20,622,414,30,Wood,Locate,out ignore);
        var labels=new[]{"全部","列强","主要政权","次要政权","弱小政权"};
        for(int i=0;i<5;i++){int f=i==0?-1:4-i;float x=left+i*160;
            var b=ButtonAt(panel,"Filter "+labels[i],ModLoc.T(labels[i]),x,185,151,34,Paper,()=>ChangeFilter(f),out ignore);
            ignore.textWrappingMode=TextWrappingModes.Normal;ignore.fontSizeMin=12;filterImages[i]=b.targetGraphic as Image;filterLabels[i]=ignore;
        }
        var head=Surface(panel,"Column headings",left,234,790,36,Wood);
        Text(head.transform,"Rank header",ModLoc.T("名次"),7,0,69,36,17,Cream,TextAlignmentOptions.Center,true);
        Text(head.transform,"Country header",ModLoc.T("国家"),87,0,356,36,17,Cream,TextAlignmentOptions.MidlineLeft,true);
        columnScore=Text(head.transform,"Prestige header",ModLoc.T("威望"),449,0,126,36,17,Brass,TextAlignmentOptions.MidlineRight,true);
        Text(head.transform,"Rank tier header",ModLoc.T("国家等级"),603,0,173,36,17,Cream,TextAlignmentOptions.Center,true);
        var sc=Surface(panel,"Rank list frame",left,271,790,501,Ink,true);
        scroll=sc.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.vertical=true;
        scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=42;scroll.inertia=false;
        var viewport=Surface(sc.transform,"Viewport",0,0,771,501,Dark,true);
        viewport.gameObject.AddComponent<RectMask2D>();content=Box(viewport.transform,"Rows",0,0,771,501);
        scroll.viewport=viewport.rectTransform;scroll.content=content;
        var track=Surface(sc.transform,"Scrollbar",774,0,15,501,Paper,true);
        var thumb=Surface(track.transform,"Scroll handle",0,0,15,100,Brass,true);
        var tr=thumb.rectTransform;tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;tr.sizeDelta=Vector2.zero;tr.anchoredPosition=Vector2.zero;
        var sb=track.gameObject.AddComponent<Scrollbar>();sb.targetGraphic=thumb;sb.handleRect=tr;
        sb.direction=Scrollbar.Direction.BottomToTop;scroll.verticalScrollbar=sb;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
        noRows=Text(viewport.transform,"No countries",ModLoc.T("此等级暂无国家"),6,15,755,56,21,Muted,TextAlignmentOptions.Center);
        footerLabel=Text(panel,"Footer",ModLoc.T("综合威望按实际国力排序 · 筛选不会改变世界名次 · ESC 返回地图"),35,781,1265,25,16,Muted,TextAlignmentOptions.Center);
        inputOwner=Inputs.Instance;if(inputOwner!=null&&!inputOwner.movementBlockers.Contains(this))inputOwner.movementBlockers.Add(this);
        Refresh(true);
    }
    sealed class Row
    {
        public Image Background, stripe, badge, bar;
        public RawImage flag;
        public TMP_Text pos,name,score,tier;
        public Nation nation;
    }
    Row MakeRow(int index)
    {
        var r=new Row();
        r.Background=Surface(content,"Nation row "+index,0,index*RowH,771,RowH-2,Paper,true);
        var p=r.Background.transform;
        r.stripe=Surface(p,"Country stripe",0,0,4,RowH-2,Brass);
        r.pos=Text(p,"Rank","",7,0,69,RowH-2,20,Cream,TextAlignmentOptions.Center,true);
        r.flag=Flag(p,"Flag",81,8,40,25);
        r.name=Text(p,"Country","",136,0,302,RowH-2,19,Cream);
        r.score=Text(p,"Prestige","",442,0,133,32,20,Brass,TextAlignmentOptions.MidlineRight,true);
        Surface(p,"Strength track",442,32,133,4,Ink);
        r.bar=Surface(p,"Strength",442,32,133,4,Brass);
        r.badge=Surface(p,"Tier badge",601,6,162,28,Dark);
        r.tier=Text(r.badge.transform,"Tier title","",4,0,154,28,17,Muted,TextAlignmentOptions.Center,true);
        var b=r.Background.gameObject.AddComponent<Button>();b.targetGraphic=r.Background;
        var col=b.colors;col.normalColor=Color.white;col.highlightedColor=new Color32(235,219,199,255);col.pressedColor=new Color32(190,167,142,255);col.selectedColor=Color.white;b.colors=col;
        var nav=b.navigation;nav.mode=Navigation.Mode.None;b.navigation=nav;b.onClick.AddListener(()=>{if(r.nation!=null){selected=r.nation;RefreshRows(false);}});
        return r;
    }
    void ChangeFilter(int value){filter=value;RefreshRows(true);}
    void ChangeMode(int value){mode=value;Refresh(true);}
    double MetricValue(Nation n){if(mode==0)return Prestige.Get(n).Score;var r=Economy.Get(n);return mode==1?r.Total:r.PerCapita;}
    int WorldPosition(Nation n){int value;return positions.TryGetValue(n,out value)?value:0;}
    void Update()
    {
        if(currentWorld!=Map.grid || Session.Instance==null || builtLanguage!=ModLoc.Language){ClosePanel();return;}
        if(Time.unscaledTime>=nextRefresh)Refresh(false);
        else BindRows(false);
    }
    void Refresh(bool reset)
    {
        nextRefresh=Time.unscaledTime+1;
        ordered=Economy.Sort(Prestige.Rank(),mode);
        positions.Clear();for(int i=0;i<ordered.Count;i++)positions[ordered[i]]=i+1;
        titleLabel.text=mode==0?ModLoc.T("世界综合国力排名"):mode==1?ModLoc.T("世界 GDP 总量排名"):ModLoc.T("世界人均 GDP 排名");columnScore.text=mode==0?ModLoc.T("威望"):mode==1?ModLoc.T("年度 GDP"):ModLoc.T("人均 GDP");footerLabel.text=mode==0?ModLoc.T("综合威望按实际国力排序 · 筛选不会改变世界名次 · ESC 返回地图"):ModLoc.T("GDP 为游戏内年度经济单位 · 不等同于现实货币 · ESC 返回地图");
        for(int i=0;i<3;i++){modeImages[i].color=mode==i?Wood:Dark;modeLabels[i].color=mode==i?Brass:Muted;}
        int[] n=new int[4];
        foreach(var country in ordered){var item=Prestige.Get(country);if(item!=null)n[Mathf.Clamp(item.Tier,0,3)]++;}
        totalLabel.text=ordered.Count+ModLoc.T(" 个国家  ·  ")+n[3]+ModLoc.T(" 个列强  ·  ")+ModLoc.T(Geography.Source);
        for(int i=0;i<4;i++)counts[i].text=n[i].ToString();
        RefreshRows(reset);
    }
    void RefreshRows(bool reset)
    {
        visible=Prestige.FilterRanked(ordered,filter);
        if(selected==null || !visible.Contains(selected))selected=visible.Count>0?visible[0]:null;
        float old=scroll.verticalNormalizedPosition;
        content.sizeDelta=new Vector2(771,Mathf.Max(501,visible.Count*RowH));
        while(pool.Count<15 && pool.Count<visible.Count)pool.Add(MakeRow(pool.Count));
        double max=ordered.Count>0?MetricValue(ordered[0]):0;
        for(int i=0;i<5;i++){bool active=filter==(i==0?-1:4-i);filterImages[i].color=active?Wood:Dark;filterLabels[i].color=active?Brass:Muted;}
        noRows.gameObject.SetActive(visible.Count==0);
        scroll.verticalNormalizedPosition=reset?1:(float.IsNaN(old)?1:Mathf.Clamp01(old));
        BindRows(true);
        RenderDetails(max);
    }
    void BindRows(bool force)
    {
        if(content==null)return;
        int first=Mathf.Clamp(Mathf.FloorToInt(content.anchoredPosition.y/RowH),0,Mathf.Max(0,visible.Count-1));
        if(!force&&first==lastFirst)return;lastFirst=first;
        double max=ordered.Count>0?MetricValue(ordered[0]):0;
        for(int i=0;i<pool.Count;i++){
            Row r=pool[i];int index=first+i;bool enabled=index<visible.Count;r.Background.gameObject.SetActive(enabled);
            if(!enabled){r.nation=null;continue;}
            r.Background.rectTransform.anchoredPosition=new Vector2(0,-index*RowH);
            Nation n=visible[index];var e=Prestige.Get(n);r.nation=n;
            var tier=TierColors[e.Tier];bool active=n==selected;
            r.Background.color=active?new Color32(101,70,47,255):(index%2==0?new Color32(67,46,42,255):new Color32(55,39,38,255));
            r.stripe.color=active?Brass:n.color;r.pos.text=WorldPosition(n).ToString("00");r.pos.color=WorldPosition(n)<=3?Brass:Cream;
            r.name.text=n.name;SetFlag(r.flag,n);r.score.text=mode==0?e.Score.ToString("N1",ModLoc.Culture):mode==1?Economy.Compact(Economy.Get(n).Total):Economy.Get(n).PerCapita.ToString("N0",ModLoc.Culture);
            r.bar.rectTransform.sizeDelta=new Vector2(max>0?(float)(133*MetricValue(n)/max):0,4);
            r.badge.color=Color.Lerp(Ink,tier,.25f);r.tier.color=tier;r.tier.text=ModLoc.T(Titles[e.Tier]);
        }
    }
    void RenderDetails(double max)
    {
        if(mode!=0){RenderEconomy(max);return;}
        dossierTitle.text=ModLoc.T("国家国力档案");scoreCaption.text=ModLoc.T("综合威望");breakdownTitle.text=ModLoc.T("威望构成");thresholdTitle.text=ModLoc.T("国家等级门槛");
        for(int i=0;i<4;i++)metricNames[i].text=ModLoc.T(MetricNames[i]);
        var e=selected==null?null:Prestige.Get(selected);
        SetFlag(detailFlag,selected);
        nameLabel.text=e==null?ModLoc.T("暂无国家"):selected.name;
        rankLabel.text=e==null?"":ModLoc.RankLine(e.Position,ordered.Count,true);
        tierLabel.text=e==null?"—":ModLoc.T(Titles[e.Tier]);tierLabel.color=e==null?Muted:TierColors[e.Tier];
        scoreLabel.text=e==null?"—":e.Score.ToString("N1",ModLoc.Culture);
        compareLabel.text=e==null?"":(ModLoc.T("相对世界第一  ")+(max>0?100*e.Score/max:0).ToString("0.0",ModLoc.Culture)+"%");
        double[] v=e==null?new double[4]:new[]{e.Economy,e.Army,e.Territory,e.Subjects};
        for(int i=0;i<4;i++){double fraction=e!=null&&e.Score>0?Math.Max(0,v[i]/e.Score):0;
            metrics[i].text=v[i].ToString("N1",ModLoc.Culture);metricPercent[i].text=(fraction*100).ToString("0.0",ModLoc.Culture)+"%";fills[i].rectTransform.sizeDelta=new Vector2((float)(414*fraction),10);}
        for(int i=0;i<3;i++){int t=3-i;thresholdNames[i].text=ModLoc.T(Titles[t]);thresholdLabels[i].text=Prestige.TierThreshold(t).ToString("N1",ModLoc.Culture);tierMarks[i].color=e!=null&&e.Tier>=t?Color.Lerp(Paper,TierColors[t],.2f):Paper;}
        noteLabel.text=e==null?"":selected.liegeId>0?ModLoc.T("属国等级受宗主国限制"):MilitaryState.For(selected).belowDays>0?
            ModLoc.T("降级宽限期剩余 ")+Math.Ceiling(180-MilitaryState.For(selected).belowDays)+ModLoc.T(" 天"):
            e.Tier<3?ModLoc.T("距下一等级 ")+Math.Max(0,Prestige.TierThreshold(e.Tier+1)-e.Score).ToString("N1",ModLoc.Culture)+ModLoc.T(" 威望"):ModLoc.T("已达到最高国家等级");
    }
    void RenderEconomy(double max)
    {
        var e=selected==null?null:Prestige.Get(selected);var g=Economy.Get(selected);
        SetFlag(detailFlag,selected);dossierTitle.text=ModLoc.T("国家经济档案");scoreCaption.text=mode==1?ModLoc.T("年度 GDP"):ModLoc.T("人均 GDP");
        nameLabel.text=e==null?ModLoc.T("暂无国家"):selected.name;
        rankLabel.text=e==null?"":ModLoc.RankLine(WorldPosition(selected),ordered.Count,false);
        tierLabel.text=e==null?"—":ModLoc.T(Titles[e.Tier]);tierLabel.color=e==null?Muted:TierColors[e.Tier];
        scoreLabel.text=e==null?"—":mode==1?Economy.Compact(g.Total):g.PerCapita.ToString("N0",ModLoc.Culture);
        compareLabel.text=e==null?"":(mode==1?ModLoc.T("人均 GDP ")+g.PerCapita.ToString("N0",ModLoc.Culture):ModLoc.T("年度 GDP ")+Economy.Compact(g.Total))+ModLoc.T(" · 国内税收 ")+Economy.Tax(selected)+ModLoc.T("/轮");
        breakdownTitle.text=ModLoc.T("GDP 产业构成");thresholdTitle.text=ModLoc.T("经济状态");
        string[] labels={ModLoc.T("农业"),ModLoc.T("工业"),ModLoc.T("服务业"),ModLoc.T("经济战损")};
        double[] parts={g.Agriculture,g.Industry,g.Services,g.Damage};
        for(int i=0;i<4;i++){
            metricNames[i].text=labels[i];double frac=i==3?g.Damage:g.Total>0?parts[i]/g.Total:0;
            metrics[i].text=i==3?(g.Damage*100).ToString("0.0",ModLoc.Culture)+"%":Economy.Compact(parts[i]);
            metricPercent[i].text=i==3?"":(frac*100).ToString("0.0",ModLoc.Culture)+"%";
            fills[i].rectTransform.sizeDelta=new Vector2((float)(414*Math.Max(0,Math.Min(1,frac))),10);
        }
        thresholdNames[0].text=ModLoc.T("人口");thresholdLabels[0].text=Economy.Compact(g.People);
        thresholdNames[1].text=ModLoc.T("发展");thresholdLabels[1].text=g.Development.ToString("0.00",ModLoc.Culture)+"×";
        thresholdNames[2].text=ModLoc.T("税收");thresholdLabels[2].text=Economy.Tax(selected)+ModLoc.T("/轮");
        for(int i=0;i<3;i++)tierMarks[i].color=Paper;
        noteLabel.text=e==null?"":(selected.IsAtWar()?ModLoc.T("战时经济"):ModLoc.T("和平发展"))+ModLoc.T(" · 较上轮 ")+g.Growth.ToString("+0.0;-0.0;0.0",ModLoc.Culture)+"%";
    }
    void Locate()
    {
        Nation n=selected;if(n==null||n.destroyed)return;ClosePanel();
        if(Inputs.Instance!=null)Inputs.Instance.FocusNationCamera(n);
        if(Session.Instance!=null)Session.Instance.SetSelectedNation(n);
    }
    void ClosePanel()
    {
        if(inputOwner!=null)inputOwner.movementBlockers.Remove(this);
        if(live==this)live=null;
        gameObject.SetActive(false);Destroy(gameObject);
    }
    void OnDestroy(){if(inputOwner!=null)inputOwner.movementBlockers.Remove(this);if(live==this)live=null;}
}








