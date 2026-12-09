# 项目名称

大肥鱼桌宠 · 外壳（Big Blue Fish Shell）

# 项目简介

给开源桌宠 [big-blue-fish-desktop-pet](https://github.com/Bai-Cute/big-blue-fish-desktop-pet)
套的一层"外壳"：启动器、托盘图标、单文件安装包、点击气泡、全屏监视，以及一套上下线词库。

桌宠本体（`BigBlueFish.exe` / dll / 106 个动画）**不在这个仓库里**，也不是作者写的。
本仓库只有外面那层壳。

# 主要功能

| 功能 | 说明 |
| --- | --- |
| 随机上下线提示 | 启动时从词库里随机挑一句，写进 dll 的两个固定位置 |
| 托盘常驻图标 | 双击叫她出来，右键显示 / 隐藏 / 退出；并负责把另外两个小工具带起来 |
| 单文件安装包 | exe 尾部附着 zip，双击即装，装到 `%LOCALAPPDATA%`，可正常卸载 |
| 点击气泡 | 左键、右键各从本地词库抽一句，不联网、不调模型 |
| 全屏监视 | 玩游戏时自动把她藏起来，退出后放回来 |
| 更新检查替身 | 在本地回一份"已是最新版"，让检查更新永远不联网也不报错 |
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
> 由启动器负责带起 `update-stub` / `fs-watch` 并换词。

# 项目截图

> 待补充。可以放进 `docs/images/`，然后在这里引用。

# 开发者信息

- 作者：把晴留在盛夏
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
  Copyright (c) 2026 把晴留在盛夏，遵循 [LICENSE](LICENSE)（非商业使用，保留署名）

- **第三方部分**各自遵循原许可：
  - 本体：Apache-2.0，全文见 [LICENSE-APACHE-2.0](LICENSE-APACHE-2.0)
  - 动画素材：MIT，全文见 [LICENSE-MIT](LICENSE-MIT)

⚠️ 本仓库的非商业限制**只适用于作者原创的部分**，不覆盖第三方代码与素材。
第三方部分仍按各自许可（允许商业化）执行，具体以原项目为准。
