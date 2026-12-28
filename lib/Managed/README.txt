把游戏目录下 `A Dance of Fire and Ice_Data\Managed\` 中的这些文件复制到本目录，
即可无需指定 GameExePath 直接 `dotnet build -c Release` 编译：

- Assembly-CSharp.dll
- Assembly-CSharp-firstpass.dll
- UnityEngine.CoreModule.dll
- UnityEngine.IMGUIModule.dll
- UnityEngine.InputLegacyModule.dll
- UnityEngine.TextRenderingModule.dll
- UnityEngine.AudioModule.dll
- UnityModManager\0Harmony.dll
- UnityModManager\UnityModManager.dll

（若编译报缺少某个 UnityEngine.*Module.dll，把对应 DLL 一并复制进来即可。）
