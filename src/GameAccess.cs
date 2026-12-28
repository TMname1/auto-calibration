using System;
using System.Globalization;
using System.Reflection;

namespace DeathCalibrationMod
{
    /// <summary>
    /// 通过反射读写游戏的输入偏移/校准值，避免对字段类型的硬编码依赖，
    /// 从而对游戏版本变化更鲁棒。
    ///
    /// r152 依据（反编译 Assembly-CSharp.dll 核实）：
    ///   - scrConductor.currentPreset ：静态字段，类型为结构体 CalibrationPreset（值类型，写入需整体回写）。
    ///   - CalibrationPreset.inputOffset ：int，单位毫秒。
    ///   - scrConductor.calibration_i ：静态只读属性，等于 currentPreset.inputOffset / 1000f（秒）。
    ///   - scrConductor.SaveCurrentPreset() ：把当前预设写回 userPresets 并持久化。
    /// </summary>
    public static class GameAccess
    {
        private static readonly FieldInfo CurrentPresetField =
            typeof(scrConductor).GetField(
                "currentPreset",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

        private static readonly PropertyInfo CalibrationProperty =
            typeof(scrConductor).GetProperty(
                "calibration_i",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

        private static readonly MethodInfo SaveCurrentPresetMethod =
            typeof(scrConductor).GetMethod(
                "SaveCurrentPreset",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

        public static double GetInputOffsetMs()
        {
            return GetCalibrationSeconds() * 1000.0;
        }

        public static double GetCalibrationSeconds()
        {
            try
            {
                object preset = CurrentPresetField?.GetValue(null);
                FieldInfo offsetField = GetInputOffsetField(preset);
                if (offsetField != null)
                {
                    object raw = offsetField.GetValue(preset);
                    if (raw != null)
                    {
                        // r152: inputOffset 为整数毫秒。
                        return Convert.ToDouble(raw, CultureInfo.InvariantCulture) / 1000.0;
                    }
                }

                if (CalibrationProperty != null)
                {
                    object value = CalibrationProperty.GetValue(null, null);
                    if (value != null)
                    {
                        return Convert.ToDouble(value, CultureInfo.InvariantCulture);
                    }
                }

                Main.Mod?.Logger.Log("GameAccess: 找不到 scrConductor.currentPreset.inputOffset 或 calibration_i。");
                return 0.0;
            }
            catch (Exception e)
            {
                Main.Mod?.Logger.Log("GameAccess: 读取输入偏移失败：" + e.Message);
                return 0.0;
            }
        }

        public static void SetInputOffsetMs(double ms)
        {
            try
            {
                object preset = CurrentPresetField?.GetValue(null);
                if (preset == null)
                {
                    Main.Mod?.Logger.Log("GameAccess: scrConductor.currentPreset 为空，无法写入输入偏移。");
                    return;
                }

                FieldInfo offsetField = GetInputOffsetField(preset);
                if (offsetField == null)
                {
                    Main.Mod?.Logger.Log("GameAccess: 当前预设上找不到 inputOffset 字段。");
                    return;
                }

                // r152: inputOffset 为整数毫秒；用 ChangeType 兼容旧版浮点类型。
                double roundedMs = Math.Round(ms, 0, MidpointRounding.AwayFromZero);
                object converted = Convert.ChangeType(roundedMs, offsetField.FieldType, CultureInfo.InvariantCulture);
                offsetField.SetValue(preset, converted);

                // r152: CalibrationPreset 是结构体，GetValue 得到的是装箱副本，
                // 必须整体写回静态字段 currentPreset，否则修改不会生效。
                CurrentPresetField.SetValue(null, preset);

                SaveCurrentPresetMethod?.Invoke(null, null);
                double readBackMs = GetCalibrationSeconds() * 1000.0;
                Main.Mod?.Logger.Log("GameAccess: 已写入 currentPreset.inputOffset = " + roundedMs + " ms（回读 " + Math.Round(readBackMs, 1) + " ms），并保存预设。");
            }
            catch (Exception e)
            {
                Main.Mod?.Logger.Log("GameAccess: 写入输入偏移失败：" + e.Message);
            }
        }

        private static FieldInfo GetInputOffsetField(object preset)
        {
            if (preset == null)
            {
                return null;
            }

            return preset.GetType().GetField(
                "inputOffset",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        }
    }
}
