# B 组工位资源与总装说明

本次交付由 [lbg926248-cell](https://github.com/lbg926248-cell) 负责，包含车间、可开引擎盖、V8 总成、可拆线束、工台和一号托盘。车间左侧放车，右侧为工台，玩家在原点面向 +Z。所有位置以米为单位。

## 素材来源

- **V8 发动机**由 lbg926248-cell 自制，制作过程中使用了 AI 辅助。作者确认将本次导出的模型及其材质用于本公开课程仓库。源文件为 `V8_Service.blend` 第 05 场景。保留装配姿态和两排点火线束，301 个检修件经减面和合批生成 16 个网格，共 211,884 个三角形。[零件对照表](../../Assets/Workshop/Art/V8Service/Parts.csv)记录原始 ID 和 Unity 网格。原 Blender 工位、交互脚本和工具未随包导入。
- **BMW M4 Competition G82** 基于 [hang0611-code 的模型](https://github.com/hang0611-code/bmw-m4-g82-blender)，沿用 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)。在黑色改编版基础上分离盖板、减面、调整材质、补建机舱和铰链。详见[署名和改动记录](../../Assets/Workshop/Art/G82Kit/Credits.txt)。V8 与车身的组合只用于课程演示。
- **车间与工台**使用基础几何体自建，包含车间地面、墙面、工具柜、工台、托盘与定位点。

## 复查与接入

在 Unity 2022.3.62f3c1 中打开 `Assets/Workshop/Tests/B/B_Workbay_V8.unity`。用 **Workshop B → V8 → 2 预览** 检查七个姿态，结束后选择 **3 复位到初始姿态**。仓库已包含测试场景和预制体，无需重新生成。

| 关盖 | 开盖 | 整机落座、线束入盘 |
| --- | --- | --- |
| ![关盖](closed.png) | ![开盖](open.png) | ![线束入盘](tray.png) |

A 在主场景中使用 `Assets/Workshop/Art/G82_V8/PF_Workbay.prefab`。预制体自带地面，不含预览相机或测试灯。请检查旧地面和占位车头是否与新工位重叠。保留 G82Kit、G82_Workbay 和 V8Service 资源依赖。

| 动作 | 移动根 | 途经点，依次填入 via | 终点 |
| --- | --- | --- | --- |
| Hood | HoodPivot | 无，绕本地 X 轴打开 88° | End_Hood |
| Engine | EngineRoot | Lift_Engine → Above_Bench | End_Engine |
| Harness | EngineRoot/Part_Harness | Lift_Harness → Above_Tray01 | End_Harness |

所有途经点和终点均在静止的 `Poses` 下。请保留 `Above_Tray01`，避免线束斜向落盘时穿过发动机。

两排线束各向外移 19 毫米，整体上移 29 毫米，以便共同竖直抬起。两排共用 Harness 目标，C 可参考下表分别设置两个命中区，避免中间空隙误触。E 使用近排上缘的 `Cue_Harness`。

| 网格 | 相对 Part_Harness 的中心 | 包围盒尺寸 |
| --- | --- | --- |
| WIREA 近排 | (0.00953, 0, −0.25723) | (0.40906, 0.01836, 0.03333) |
| WIREB 远排 | (−0.00953, 0, 0.25723) | (0.40906, 0.01836, 0.03333) |

编辑器中已检查姿态切换、撤销和复位，并对开盖、移机及拆线束路径做了网格抽样检查。工位共 482,537 个三角形。PICO Neo3 真机帧率、双眼显示、手柄输入与运行时流程仍待联调。
