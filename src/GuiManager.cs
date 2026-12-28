using System;
using UnityEngine;

namespace DeathCalibrationMod
{
    /// <summary>
    /// 常驻 GUI：追踪最后按下的按键，并在死亡后绘制“确认/取消”弹窗。
    /// </summary>
    public class GuiManager : MonoBehaviour
    {
        private void Update()
        {
            if (Main.Settings == null || !Main.Settings.Enabled)
            {
                return;
            }

            // 传统 Input 路径下识别最后按下的键（异步输入 SkyHook 时可能捕获不到键名，
            // 但时机误差仍然由 GetHitMargin 补丁精确记录，不影响校准建议）。
            try
            {
                if (Input.anyKeyDown)
                {
                    foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
                    {
                        if (key != KeyCode.None && Input.GetKeyDown(key))
                        {
                            TimingTracker.RecordKey(key.ToString());
                            break;
                        }
                    }
                }
            }
            catch
            {
                // 忽略输入系统异常。
            }
        }

        private void OnGUI()
        {
            // 从 IMGUI 事件里补充捕获键盘按键。
            Event evt = Event.current;
            if (evt != null && evt.type == EventType.KeyDown && evt.keyCode != KeyCode.None)
            {
                TimingTracker.RecordKey(evt.keyCode.ToString());
            }

            if (Main.Settings == null || !Main.Settings.Enabled)
            {
                return;
            }

            TimingTracker.Suggestion pending = TimingTracker.Pending;
            if (pending == null)
            {
                return;
            }

            float width = 430f;
            float height = 190f;
            Rect area = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);

            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Space(8f);
            GUILayout.Label("死亡后的输入延迟校准建议");

            string lastKey = string.IsNullOrEmpty(pending.LastKey) ? "（未知）" : pending.LastKey;
            GUILayout.Label("最后按键：" + lastKey);
            GUILayout.Label("最后判定：" + FormatError(pending.LastErrorMs));
            GUILayout.Label("当前输入延迟：" + pending.CurrentOffsetMs + " ms");
            GUILayout.Label("建议调整为：" + pending.SuggestedOffsetMs + " ms");

            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("确认"))
            {
                TimingTracker.Confirm();
            }
            if (GUILayout.Button("取消"))
            {
                TimingTracker.Cancel();
            }
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }

        private static string FormatError(double errorMs)
        {
            if (errorMs < 0)
            {
                return "太快 " + (-errorMs) + " ms";
            }
            if (errorMs > 0)
            {
                return "太慢 " + errorMs + " ms";
            }
            return "完美";
        }
    }
}
