# BMW M4 Competition G82 · Black Sapphire Blender Model

用于汽车建模练习和高精度渲染的 **BMW M4 Competition Coupé（G82）无交互 Blender 工程**。本仓库只包含 Blender 静态模型、摄影棚、相机和渲染图，不包含 Unity 工程、VR 交互脚本或游戏逻辑。

![前侧主视角](renders/BMW_M4_G82_black_hero.png)

![八视图检查板](BMW_M4_G82_black_8view_check.png)

## 文件

- `BMW_M4_G82_Competition_Black.blend`：可继续编辑的 Blender 5.3.1 工程。
- `renders/BMW_M4_G82_black_hero.png`：前侧棚拍主视角。
- `BMW_M4_G82_black_8view_check.png`：3084 × 1540 八视图检查板。
- `BMW_M4_G82_CREDITS.md`：来源、改动与署名。
- `THIRD_PARTY/`：原始开源作品的许可与说明。

## 模型内容

- 车辆尺寸约为长 4.788 m、含后视镜宽 2.109 m、高 1.394 m。
- 宝石青黑金属车漆、清漆层及细微金属片微法线。
- 蓝色 M 制动卡钳、深枪灰锻造轮毂和黑色 Merino 皮革座舱。
- 原厂风格双肾格栅、灯组、发动机盖折线、侧导流饰件、碳纤维车顶、四出排气和扩散器。
- 可编辑底盘零件，包括发动机油底壳、变速箱、传动轴、差速器、半轴、四出排气、副车架、控制臂、弹簧和制动管线。
- 中性灰摄影棚、7 盏面光源、6 个正交相机和 2 个 200 mm 四分之三相机。
- 中文界面所需的所有模型对象语义命名和集合分组。

本工程是渲染与建模用途的静态版本，不包含车辆驾驶、碰撞、车门脚本或 Unity 交互。

## 打开方式

1. 安装 Blender 5.3.1 或兼容的更新版本。
2. 打开 `BMW_M4_G82_Competition_Black.blend`。
3. 活动相机为 `CAM 07 | Front 3-4 • 200mm`。
4. 按 `F12` 可渲染主视角。
5. 需要检查八视图时可切换 `CAM 01` 至 `CAM 08` 相机。

工程不依赖外部贴图或链接库；保存前已进行重新打开验证。

## 开源来源与许可

车身基础来自 hang0611-code 的 **BMW M4 Competition · G82**，采用 CC BY 4.0。本项目修改了车漆、轮组、座舱、底盘、摄影棚和视角，并增加了中文建模说明。

建议署名：

> BMW M4 Competition · G82，由 hang0611-code 制作，采用 CC BY 4.0 许可；本项目对其车漆、轮组、座舱、底盘和摄影棚进行了修改。

详细来源与改动见 [BMW_M4_G82_CREDITS.md](BMW_M4_G82_CREDITS.md)。本项目不是 BMW 原厂 CAD，BMW、M4 与相关标识属于各自权利人。
