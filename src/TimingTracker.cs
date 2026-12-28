using System;
using UnityEngine;

namespace DeathCalibrationMod
{
    /// <summary>
    /// 记录“最后一次按键”的时机误差，并在死亡时生成校准建议。
    /// </summary>
    public static class TimingTracker
    {
        public class HitInfo
        {
            public double ErrorMs;
            public HitMargin Margin;
            public string KeyName = "";
            public float Time;
        }

        public class Suggestion
        {
            public double LastErrorMs;
            public double CurrentOffsetMs;
            public double SuggestedOffsetMs;
            public string LastKey = "";
        }

        public static HitInfo LastHit;
        public static string LastKeyName = "";
        public static Suggestion Pending;

        private const float StaleAfterSeconds = 15f;

        public static void RecordKey(string keyName)
        {
            if (!string.IsNullOrEmpty(keyName))
            {
                LastKeyName = keyName;
            }
        }

        public static void RecordHit(double errorMs, HitMargin margin)
        {
            LastHit = new HitInfo
            {
                ErrorMs = errorMs,
                Margin = margin,
                KeyName = LastKeyName,
                Time = Time.realtimeSinceStartup
            };
        }

        public static void OnDeath()
        {
            if (LastHit == null)
            {
                return;
            }

            // 防止跨关卡残留的旧数据被误用。
            if (Time.realtimeSinceStartup - LastHit.Time > StaleAfterSeconds)
            {
                return;
            }

            double currentOffsetMs = GameAccess.GetInputOffsetMs();
            double errorMs = LastHit.ErrorMs;

            // 误差为负 = 太早，需要增大输入延迟；误差为正 = 太慢，需要减小输入延迟。
            double correction = -errorMs;
            if (Main.Settings.InvertDirection)
            {
                correction = -correction;
            }

            double suggestedMs = Math.Round(currentOffsetMs + correction, 0);
            double roundedErrorMs = Math.Round(errorMs, 0);

            if (Math.Abs(roundedErrorMs) < Main.Settings.MinimumErrorMs)
            {
                return;
            }

            Pending = new Suggestion
            {
                LastErrorMs = roundedErrorMs,
                CurrentOffsetMs = Math.Round(currentOffsetMs, 0),
                SuggestedOffsetMs = suggestedMs,
                LastKey = LastHit.KeyName
            };

            Main.Mod?.Logger.Log(
                $"死亡。最后按键误差 {roundedErrorMs} ms，当前输入延迟 {currentOffsetMs:0} ms，建议调整为 {suggestedMs} ms。");
        }

        public static void Confirm()
        {
            if (Pending == null)
            {
                return;
            }

            GameAccess.SetInputOffsetMs(Pending.SuggestedOffsetMs);
            Pending = null;
        }

        public static void Cancel()
        {
            Pending = null;
        }

        public static void Reset()
        {
            LastHit = null;
            Pending = null;
        }
    }
}
