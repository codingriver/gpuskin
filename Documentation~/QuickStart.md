# 从 FBX 到运行时角色

1. 在 URP 工程打开 **Window → GPUSkin → 模型烘焙**，把骨骼模型 FBX 拖入 Model，指定 Source Material。每份配置对应一个材质，同材质的多个 Mesh 和子网格可以一起导出。
2. Clips 可以显式指定。留空时先使用 Controller 的动作，再按模型前缀发现同目录的 `角色@动作.fbx`，最后读取模型内嵌动作。所有动作应使用相同骨架和唯一的名称。FPS 默认为 30。
3. 可指定 LOD1、LOD2、上半身 AvatarMask、绑点模板、描边和特效材质。绑点路径相对于 FBX 根，骨骼名称唯一时可直接填写名称。LOD 模型应共享骨架层级。独立特效模型可勾选 Effect，流动速度、遮罩、噪声、扭曲和溶解可在生成的材质中调整。
4. 确认输出预览后点击 **开始烘焙**。默认目标是 `Assets/GPUSkinGenerated/<角色键>/<角色键>.asset`。展开此资产可见材质、动画纹理与各 LOD Mesh。重导使用原角色键和源 FBX，可保留对同名生成对象的引用。
5. 在 GameObject 上添加 **Gpu Skin Player**，将生成的数据拖入 Data，选择 Instancing 或 Srp Batcher。进入 PlayMode 后以 Initial Clip 或动作表首项开始播放。调用 `Play("Walk")` 切换全身，`Play("Attack", true)` 切换上半身，`ClearUpperLayer()` 恢复全身。附件通过 GpuSkinAttachment 指定播放器、路径及播放层。
6. 在 **绑点与配置** 中创建可保存的角色、批量配置及绑点模板，选中资产后用 Inspector 编辑。批量配置引用角色配置；在 **批量烘焙** 窗口核对所有输出路径后执行。**资源检查与修复** 支持材质参数、纹理过滤及 UV4 平滑法线；骨骼索引或帧表损坏时需要重新烘焙。

## 给角色叠加动态材质

在 GpuSkinPlayer 的 Effect Material 指定使用 CodingRiver/GPUSkin/Effect Shader 的透明材质，勾选 Effect Enabled，或调用 `player.SetEffect(true, flowMaterial)`。调用 `player.SetEffect(false)` 关闭，再用 `player.SetEffect(true)` 恢复上一次的材质。叠加层使用当前角色的网格、LOD、骨骼纹理和上下身动画帧。在 Instancing 路径下，启用 GPU Instancing 的特效材质按批绘制；其余情况使用逐实例材质。默认关闭叠加。

### 按实例调整外观

在 **Window → GPUSkin → 示例 → 角色特效** 进入 Play Mode。选中 `Subject`，在 **Skeleton Effects Sample → Overlay** 切换 None、Flow、Fire、Lightning。三种透明效果共用一个槽，可与 **Gpu Skin Player → Appearance** 的效果组合。

| 控件 | 用途 |
| --- | --- |
| Tint Enabled / Color / Strength | 以 0–1 强度混合染色。驱动强度淡入淡出即可做受击闪色。Tint Region 可选全身或 RGB 区域，烘焙设置的 Tint Mask 使用模型 UV0，按线性数据导入。缺少遮罩时三个通道均为白色。 |
| Rim Enabled / Color / Intensity / Edge Power | 在原表面叠加视角相关的边缘光。Edge Power 越大，发光越贴近轮廓。 |
| Xray Enabled / Color / Intensity | 使用相同的视角衰减，仅显示边缘着色。与 Rim 同开时优先显示 XRay，保留场景深度遮挡。 |
| Outline Mode / Color / Width | Baked 沿用资产描边，Off 关闭，Custom 按实例颜色和模型空间宽度绘制。无烘焙描边时，给 Outline Template 指定 GPUSkin/Outline 材质。 |

例如在运行时调用 `player.SetEffect(true, fireMaterial)`，设置 `player.appearance.rimEnabled = true` 和 `player.appearance.outlineMode = SkinOutlineMode.Custom`。三者可独立关闭，沿用当前动画帧和骨骼纹理。角色主材质使用 GPUSkin/Role；透明叠加和描边各增加一次对应网格的绘制。
