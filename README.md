# Motion Media Saver

轻量的 Windows 桌面媒体保存工具（C# WinForms，零第三方依赖），支持保存：

- **静态图片**：下载后自动将 `.webp` 转换为 `.jpg`（调用 Windows 内置 WinRT `BitmapDecoder`）。
- **视频**：直接保存原画 `.mp4`。
- **动态照片（实况照片）** — 提供两个独立选项，可单独勾选或同时导出：
  - **安卓 Motion Photo (`MVIMG_*.jpg`)**：单文件标准封装（Google `MotionPhoto` / `MicroVideo` XMP 元数据 + 原始 MP4 字节流），传至安卓手机相册即可播放。
  - **苹果 Live Photo (`IMG_XXXX.JPG` + `IMG_XXXX.MOV`)**：自动生成相同 UUID `ContentIdentifier` 配对文件（JPEG 写入 Apple MakerNote `0x0011`，MOV 写入 `com.apple.quicktime.content.identifier`；若系统已安装 `ffmpeg` 会自动优先调用无损封装，未安装时使用内置纯 C# QuickTime `meta` 封装）。

## 特性

- 单文件 C# 源码编译，零外部强依赖（无需安装 Python、ffmpeg 或 Node.js）。
- 内置独立浏览器调试协议（CDP）自动化提取：粘贴分享链接或文案即可自动打开页面、翻页采集并下载合成。
- 使用独立的浏览器配置目录（`%APPDATA%\MotionMediaSaver\browser_profile`），不影响日常浏览器，登录状态可持久化复用。
- 内置本地监听接口（`http://127.0.0.1:18765/download`），也支持剪贴板 JSON 导入和可选的浏览器用户脚本（`browser_helper.user.js`）。

## 环境要求

- Windows 10 / 11（自带 .NET Framework 4.x 与 `csc.exe`）
- Microsoft Edge 或 Google Chrome
- （可选）`ffmpeg`：安装后苹果 Live Photo 导出会优先使用 `ffmpeg -c copy` 无损重封装

## 编译

在项目目录执行：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

编译后会生成 `MotionMediaSaver.exe`。

## 使用方式

1. 双击运行 `MotionMediaSaver.exe`（或直接从 Releases 下载编译好的可执行文件）。
2. 在顶部输入框粘贴目标页面链接或包含链接的分享文案。
3. 勾选需要的实况照片格式（安卓 Motion / 苹果 Live）。
4. 点击 **「解析并下载」**（或直接按回车）。
5. 程序会自动调起独立浏览器窗口提取媒体并保存至指定目录（默认为 `下载\MotionMedia`）。

## 免责声明

本工具仅供个人学习与备份交流使用，请勿用于任何侵犯版权或违反目标站点服务条款的用途。
