
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

public static class Geography
{
    const int MaxTile=180000; // stays below the original save's per-tile validation bound
    static SimpleGrid<LandTile> grid;
    static int[] baseline;
    static bool premade;
    public static string Source {get;private set;}="通用地理密度";
    public static int MappedCountries {get;private set;}
    public static void NoteScenario(DataCollection c){premade=c!=null&&c.dataSource==DataSource.Premade;}
    static int Index(LandTile t){if(t==null||baseline==null||grid==null||t.x<0||t.y<0||t.x>=grid.width||t.y>=grid.height)return -1;return t.y*grid.width+t.x;}
    public static int GetBaseline(LandTile t){if(grid!=Map.grid)return -1;int i=Index(t);return i<0?-1:baseline[i];}
    public static double Weight(int legacy,bool city,int distance)
    {
        if(legacy<=0)return 0;if(city)return legacy;
        double d=distance<0?40:Math.Min(60,distance);
        return legacy*(.025+.975*Math.Exp(-d/5.0));
    }
    public static int[] Apportion(double[] weights,long total)
    {
        var result=new int[weights.Length];if(total<=0||weights.Length==0)return result;
        double sum=0;foreach(var x in weights)sum+=Math.Max(0,x);if(sum<=0)return result;
        double cum=0;long given=0;
        for(int i=0;i<weights.Length;i++){
            cum+=Math.Max(0,weights[i]);long want=i==weights.Length-1?total:(long)Math.Round(total*cum/sum);
            result[i]=(int)Math.Max(0,Math.Min(int.MaxValue,want-given));given+=result[i];
        }return result;
    }
    public static int[] AllocateCapped(double[] weights,long requested,int cap)
    {
        var result=new int[weights.Length];var available=(double[])weights.Clone();long left=Math.Min(requested,(long)cap*weights.Length);
        for(int iteration=0;iteration<weights.Length+1&&left>0;iteration++){
            var proposal=Apportion(available,left);bool over=false;
            for(int i=0;i<proposal.Length;i++)if(available[i]>0&&proposal[i]>cap){result[i]=cap;left-=cap;available[i]=0;over=true;}
            if(over)continue;
            for(int i=0;i<result.Length;i++)if(available[i]>0)result[i]=proposal[i];break;
        }
        return result;
    }
    static int Dist(LandTile t){return t.city!=null?0:t.nearestCity==null||t.distanceToNearestCity<0?40:t.distanceToNearestCity;}
    static bool Coast(LandTile t){return Water(t.pleft)||Water(t.pright)||Water(t.pup)||Water(t.pdown);}
    static bool Water(LandTile t){return t!=null&&!t.isLand&&!t.isOwnable;}
    static double TileWeight(LandTile t){return Weight(Population.LegacyBaseline(t),t.city!=null,Dist(t))*(Coast(t)?1.18:1);}
    sealed class Group {
        public readonly List<LandTile> tiles=new List<LandTile>();
        public long oldPeople; public double weight,real; public GeoData.Seed seed; public bool edge;
    }
    public static void Initialize(SimpleGrid<LandTile> current,GameData data,Demography.Snapshot state)
    {
        grid=current;baseline=null;Source="通用地理密度";MappedCountries=0;
        bool usePremade=premade;premade=false;
        if(grid==null||grid.width<=0||grid.height<=0||(long)grid.width*grid.height>16000000)return;
        int count=grid.width*grid.height;
        if(state!=null&&!string.IsNullOrEmpty(state.geoBaseline)){
            var recovered=new int[count];if(Decode(state.geoBaseline,recovered)){baseline=recovered;Source=string.IsNullOrEmpty(state.geoSource)?"存档地理密度":state.geoSource;MappedCountries=state.geoMapped;return;}
        }
        if(state!=null&&!string.IsNullOrEmpty(state.population)){Source="旧存档人口（保留）";return;}
        var cells=grid.GetMatrix();if(cells==null)return;baseline=new int[count];
        GeoData.Scenario modern=usePremade&&data!=null&&data.startingYear==2026&&data.currentGameTime<=.01f&&data.nations!=null?GeoData.Find(grid.width,grid.height,data.nations.Count):null;
        bool regional=modern!=null&&modern.Region;
        if(modern!=null)Source=modern.Name.StartsWith("US")?"美国真实人口比例 2025":regional?"UN人口比例・区域估计":"UN 2026人口比例";
        var groups=new Dictionary<int,Group>();
        foreach(var t in cells){
            if(t==null)continue;int i=Index(t);if(i<0)continue;int old=Population.LegacyBaseline(t);if(old==0)continue;
            double wt=TileWeight(t);baseline[i]=(int)Math.Max(1,Math.Round(wt));
            Nation n=t.owner;if(n==null||n.id<=0)continue;Group g;
            if(!groups.TryGetValue(n.id,out g)){g=new Group();groups.Add(n.id,g);}
            g.tiles.Add(t);g.oldPeople+=old;g.weight+=wt;
            if(t.x==0||t.y==0||t.x==grid.width-1||t.y==grid.height-1)g.edge=true;
        }
        double mappedReal=0,mappedOld=0,allWeight=0,allOld=0;
        foreach(var pair in groups){var g=pair.Value;allWeight+=g.weight;allOld+=g.oldPeople;
            if(modern!=null&&modern.Seeds.TryGetValue(pair.Key,out g.seed)){g.real=g.seed.People*(regional&&g.edge?g.seed.Partial:1);mappedReal+=g.real;mappedOld+=g.oldPeople;}
        }
        double realScale=mappedReal>0?mappedOld/mappedReal:1, genericScale=allWeight>0?allOld/allWeight:1;
        foreach(var pair in groups){
            var g=pair.Value;
            if(g.seed==null){Allocate(g.tiles,(long)Math.Round(g.weight*genericScale));continue;}
            long pop=Math.Min((long)MaxTile*g.tiles.Count,(long)Math.Round(g.real*realScale));
            var urban=new List<LandTile>();var rural=new List<LandTile>();
            foreach(var t in g.tiles)if(t.city!=null||Dist(t)<=2)urban.Add(t);else rural.Add(t);
            long desired=(long)Math.Round(pop*g.seed.Urban);
            long urbanTarget=Math.Max(pop-(long)MaxTile*rural.Count,Math.Min((long)MaxTile*urban.Count,desired));urbanTarget=Math.Max(0,Math.Min(pop,urbanTarget));
            Allocate(urban,urbanTarget);Allocate(rural,pop-urbanTarget);MappedCountries++;
        }
    }
    static void Allocate(List<LandTile> tiles,long pop)
    {
        if(tiles.Count==0)return;double[] weights=new double[tiles.Count];
        for(int i=0;i<tiles.Count;i++)weights[i]=Math.Max(.001,TileWeight(tiles[i]));
        var dist=AllocateCapped(weights,pop,MaxTile);for(int i=0;i<tiles.Count;i++)baseline[Index(tiles[i])]=dist[i];
    }
    public static void TerrainChanged(LandTile tile){int i=Index(tile);if(i<0)return;if(Population.LegacyBaseline(tile)<=0)baseline[i]=0;else if(baseline[i]<=0)baseline[i]=(int)Math.Max(1,Math.Round(TileWeight(tile)));}
    public static string Save(){return grid==Map.grid&&baseline!=null?Encode(baseline):null;}
    static string Encode(int[] src)
    {
        var bytes=new byte[src.Length*4];Buffer.BlockCopy(src,0,bytes,0,bytes.Length);
        using(var s=new MemoryStream()){using(var z=new DeflateStream(s,CompressionMode.Compress,true))z.Write(bytes,0,bytes.Length);return Convert.ToBase64String(s.ToArray());}
    }
    static bool Decode(string encoded,int[] result)
    {
        try{
            var bytes=new byte[result.Length*4];using(var s=new MemoryStream(Convert.FromBase64String(encoded)))using(var z=new DeflateStream(s,CompressionMode.Decompress)){
                int r=0;while(r<bytes.Length){int n=z.Read(bytes,r,bytes.Length-r);if(n==0)return false;r+=n;}if(z.ReadByte()!=-1)return false;
            }
            Buffer.BlockCopy(bytes,0,result,0,bytes.Length);for(int i=0;i<result.Length;i++)if(result[i]<0||result[i]>MaxTile)return false;return true;
        }catch(FormatException){}catch(InvalidDataException){}catch(IOException){}return false;
    }
}

