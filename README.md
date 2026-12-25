# Conflict Balance / 冲突时代：国家模拟增强

非官方《Ages of Conflict: World War Simulator》功能模组，V13.1。由 Max Miller 的游戏设计需求发展而来。该仓库包含模组自己的 C# 源码、基于准确原版哈希的 IL 修改配方、安装器和测试。**不包含游戏本体、破解文件、Unity 资源、官方程序集、用户存档或第三方工具二进制文件。**

## 功能

- 综合国力与独立世界排行榜：等级、筛选、国家详情、GDP 总量及人均 GDP。
- GDP 模拟：农业、工业、服务业、地区发展、战争损毁与财政收入，避免重复计算国内税收。
- 人口：自然增长、战争损失、领土转移，以及地块地理密度；现代预设地图参考人口比例，其他地图使用通用地理分布，历史和自定义地图不套用现代国家数据。
- 游戏内部军事与外交模拟：动员、补给、作战损耗、停战条件及国力判断；仅作用于游戏世界。
- 存档：附加模组状态；已有旧档不强制重置人口。建议备份存档。

所有人口均是游戏模拟规模，GDP 为游戏经济单位，不是现实 GDP 或真实货币。人口数据的来源和估算范围见 [数据说明](docs/DATA_SOURCES.md)。

## 推荐安装（Windows 10 / 11，双击安装）

1. 从 [Releases](https://github.com/max233-byte/ages-of-conflict-conflict-balance/releases) 下载 ConflictBalance-Setup-v13.1.exe。
2. 先关闭游戏，双击安装器。右上角可切换 15 种语言（默认识别 Windows 系统语言）。程序会读取 Steam 库位置并自动寻找游戏；找不到时才需要浏览选择目录。
3. 点击「安装 MOD」或「更新 MOD」。已有向导管理的 V13 可直接升级，保留原版备份。安装器会在本机生成补丁、校验原版版本、保存可恢复备份，并在完成后提示启动游戏。无需安装 Mono、PowerShell 7 或手动复制文件。卸载时打开同一个安装器，点击「卸载 / 恢复原版」。
4. Windows 自带 .NET Framework 4.x 即可运行；如果系统安全策略要求管理员权限，安装器会提供重新以管理员身份打开的选项。此私有测试构建目前未做代码签名。请仅从本项目的可信发布渠道下载并核对 SHA-256，不要忽略异常安全提示。

旧版手工安装且缺少此安装器的清单时，会识别已安装版本而不冒险重写。需要使用新安装器卸载/重装时，请先备份存档，再通过旧版工具或 Steam 恢复原版。

## 开发者 / 备用命令行安装

1. 关闭游戏，备份游戏存档。使用自己合法安装的原版游戏；本版本只支持经过验证的原版 Assembly-CSharp.dll 的 SHA-256：
   08E83D5D569401144AF960B36B48ADB5D95E1A47F4A19B4BA27EC1B1C9F160F1
2. 安装 Mono（含 mcs 和 Mono.Cecil 0.11.1）。从 [Mono 官网](https://www.mono-project.com/download/stable/) 获取。需要 PowerShell 7（pwsh）；Windows PowerShell 5.1 与该 Mono.Cecil 版本不兼容。若程序集哈希不匹配（游戏更新或其他模组修改），安装器会拒绝覆盖，不能强行使用。
3. 下载/克隆仓库，打开 PowerShell，进入仓库目录，执行（路径替换为实际位置）：

       pwsh -NoProfile -ExecutionPolicy Bypass -File .\Install.ps1 -GamePath "D:\SteamLibrary\steamapps\common\Ages of Conflict World War Simulator" -MonoRoot "C:\Program Files\Mono"

   如果 Mono.Cecil 安装在其他位置，附加 -CecilPath 指向自己的 Mono.Cecil.dll。安装器使用本机合法原版文件编译并生成 MOD，不下载或分发游戏程序集。重新启动游戏。

4. 新开局见到新的地理人口模型，打开统计下拉菜单的综合国力进入世界排行。旧版本 MOD 如果不是由这个安装器安装，先用旧版安装器卸载或通过 Steam 恢复原版（先备份存档）。

## 卸载

       pwsh -NoProfile -ExecutionPolicy Bypass -File .\Install.ps1 -GamePath "D:\SteamLibrary\steamapps\common\Ages of Conflict World War Simulator" -Action Uninstall

原版程序集备份保存在游戏 Managed/ConflictBalance.backup，卸载只接受安装清单记录的文件，避免误覆盖其他 MOD。Steam 更新也可能替换文件；需要适配后才可重装。

## 构建独立安装器（仅开发者）

使用本机原版游戏、Windows PowerShell 7 和 Mono，运行 Build-Setup.ps1。构建脚本从官方 NuGet 获取并校验 Mono.Cecil 0.11.6 的 .NET Framework 版本；将自有模组程序集、修改配方和 MIT 依赖嵌入单个 EXE。玩家不需要这些开发工具。第三方许可见 [THIRD-PARTY-NOTICES.txt](installer/THIRD-PARTY-NOTICES.txt)。

## 本地化

游戏模组自动跟随原版 15 种语言，安装器允许选择相同语言。西班牙及拉美西班牙语共享本地化用词，数字格式按地区处理。支持英语、德语、法语、意大利语、巴西葡萄牙语、西班牙语、拉美西班牙语、芬兰语、土耳其语、波兰语、俄语、简体中文、乌克兰语、日语和韩语；修改 localization/strings.tsv 与 localization/setup.tsv 后运行对应 Python 生成脚本即可更新字典。原版游戏提供的地图国家名称仍由原游戏处理。

## 测试

       pwsh -NoProfile -ExecutionPolicy Bypass -File .\Test.ps1 -GamePath "D:\SteamLibrary\steamapps\common\Ages of Conflict World War Simulator" -MonoRoot "C:\Program Files\Mono"

Test.ps1 在忽略的 work/ 下创建测试副本，不修改正式游戏。测试包括人口增长、战损、领土转移、税收、GDP、旧档兼容、排行榜、地理密度与阈值。实机回归及已知限制详见 [测试报告](docs/QA.md)。

## 许可与兼容性

这是独立的非官方模组，与游戏开发商无隶属关系。游戏及相关标识归其权利人所有；本仓库未分发游戏本体。未授予第三方资源重新分发权。适用原游戏许可及平台规则。当前仓库用于私有版本管理，公开发布前需核对游戏许可及数据来源对应的使用条件。



