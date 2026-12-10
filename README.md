# GPUSkin
Unity 2022.3 和 URP 14 的骨骼动画纹理烘焙与播放包。包名 `io.github.codingriver.gpuskin`，运行时命名空间 `CodingRiver.GpuSkin`。

从 **Window → GPUSkin → 单角色导出** 打开烘焙器。独立项目可以通过 Package Manager 的 **Add package from disk** 选择本包的 `package.json`。从 Samples 导入 **Basic Playback** 后，直接打开 `Playback.unity` 并进入 PlayMode。场景中的 Role 使用 Instancing，Effect 使用 SRP Batcher 和特效材质。示例包含带有骨骼、权重和动作的 `Flag.fbx`。**Window → GPUSkin → 示例 → 生成播放场景** 可定位现有场景，也可在场景缺失时重新创建。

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
