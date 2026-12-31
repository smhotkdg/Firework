using System;
using System.IO;
using System.Collections.Generic;

namespace Fireworks
{
    [Serializable]
    public sealed partial class SpringState
    {
        public int weather,starRank;
        public List<UpgradeId> choices = new List<UpgradeId>();
        public int[] progress = new int[UpgradeDefs.All.Length];
        public List<ShellType> palette = new List<ShellType>();

        public SpringState Copy() => new SpringState {
            medals=new List<UpgradeId>(medals),known=new List<UpgradeId>(known),
            starMask=starMask,earned=earned,spent=spent,festivals=festivals,usedKey=usedKey,
            limbs=new List<UpgradeId>(limbs),tickets=tickets,skyTone=skyTone,moonStyle=moonStyle,
            decor=new List<Ornament>(decor),stars=new List<Ornament>(stars),
            title=title,weather=weather,starRank=starRank, choices=new List<UpgradeId>(choices), progress=(int[])progress.Clone(), palette=new List<ShellType>(palette)
        };

        public static int Group(UpgradeId id)
        {
            switch(id)
            {
                case UpgradeId.Solo: case UpgradeId.Cycle: return 1;
                case UpgradeId.Ripple: case UpgradeId.High: return 2;
                case UpgradeId.Breeze: case UpgradeId.Still: return 3;
                case UpgradeId.Family: case UpgradeId.Couple: return 4;
                case UpgradeId.RoundSong: case UpgradeId.Unison: return 5;
                default: return 0;
            }
        }

        public void Validate(Economy e)
        {
            ValidateSky();ValidateStars();
            choices ??= new List<UpgradeId>();
            palette ??= new List<ShellType>();
            progress ??= Array.Empty<int>();
            var groups=new HashSet<int>();
            if((uint)weather>4 || starRank<0 || starRank>10 || progress.Length>UpgradeDefs.All.Length || Array.Exists(progress,p=>p<0) ||
                palette.Count>6 || new HashSet<ShellType>(palette).Count!=palette.Count ||
                palette.Exists(s=>(uint)s>5)) throw new InvalidDataException("봄밤 기록 오류");
            Array.Resize(ref progress,UpgradeDefs.All.Length);
            int screens=0;
            var seen=new HashSet<UpgradeId>();
            foreach(var id in choices)
            {
                if((uint)id>=UpgradeDefs.All.Length || e.Level(id)==0 || !seen.Add(id) ||
                   !UpgradeDefs.Get(id).Selectable || (Group(id)==0 ? ++screens>Slots : !groups.Add(Group(id))))
                    throw new InvalidDataException("갈림 또는 병풍 선택 오류");
            }
        }
    }

    public sealed partial class Economy
    {
        public SpringState Spring = new SpringState();
        public bool Enabled(UpgradeId id) => Level(id)>0 && (!UpgradeDefs.Get(id).Selectable || Spring.choices.Contains(id) || (Spring.Has(StarGift.Double) && SpringState.Group(id)==1));
        public int[] ActiveLevels()
        {
            var result=(int[])Levels.Clone();
            for(int i=(int)UpgradeId.Bouquet+1;i<result.Length;i++)
                if(result[i]>0 && !Enabled((UpgradeId)i))result[i]=0;
            return result;
        }
        bool Choose(UpgradeId id)
        {
            var list=Spring.choices;
            int group=SpringState.Group(id);
            if(group>0)list.RemoveAll(item=>SpringState.Group(item)==group);
            else if(list.Remove(id))return true;
            else if(list.FindAll(item=>SpringState.Group(item)==0).Count>=Spring.Slots)
                list.Remove(list.Find(item=>SpringState.Group(item)==0));
            list.Add(id);
            return true;
        }
        public int Required(UpgradeId id) => id==UpgradeId.Recall ? 5 : id==UpgradeId.Last ? 12 : id==UpgradeId.Milky ? 30 : id==UpgradeId.Orchestra ? 25 : id==UpgradeId.Friend ? 5 : id==UpgradeId.Parade ? 100 : id==UpgradeId.MySky ? 5 : id==UpgradeId.AllRopes ? 3 : id==UpgradeId.TitleArt ? 10 : id==UpgradeId.Team ? 5 : 0;
        public void Record(UpgradeId id,int value)
        {
            int i=(int)id;
            Spring.progress[i]=Math.Max(Spring.progress[i],Math.Min(value,Required(id)));
            if(Spring.progress[i]>=Required(id) && Required(id)>0 && IsOpen(id))Spring.Medal(id);
        }
        public static long Sum(long a,long b) => b>0 && a>long.MaxValue-b ? long.MaxValue : a+b;
    }
}
