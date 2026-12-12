# 项目名称

大肥鱼桌宠 · 外壳（Big Blue Fish Shell）

# 项目简介

给开源桌宠 [big-blue-fish-desktop-pet](https://github.com/Bai-Cute/big-blue-fish-desktop-pet)
套的一层"功能性外壳"：启动器、托盘图标、单文件安装包、全屏监视，以及一套上下线词库。

桌宠本体（`BigBlueFish.exe` / dll / 动画）**不在这个仓库的源码里**，也不是作者写的。
本仓库只有外面那层壳（发行版安装包已包含一个可用的本体版本与动画，下载后可完整体验）

# 主要功能

| 功能 | 说明 |
| --- | --- |
| 随机上下线提示 | 启动时从词库里随机挑一句，写进 dll 的两个固定位置 |
| 托盘常驻图标 | 双击叫她出来，右键显示 / 隐藏 / 退出；并负责把全屏监视带起来 |
| 单文件安装包 | exe 尾部附着 zip，双击即装，装到 `%LOCALAPPDATA%`，可正常卸载 |
| 全屏监视 | 玩游戏时自动把她藏起来，退出后放回来 |
| 偏移可配 | dll 偏移写进 `config/slot-offsets.json`，换版本不用重编 |
| 定时换会话 | 每半小时换一次新会话，省 token |

# 安装与使用

见 [docs/installation.md](docs/installation.md)。

简要：

1. 从原项目下载 Windows 版本体，装到比如 `D:\Pet\runtime`
2. 运行 `build.cmd` 编译出各个 exe
3. 把 `assets\greets\`、`config\slot-offsets.json` 和 exe 放到 `D:\Pet`
4. 双击 `tray-keeper.exe` 挂托盘，之后双击托盘图标叫她出来

> 双击托盘会跑 `start-hidden.vbs` → `launcher.exe`，
> 由启动器负责带起 `fs-watch` 并换词。

# 演示视频

[在 Releases 里下载演示视频](https://github.com/GrayRaven-Lucia/big-fish-pet-shell/releases/download/v1.1.5/demo.mp4)

约 1 分半，720p，内容：托盘启动、她说话、右键菜单、全屏自动隐藏。

# 项目截图

| | |
| --- | --- |
| ![托盘图标](docs/images/01-tray.png) | **托盘图标**<br>常驻任务栏通知区域。双击叫她出来，右键可以显示、隐藏、退出或打开安装目录。 |
| ![说话](docs/images/02-speech.png) | **她说话的样子**（需连接大模型）<br>平时会自己冒出一句话，内容跟时间、天气和当前在做什么有关。 |
| ![菜单](docs/images/03-menu.png) | **右键菜单**<br>在她身上点右键：设置、天气、吐字测试、隐藏桌宠。 |
| ![天气](docs/images/04-weather.png) | **天气**（需连接大模型）<br>开了自动天气之后，她会按当地天气提醒你穿衣、带伞。 |
| ![连接模型](docs/images/05-agent.png) | **连接 Agent**<br>把桌宠接到本机的 DeepSeek Harness，点她就能直接对话。 |

# 开发者信息

- 作者：GrayRaven-Lucia
- 仓库：本仓库
- 联系方式：通过 GitHub Issue

# 致谢与第三方项目声明

详见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。

| 项目 | 作者 | 许可证 | 本项目用到的部分 |
| --- | --- | --- | --- |
| [big-blue-fish-desktop-pet](https://github.com/Bai-Cute/big-blue-fish-desktop-pet) | Bai-Cute | Apache-2.0 | 桌宠本体（exe / dll / 动画），外壳通过启动器与安装包与之配合 |
| [dsh-pet](https://github.com/PC2005-cloud/dsh-pet) | PC2005-cloud | MIT | 动画素材（106 个 webm） |

本项目不代表上述作者的官方发布。

# 许可证说明

- **本仓库的原创部分**（`src/`、`scripts/`、`assets/greets/`、`config/`、文档）：
  Copyright (c) 2026 GrayRaven-Lucia，遵循 [LICENSE](LICENSE)（非商业使用，保留署名）

- **第三方部分**各自遵循原许可：
  - 本体：Apache-2.0，全文见 [LICENSE-APACHE-2.0](LICENSE-APACHE-2.0)
  - 动画素材：MIT，全文见 [LICENSE-MIT](LICENSE-MIT)

⚠️ 本仓库的非商业限制**只适用于作者原创的部分**，不覆盖第三方代码与素材。
第三方部分仍按各自许可（允许商业化）执行，具体以原项目为准。
