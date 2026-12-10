# GPUSkin

GPUSkin 将 FBX 的骨骼动画烘焙为纹理，在 Unity URP 中通过 Shader 为网格顶点蒙皮。适合大量角色反复播放预制动作，也支持带骨骼动画的独立特效。多个实例可共用网格、动画纹理和动作表，各自选择播放帧和外观。

![两只 Skel 同步跑步，左侧角色叠加火焰，右侧保留基础材质](Documentation~/Media/skel-running.gif)

## 安装

使用 **Unity 2022.3 LTS、URP 14**。包名为 `io.github.codingriver.gpuskin`，运行时命名空间为 `CodingRiver.GpuSkin`。

在 **Window → Package Manager → +** 选择一种安装方式：

- **Add package from git URL**：输入 `https://github.com/codingriver/gpuskin.git`。私有仓库需要当前 Git 客户端具备读取权限。
- **Add package from disk**：选择本地包根目录的 `package.json`。

## 快速体验

打开 **Window → GPUSkin → 示例 → 角色特效**，等待首次烘焙后点击 **Play**。两只骷髅同步播放 `Running_A`。选中左侧 `Subject`，在 **Skeleton Effects Sample → Overlay** 切换流光、火焰或闪电，再展开 **Gpu Skin Player → Appearance** 调整边缘光、染色或描边。右侧 `Control` 可用于对照。

**性能对比（1000 实例）** 使用同一套 Skel 素材和烘焙数据。两个场景都能在首次打开时自动生成所需资产。手动点击 **烘焙示例模型** 可更新七个动作，完成后会在 Project 窗口选中生成的资产。宿主输出位于 `Assets/GPUSkinSamples/CrowdBenchmark/`。[示例操作与素材说明](Samples/Skel/README.md)

## 功能

| 环节 | 支持的操作 |
| --- | --- |
| 编辑器烘焙 | 单模型或批量烘焙，可指定动作片段、Animator Controller、采样率、LOD1/LOD2、上半身 AvatarMask 及绑点模板。按相同源模型和角色键重新烘焙可保留同名生成对象的引用。 |
| 动画播放 | `GpuSkinPlayer` 支持初始动作、播放速度、全身与上半身双层播放，按距离选择 LOD。附件可跟随烘焙的骨骼绑点。 |
| 绘制路径 | **Instancing** 按网格、材质等条件合批并上传实例帧参数，需要设备支持 GPU Instancing。**SrpBatcher** 路径使用逐实例材质和 SRP Batcher 兼容的 Shader。 |
| 角色外观与特效 | 每实例染色、RGB 区域遮罩、Rim、XRay 边缘着色、描边，以及一个透明材质叠加槽。示例提供流光、火焰和闪电材质。独立骨骼特效也可以用 Effect 材质烘焙。 |
| 检查与修复 | 检查生成资产，可修复材质绑定、纹理采样设置及 UV4 平滑法线。骨骼索引或帧表损坏时需要重新烘焙。 |

## 使用自己的模型

1. 打开 **Window → GPUSkin → 模型烘焙**，将带骨架的 FBX 拖到 **Model**，指定 **Source Material**。
2. 在 **Clips** 选择同一骨架的动画，或指定 Controller。根据需要设置采样率、LOD、上半身遮罩和绑点。
3. 点击 **开始烘焙**。默认输出为 `Assets/GPUSkinGenerated/<角色键>/<角色键>.asset`，展开后可查看网格、材质与动画纹理。
4. 创建 GameObject，添加 **Gpu Skin Player**，把生成资产拖入 **Data**，选择 **Render Path**，将 **Initial Clip** 设为资产中的动作名，然后点击 **Play**。

也可以在脚本中切换动作。以下脚本挂在带有 `GpuSkinPlayer` 的对象上，以 Skel 的动作为例：

```csharp
using CodingRiver.GpuSkin;
using UnityEngine;

[RequireComponent(typeof(GpuSkinPlayer))]
public class RunOnStart : MonoBehaviour
{
    void Start() => GetComponent<GpuSkinPlayer>().Play("Running_A");
}
```

上半身动作可通过 `Play(动作名, true)` 播放，用 `ClearUpperLayer()` 恢复全身动作；可用 `SetEffect(true, material)` 启用透明叠加。配置方法见[操作手册](Documentation~/QuickStart.md)。

