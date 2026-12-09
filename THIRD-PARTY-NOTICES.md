# 第三方项目声明

本仓库只包含"外壳"代码，不含桌宠本体与动画素材。以下两部分的版权归各自原作者所有。

---

## 1. big-blue-fish-desktop-pet

- **项目名称**：蓝色大肥鱼桌面宠物（Big Blue Fish desktop pet）
- **原作者**：Bai-Cute
- **GitHub 地址**：https://github.com/Bai-Cute/big-blue-fish-desktop-pet
- **许可证**：Apache License 2.0（全文见 [LICENSE-APACHE-2.0](LICENSE-APACHE-2.0)）
- **使用的功能或代码**：
  - 桌宠本体 `BigBlueFish.exe` / `BigBlueFish.dll`
  - 动画 `.webm`（位于 `assets\fish` 与 `assets\fish-518-new`）
  - 本仓库不复制其源码，仅在运行时与本体交互
- **修改情况**：
  - 启动前把上下线提示写入 `BigBlueFish.dll` 的两个固定偏移（仅 1.1.5 适用）
  - 在外面套了自己的启动器、托盘图标与安装包
  - 未修改其核心逻辑

> 按 Apache-2.0 要求：再分发本体时须附上本文件与 [LICENSE-APACHE-2.0](LICENSE-APACHE-2.0) 全文，
> 保留原有版权声明，并注明上述修改。

---

## 2. dsh-pet

- **项目名称**：dsh-pet
- **原作者**：PC2005-cloud
- **GitHub 地址**：https://github.com/PC2005-cloud/dsh-pet
- **许可证**：MIT（全文见 [LICENSE-MIT](LICENSE-MIT)）
- **使用的功能或代码**：
  - 动画素材包（`assets\fish\LICENSE.txt` 即其 MIT 声明）
- **修改情况**：
  - 素材按原样使用
  - 另存了一份 640x360 的转码版本以兼顾性能（画面内容不变）

> 按 MIT 要求：再分发时须保留版权声明与许可文本。

---

## 3. 版权说明

- 第三方项目的版权归原作者所有。
- 第三方部分继续遵循原许可证，**不适用本仓库的非商业限制**。
- 本项目不代表原作者官方发布。

---

## 4. 本仓库

- 原创部分：Copyright (c) 2026 GrayRaven-Lucia
- 许可：见 [LICENSE](LICENSE)
