
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.IO;
using System.IO.Compression;

public static class Economy
{
    public struct Report
    {
        public double Agriculture {get;set;} public double Industry {get;set;} public double Services {get;set;}
        public long People {get;set;} public double WeightedDevelopment {get;set;} public double WeightedDamage {get;set;}
        public double Growth {get;set;}
        public double Total {get{return Agriculture+Industry+Services;}}
        public double PerCapita {get{return People>0?Total/People:0;}}
        public double Development {get{return People>0?WeightedDevelopment/People:1;}}
        public double Damage {get{return People>0?WeightedDamage/People:0;}}
        public void Add(Report r){Agriculture+=r.Agriculture;Industry+=r.Industry;Services+=r.Services;People+=r.People;WeightedDevelopment+=r.WeightedDevelopment;WeightedDamage+=r.WeightedDamage;}
    }
    sealed class Census { public Report value; public bool hasValue; public bool war; public bool dirty=true; public double previous; public bool hasPrevious; public double growth; }
    static ConditionalWeakTable<Nation,Census> nations=new ConditionalWeakTable<Nation,Census>();
    static SimpleGrid<LandTile> grid;
    static float[] development,damage;
    static double Clamp(double v,double lo,double hi){return double.IsNaN(v)||double.IsInfinity(v)?lo:Math.Max(lo,Math.Min(hi,v));}
    public static double AdvanceDevelopment(double level,double years,double urban,bool war,bool occupied,bool poor)
    {
        level=Clamp(level,.35,3.5);years=Clamp(years,0,100);urban=Clamp(urban,0,1);
        double growth=.012 + .018*urban - (poor?.006:0) - (war?.024:0) - (occupied?.025:0);
        return Clamp(level*Math.Exp(growth*years),.35,3.5);
    }
    public static double RecoverDamage(double harm,double years,bool war,bool occupied)
    {
        return Clamp(harm,0,.8)*Math.Exp(-(!war&&!occupied?.20:occupied?.015:.035)*Clamp(years,0,100));
    }
    public static Report Model(Terrain terrain,int people,bool city,double proximity,double capital,double harm,bool war,bool occupied)
    {
        var r=new Report();if(people<=0)return r;double agricultural=0,resource=0;
        switch(terrain){
            case Terrain.Grassland:agricultural=620;resource=40;break;
            case Terrain.Land:agricultural=510;resource=55;break;
            case Terrain.Forest:agricultural=300;resource=105;break;
            case Terrain.Hill:agricultural=210;resource=160;break;
            case Terrain.Desert:agricultural=75;resource=80;break;
            case Terrain.Tundra:agricultural=60;resource=65;break;
            default:return r;
        }
        proximity=city?1:Clamp(proximity,0,1);capital=Clamp(capital,.35,3.5);harm=Clamp(harm,0,.8);
        double factor=capital*(1-harm)*(war?.86:1)*(occupied?.76:1);
        r.People=people;r.WeightedDevelopment=capital*people;r.WeightedDamage=harm*people;
        r.Agriculture=people*agricultural*(city?.20:1)*factor;
        r.Industry=people*(city?1050+resource:90+resource+260*proximity)*factor;
        r.Services=people*(city?1550:100+350*proximity)*factor;
        return r;
    }
    static double Proximity(LandTile t)
    {
        if(t.city!=null)return 1;
        if(t.nearestCity==null||t.nearestCity.owner!=t.owner||t.distanceToNearestCity<0)return 0;
        return Math.Max(0,1-t.distanceToNearestCity/12.0);
    }
    public static void Load(SimpleGrid<LandTile> current,string encoded)
    {
        grid=current;development=null;damage=null;nations=new ConditionalWeakTable<Nation,Census>();
        if(current==null||current.width<=0||current.height<=0||(long)current.width*current.height>16000000)return;
        int count=current.width*current.height;development=new float[count];damage=new float[count];
        Decode(encoded,development,damage);
    }
    public static string Encode(float[] dev,float[] scars)
    {
        if(dev==null||scars==null||dev.Length!=scars.Length)return null;
        var bytes=new byte[checked(dev.Length*8)];
        Buffer.BlockCopy(dev,0,bytes,0,dev.Length*4);Buffer.BlockCopy(scars,0,bytes,dev.Length*4,dev.Length*4);
        using(var stream=new MemoryStream()){
            using(var zip=new DeflateStream(stream,CompressionMode.Compress,true))zip.Write(bytes,0,bytes.Length);
            return Convert.ToBase64String(stream.ToArray());
        }
    }
    public static bool Decode(string encoded,float[] dev,float[] scars)
    {
        if(string.IsNullOrEmpty(encoded)||dev==null||scars==null||dev.Length!=scars.Length)return false;
        try{
            var bytes=new byte[checked(dev.Length*8)];
            using(var stream=new MemoryStream(Convert.FromBase64String(encoded)))
            using(var zip=new DeflateStream(stream,CompressionMode.Decompress)){
                int read=0;while(read<bytes.Length){int n=zip.Read(bytes,read,bytes.Length-read);if(n==0)return false;read+=n;}
                if(zip.ReadByte()!=-1)return false;
            }
            Buffer.BlockCopy(bytes,0,dev,0,dev.Length*4);Buffer.BlockCopy(bytes,dev.Length*4,scars,0,dev.Length*4);
            for(int i=0;i<dev.Length;i++){if(float.IsNaN(dev[i])||float.IsInfinity(dev[i])||dev[i]<0||dev[i]>3.5f)dev[i]=0;if(dev[i]>0&&dev[i]<.35f)dev[i]=.35f;scars[i]=(float)Clamp(scars[i],0,.8);}
            return true;
        }catch(FormatException){}catch(InvalidDataException){}catch(IOException){}catch(OverflowException){}
        return false;
    }
    public static string Save(){return grid==Map.grid?Encode(development,damage):null;}
    static void Ensure(){if(grid!=Map.grid)Load(Map.grid,null);}
    static int Index(LandTile t){if(t==null||development==null||grid==null||t.x<0||t.y<0||t.x>=grid.width||t.y>=grid.height)return -1;return t.y*grid.width+t.x;}
    static double Level(int index,double urban){return index>=0&&development[index]>0?development[index]:1+.15*urban;}
    public static Report Tile(LandTile t,int people,double years,bool war,bool poor)
    {
        if(t==null||people<=0)return new Report();Ensure();double urban=Proximity(t);int i=Index(t);
        bool occupied=t.rightfulOwner!=null&&t.rightfulOwner!=t.owner;
        double level=Level(i,urban),harm=i>=0?damage[i]:0;
        if(i>=0&&years>0){level=AdvanceDevelopment(level,years,urban,war,occupied,poor);harm=RecoverDamage(harm,years,war,occupied);development[i]=(float)level;damage[i]=(float)harm;}
        return Model(t.type,people,t.city!=null,urban,level,harm,war,occupied);
    }
    public static void MarkDamage(LandTile t)
    {
        if(t==null||!t.isLand)return;Ensure();int i=Index(t);if(i<0)return;
        if(development[i]==0)development[i]=(float)Level(i,Proximity(t));
        damage[i]=(float)Math.Min(.8,damage[i]+(t.city!=null?.012:.006));
        Invalidate(t.owner);
    }
    public static void Invalidate(Nation n){if(n==null)return;Census s;if(nations.TryGetValue(n,out s))s.dirty=true;}
    public static void Commit(Nation n,Report current,double years)
    {
        if(n==null)return;var s=nations.GetOrCreateValue(n);
        if(years>0&&s.hasPrevious&&s.previous>0)s.growth=100*(current.Total/s.previous-1);
        if(!s.hasPrevious||years>0){s.previous=current.Total;s.hasPrevious=true;}
        current.Growth=s.growth;s.value=current;s.hasValue=true;s.war=n.IsAtWar();s.dirty=false;
    }
    public static Report Get(Nation n)
    {
        if(n==null||n.destroyed)return new Report();Ensure();var s=nations.GetOrCreateValue(n);
        bool war=n.IsAtWar(); if(s.hasValue&&!s.dirty&&s.war==war)return s.value;
        var r=new Report();
        if(n.tiles!=null)foreach(var t in n.tiles)if(t!=null&&t.owner==n)r.Add(Tile(t,Population.Residents(t),0,war,false));
        r.Growth=s.growth;s.value=r;s.hasValue=true;s.war=war;s.dirty=false;if(!s.hasPrevious){s.previous=r.Total;s.hasPrevious=true;}
        return r;
    }
    public static int TaxFromGdp(double gdp){if(gdp<=0||double.IsNaN(gdp))return 0;return (int)Math.Min(100000,Math.Ceiling(5.0*Math.Pow(gdp/30000000.0,.34)));}
    public static int Tax(Nation n){return TaxFromGdp(Get(n).Total);}
    public static bool IsDomestic(BonusHit b){return b.bonus is Bonus_Land||b.bonus is Bonus_Cores;}
    public static int StripDomestic(int value,Nation n,bool positiveOnly)
    {
        if(n!=null&&n.staticBonuses!=null)foreach(var b in n.staticBonuses)if(IsDomestic(b)&&(!positiveOnly||b.points>0))value-=b.points;
        return value;
    }
    public static int LandTax(Nation n,out int level){level=0;return Tax(n);}
    public static int NetCosts(Nation n){return Campaign.NetIncome(n)-Tax(n);}
    public static void TaxTooltip(TooltipTrigger tip,BonusHit hit)
    {
        if(tip==null||!(hit.bonus is Bonus_Land))return;
        tip.content_key="";tip.content="GDP 税收 / GDP Tax\n各国年度经济产值折算为每轮财政金币；农业、工业和服务业共同影响税收。";
    }
    public static List<Nation> Sort(List<Nation> source,int mode)
    {
        var list=new List<Nation>();if(source!=null)list.AddRange(source);if(mode==0)return list;
        list.Sort((a,b)=>{var x=Get(a);var y=Get(b);int c=(mode==1?y.Total:y.PerCapita).CompareTo(mode==1?x.Total:x.PerCapita);return c!=0?c:a.id.CompareTo(b.id);});return list;
    }
    public static string Compact(double value)
    {
        if(value>=1e12)return (value/1e12).ToString("0.00")+" 万亿";
        if(value>=1e8)return (value/1e8).ToString("0.00")+" 亿";
        if(value>=1e4)return (value/1e4).ToString("0.0")+" 万";
        return value.ToString("N0");
    }
}



