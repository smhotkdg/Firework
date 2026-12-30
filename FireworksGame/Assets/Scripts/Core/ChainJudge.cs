using System;
using System.Collections.Generic;

namespace Fireworks
{
    /// <summary>연쇄 판정: 거리, 시간, 부모, 묶음 (§6.1). 카메라·품질과 무관.</summary>
    public sealed class ChainJudge
    {
        public sealed class Node
        {
            public int Id;
            public double U, V;
            public ShellType Shell;
            public long BloomTick;
            public long ExpireTick;   // 이 틱까지(포함) 연결 가능
            public int BundleId;
            public double ParentBonus;
        }

        public sealed class Bundle
        {
            public int Id;
            public int Count, ManualCount, Streak;
            public readonly List<ShellType> Colors=new List<ShellType>(6);
        }

        public struct Resolution
        {
            public Bundle Group;
            public Node Parent;       // null이면 새 묶음
            public int BundleId;
            public int N;             // 묶음 안 주꽃 총 개수
            public bool SameSpot;     // 같은 색 + 0.05 미만: 보너스 없음
            public double Distance;
        }

        readonly List<Node> active = new List<Node>();
        readonly Dictionary<int, Bundle> bundles = new Dictionary<int, Bundle>();
        int nextBundleId = 1;

        public IReadOnlyList<Node> Active => active;

        public static double Dist(double u1, double v1, double u2, double v2)
        {
            double du = (u1 - u2) * 1.6;
            double dv = v1 - v2;
            return Math.Sqrt(du * du + dv * dv);
        }

        /// <summary>tick 시점에 (u,v)에서 개화할 때 선택될 부모. 미리보기에도 사용한다.</summary>
        public Node FindParent(long tick, double u, double v, double connectDist, out double dist)
        {
            Node best = null;
            dist = 0;
            for (int i = 0; i < active.Count; i++)
            {
                var n = active[i];
                if (n.ExpireTick < tick || n.BloomTick > tick) continue;
                double d = Dist(u, v, n.U, n.V);
                if (d > connectDist + n.ParentBonus + 1e-9) continue;
                if (best == null
                    || n.BloomTick > best.BloomTick
                    || (n.BloomTick == best.BloomTick && (d < dist - 1e-12 || (Math.Abs(d - dist) <= 1e-12 && n.Id < best.Id))))
                {
                    best = n;
                    dist = d;
                }
            }
            return best;
        }

        public Resolution Resolve(int id, long tick, double u, double v, ShellType shell, double connectDist, int windowTicks, bool repeat=false)
        {
            var r = new Resolution();
            var parent = FindParent(tick, u, v, connectDist, out double d);
            r.Distance = d;
            if (!repeat && parent != null && parent.Shell == shell && d < Rules.SameSpotDistance)
            {
                parent = null;
                r.SameSpot = true;
            }

            Bundle b;
            if (parent == null)
            {
                b = new Bundle { Id = nextBundleId++, Count = 0 };
                bundles[b.Id] = b;
            }
            else
            {
                b = bundles[parent.BundleId];
            }
            b.Count++;

            r.Group = b;
            r.Parent = parent;
            r.BundleId = b.Id;
            r.N = b.Count;

            active.Add(new Node
            {
                Id = id, U = u, V = v, Shell = shell, BloomTick = tick,
                ExpireTick = tick + windowTicks, BundleId = b.Id,
                ParentBonus = ShellDefs.ParentConnectBonus(shell),
            });
            return r;
        }

        /// <summary>만료된 후보 정리. 부모 제한시간은 연결 후에도 갱신하지 않는다.</summary>
        public void Prune(long tick)
        {
            active.RemoveAll(n => n.ExpireTick < tick);
            if (bundles.Count > 256)
            {
                var live = new HashSet<int>();
                foreach (var n in active) live.Add(n.BundleId);
                var dead = new List<int>();
                foreach (var kv in bundles) if (!live.Contains(kv.Key)) dead.Add(kv.Key);
                foreach (var k in dead) bundles.Remove(k);
            }
        }

        public void Merge(double u,double v,double radius,bool path=false)
        {
            Bundle target=null;
            foreach(var n in active)
            {
                if(path ? Math.Abs(n.U-u)>radius : Dist(u,v,n.U,n.V)>radius)continue;
                var b=bundles[n.BundleId];
                if(target==null){target=b;continue;}
                if(target==b)continue;
                target.Count+=b.Count;
                target.ManualCount+=b.ManualCount;
                foreach(var c in b.Colors)if(!target.Colors.Contains(c))target.Colors.Add(c);
                foreach(var p in active)if(p.BundleId==b.Id)p.BundleId=target.Id;
            }
        }

        public bool Broken(Node node,long tick)
        {
            if(!bundles.TryGetValue(node.BundleId,out var b) || b.Count<5)return false;
            foreach(var n in active)if(n.BundleId==node.BundleId && n.ExpireTick>=tick)return false;
            return true;
        }

        public void Clear()
        {
            active.Clear();
            bundles.Clear();
        }
    }
}
