# Skel 示例

这个示例在同一场景中生成 40 × 25 个 Skeleton Warrior。FBX 模式通过 Animator 和 SkinnedMeshRenderer 播放动画，两种 GPUSkin 模式共享同一份烘焙资产，通过纹理读取骨骼姿态。GPUSkin SRP 使用逐实例材质和 DrawMesh，GPUSkin Instancing 使用共享材质和 DrawMeshInstanced。三种模式均使用 `Running_A`，每个角色包含 9 个网格、5,104 个三角形。

## 运行与测量

1. 在使用 URP 14 的 Unity 2022.3 工程中，选择 **Window → GPUSkin → 示例 → 性能对比（1000 实例）**。菜单首次烘焙，然后生成绑定好数据的 GPUSkin 预制体和千人场景。这个预制体也可以直接拖入其他场景。
2. 选中 Hierarchy 中的 `CrowdBenchmark`，点击 Play。在 Inspector 的 `Mode` 下拉框切换 **FBX**、**GPUSkin SRP** 和 **GPUSkin Instancing**。切换会销毁当前阵列，再生成 1000 个新实例。Instancing 模式需要设备支持 GPU Instancing。
3. 在三种模式下使用相同的 Game 视图分辨率、质量级别和渲染器配置。待阵列生成后预热至少 5 秒，再采集 300 帧，对比整帧、主线程和渲染线程的 P50/P95，以及 Draw Calls 和 SetPass Calls。用 Frame Debugger 检查 SRP Batch 与实例化绘制事件时，单独抓帧。运行期间示例关闭 VSync 和帧率上限，退出时恢复。相同几何在不同 Shader 和 URP Pass 中可能有不同的提交次数。

## 双角色特效对照

选择 **Window → GPUSkin → 示例 → 角色特效** 并播放。左侧 Subject、右侧 Control 共用 `Running_A` 和同一烘焙资产。选中 Subject，在 Skeleton Effects Sample 的 Overlay 切换流光、火焰、闪电或关闭。展开播放器的 Appearance 可调节染色、Rim、XRay 和描边。选择 Fire、启用 Rim，再将 Outline Mode 切到 Custom 即可预览三者叠加。场景生成在 `Assets/GPUSkinSamples/CrowdBenchmark/SkeletonWarrior_Effects.unity`。

火焰贴图 FireEmbers、电弧贴图 LightningArcs、扰动与溶解噪声 EffectNoise 和染色遮罩 Skel_TintMask 由本包为示例程序化绘制。RGB 遮罩按模型的调色板 UV 分区。火焰材质使用预乘透明混合，闪电材质使用遮罩与加法混合，流光沿用共享贴图 FlowBands。

## 预览角色流光

在 Play Mode 选择任一 GPUSkin 模式，展开阵列并选中一个骷髅实例，勾选其 Gpu Skin Player 的 **Effect Enabled**。该实例会在跑步时叠加 Skel_FlowOverlay 材质，取消勾选即可恢复。已生成过示例的工程可通过“性能对比（1000 实例）”补上预制体的材质引用。

## 资源与重新烘焙

模型位于 `Models/Skel.fbx`，贴图和材质分别位于 `Textures/` 和 `Materials/`。角色特效菜单只生成烘焙数据和双角色场景。`Generated/Skeleton_Warrior/Skeleton_Warrior.asset` 位于项目 Assets/GPUSkinSamples/CrowdBenchmark 下，包含 30 FPS 下的 212 帧，动画纹理为 512 × 256 RGBAHalf。保留的动作为 `Idle`、`Walking_A`、`Running_A`、`1H_Melee_Attack_Chop`、`1H_Melee_Attack_Stab`、`Hit_A` 和 `Death_A`。

选择 **Window → GPUSkin → 示例 → 烘焙示例模型** 更新已有资产。

模型和贴图来自 Kay Lousberg 的 *KayKit Character Pack: Skeletons (1.0)*，授权为 CC0。示例精简了动画并移除了头盔。见[随附许可](Models/KayKit-LICENSE.txt)。
