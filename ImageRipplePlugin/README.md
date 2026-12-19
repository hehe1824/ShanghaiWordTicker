# 图片涟漪提醒

将 ClassIsland 原生上下课全屏涟漪提醒替换为自定义图片。

- 仍由 ClassIsland 原生上下课提醒流程触发。
- 仍通过原生 TopmostEffectWindow 播放，不另建窗口。
- 保留原生 RippleEffect 的 600 ms 缩放/透明度动画、缓动曲线和约 750 ms 完成时序。
- 图片可在插件设置页选择；插件会复制到自己的配置目录。
- 清除图片即可恢复原生纯色效果。

适配目标：ClassIsland 2.1.0.1，Plugin SDK 2.0.0.*，.NET 8。

实现通过替换 ITopmostEffectPlayer 服务代理，只拦截原生 RippleEffect；其他实现 INotificationEffectControl 的特效会原样转发。若运行时内部类型发生变化，代理会退回原生播放路径。
