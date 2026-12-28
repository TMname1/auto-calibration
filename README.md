# 死亡后输入延迟校准建议（Death Calibration Mod）

这是一个《A Dance of Fire and Ice》（冰与火之舞，ADOFAI）的 UnityModManager(UMM) Mod：

> 死亡时，读取“最后一次按键”的时机误差（太快 / 太慢多少毫秒），
> 弹出“建议将输入延迟调整为 xxx ms”，下面有“确认 / 取消”两个按钮。
> 点击“确认”后，把新的输入偏移写入游戏。

---

## 一、调研结论：ADOFAI 如何写 Mod

ADOFAI 是 Unity 游戏。Mod 的标准做法是：

1. 安装 **UnityModManager (UMM)**（0.27.0+），用它给游戏注入 Mod 加载器。
2. 一个 Mod = `Info.json`（清单）+ 一个 C# DLL（用 **Harmony** 打补丁）。
3. 官方模板：`adofaiex/ADOFAIModTemplate`，编译时引用游戏 `Managed` 目录里的
   `Assembly-CSharp.dll` 等程序集。

本项目就是按这套模板结构写的。

### 用到的游戏 API（均已从公开源码/社区 Mod 核实）

| 目标 | 符号（游戏 r152） |
|---|---|
| 判定入口函数（角度路径） | `scrMisc.GetHitMarginInDeg(Difficulty difficulty, float hitAngle, float refAngle, bool clockwise, float floorBpm, float conductorPitch, double marginScale)` |
| 判定入口函数（异步输入时间路径） | `scrMisc.GetHitMarginInSec(Difficulty difficulty, double timeDiff, float floorBpm, float conductorPitch, double marginScale)` |
| 判定枚举 | `HitMargin`（`TooEarly/VeryEarly/EarlyPerfect/PerfectMinus/XPerfect/PerfectPlus/LatePerfect/VeryLate/TooLate/...`） |
| 死亡记录 | `scrMarginTracker.MarkDeath(int floorID)` |
| 输入偏移（运行时，秒） | `scrConductor.calibration_i`（静态只读属性 = `currentPreset.inputOffset / 1000f`） |
| 输入偏移（按设备预设，毫秒） | `scrConductor.currentPreset.inputOffset`（`int`；静态字段 `currentPreset`），改后调用 `scrConductor.SaveCurrentPreset()` |
| 控制器单例 | `scrController.instance`、`scrConductor.instance` |

### 误差换算

`GetHitMargin` 内部计算角度差 `(hitangle - refangle) * (isCW ? 1 : -1)`，
其中 **负值 = 太早（太快），正值 = 太慢**。换算成毫秒：

```
误差(ms) = 角度差(弧度) × 60000 / (π × bpmTimesSpeed × conductorPitch)
```

`bpmTimesSpeed` 是“BPM × 谱面变速”，`conductorPitch` 是播放音高，两者相乘才是有效 BPM。

### 校准方向（重要）

- 误差为负（太快）→ 需要**增大**输入延迟；
- 误差为正（太慢）→ 需要**减小**输入延迟。

所以默认 `新输入延迟 = 当前输入延迟 - 误差`。
如果你实测发现方向反了，在 UMM 面板（Ctrl+F10）勾选“反向校正方向”即可，无需改代码。

---

## 二、目录结构

```
DeathCalibrationMod.csproj   # 项目文件（决定引用哪些游戏 DLL）
Info.json                    # UMM 清单
src/
  Main.cs                    # 入口 Load / OnToggle
  Settings.cs                # UMM 设置面板
  Patches.cs                 # Harmony 补丁
  TimingTracker.cs           # 状态与校准建议计算
  GameAccess.cs              # 反射读写输入偏移
  GuiManager.cs              # 常驻 GUI 与确认/取消弹窗
lib/Managed/                 # 可选：把游戏 DLL 复制到这里以离线编译
```

---

## 三、编译

需要：`.NET SDK 6.0+` 与已安装的 ADOFAI（Steam 版）。

两种方式任选其一：

**方式 A：指定游戏 exe（推荐）**

```powershell
dotnet build -c Release -p:GameExePath="D:\Steam\steamapps\common\A Dance of Fire and Ice\A Dance of Fire and Ice.exe"
```

**方式 B：把游戏 DLL 复制到本地**

把游戏目录下 `A Dance of Fire and Ice_Data\Managed\` 里的
`Assembly-CSharp.dll`、`Assembly-CSharp-firstpass.dll`、`UnityEngine.*.dll`，
以及 `Managed\UnityModManager\0Harmony.dll`、`UnityModManager.dll`
复制到本项目的 `lib/Managed/`，然后：

```powershell
dotnet build -c Release
```

产物是 `bin\Release\netstandard2.1\DeathCalibrationMod.dll`。

> 若提示缺少某个 `UnityEngine.*Module.dll`，把对应 DLL 也复制到 `lib/Managed`，
> 或在 `.csproj` 里补充一行 `<Reference>`。

---

## 四、安装

1. 安装 UMM 并注入到 ADOFAI（`https://adof.ai/umm`）。
2. 新建目录 `游戏目录\Mods\DeathCalibrationMod\`。
3. 放入 `DeathCalibrationMod.dll` 和 `Info.json`。
4. 启动游戏，按 `Ctrl+F10` 打开 UMM 面板，确认本 Mod 已启用。

---

## 五、验证

1. 进任意关卡，故意在某个砖块“按早”一次触发死亡（或按晚）。
2. 死亡后应弹出窗口：显示最后判定、当前输入延迟、建议值，以及“确认 / 取消”。
3. 点“确认”，观察 UMM 日志输出“已写入 …”，并进入下一次尝试感受是否更准。
4. 若建议方向反了：UMM 面板勾选“反向校正方向”。

---

## 六、已知限制与说明

- **未在本环境实测**：这里没有游戏本体和 `Assembly-CSharp.dll`，无法代你编译/运行，
  请按上文在你的机器上编译验证。
- **版本敏感**：游戏更新可能改名/改签名（例如判定系统曾在 3.x 从 `scrMistakesManager`
  迁移到 `scrMarginTracker`）。若某符号找不到，补丁会静默失效并写日志，按日志定位即可。
- **持久化**：确认后会写入运行时的 `scrConductor.calibration_i`，并尽力同步
  `currentPreset.inputOffset`（按设备预设，通常能随游戏设置保存）。若完全重启后值被还原，
  说明需要额外的存档钩子，届时可再补。
- **按键名**：键名是尽力识别（传统 Input + IMGUI）。若你在游戏里开了“异步输入(SkyHook)”，
  键名可能显示“（未知）”，但**毫秒误差与校准建议不受影响**（来自判定补丁，与输入路径无关）。
- 本 Mod 只改本地校准，不修改谱面、分数或排行。
