# 倩女幽魂

Unity 2D 叙事冒险练习，串联 NPC 对话、物品收集、描画任务和场景切换。

技术点

- Rigidbody2D 移动、地面检测和跳跃，结合 Animator 更新角色动作及朝向。
- ScriptableObject 配置双人对话，支持一次性对话、重复对话起点和剧情解锁传送。
- RenderTexture 自由绘画，支持 UI 与碰撞体输入；按目标笔触覆盖率和越界精度计算描画分数。
- 收集计数推进关卡，减速状态与材质渐变联动，配合死亡、复活事件。
- 多层视差背景、URP 溶解与燃烧边缘效果，以及可跳过的 VideoPlayer 开场视频。

使用 Unity 2022.3.17f1c1，依赖 URP 14.0.9、Cinemachine 2.9.7 和 TextMesh Pro。

克隆后用 Unity 打开工程，运行 `Assets/Scenes/StartScene.unity`。构建设置已包含开始场景和五个关卡，`DrawTest.unity` 用于单独测试画板。

第三方依赖及素材沿用各自原有许可。
