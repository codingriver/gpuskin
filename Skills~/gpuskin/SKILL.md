---
name: gpuskin
description: 在 Unity URP 中用 GPUSkin 烘焙或重烘焙 FBX 骨骼动画，用 GpuSkinPlayer 播放并挂接附件，诊断材质、纹理采样、骨骼通道及动作帧表问题。
---

# GPUSkin 烘焙、播放与修复

## 先确定烘焙目标

在 Unity 2022.3、URP 14 环境中打开 **Window → GPUSkin → 模型烘焙**。选择骨骼模型 FBX 和源材质；同一份配置中的 Mesh 共用该材质。动作可显式选择；留空时依次检查 Controller、同目录的角色动作 FBX、模型内嵌动作。动作名称须唯一，LOD 和动作需与模型骨架匹配。上半身播放配置 AvatarMask，挂武器时把对应骨骼路径加入绑点模板。[操作手册](../../Documentation~/QuickStart.md)

导出前用窗口输出预览核对目标资产；程序化烘焙时，将本次的 `BakeSettings` 传给 `GpuSkinBaker.OutputPath(settings)` 取得相同的路径。重烘焙时核实是原模型、原输出目录和角色键；批量烘焙时逐项核对。导出后展开数据资产，查看动作表、动画纹理、材质和各级 Mesh，重导后核对使用方仍引用预期对象。[路径与烘焙实现](../../Editor/Baking/GpuSkinBaker.cs)

## 验证播放和绑点

选择 **Window → GPUSkin → 示例 → 角色特效**，等待首次烘焙完成后进入 Play Mode。切换 Subject 的流光并与 Control 对照。千人场景使用同级的 **性能对比（1000 实例）**，可在两种 GPU 绘制路径间切换。验证自己的模型时给 GameObject 添加 `GpuSkinPlayer`，指定 Data，用动作表里的名称调用 `Play`。上半身动作使用第二个参数 true，结束用 `ClearUpperLayer()`。在附件上配置 `GpuSkinAttachment` 的播放器、已烘焙的路径和播放层；切换动作后观察附件是否随对应骨骼移动。[示例说明](../../Samples/Skel/README.md)

## 根据故障选择处理方式

先在 Editor 调用 `GpuSkinRepair.Check(data, repair: false)`，或使用 **资源检查与修复** 窗口检查选中的数据。保留异常原文和资产路径，再按检查结果处理。[检查实现](../../Editor/Repair/GpuSkinRepair.cs)

- 材质骨纹理绑定、骨骼数量参数或纹理 Point/Clamp 采样有误时，可通过修复操作重新绑定。修复还会重写 Mesh 的 UV4 平滑法线；若问题是描边异常，实际观察修复前后的描边，普通检查并未逐顶点验证 UV4。
- 缺少有效烘焙数据、骨骼索引或权重通道损坏、帧表超出纹理容量时，回到源模型和动作配置重新烘焙。修复或重烘焙后再次检查，并在原先出错的动作和播放层观察实际渲染。[纹理布局与 Mesh 通道](../../Documentation~/BakeFormat.md)

若 Skill 经客户端单独安装，以上链接以当前项目实际解析的 `io.github.codingriver.gpuskin` 包为准；在其包根内打开对应文档、源码或样例。
