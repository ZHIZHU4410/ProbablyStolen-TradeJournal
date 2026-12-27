<p align="center">
  <img src="poster.png" width="360" alt="商行情报时间线海报，半圆表盘下方摆着金币和水资源情报单">
</p>

<h1 align="center">商行情报时间线 · Trade Journal</h1>

<p align="center">
  <a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3864056479">Steam 创意工坊</a>
  · <a href="https://github.com/ZHIZHU4410/ProbablyStolen-TradeJournal/raw/refs/heads/main/TradeJournal-v1.0.0.zip">下载 v1.0.0 安装包</a>
</p>

在《Probably Stolen》店内按 **F8** 打开时间线。滚轮翻动日期，悬停查看详情，点击选中某一天。按 F8 或 Esc 关闭。

![商行情报时间线实机截图](preview.png)

## 如何读表盘

- 绿色三角代表涨价，红色倒三角代表跌价。每个生效日都有标记，悬停可查看商品类别、百分比和起止日期。比如第 21 天获知三天后涨价、持续三天，标记会出现在第 24、25、26 天。
- 黄色菱形标记情报和其他已知事件。蓝色菱形表示当天写过备忘。选中日期后在底部填写，清空即可删除。
- 日期下方的盈亏是相邻两日总资产估值的差额，包含库存估值变化。当天使用实时数据。金币余额另行显示。
- 旧存档可以读取游戏已有的结算记录。事件归档从启用后开始，备忘和历史事件随当前存档保存。

## 安装与卸载

适配 Windows 版 Probably Stolen 1.0.2.2，界面为简体中文。使用游戏自带的 Mod 加载器和 Harmony。

1. 在创意工坊订阅，或将安装包里的 `TradeJournal` 文件夹解压到游戏的 `Mods` 目录。手动安装后应能看到 `Mods/TradeJournal/manifest.xml` 和 `Mods/TradeJournal/TradeJournal.dll`。
2. 在游戏主菜单的 Mod 列表里启用「商行情报时间线」，确认后重启游戏。
3. 进入存档后按 F8。若同时安装了本地版和工坊版，游戏优先加载本地版。改用工坊更新前，请移走本地副本。

卸载时先在游戏内禁用，退出游戏后取消订阅或移走本地文件夹。排查问题时可在 `%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen\Player.log` 中搜索 `TradeJournal`。

## 从源码构建

安装 .NET SDK 后，在仓库根目录用 PowerShell 运行以下命令，将示例路径换成本机游戏安装目录。

```powershell
./build.ps1 -GamePath 'D:\SteamLibrary\steamapps\common\Probably Stolen'
```

生成的文件位于 `dist/TradeJournal`。编译时从用户自己的游戏副本引用依赖。

## 版本与致谢

**1.0.0** 首次发布，包含弧形时间线、行情预告、每日结算和日期备忘。

由 ZHIZHU4410 提出设计并提供实机截图，使用 OpenAI Codex 辅助开发，海报由 OpenAI 图像工具生成。感谢 Probably Stolen 提供 Mod 接口。游戏及相关素材权利归各自权利人所有。
