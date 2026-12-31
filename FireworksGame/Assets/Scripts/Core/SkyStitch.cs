using System;
using System.Collections.Generic;

namespace Fireworks
{
    [Serializable]
    public struct Ornament
    {
        public UpgradeId id;
        public double x,y;
        public bool Valid => x>=0 && x<=1 && y>=0 && y<=1;
        public Ornament(UpgradeId kind,double u,double v){id=kind;x=Math.Clamp(u,0,1);y=Math.Clamp(v,0,1);}
        public bool Close(PendingShot s,double radius=.18)=>ChainJudge.Dist(x,y,s.U,s.V)<radius;
    }
    public sealed partial class SpringState
    {
        public List<UpgradeId> limbs=new List<UpgradeId>();
        public List<Ornament> decor=new List<Ornament>(), stars=new List<Ornament>();
        public string title="봄밤";
        public void Rename(string name)
        {
            title="";
            if(name!=null)foreach(var c in name)
                if(c>='가' && c<='힣' && title.Length<6)title+=c;
            if(title.Length==0)title="봄밤";
        }
        public int tickets,skyTone,moonStyle;
        public void Carry(SpringState other)
        {
            decor=new List<Ornament>(other.decor);
            stars=new List<Ornament>(other.stars);
            title=other.title;skyTone=other.skyTone;moonStyle=other.moonStyle;
        }
        public void Star(double u,double v)
        {
            if(stars.Count==30)stars.RemoveAt(0);
            stars.Add(new Ornament(UpgradeId.Seed,u,v));
        }
        public bool Put(UpgradeId id,double u,double v)
        {
            if(id==UpgradeId.Seed){Star(u,v);return true;}
            if(id<UpgradeId.MoonPin||id>UpgradeId.Crane)return false;
            decor.RemoveAll(o=>o.id==id);
            if(decor.Count>=5)return false;
            decor.Add(new Ornament(id,u,v));
            return true;
        }
        public static readonly UpgradeId[] Roots={UpgradeId.Sparkler,UpgradeId.Rope,UpgradeId.TwoTone,UpgradeId.Whistle,UpgradeId.SmokeInk,UpgradeId.PetalRain,UpgradeId.Sketch,UpgradeId.Rival};
        public bool Visible(UpgradeId id)
        {
            if(id==UpgradeId.LineArt)return limbs.Contains(UpgradeId.Sparkler);
            if(id==UpgradeId.SkyRope)return limbs.Contains(UpgradeId.Rope);
            foreach(var root in Roots)if(id>=root && id<root+6)return limbs.Contains(root);
            return true;
        }
        public List<UpgradeId> Cards(Economy e)
        {
            var options=new List<UpgradeId>();
            foreach(var root in Roots)
            {
                var d=UpgradeDefs.Get(root);
                if(limbs.Contains(root))continue;
                if(root==UpgradeId.Sparkler || root==UpgradeId.Rope || e.IsOpen(d.Parents[0]) || e.Level(d.Parents[0])>0)
                    options.Add(root);
            }
            int start=limbs.Count==0 ? 2:0;
            for(int k=start;k<options.Count-1;k++)
            {
                int j=k+(int)((e.TotalCheers/97+e.Night*17+k*11)%(options.Count-k));
                (options[k],options[j])=(options[j],options[k]);
            }
            if(options.Count>3)options.RemoveRange(3,options.Count-3);
            return options;
        }
        public bool Pick(Economy e,UpgradeId id)
        {
            if(tickets<=0 || limbs.Count>=3 || !Cards(e).Contains(id))return false;
            limbs.Add(id);tickets--;
            return true;
        }
        void ValidateSky()
        {
            Rename(title);
            limbs??=new List<UpgradeId>();stars??=new List<Ornament>();decor??=new List<Ornament>();
            var seen=new HashSet<UpgradeId>();
            if(limbs.Count+tickets>3 || tickets<0 || limbs.Exists(i=>Array.IndexOf(Roots,i)<0 || !seen.Add(i)) ||
               stars.Count>30 || stars.Exists(o=>!o.Valid || o.id!=UpgradeId.Seed) ||
               decor.Count>5 || decor.Exists(o=>!o.Valid || o.id<UpgradeId.MoonPin || o.id>UpgradeId.Crane || !seen.Add(o.id)) ||
               (uint)skyTone>2 || (uint)moonStyle>2)
                throw new System.IO.InvalidDataException("하늘 장식 또는 가지 기록 오류");
        }
    }
}
