# GPUSkin
Unity 2022.3 和 URP 14 的骨骼动画纹理烘焙与播放包。包名 `io.github.codingriver.gpuskin`，运行时命名空间 `CodingRiver.GpuSkin`。

通过 Package Manager 的 **Add package from disk** 选择本包的 `package.json`。模型烘焙工具位于 **Window → GPUSkin → 模型烘焙**。

在 **Window → GPUSkin → 示例** 选择角色特效或性能对比，打开后点击 Play。示例菜单直接读取包内 Samples 源资产，首次烘焙到项目的 Assets/GPUSkinSamples，再次打开会复用已有数据。两个场景共用骷髅的烘焙数据。选择 **示例 → 烘焙示例模型** 可单独生成或更新数据，完成后在 Project 窗口选中结果，当前场景保持打开。

- **角色特效** 并排播放两只跑步骷髅。在 `Subject` 上选择流光、火焰或闪电，展开播放器的 Appearance 调节染色、边缘光和描边。右侧 `Control` 保留原始外观。
- **性能对比（1000 实例）** 展示 1,000 个 Skeleton Warrior 同时跑步。在 CrowdBenchmark 的 Mode 字段切换 FBX、GPUSkin SRP 和 GPUSkin Instancing。[操作与授权](Samples/Skel/README.md)

[操作手册](Documentation~/QuickStart.md) · [数据格式](Documentation~/BakeFormat.md)

## Agent Skill

可让 AI 直接阅读随包提供的 [gpuskin Skill](Skills~/gpuskin/SKILL.md)。若客户端支持注册 Skill 目录，将本包的 `Skills~/gpuskin/` 注册后即可按短名调用。例如：

> 使用 `$gpuskin`，把角色 FBX 烘焙为 GPU 动画，在 URP 中播放并验证武器绑点。

### 使用相邻目录中的源码

当 Unity 工程和 `gpuskin/` 位于同一父目录时，在工程的 `Packages/manifest.json` 的 `dependencies` 中添加以下条目。Unity 从该清单所在的 `Packages/` 目录解析相对路径。

```json
"io.github.codingriver.gpuskin": "file:../../gpuskin"
```

Unity 内的资源路径仍为 `Packages/io.github.codingriver.gpuskin/`。宿主测试需要引用 `CodingRiver.GpuSkin.Tests` 时，将包名加入同一清单的 `testables` 数组。
