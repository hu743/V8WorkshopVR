# A 贡献记录

- GitHub 账号：`@mo-tianyi`
- 角色：A，组长、平台与总装负责人。
- 负责范围：Public 仓库、Unity 2022.3 基线、包与 XR 配置、Android/PICO 构建、主场景入口、五人协作规则和最终复建。

## 已完成的实质性工作

- 建立 Unity 2022.3.62f3c1、Built-In 3D 工程基线。
- 固定 Input System、XRI、XR Management、TMP 和官方 PICO Integration 2.5.3 版本。
- 配置 Android IL2CPP、ARM64、Minimum API 29、OpenGLES3、Multiview、72Hz。
- 创建并固定 `WorkshopHit` User Layer 8。
- 创建 `Assets/Workshop/Main/Workshop.unity` 和 A 的平台启动测试场景。
- 导入 TMP Essentials 与 XRI Starter Assets。
- 构建并检查 Android/PICO 平台测试 APK。
- 编写 README、环境固定版本和协作目录规则。

## 核心提交与 Pull Request

- [A 个人平台核心提交 681bba9](https://github.com/mo-tianyi/V8WorkshopVR/commit/681bba967974d48969c276f3d8fbd8751195e102)
- [A 平台 Pull Request #1](https://github.com/mo-tianyi/V8WorkshopVR/pull/1)
- 合并提交：`ce498ab`，使用 Create a merge commit 保留原始功能提交。

## 复现与证据

1. 克隆仓库到纯英文路径。
2. 用 Unity `2022.3.62f3c1` 打开。
3. 执行 `Workshop A/Configure Project and Create Scenes`。
4. 执行 `Workshop A/Build Android Platform Smoke APK`。
5. 核对 `Docs/A/Platform.md` 与本地 `Builds/platform_build_report.json`。

当前真实结果：

- 平台 APK 构建成功，0 errors。
- APK 已核对包名、版本、Minimum API 29、ARM64。
- 测试时 PICO 设备未连接 USB，安装与实际佩戴保持待测。
- B/C/D/E 的最终资产、交互、流程和引导尚未交付，因此总装和完整课程验收不能提前标记完成。