## 1,000 实例性能实测

在同一个 40 × 25 阵列中播放 `Running_A`，每个角色包含 9 个网格、5,104 个三角形。在这台机器上，Animator 的 CPU 整帧耗时中位数为 **124.4 ms**，GPUSkin SRP 为 **31.0 ms**，Instancing 为 **17.5 ms**。Instancing 的 Draw Calls 中位数为 **23**。

![三种绘制模式的 CPU 整帧耗时 P50 和 P95，单位毫秒，越低越好](Documentation~/Benchmarks/skel-1000-frame-time.png)

| 模式 | CPU 整帧 P50 / P95（ms） | 主线程 P50 / P95（ms） | 渲染线程 P50 / P95（ms） | Draw Calls 中位数 | SetPass 中位数 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Animator + SkinnedMeshRenderer | 124.4 / 218.5 | 59.9 / 97.0 | 0.7 / 1.2 | 18,005 | 19 |
| GPUSkin SRP | 31.0 / 49.3 | 23.4 / 35.7 | 1.8 / 3.0 | 9,005 | 12 |
| GPUSkin Instancing | 17.5 / 39.0 | 11.1 / 17.4 | 1.6 / 3.6 | 23 | 6 |

**测试条件**：Windows 10、Core i7-6700K、GeForce GTX 970、Direct3D 11；Unity 2022.3.62f3c1 Editor Play Mode、URP 14.0.12、High Fidelity、Game 视图 1080 × 1920、VSync 关闭、帧率上限为 -1。三种模式各测两轮，第二轮反向切换。每次确认 1,000 个实例生成并预热至少 5 秒后，用 UPilot Profiler 逐帧采样，跳过采集开头 10 帧，取随后连续 300 帧；每种模式合并 600 帧计算分位数。P95 表示 95% 的采样帧耗时在该值以内。线程指标分别统计，不能相加得到整帧耗时。

这些是该 Editor 场景的 CPU 帧时间与渲染计数；GPU 耗时及目标设备 Player 性能需另行测量。可在 **Window → GPUSkin → 示例 → 性能对比（1000 实例）** 进入 Play，然后切换 `CrowdBenchmark.Mode` 复现。[逐轮结果与指标口径](Documentation~/Benchmarks/Skel-1000.md) · [1,800 帧原始指标 CSV](Documentation~/Benchmarks/skel-1000-frames.csv)

## 数据如何流向 Shader

```mermaid
flowchart LR
    A[FBX 网格、骨架与动画] --> B[编辑器逐帧烘焙]
    B --> C[网格 UV2 / UV3：骨骼编号与权重]
    B --> D[动画纹理：各帧的骨骼蒙皮矩阵]
    B --> E[动作表：起始帧、帧数和循环标记]
    E --> F[播放器选择当前帧]
    F --> G[Shader 读取矩阵并对顶点蒙皮]
    D --> G
    C --> G
```

一个角色的多段动作可共用同一张动画纹理。同一顶点的骨骼编号和权重在各段动作间复用，每顶点最多四个影响。模型和动作应使用相容的骨架；可播放动作取决于烘焙时选入的片段。透明叠加和描边会增加对应网格的绘制次数。[矩阵计算、纹理布局和绑点数据](Documentation~/BakeFormat.md)

## 素材与许可

Skel 模型及其原始调色板纹理来自 **Kay Lousberg** 的 *KayKit Character Pack: Skeletons (1.0)*，使用 CC0 许可。示例精简了骨骼动画，并自制了火焰、电弧、流光、噪声和染色遮罩贴图。KayKit 的 CC0 授权覆盖该素材包；本仓库当前未提供单独的代码许可证。[KayKit 许可原文](Samples/Skel/Models/KayKit-LICENSE.txt)

## 开发者工具

随包提供可供 AI 客户端读取或注册的 [GPUSkin Skill](Skills~/gpuskin/SKILL.md)。当包源码与 Unity 工程位于相邻目录时，可在宿主的 `Packages/manifest.json` 中使用以下依赖：

```json
"io.github.codingriver.gpuskin": "file:../../gpuskin"
```

Unity 内的包路径为 `Packages/io.github.codingriver.gpuskin/`。宿主需要使用包内测试程序集时，将包名加入宿主清单的 `testables` 数组。
