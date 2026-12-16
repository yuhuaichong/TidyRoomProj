// Arrow baseline, isolated behind production host adapters. See migration documentation.
namespace TidyCommercial {
using System.Collections.Generic;

/// <summary>
/// 逻辑关进度表。1～24 关进度加总为 1，25 关及以后不加进度、小关卡数为 1。
/// 方案甲：按逻辑关顺序连续占用玩法关卡序号。
/// </summary>
public static class ProgressGoalConfig
{
    public struct Goal
    {
        public int LogicalSn;
        public int ProgressUnits;
        public int SubCount;
    }

    public struct MapResult
    {
        public int LogicalSn;
        public int SubIndex;
        public int SubCount;
        public int ProgressUnits;
    }

    private static readonly List<Goal> Goals = Build();

    private static List<Goal> Build()
    {
        var list = new List<Goal>();
        void AddRange(int from, int to, int progressUnits, int subCount)
        {
            for (int sn = from; sn <= to; sn++)
            {
                list.Add(new Goal { LogicalSn = sn, ProgressUnits = progressUnits, SubCount = subCount });
            }
        }

        // 单位是 1/10000，1～24 关合计 10000
        AddRange(1, 8, 1000, 1);
        AddRange(9, 10, 500, 1);
        AddRange(11, 11, 300, 1);
        AddRange(12, 13, 200, 1);
        AddRange(14, 15, 100, 1);
        AddRange(16, 16, 50, 1);
        AddRange(17, 17, 20, 1);
        AddRange(18, 19, 10, 2);
        AddRange(20, 20, 5, 2);
        AddRange(21, 21, 2, 2);
        AddRange(22, 24, 1, 3);
        return list;
    }

    /// <summary>
    /// 逻辑关 1～logicalSn（含）的进度单位合计。25 关及以后为 100%。
    /// </summary>
    public static int CumulativeUnits(int logicalSn)
    {
        if (logicalSn < 1)
            return 0;
        int sum = 0;
        for (int i = 0; i < Goals.Count; i++)
        {
            if (Goals[i].LogicalSn <= logicalSn)
                sum += Goals[i].ProgressUnits;
        }
        if (sum > 10000)
            sum = 10000;
        if (logicalSn >= 25)
            return 10000;
        return sum;
    }

    public static MapResult Map(int gameplayLevel)
    {
        if (gameplayLevel < 1)
            gameplayLevel = 1;

        int cursor = 1;
        for (int g = 0; g < Goals.Count; g++)
        {
            Goal goal = Goals[g];
            int subCount = goal.SubCount < 1 ? 1 : goal.SubCount;
            for (int i = 0; i < subCount; i++)
            {
                if (cursor == gameplayLevel)
                {
                    return new MapResult
                    {
                        LogicalSn = goal.LogicalSn,
                        SubIndex = i,
                        SubCount = subCount,
                        ProgressUnits = goal.ProgressUnits
                    };
                }
                cursor++;
            }
        }

        int logical = 25 + (gameplayLevel - cursor);
        if (logical < 25)
            logical = 25;
        return new MapResult
        {
            LogicalSn = logical,
            SubIndex = 0,
            SubCount = 1,
            ProgressUnits = 0
        };
    }
}

}
