# RandomerSpire

适用于《杀戮尖塔 2》v0.115.0 的单人模组。新牌越符合当前构筑，出现的机会越高。

## 安装

1. 安装并启用 [RitsuLib 0.6.19](https://github.com/BAKAOLC/STS2-RitsuLib/releases/tag/v0.6.19)。
2. 将压缩包中的 `RandomerSpire` 文件夹解压到游戏安装目录的 `mods/` 下。确认 `mods/RandomerSpire/RandomerSpire.dll` 与 `RandomerSpire.json` 位于同一目录。
3. 在游戏的模组列表中启用 RandomerSpire，重启游戏。打开 RitsuLib 的模组设置，选择 RandomerSpire。

## 使用

支持铁甲战士、静默猎手、储君、亡灵契约师、故障机器人和愚者的单人标准、恐惧、极速及自定义对局。每日挑战和联机对局保持原版概率。

调整范围包括战后奖励、重掷、商店与补货、事件和遗物提供的随机新牌，以及战斗外的永久随机变化。[特殊情况清单](docs/ignore.md)列出了保持原版行为的场景。

模组根据当前永久牌组中的标签判断构筑方向。重复牌逐张计入，升级前后共用标签。基础牌、诅咒、状态和衍生牌不参与统计。多个标签可以共同提高同一张牌的出现概率，跨角色的相同标签也会生效。各稀有度的总概率保持原样。

| 调整强度 | 无标签牌最低保留原概率 |
| --- | ---: |
| 低 · Low | 93% |
| 中 · Medium（默认） | 90% |
| 高 · High | 85% |
| 极高 · Extra High | 75% |
| Ultra | 60% |

只带通用标签的牌至少享有同档保底，匹配度高时保底会进一步提高。例如，原概率是 5% 的无标签牌在 Medium 档下至少保留 4.5%。更改设置从下一次生成新牌时生效，已展示的选项保持不变。

## 标签数据

随模组安装的 `data/tags.JSON` 定义标签，`data/card-tags.JSON` 记录每张牌的标签编号。设置页显示当前加载的标签数和卡牌数。

使用 StsCardTagger 导出数据后，可在「标签定义」和「卡牌标签」中分别填写文件完整路径。留空使用对应的默认文件。同一路径下更新文件后，点击「重新加载」。读取失败时设置页会显示具体问题，游戏使用原版概率。

## 从源码构建

安装支持 .NET 9 的 SDK 和 Godot 4.5.1 .NET，复制 `local.props.template` 为 `local.props`。将 `Sts2Dir` 指向游戏目录，`RitsuLibDir` 指向包含 `RitsuLib.References.props` 的完整运行包目录。运行 `dotnet build RandomerSpire.csproj -c Release`，将生成的 `artifacts/RandomerSpire/` 复制到游戏的 `mods/` 目录。
