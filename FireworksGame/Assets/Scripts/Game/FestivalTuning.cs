using System;
using UnityEngine;

namespace Fireworks
{
    // Optional overrides for content updates. Zero means keep the code default.
    [Serializable]
    public sealed class FestivalTuning
    {
        [Serializable]
        public sealed class Node
        {
            public string id;
            public int price, applause;
            public double rate;
            public bool move;
            public float x, y;
        }

        public int version;
        public Node[] nodes;
        public long[] nightTargets;

        public static void Load()
        {
            var file = Resources.Load<TextAsset>("FestivalTuning");
            if (file == null) return;
            try
            {
                var data = JsonUtility.FromJson<FestivalTuning>(file.text);
                if (!data.Valid()) throw new ArgumentException("Invalid tuning");
                if (data.nightTargets != null && data.nightTargets.Length > 0)
                    Array.Copy(data.nightTargets, 0, NightDefs.Target, 1, data.nightTargets.Length);
                foreach (var node in data.nodes)
                {
                    var d = UpgradeDefs.Get((UpgradeId)Enum.Parse(typeof(UpgradeId), node.id));
                    if (node.price > 0) d.First = node.price;
                    if (node.rate >= 1) d.Rate = node.rate;
                    if (node.applause > 0) d.Applause = node.applause;
                    if (node.move) { d.X = node.x; d.Y = node.y; }
                }
            }
            catch (Exception e) { Debug.LogWarning("FestivalTuning: " + e.Message); }
        }

        public bool Valid()
        {
            if (version != 1 || nodes == null) return false;
            if (nightTargets != null && nightTargets.Length > 0)
            {
                if (nightTargets.Length != NightDefs.Target.Length - 1) return false;
                foreach (long target in nightTargets) if (target <= 0) return false;
            }
            foreach (var n in nodes)
            {
                if (n == null || !Enum.TryParse(n.id, out UpgradeId id) || !Enum.IsDefined(typeof(UpgradeId), id)
                    || n.price < 0 || n.applause < 0 || (n.rate != 0 && n.rate < 1)) return false;
                var d = UpgradeDefs.Get(id);
                if (Math.Max(n.price, d.First) * Math.Pow(n.rate == 0 ? d.Rate : n.rate, d.Max) >= long.MaxValue)
                    return false;
            }
            return true;
        }
    }
}
