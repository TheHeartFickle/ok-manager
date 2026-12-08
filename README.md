<div align="center">

<img src="docs/images/ok-manager.svg" width="160" alt="OK脚本管家图标">

# OK脚本管家（OK-Manager）

**把你的游戏日常脚本放在一起：一键安装、自动更新、排队执行。**

[**下载最新版**](https://github.com/ok-oldking/ok-manager/releases/latest) · [更新日志](CHANGELOG.zh-CN.md) · [反馈问题](https://github.com/ok-oldking/ok-manager/issues) · [官网文档](https://ok-script.com/ok-manager/)

国内下载：[Mirror酱](https://mirrorchyan.com/zh/projects?rid=ok-manager&source=ok-manager_readme) · [百度网盘（提取码 s87t）](https://pan.baidu.com/s/1j68lElVCta4rlGf4U7X0-Q?pwd=s87t) · [夸克网盘](https://pan.quark.cn/s/97a3a3e5cad1)

[加入社区](https://ok-script.com/community/?project=ok-manager)

</div>

## 它能帮你做什么

- **一处管理所有脚本**：不用到处找下载页，在软件里选好游戏就能安装、更新和启动。
- **一键清日常**：把多个游戏排进队列，点一次「开始队列」，依次自动完成；今天已完成的会自动跳过。
- **不占用你的桌面**：支持的项目可以在 Windows 子会话（相当于本机的另一个独立桌面）里运行，你可以继续用电脑做别的事。
- **支持安卓模拟器**：自动识别 MuMu 和雷电模拟器，MAA 可以按顺序在多个模拟器实例上运行。
- **跑得怎么样一看便知**：运行后生成带截图的报告（可在设置中开关），标出画面卡住、日志停滞和报错的地方。

## 支持的游戏

| | 游戏 | 项目 | | 游戏 | 项目 |
|:-:|---|---|:-:|---|---|
| <img src="scripts/icons/okww.png" width="40" alt=""> | 鸣潮 | [OK-WW](https://github.com/ok-oldking/ok-wuthering-waves) | <img src="scripts/icons/bettergi.png" width="40" alt=""> | 原神 | [BetterGI](https://github.com/babalae/better-genshin-impact) |
| <img src="scripts/icons/m7a.webp" width="40" alt=""> | 崩坏：星穹铁道 | [三月七小助手](https://github.com/moesnow/March7thAssistant) | <img src="scripts/icons/zzz-od.png" width="40" alt=""> | 绝区零 | [绝区零一条龙](https://github.com/OneDragon-Anything/ZenlessZoneZero-OneDragon) |
| <img src="scripts/icons/maa.png" width="40" alt=""> | 明日方舟 | [MAA](https://github.com/MaaAssistantArknights/MaaAssistantArknights) | <img src="scripts/icons/m9a.png" width="40" alt=""> | 重返未来：1999 | [M9A](https://github.com/MAA1999/M9A) |
| <img src="scripts/icons/nkas.png" width="40" alt=""> | 胜利女神：NIKKE | [NIKKEAutoScript](https://github.com/megumiss/NIKKEAutoScript) | <img src="scripts/icons/aalc.png" width="40" alt=""> | 边狱公司 | [AALC](https://github.com/KIYI671/AhabAssistantLimbusCompany) |
| <img src="scripts/icons/baah.png" width="40" alt=""> | 蔚蓝档案 | [BAAH](https://github.com/sanmusen214/BAAH) | <img src="scripts/icons/alas.png" width="40" alt=""> | 碧蓝航线 | [ALAS](https://github.com/LmeSzinc/AzurLaneAutoScript) |
| <img src="scripts/icons/ok-end-field.png" width="40" alt=""> | 明日方舟：终末地 | [OK-EndField](https://github.com/AliceJump/ok-end-field) | <img src="scripts/icons/maaend.png" width="40" alt=""> | 明日方舟：终末地 | [MaaEnd](https://github.com/MaaEnd/MaaEnd) |
| <img src="scripts/icons/ok-nte.png" width="40" alt=""> | 异环 | [OK-NTE](https://github.com/BnanZ0/ok-nte) | <img src="scripts/icons/ok-duet-night-abyss.png" width="40" alt=""> | 二重螺旋 | [OK-DNA](https://github.com/BnanZ0/ok-duet-night-abyss) |
| <img src="scripts/icons/ok-gf2.png" width="40" alt=""> | 少女前线2：追放 | [OK-GF2](https://github.com/ok-oldking/ok-gf2) | <img src="scripts/icons/ok-ap.png" width="40" alt=""> | 蓝色星原：旅谣 | [OK-AP](https://github.com/longer-sausage/ok-ap) |
| <img src="scripts/icons/ok-bd2.png" width="40" alt=""> | 棕色尘埃2 | [OK-BD2](https://github.com/GodRaymond233/ok-bd2) | <img src="scripts/icons/ok-kes.png" width="40" alt=""> | 卡厄思梦境 | [OK-KES](https://github.com/baoxin1100/ok-kes) |
| <img src="scripts/icons/ok-star-resonance.png" width="40" alt=""> | 星痕共鸣 | [OK-Star-Resonance](https://github.com/Sanheiii/ok-star-resonance) | <img src="scripts/icons/ok-onmyoji.png" width="40" alt=""> | 阴阳师 | [OK-Onmyoji](https://github.com/YunLiuZ/ok-Onmyoji) |
| <img src="scripts/icons/whimbox.png" width="40" alt=""> | 无限暖暖 | [奇想盒](https://github.com/nikkigallery/Whimbox) | <img src="scripts/icons/maa-punish.png" width="40" alt=""> | 战双帕弥什 | [MAA_Punish](https://github.com/overflow65537/MAA_Punish) |
| ➕ | 任意游戏 | [自定义脚本](#添加自定义脚本) | | | |

除 M9A、NIKKEAutoScript、ALAS 与 BAAH 外，其余项目都支持在子会话中运行；MAA 与 MAA_Punish 在子会话中运行的是对应的 PC 端。

列表里没有你的脚本？可以[添加自定义脚本](#添加自定义脚本)。

## 下载与安装

需要 64 位 Windows 10 或 Windows 11。

1. 打开[下载页面](https://github.com/ok-oldking/ok-manager/releases/latest)，在 Assets 中下载文件名以 **`-setup.exe`** 结尾的安装包。
2. 运行安装包，按提示完成安装。
3. 启动软件。每次启动时 Windows 会询问是否允许以管理员身份运行，请选择「是」。

也可以从 [Mirror酱](https://mirrorchyan.com/zh/projects?rid=ok-manager&source=ok-manager_readme) 下载，或使用 v0.1.27 安装包的 [百度网盘（提取码 s87t）](https://pan.baidu.com/s/1j68lElVCta4rlGf4U7X0-Q?pwd=s87t)和 [夸克网盘](https://pan.quark.cn/s/97a3a3e5cad1)。

> 不想安装？下载以 `-full.7z` 结尾的文件，解压到一个普通文件夹（不要放在 Program Files 里）即可使用。`-update.7z` 和 `-files.json` 供软件自动更新使用，不需要手动下载。

## 快速上手

1. **添加项目**：在「项目管理」页点击「添加项目」→「内置项目…」，选择你的游戏。
2. **选择来源**：选择 GitHub 或 Mirror酱自动下载并安装。如果项目提供百度网盘或夸克网盘链接，可以在浏览器中下载安装包。安装后，选择「使用本地已有安装」。
3. **先单独启动一次**：在项目自己的界面里完成首次设置，确认能正常运行。
4. **加入队列**：在项目卡片上选择要执行的任务和运行位置（桌面、子会话或模拟器）。已加入队列的项目始终排在前面，拖动卡片可以在同一组内调整顺序。
5. **开始队列**：点击「开始队列」，剩下的交给它。

### 添加自定义脚本

在「项目管理」页点击「添加项目」→「自定义脚本…」，选择你自己的 `.exe`、`.bat`、`.cmd`、`.ps1` 或 `.py`（也可以是指向它们的快捷方式）。软件会自动填好名称、工作目录和参数，通常直接点「添加」即可。自定义脚本和内置项目一样可以单独运行、加入队列、在桌面或子会话中运行，并生成运行报告；还可以关联一个游戏窗口，让运行报告截取游戏画面。移除自定义脚本不会删除你的文件。

### 使用子会话

打开「子会话」页，点击「检测环境」。如果提示环境未就绪，点击「一键修复」，通过后点击「连接子会话」。需要查看里面的画面时，点击「显示预览」。

## 常见问题

### GitHub 下载很慢怎么办？

可以改用 [Mirror酱](https://mirrorchyan.com/zh/projects?rid=ok-manager&source=ok-manager_readme) 高速下载。它需要 CDK，同一个 CDK 适用于所有支持 Mirror酱 的项目，在「设置」中填写即可，仅保存在本机。不使用 Mirror酱 时不需要 CDK。

### 怎么更新？

项目：在「项目管理」页点击「检查全部更新」。软件本身：在「设置」中点击「检查更新」，发现新版本后点击「更新并重启」，完成后会自动重启，已安装的项目和设置会保留。更新会停止正在运行的项目和队列。

### 为什么需要管理员权限？

很多游戏和脚本本身要以管理员身份运行，启动和控制它们需要同样的权限。

### 项目运行失败了，去哪里看原因？

在项目卡片上点击「运行报告」，或打开「运行报告」页查看最近 7 天的记录。「实时日志」页可以看到运行中的输出。

### 「今日已完成」是几点刷新？

默认每天 05:00（按电脑时间），可以在「设置」的「每日刷新时间」中修改。

### 卸载项目会删除什么？

会永久删除该项目的安装文件夹，包括里面的配置，无法恢复。如果添加的是本地 Git 仓库，则只从列表移除，不会删除文件。

### 可以切换语言和主题吗？

可以，在「设置」中切换简体中文、繁体中文或 English，以及深色、浅色主题。

## 反馈与参与

遇到问题或有建议，欢迎[提交 Issue](https://github.com/ok-oldking/ok-manager/issues)，并附上运行报告或日志截图（请先遮住账号等个人信息）。某个脚本自身的功能问题，请到上表中对应的项目页面反馈。

想自行编译、参与开发或添加新项目？请看[开发者文档](docs/DEVELOPMENT.md)。
