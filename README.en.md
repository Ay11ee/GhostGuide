# GhostGuide

**[Download the Windows Skill (ZIP, 30 KB)](https://github.com/Ay11ee/GhostGuide/releases/download/v0.1.10-beta/GhostGuide-Skill-0.1.10.zip)** · [Installation](#install-in-codex) · [简体中文](README.md)

Windows x64 · 0.1.10 Beta · [MIT](LICENSE)

**New to a website? Learn one step at a time, right on the page.**

Say you want to filter products by shipping location. You switch back from a tutorial, only to find that the filters look nothing like the screenshot. GhostGuide shows you what to do on the page you have open, so you can stop switching tabs to follow a guide.

Tell your AI assistant what you want to do, even if you're already halfway through. It explains where to click next and why. When GhostGuide can identify the target, it draws a green outline around it. You click, and the assistant checks what changed before continuing. You can learn Windows apps like Word and Excel the same way.

![Two Preview buttons trade places. The green outline follows the intended button to the right.](docs/demo.gif)

The GIF combines frames rendered by the included test window and overlay during a live run. The pointer and English captions were added for clarity. After the swap, the right-hand button produced the expected preview with column headings.

## Install in Codex

You need Windows x64, Python 3.10+ and .NET Framework 4.8. Extract the ZIP linked above and copy the entire `ghostguide` folder into `%USERPROFILE%\.codex\skills\`. Back up an existing installation first. Check that `%USERPROFILE%\.codex\skills\ghostguide\SKILL.md` exists. Start a new session, open the website and try this prompt.

> Use $ghostguide to show me how to filter products shipped from Zhejiang. I'm already on the results page. Start here, explain one step at a time and wait for me to click.

Keep the website in the foreground. Esc ends the current guide and can also affect the active app. Only one step can wait at a time. Your host must allow local execution. Visual reasoning requires read-only screen access through the host. Without it, the agent can use accessible controls or your description.

## Optional demo (full source required)

Use a regular interactive desktop on Windows 10 version 1703 or later, x64, with Python 3.10+ and .NET Framework 4.8 including the C# compiler. On first run, the helper compiles the bundled source into `%LOCALAPPDATA%\GhostGuide`.

[Download the ZIP](https://github.com/Ay11ee/GhostGuide/archive/refs/heads/main.zip), extract it and run this command from the repository root.

```powershell
python -X utf8 tests/demo.py
```

1. Check **包含列标题** (include column headings).
2. When the outline appears, click **交换按钮位置** (swap buttons).
3. Click the highlighted **预览** (preview). Check the terminal for both verification results.

The demo uses fixed Chinese prompts and needs no model or API key. In normal use, your host agent chooses each step from the current interface. No prerecorded workflow is required.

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
