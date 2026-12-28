using System;
using HarmonyLib;

namespace DeathCalibrationMod
{
    /// <summary>
    /// Harmony 补丁：
    ///   1) scrMisc.GetHitMargin  —— 每次按键判定时反算出时机误差（毫秒）。
    ///   2) scrMarginTracker.MarkDeath —— 死亡时生成校准建议。
    ///   3) scrController.Start —— 关卡开始/重置时清空旧状态。
    /// </summary>
    public static class Patches
    {
        [HarmonyPatch(
            typeof(scrMisc),
            "GetHitMarginInDeg",
            new Type[] { typeof(Difficulty), typeof(float), typeof(float), typeof(bool), typeof(float), typeof(float), typeof(double) })]
        private static class GetHitMarginInDegPatch
        {
            private static void Postfix(
                float hitAngle,
                float refAngle,
                bool clockwise,
                float floorBpm,
                float conductorPitch,
                HitMargin __result)
            {
                try
                {
                    // 角度差（弧度），负值 = 太早，正值 = 太慢。
                    float angleDiff = (hitAngle - refAngle) * (clockwise ? 1f : -1f);

                    double effectiveBpm = (double)floorBpm * (double)conductorPitch;
                    if (Math.Abs(effectiveBpm) < 0.0001)
                    {
                        return;
                    }

                    // 误差(ms) = 角度差(弧度) * 60000 / (π * 有效BPM)
                    double errorMs = (double)angleDiff * 60000.0 / (Math.PI * effectiveBpm);

                    TimingTracker.RecordHit(errorMs, __result);
                }
                catch (Exception e)
                {
                    Main.Mod?.Logger.Log("GetHitMarginInDeg 后置补丁异常：" + e.Message);
                }
            }
        }

        [HarmonyPatch(
            typeof(scrMisc),
            "GetHitMarginInSec",
            new Type[] { typeof(Difficulty), typeof(double), typeof(float), typeof(float), typeof(double) })]
        private static class GetHitMarginInSecPatch
        {
            private static void Postfix(
                double timeDiff,
                HitMargin __result)
            {
                try
                {
                    // 异步输入路径：timeDiff 单位为秒，负值 = 太早，正值 = 太慢。
                    TimingTracker.RecordHit(timeDiff * 1000.0, __result);
                }
                catch (Exception e)
                {
                    Main.Mod?.Logger.Log("GetHitMarginInSec 后置补丁异常：" + e.Message);
                }
            }
        }

        [HarmonyPatch(typeof(scrMarginTracker), "MarkDeath", new Type[] { typeof(int) })]
        private static class MarkDeathPatch
        {
            private static void Postfix()
            {
                try
                {
                    TimingTracker.OnDeath();
                }
                catch (Exception e)
                {
                    Main.Mod?.Logger.Log("MarkDeath 后置补丁异常：" + e.Message);
                }
            }
        }

        [HarmonyPatch(typeof(scrController), "Start")]
        private static class ControllerStartPatch
        {
            private static void Postfix()
            {
                TimingTracker.Reset();
            }
        }
    }
}
