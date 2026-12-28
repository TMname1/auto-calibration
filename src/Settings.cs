using UnityModManagerNet;
using UnityEngine;

namespace DeathCalibrationMod
{
    /// <summary>
    /// Mod 设置（在 UMM 面板 Ctrl+F10 中显示）。
    /// </summary>
    public class Settings : UnityModManager.ModSettings
    {
        /// <summary>总开关。</summary>
        public bool Enabled = true;

        /// <summary>反向校正方向：默认 false，表示“按早了则增大输入延迟”。若实测方向相反，勾选此项。</summary>
        public bool InvertDirection = false;

        /// <summary>误差小于该毫秒数时不弹窗（避免完美命中时也骚扰）。</summary>
        public float MinimumErrorMs = 0f;

        public void OnGUI(UnityModManager.ModEntry modEntry)
        {
            GUILayout.Label("死亡后输入延迟校准建议（Death Calibration）");

            Enabled = GUILayout.Toggle(Enabled, "启用本 Mod");
            InvertDirection = GUILayout.Toggle(InvertDirection, "反向校正方向（若建议方向相反请勾选）");

            GUILayout.BeginHorizontal();
            GUILayout.Label("最小提示误差 (ms)：", GUILayout.Width(160));
            string minText = GUILayout.TextField(MinimumErrorMs.ToString(), GUILayout.Width(80));
            if (float.TryParse(minText, out float minVal))
            {
                MinimumErrorMs = minVal;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label("说明：死亡时会读取“最后一次按键”的时机误差，");
            GUILayout.Label("并弹出“建议将输入延迟调整为 xxx ms”，确认后写入游戏校准值。");
        }

        public void OnSaveGUI(UnityModManager.ModEntry modEntry)
        {
            Save(modEntry);
        }

        public override void Save(UnityModManager.ModEntry modEntry)
        {
            Save(this, modEntry);
        }
    }
}
