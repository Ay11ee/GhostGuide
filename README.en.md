# GhostGuide

**Your agent highlights the next step. You do the clicking.** &nbsp; [简体中文](README.md) · [MIT](LICENSE) · Windows x64 · 0.1.10 Beta

Already halfway through a Word dialog and unsure what to click? Tell your agent what you want to achieve. It looks at the current window and explains one action at a time. When GhostGuide can identify the control, it draws a green outline and waits for you to act before checking the result.

![Two Preview buttons trade places. The green outline follows the intended button to the right.](docs/demo.gif)

The GIF combines frames rendered by the included test window and overlay during a live run. The pointer and English captions were added for clarity. After the swap, the right-hand button produced the expected preview with column headings.

## Try the demo

Use a regular interactive desktop on Windows 10 version 1703 or later, x64, with Python 3.10+ and .NET Framework 4.8 including the C# compiler. On first run, the helper compiles the bundled source into `%LOCALAPPDATA%\GhostGuide`.

[Download the ZIP](https://github.com/Ay11ee/GhostGuide/archive/refs/heads/main.zip), extract it and run this command from the repository root.

```powershell
python -X utf8 tests/demo.py
```

1. Check **包含列标题** (include column headings).
2. When the outline appears, click **交换按钮位置** (swap buttons).
3. Click the highlighted **预览** (preview). Check the terminal for both verification results.

The demo uses fixed Chinese prompts and needs no model or API key. In normal use, your host agent chooses each step from the current interface. No prerecorded workflow is required.

## Install in Codex

Copy the `ghostguide` folder into `%USERPROFILE%\.codex\skills\ghostguide`. Back up an existing installation first. Check that `SKILL.md` sits directly inside the destination folder. Start a new session, open Windows Calculator in Standard mode, clear the display and ask your agent:

> Use $ghostguide to teach me how to find the square root of 9 in Calculator. Highlight one step, explain why, and wait for me to click.

Keep Calculator in the foreground. Esc ends the current guide and can also affect the active app. Only one step can wait at a time. Your host must allow local execution. Visual reasoning requires read-only screen access through the host. Without it, the agent can use accessible controls or your description.

## What counts as success?

GhostGuide uses Windows UI Automation to identify controls and check their position and state. Window context and nearby labels help distinguish duplicate names. Hidden targets and unstable layouts can prevent highlighting.

Only `verified` confirms that the tool checked the outcome. A new dialog or an unfamiliar menu may return `needs_review`. The agent should inspect the current view before deciding how to proceed.

Individual tests covered Word page setup, Excel data validation, JD Help, Douban film reviews and Bilibili rankings. Excel popups that lose focus and web redirects can still require manual checks. Custom canvases, elevated windows and cross-process dialogs may be inaccessible. Mixed-DPI multi-monitor setups have limited test coverage.

## Privacy and permissions

The local helper does not connect to the network, record the screen or inject input. It briefly observes mouse press and release positions and control events. It cannot tell who generated the input. Window titles, visible labels and control IDs may reach your host's model or logs. Filtering password fields cannot protect private information in ordinary text. Avoid sensitive screens.

The host controls screen capture, retention and access to other tools. To restrict automation, expose only the three tools below and the read-only observation capabilities you need.

## Optional MCP integration and tests

The default CLI setup needs no MCP package. For stdio, run `python -m pip install "mcp>=2,<3"`. Set the client command to the absolute path of your Python interpreter. Pass `-X`, `utf8` and the absolute path of `ghostguide/scripts/server.py` as separate arguments. Allow 300 seconds and use the [agent instructions](ghostguide/SKILL.md). The server exposes only `windows`, `inspect_window` and `guide_step`.

Run these checks from the repository root on Windows. Keep the test windows in front. Only the final check requires the MCP package.

```powershell
python -X utf8 tests/test_page.py
python -X utf8 tests/regression.py
python -X utf8 tests/nested.py
python -X utf8 tests/test_mcp.py
```

[Report a misplaced highlight or skipped step](https://github.com/Ay11ee/GhostGuide/issues) with the application version, display scaling, starting screen, expected target and observed behavior. Redact screenshots before sharing.
