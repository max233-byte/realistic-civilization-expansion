# 写实文明扩展 V1.0 | Realistic Civilization Expansion V1.0

> 《冲突时代》（Ages of Conflict: World War Simulator）的非官方 MOD / An unofficial mod for Ages of Conflict: World War Simulator.

[**下载 MOD / Download V1.0**](https://github.com/max233-byte/realistic-civilization-expansion/releases/tag/v1.0) · [Windows 安装器 / Windows installer](https://github.com/max233-byte/realistic-civilization-expansion/releases/download/v1.0/Realistic-Civilization-Expansion-v1.0-Setup.exe)

我一直觉得原版的国力和战争模拟比较简单，有时候一个小国和一个实力差距很明显的大国也能僵持很久，而且很多东西都没有具体的数值，很难看出一个国家到底为什么强、为什么弱。

所以我做了这个 MOD。我想在保留原版本身玩法的基础上，把简单的模拟变得更丰富、更复杂，也更贴近现实一些。人口、经济、国力、军队、补给和战争消耗之间都应该有联系，而不只是多几个排行榜。现代、历史和自定义地图也尽量用同一套逻辑。

I always felt that national power and warfare in the original game were a little too simple. Sometimes a small country can fight a much stronger one to a long stalemate, and there aren't many concrete numbers to explain why one country is stronger than another.

That's why I made this mod. I want to keep the original gameplay but make its simulation deeper, more complex and a little more realistic. Population, the economy, national power, armies, supply and the cost of war should all affect each other, rather than just adding a few rankings. I also want the same general rules to work in modern, historical and custom maps.

![世界国力排名 / World power rankings](docs/screenshots/PowerRank-modern.png)

## 都改了些什么？ / What's changed?

### 人口和地理 / Population & geography

- 地块不再简单地按面积计算人口。城市、城市周边、平原和偏远地区有不同的人口密度。现代世界地图采用现实人口比例作为参考，其他年代和自定义地图则按通用地理逻辑计算。
- 人口会随游戏时间增长，战争、占领和贫困会影响增长。地块被占领后，人口也跟着地块走，而不是凭空消失或按新国名重算。
- Population depends on geography and settlement density, not just area. The modern scenario uses real-world population proportions as a starting point; historical and custom maps use the same general geographical model.
- Population changes over time. War, occupation and poverty affect growth, and the residents of captured land remain associated with that land.

### GDP 和经济 / GDP & economy

- 新增年度 GDP、人均 GDP、农业、工业、服务业。城市更容易发展工业和服务业，不同地形也有不同的经济产出。
- 经济发展水平与人口是两个概念。发达、人口较少的国家也有机会获得较高的人均 GDP，而不是人口越多就一定越强。
- 国内税收和 GDP 挂钩，不会再把原本的领土税重复叠加。战争破坏会降低经济产出，和平后经济会慢慢恢复。不同年代的发展上限和速度也有所区别。
- Added annual GDP, GDP per capita, agriculture, industry and services. Urban areas and different kinds of terrain produce different kinds of economic output.
- Development is separate from population. A smaller developed country can have a high GDP per capita, even if it has fewer people.
- Domestic tax revenue now depends on GDP, replacing the original overlapping land-based income. War damage lowers output and economies recover during peace. Development also takes the scenario's era into account.

![GDP 总量和产业构成 / GDP and economic sectors](docs/screenshots/PowerGDP-modern.png)

### 国家实力和列强 / National power & great powers

- 国力由经济实力、军事力量、国土及城市、属国贡献共同决定。人口和领土仍然重要，但有递减收益；属国也不会无限堆高宗主国的分数。
- 国家分为列强、主要政权、次要政权、弱小政权。门槛会根据地图上的国力分布调整，避免只有一个列强或者满地图都是列强。降级设有缓冲期。
- 对现代、历史和自定义地图使用同一套计算逻辑，不给某个指定国家强行加国力。
- National power combines economic strength, military strength, territory and cities, and subject contributions. Population and land still matter, but with diminishing returns. Subject contributions are capped.
- Four levels: great powers, major powers, regional powers and minor powers. Thresholds respond to each scenario's distribution of power, with a grace period before demotion.
- The same rules work across eras and custom maps, without a special prestige bonus hard-coded for particular countries.

### 战争与军队 / War & military

- 增加兵员储备、动员、战损、战后兵员恢复和军费负担。军队不再是完全不考虑经济与人口的数字。
- 战争有补给、孤立和消耗的影响；AI 开战也会考虑敌我双方及盟友的实力。僵持、疲惫、战争目标等会影响和平，避免无休止地打下去。
- 增加战线交战时的地图视觉反馈，可以跟随游戏原本的地图动画设置开关。
- Added manpower reserves, mobilization, losses, recovery after war and military expenses.
- Supply, isolation and exhaustion influence simulated wars; the AI considers relative strength and allies before declaring war. Stalemate, exhaustion and war goals can influence peace.
- Added visual feedback for fighting on the map, controlled by the game's existing map animation setting.

### 统计界面 / Statistics UI

- 做了一个独立的世界排行榜，保留游戏本身的像素风格，可以切换综合国力、GDP 总量和人均 GDP。
- 能按国家等级筛选，不改变全球实际名次。选择国家能看到对应分数构成、晋升门槛、经济档案、人口、发展和税收，还能定位到地图。
- 扩充了地图上的国家信息卡，显示地块和国家人口、经济、军队动员等情况。
- 游戏内 MOD 文本自动跟随原版游戏语言，安装器也提供 15 种语言。存档会保存 MOD 的人口、经济及军事状态。
- A separate world ranking panel in the game's pixel-art style, with national power, total GDP and GDP per capita views.
- Filter by tier without changing global rank. Select a country to see its score breakdown, tier thresholds, economic profile, population, development and tax, or locate it on the map.
- Expanded country information on the map, including population, the economy and mobilization. Mod text follows the game's language. The installer offers 15 language choices, and mod simulation state is saved with the game.

## 实机效果 / In-game screenshots

这些都是实际运行游戏时截的图。排名是游戏内模拟的结果，不是现实 GDP 或历史国力排行榜。

These are screenshots taken in the game. The rankings are simulated, not a real-world GDP or historical power ranking.

**1792 年 / 1792**

![1792 世界排名 / 1792 world rankings](docs/screenshots/PowerRank-1792.png)

[1792 GDP](docs/screenshots/PowerGDP-1792.png)

**908 年 / 908**

![908 世界排名 / 908 world rankings](docs/screenshots/PowerRank-908.png)

[908 GDP](docs/screenshots/PowerGDP-908.png)

**通用地理模式 / Generic geography**

![通用模型世界排名 / Generic model rankings](docs/screenshots/PowerRank-generic.png)

[通用模式 GDP / Generic GDP](docs/screenshots/PowerGDP-generic.png)

## 怎么安装 / Installation

1. 关闭游戏 / Close the game.
2. 到 [Releases](https://github.com/max233-byte/realistic-civilization-expansion/releases/tag/v1.0) 下载 `Realistic-Civilization-Expansion-v1.0-Setup.exe` / Download the installer from Releases.
3. 双击运行，选择语言，安装器一般会自动找到 Steam 中的游戏目录，然后点击安装 / Run it, choose your language and click Install. It should detect the Steam folder automatically.
4. 已装过旧版也可以直接升级。想恢复原版就用同一个安装器卸载 / Existing supported installs can be updated. Use the same installer to uninstall and restore the original game.

![英文安装器 / English installer](docs/screenshots/Installer-English.png)

目前测试的是 Windows Steam 版本。游戏更新后不一定还能兼容，所以安装器会先检查游戏版本。不会覆盖不认识的游戏文件。

Currently tested on the Windows Steam version. Future game updates may break compatibility, so the installer checks the game files before patching.

我测试过现代、1792、908 和通用地理模式。它还不能完全模拟现实世界，毕竟原版地图所提供的数据有限。能做得更合理一点就很不错了。如果你发现了什么问题，可以告诉我。

I've tested the modern, 1792, 908 and generic geography scenarios. It won't recreate real life perfectly because the original game has limited data. I just wanted to make it a little more realistic. Let me know if you find any bugs.
