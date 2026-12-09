# 从 FBX 到运行时角色

1. 在 URP 工程打开 **Window → GPUSkin → 单角色导出**，把骨骼模型 FBX 拖入 Model，指定 Source Material。每份配置对应一个材质，同材质的多个 Mesh 和子网格可以一起导出。
2. Clips 可以显式指定。留空时先使用 Controller 的动作，再按模型前缀发现同目录的 `角色@动作.fbx`，最后读取模型内嵌动作。所有动作应使用相同骨架和唯一的名称。FPS 默认为 30。
3. 可指定 LOD1、LOD2、上半身 AvatarMask、绑点模板、描边和特效材质。绑点路径相对于 FBX 根，骨骼名称唯一时可直接填写名称。LOD 模型应共享骨架层级。独立特效模型可勾选 Effect，流动速度、遮罩、噪声、扭曲和溶解可在生成的材质中调整。
4. 确认输出预览并导出。默认目标是 `Assets/GPUSkinGenerated/<角色键>/<角色键>.asset`。展开此资产可见材质、动画纹理与各 LOD Mesh。重导使用原角色键和源 FBX，可保留对同名生成对象的引用。
5. 在 GameObject 上添加 **Gpu Skin Player**，将生成的数据拖入 Data，选择 Instancing 或 Srp Batcher。进入 PlayMode 后以 Initial Clip 或动作表首项开始播放。调用 `Play("Walk")` 切换全身，`Play("Attack", true)` 切换上半身，`ClearUpperLayer()` 恢复全身。附件通过 GpuSkinAttachment 指定播放器、路径及播放层。
6. 在 **绑点与配置** 中创建可保存的角色、批量配置及绑点模板，选中资产后用 Inspector 编辑。批量配置引用角色配置；在 **批量导出** 窗口核对所有输出路径后执行。**资源检查与修复** 支持材质参数、纹理过滤及 UV4 平滑法线；骨骼索引或帧表损坏时需要重新烘焙。
