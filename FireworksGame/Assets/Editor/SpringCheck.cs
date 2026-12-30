using UnityEditor;
using UnityEngine;
using System.IO;
using System.Linq;

namespace Fireworks.EditorTools
{
    public static class SpringCheck
    {
        const string Folder = "../Docs/SpringNight/0/";
        public static void Fixtures()
        {
            FestivalTuning.Load();
            Directory.CreateDirectory(Folder);
            foreach (int rank in new[]{1,5,10})
            {
                var s = new GameSim { Night=rank, NightsCleared=rank-1, FirstCompletionGranted=rank>1 };
                var e=s.Eco;
                e.TotalCheers=NightDefs.UnlockAt(rank)+360;
                e.NightCheers=360;
                e.Gold=rank*10000;
                if (rank==10)
                {
                    foreach(var d in UpgradeDefs.All) e.Levels[(int)d.Id]=d.Max;
                    e.Style=PathStyle.Gold;
                    e.Equip(UpgradeId.Bouquet);
                    e.SelectPattern(12);
                }
                else
                {
                    foreach(var d in UpgradeDefs.All)
                        if(e.IsOpen(d.Id) && e.CapOf(d.Id)>0) e.GrantFreeLevel(d.Id);
                }
                var data=FestivalSave.Capture(s);
                data.utc=0;
                File.WriteAllText(Folder+"save"+rank+".json",JsonUtility.ToJson(data,true));
            }
            VerifySaves();
            EditorApplication.Exit(0);
        }

        public static void VerifySaves()
        {
            foreach(var file in Directory.GetFiles(Folder,"save*.json"))
            {
                var data=JsonUtility.FromJson<FestivalSave>(File.ReadAllText(file));
                var sim=data.Restore();
                if(!sim.Eco.Levels.Take(data.levels.Length).SequenceEqual(data.levels) ||
                   sim.Night!=data.night || sim.Eco.Gold!=data.gold || sim.Eco.PinnedShow!=data.pinnedShow ||
                   sim.Eco.ChosenPattern!=data.pattern || sim.Eco.TotalCheers!=data.total)
                    throw new InvalidDataException(file);
            }
            Debug.Log("SPRING SAVES PASS");
        }
        public static void Build()
        {
            VerifySaves();
            if(!FwTests.RunAll()) { EditorApplication.Exit(1); return; }
            FwBalance.WriteBalance();
            if(File.ReadAllText("Logs/balance.txt").Contains("stopped at")) throw new InvalidDataException("Progress stalled");
            ProjectSetup.BuildWindows();
        }
    }
}
