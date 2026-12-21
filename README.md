# Motion Media Saver

轻量的 Windows 桌面媒体保存工具（C# WinForms，零第三方依赖），支持保存：

- **静态图片**：下载后自动将 `.webp` 转换为 `.jpg`（调用 Windows 内置 WinRT `BitmapDecoder`）。
- **视频**：直接保存原画 `.mp4`。
- **动态照片（实况照片）**：自动下载封面与动态视频片段，注入标准 Google `MotionPhoto` / `MicroVideo` XMP 元数据并封装为安卓通用的 `MVIMG_*.jpg`，传至手机相册即可播放。

## 特性

- 单文件 C# 源码编译，无需安装 Python、ffmpeg 或 Node.js。
- 内置独立浏览器调试协议（CDP）自动化提取：粘贴分享链接或文案即可自动打开页面、翻页采集并下载合成。
- 使用独立的浏览器配置目录（`%APPDATA%\MotionMediaSaver\browser_profile`），不影响日常浏览器，登录状态可持久化复用。
- 内置本地监听接口（`http://127.0.0.1:18765/download`），也支持剪贴板 JSON 导入和可选的浏览器用户脚本（`browser_helper.user.js`）。

## 环境要求

- Windows 10 / 11（自带 .NET Framework 4.x 与 `csc.exe`）
- Microsoft Edge 或 Google Chrome

## 编译

在项目目录执行：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

编译后会生成 `MotionMediaSaver.exe`。

## 使用方式

1. 双击运行 `MotionMediaSaver.exe`。
2. 在顶部输入框粘贴目标页面链接或包含链接的分享文案。
3. 点击 **「解析并下载」**（或直接按回车）。
4. 程序会自动调起独立浏览器窗口提取媒体并保存至指定目录（默认为 `下载\MotionMedia`）。

### 选项说明

- **动态照片自动合成为安卓实况 JPG (`MVIMG_*.jpg`)**：默认开启。
- **静态 WebP 自动转 JPG**：默认开启。
- **同时保留动态 MP4 原文件**：默认关闭。

### 备用方式

- **用户脚本**：将 `browser_helper.user.js` 导入 Tampermonkey 等脚本管理器，在目标页面点击右下角悬浮按钮发送到本地下载器。
- **剪贴板导入**：在软件内点击「复制控制台提取代码」，在浏览器控制台执行后点击「从剪贴板导入 JSON 下载」。

## 免责声明

本工具仅供个人学习与备份交流使用，请勿用于任何侵犯版权或违反目标站点服务条款的用途。
