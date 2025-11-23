using System;

namespace RainclassAvalonia.Core.Utilities;

/// <summary>
/// 答题延迟计算器，基于泊松分布
/// </summary>
public static class AnswerDelayCalculator
{
    private static readonly Random Random = new();

    /// <summary>
    /// 计算答题等待时间
    /// </summary>
    /// <param name="limit">题目限时（秒），-1表示不限时</param>
    /// <param name="type">延迟类型：1=中庸, 2=激进, 3=保守, 4=自定义</param>
    /// <param name="customPercent">自定义百分比（当type=4时使用）</param>
    /// <returns>等待时间（秒）</returns>
    public static int CalculateWaitTime(int limit, int type, int customPercent = 50)
    {
        if (limit == -1)
        {
            limit = 60;
        }

        double waitTime;
        double percent = type switch
        {
            1 => 65, // 中庸
            2 => 35, // 激进
            3 => 85, // 保守
            4 => customPercent, // 自定义
            _ => 65
        };

        double lambda = CalculateLambda(limit, percent);

        if (type == 3) // 保守模式特殊处理
        {
            waitTime = limit * 0.2 + RandPoisson(lambda) * 0.8;
        }
        else
        {
            waitTime = RandPoisson(lambda);
        }

        // 如果等待时间超过限制，使用随机值
        if (waitTime > limit)
        {
            waitTime = Random.Next((int)(limit * 0.25), (int)(limit * 0.75));
        }

        return (int)waitTime;
    }

    /// <summary>
    /// 计算 Lambda 参数（泊松分布参数）
    /// </summary>
    private static double CalculateLambda(int limit, double percent)
    {
        if (limit == -1)
        {
            return Random.Next(5, 25);
        }
        else
        {
            return limit * percent * 0.9 / 150;
        }
    }

    /// <summary>
    /// 泊松分布随机数生成
    /// </summary>
    private static double RandPoisson(double lambda)
    {
        double baseValue = Math.Exp(-lambda);
        double sum = 1;
        int answerTime = 0;

        while (sum > baseValue)
        {
            sum *= Random.NextDouble();
            answerTime++;
        }

        return Math.Min(answerTime, lambda * 1.4);
    }
}
