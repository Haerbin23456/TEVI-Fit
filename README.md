# TEVI Fit

让《TEVI》按你选择的分辨率直接渲染。文字和部分界面会更清晰，像素边缘也会更锐利。适用于 **Windows x64 · Steam 版 TEVI**。

[下载 0.5.1 Beta 玩家包](https://github.com/Haerbin23456/TEVI-Fit/releases/download/v0.5.1-beta/TEVI-Fit-0.5.1-beta.zip) · [所有版本](https://github.com/Haerbin23456/TEVI-Fit/releases) · [报告问题](https://github.com/Haerbin23456/TEVI-Fit/issues)

原版在 100% 渲染倍率下先画出 1280×720 的画面，再放大到显示分辨率。只调高显示分辨率，画面仍可能发糊。TEVI Fit 把分辨率选项整合进游戏原有的画面设置，默认让内部渲染尺寸和输出尺寸一致，最高支持 3840×2160。

## 同一帧，两个渲染分辨率

点开图片，按原始尺寸查看。手机或 GitHub 缩略图会缩小两边的差异。

### 游戏画面

可以对比左上角的状态栏、角色轮廓和栏杆边缘。

| 720p 渲染后放大 | 3200×1800 原生渲染 |
| :---: | :---: |
| [![游戏场景，720p 放大](docs/images/game-720.png)](docs/images/game-720.png) | [![游戏场景，原生 1800p](docs/images/game-native.png)](docs/images/game-native.png) |

### 物品菜单

看左侧说明文字的细笔画，再看右侧的物品名称。部分图标和背景仍受原始贴图精度限制。

| 720p 渲染后放大 | 3200×1800 原生渲染 |
| :---: | :---: |
| [![物品菜单，720p 放大](docs/images/menu-720.png)](docs/images/menu-720.png) | [![物品菜单，原生 1800p](docs/images/menu-native.png)](docs/images/menu-native.png) |

每组 PNG 都来自同一个游戏帧。截图工具保留原生画面，再用同一组相机以 1280×720 重绘，按游戏的过滤设置放大到 3200×1800。左图用于对比原版 100% 倍率的渲染尺寸，拍摄时插件仍在运行。截图工具不随插件发布。

部分美术贴图和预录视频只有 720p，放大后仍可能模糊。插件不会重绘素材或补出原图没有的细节。

## 安装

1. 退出游戏，下载上方的**玩家包**，完整解压后双击 **Setup.exe**。GitHub 的 Source code 压缩包仅供开发使用。
2. 核对自动识别的目录，点 **安装插件**。找不到游戏时，在 Steam 库右键 TEVI → 管理 → 浏览本地文件，把 TEVI.exe 拖进安装器。
3. 从 Steam 启动游戏，在画面设置中选 **无边框全屏 · 16:9 开启 · 分辨率自动 · 特效比例还原开启**，应用并确认。

安装器会复用兼容的 BepInEx 5。首次安装需要联网下载并校验加载器。若下载失败，请从 [BepInEx 官方发布页](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6) 下载 BepInEx_win_x64_5.4.23.6.zip，保持压缩包原样放在 Setup.exe 旁，再运行安装器。

已经使用 BepInEx 5 的玩家也可以下载 [纯插件包](https://github.com/Haerbin23456/TEVI-Fit/releases/download/v0.5.1-beta/TEVI-Fit-0.5.1-beta-plugin.zip)，将 TEVIFit.dll 放到游戏目录下的 BepInEx/plugins/TEVIFit/。两种安装方式选一种即可。

## 常见问题

**16:10 或超宽屏怎么设置？**

推荐保留 16:9，避免拉伸。3200×2000 屏幕会自动选 3200×1800，3440×1440 屏幕会选 2560×1440。多出的区域留黑。独占全屏只能选显卡提供的显示模式，档位不足时建议用无边框。

**切换全屏后画面还是糊怎么办？**

选择无边框和自动分辨率，再应用一次。0.5.1 会在无边框输出尺寸未生效时自动重试一次。高分辨率会增加显卡负担，掉帧时可手动降低一档。

**特效比例还原有什么用？**

让菜单模糊、护盾光晕和像素化演出的相对大小尽量接近原版。部分演出仍会主动降低分辨率。

**如何更新或停用？**

退出游戏后打开安装器。支持直接更新本项目发布的 0.4.0、0.4.1、0.5.0。选择“停用插件”会保留配置与备份。手动安装的用户只需移走对应的 TEVIFit.dll。详见[安装与配置说明](docs/使用说明.txt)。

## 兼容性与反馈

当前为测试版，开发基于 Steam Windows build 26941669。游戏更新可能改变菜单或渲染逻辑，尚未覆盖全部显卡和 DLC 流程。

反馈时请附游戏版本、显卡、桌面分辨率、显示模式、是否使用 DLC 和复现步骤。若方便，请提供 Player.log 中带有 [TEVI Fit] 和 outputMatch 的几行，省略个人路径、完整日志和存档。

## 从源码构建

需要 Windows、.NET Framework 4.x 的 C# 编译器、本机 TEVI 和 BepInEx 5。用 PowerShell 在仓库根目录执行下列命令，将示例路径换成本机目录。

~~~powershell
.\tools\build.ps1 -Game "D:\SteamLibrary\steamapps\common\TEVI" -Loader "D:\BepInEx" -Package
~~~

- Game 指向包含 TEVI.exe 的目录，Loader 指向包含 BepInEx/core 的目录。游戏已安装加载器时可省略 Loader。
- -Test 编译并运行离线测试。依赖本机游戏副本的菜单集成测试在缺少测试环境时会跳过。
- -Package 包含测试，生成的 ZIP 在 artifacts 下。仓库不含游戏 DLL 或第三方加载器。

## 许可

本项目是非官方玩家插件，与游戏开发商及发行商无隶属关系。插件和安装器源码采用 [MIT 许可证](LICENSE)。游戏截图中的角色、画面、商标及其他游戏素材归各自权利人所有，不包含在本项目的 MIT 授权范围内。
