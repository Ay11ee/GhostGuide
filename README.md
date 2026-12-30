# GhostGuide

**让 AI 指给你看，自己动手学会。** &nbsp; [English](README.en.md) · [MIT](LICENSE) · Windows x64 · 0.1.10 Beta

忘了 Word 里怎么设置首页页眉？已经打开了一个弹窗，却不知道下一步该点哪里？告诉 Agent 你的目标。它从当前界面开始，一次解释一个动作和原因。能可靠定位时，GhostGuide 会在目标周围画绿框，等你操作后再检查结果。

![勾选列标题后，两个同名的预览按钮互换位置，绿框跟着目标移到右侧](docs/demo.gif)

上图来自项目自带的测试窗口，按实际运行状态合成，光标和英文说明为后加标注。演示刻意交换了两个同名按钮。点击右侧目标后，程序核验了“已生成带列标题的预览”。

## 先试一次

需要 Windows 10 1703 或更高版本、x64、Python 3.10+ 和 .NET Framework 4.8（含 C# 编译器）。在普通权限的交互式桌面运行。首次启动会将随附源码编译到 `%LOCALAPPDATA%\GhostGuide`。

[下载源码 ZIP](https://github.com/Ay11ee/GhostGuide/archive/refs/heads/main.zip) 并解压，双击 **体验引导.cmd**。也可以在仓库根目录执行以下命令。

```powershell
python -X utf8 tests/demo.py
```

1. 勾选“包含列标题”。
2. 等绿框出现，再点“交换按钮位置”。
3. 点击绿框现在指向的“预览”，在终端查看两步核验结果。

演示使用固定文案，无需模型或 API 密钥。日常使用时，由宿主 Agent 根据实时界面决定下一步，无需预录流程。

## 安装到 Codex

将仓库里的 `ghostguide` 目录复制到 `%USERPROFILE%\.codex\skills\ghostguide`，确保里面直接包含 `SKILL.md`。已有同名目录时先备份。开启新会话，打开 Windows 计算器，切换到标准模式并清零，然后试试这样说。

> 用 $ghostguide 教我用计算器求 9 的平方根。一次只告诉我一步，说明为什么，等我自己点。

让目标窗口保持在前台。按 Esc 可停止当前引导，应用本身也可能响应 Esc。一个会话同时只等待一步。宿主需要能运行本地程序，视觉分析还需要宿主提供只读画面。缺少画面时可依据控件信息或你的描述继续。

## 怎么判断这一步完成了

- 通过 Windows UI Automation 获取控件身份、位置和状态。重名时结合所在窗口与附近内容判断，位置不稳定或被遮挡时暂停标注。
- 结合目标上的操作和界面变化核验结果。只有 `verified` 表示工具已确认。遇到未知菜单或新弹窗，`needs_review` 提醒 Agent 重新看界面。
- 试过 Word 页面设置、Excel 数据验证、京东帮助中心、豆瓣影评和哔哩哔哩排行榜。Excel 下拉层失焦、网页重定向仍可能需要手动核对。画布、自绘控件、提权窗口和跨进程弹窗可能无法定位或核验。不同缩放比例的多屏组合尚未充分测试。

## 隐私与权限

本地引导程序不联网、不录屏、不注入鼠标或键盘输入。它短时观察鼠标按下、释放位置及控件事件，无法确认输入来自谁。窗口标题、可见文字与控件标识可能经宿主发送给模型或进入日志。密码框过滤无法覆盖普通文本中的隐私，请避开敏感页面。

宿主的截图、留存和其他操作权限由宿主控制。若需要限制代操作，请只开放下方三项工具及必要的只读观察能力。

## 可选 MCP 与开发

普通安装无需 MCP。需要 stdio 接入时，运行 `python -m pip install "mcp>=2,<3"`。客户端使用 Python 解释器绝对路径，参数依次为 `-X`、`utf8` 和 `ghostguide/scripts/server.py` 的绝对路径。建议超时 300 秒，配合 [引导规则](ghostguide/SKILL.md) 使用。仅提供 `windows`、`inspect_window` 和 `guide_step`。

在 Windows 上从仓库根目录运行以下测试。保持测试窗口在前台，最后一项需要 MCP 依赖。

```powershell
python -X utf8 tests/test_page.py
python -X utf8 tests/regression.py
python -X utf8 tests/nested.py
python -X utf8 tests/test_mcp.py
```

欢迎[反馈圈错、跳步或漏步](https://github.com/Ay11ee/GhostGuide/issues)。请提供应用版本、显示缩放、起始界面、预期目标和实际结果，截图请先打码。
