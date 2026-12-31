using System;
using System.Collections.Generic;
using System.IO;

namespace Fireworks
{
    public enum StarGift { Cash,Seat,Launcher,Practice,Sketch,Partner,Third,Double,Busy,Key,Grown,Lights,Pier,Sign }

    public sealed partial class SpringState
    {
        public int festivals,spent,earned,starMask;
        public bool usedKey;
        public List<UpgradeId> medals=new List<UpgradeId>(),known=new List<UpgradeId>();
        public static readonly string[] Names={"남은 냥","깔아 둔 돗자리","첫 발사대","익숙한 손","지난 그림",
            "두 번째 주력","세 번째 병풍","둘 다 갖기","부지런한 손님","만능열쇠",
            "자란 아이들","강 건너 등불","두 번째 부두","별자리 이름"};
        public static readonly string[] Detail={"시작할 때 120냥","돗자리로 시작","자동 발사대 한 대","점화 한 단계","지난 꽃의 밑그림",
            "주력 하나 더 적용","병풍 한 자리 추가","갈림 한 쌍 동시 적용","손님 간격 10% 단축","축제마다 과제 하나 면제",
            "아이들이 자라요","강 건너 불빛 추가","부두 한 채 추가","하늘에 축제 이름"};
        public static readonly int[] Prices={2,2,3,2,2,3,4,3,2,5,2,2,2,2};
        public int Balance=>earned-spent;
        public int Slots=>Has(StarGift.Third)?3:2;
        public bool Has(StarGift gift)=>(starMask&(1<<(int)gift))!=0;
        public bool Unlock(int k)
        {
            if(festivals<1 || (uint)k>=Names.Length || Has((StarGift)k) || Balance<Prices[k])return false;
            spent+=Prices[k];starMask|=1<<k;return true;
        }
        public void Earn(int n)
        {
            earned=(int)Math.Min(int.MaxValue,(long)earned+Math.Max(0,n));
        }
        public void Medal(UpgradeId id)
        {
            if(medals.Contains(id))return;
            medals.Add(id);Earn(1);
        }
        public void Inherit(SpringState previous)
        {
            festivals=previous.festivals;spent=previous.spent;earned=previous.earned;starMask=previous.starMask;
            medals=new List<UpgradeId>(previous.medals);known=new List<UpgradeId>(previous.known);
        }
        void ValidateStars()
        {
            medals??=new List<UpgradeId>();known??=new List<UpgradeId>();
            int total=0;
            for(int i=0;i<Prices.Length;i++)if(Has((StarGift)i))total+=Prices[i];
            var seen=new HashSet<UpgradeId>();
            if((uint)starMask>=1<<14 || festivals<0 || spent!=total || earned<spent ||
                medals.Exists(i=>(uint)i>=UpgradeDefs.All.Length || UpgradeDefs.Get(i).Kind!=BudKind.과제 || !seen.Add(i)))
                throw new InvalidDataException("별가루 기록 오류");
            seen.Clear();
            if(known.Exists(i=>(uint)i>=UpgradeDefs.All.Length || !seen.Add(i)))throw new InvalidDataException("밑그림 기록 오류");
        }
    }
}