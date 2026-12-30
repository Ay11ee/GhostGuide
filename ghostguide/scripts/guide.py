"""GhostGuide CLI. No input injection or screenshot collection."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import time

HERE = Path(__file__).resolve().parent
EXPECT = ("observe", "page", "dialog", "replace", "return", "collapse", "on", "off", "toggle", "select", "expand", "focus", "appears")


def build(source=HERE / "Guide.cs", gui=False):
    import ctypes
    # Stdio hosts often pass only a small allowlist of environment variables.
    buf = ctypes.create_unicode_buffer(1024)
    if not ctypes.windll.kernel32.GetWindowsDirectoryW(buf, len(buf)):
        raise ctypes.WinError()
    fx = Path(buf.value) / "Microsoft.NET/Framework64/v4.0.30319"
    os.environ.setdefault("SystemRoot", buf.value)
    if ctypes.windll.shell32.SHGetFolderPathW(None, 28, None, 0, buf):
        raise RuntimeError("Local application data directory unavailable")
    digest = hashlib.sha256(source.read_bytes()).hexdigest()[:20]
    cache = Path(buf.value) / "GhostGuide" / digest
    cache.mkdir(parents=True, exist_ok=True)
    exe = cache / (source.stem + ".exe")
    if exe.exists():
        return exe
    with tempfile.TemporaryDirectory(dir=cache) as tmp:
        output = Path(tmp) / exe.name
        refs = ["Accessibility", "System.Windows.Forms", "System.Drawing", "System.Web.Extensions"]
        wpf = ["WindowsBase", "UIAutomationClient", "UIAutomationTypes"]
        result = subprocess.run([
            fx / "csc.exe", "/nologo", "/codepage:65001", "/platform:x64",
            "/target:" + ("winexe" if gui else "exe"), "/out:" + str(output),
            *["/r:" + r + ".dll" for r in refs],
            *["/r:" + str(fx / "WPF" / (r + ".dll")) for r in wpf], source,
        ], capture_output=True, creationflags=subprocess.CREATE_NO_WINDOW, timeout=30)
        if result.returncode:
            raise RuntimeError(result.stdout.decode("mbcs", errors="replace"))
        try:
            output.rename(exe)
        except FileExistsError:
            pass
    return exe


def run(op, window=0, target="", action="", why="", expect="", name="", role="", seconds=45, label="", box=None, page_edits=False, page_only=False, result_label="", row_peer="", column_peer="", list_peer="", preserve_query=False):
    data = locals().copy()
    if expect == "observe" and (op != "step" or name or role or result_label or preserve_query):
        return {"status": "unsupported_target"}
    if preserve_query and (op!="step" or expect!="page"):
        return {"status":"unsupported_target"}
    if sum(map(bool, (row_peer, column_peer, list_peer))) > 1:
        return {"status": "unsupported_target"}
    if page_only and (op != "inspect" or not label.strip()):
        return {"status": "missing_condition"}
    if result_label and (op != "step" or expect != "page" or not result_label.strip() or not role.strip()):
        return {"status": "missing_condition"}
    if expect == "page" and role and not result_label:
        return {"status": "missing_condition"}
    if op == "step":
        if not (1 <= seconds <= 180 and expect in EXPECT and target and
                0 < len(action.strip()) <= 36 and 0 < len(why.strip()) <= 60 and
                not any(ord(c) < 32 for c in action + why)):
            return {"status": "invalid_step"}
    try:
        exe = build()
        started = time.monotonic()
        deadline = started + 5
        timeout = seconds+(96 if expect=="page" else 10) if op=="step" else 20
        while True:
            result = subprocess.run([exe], input=json.dumps(data).encode()+b"\n",
                                    stdout=subprocess.PIPE, timeout=timeout,
                                    creationflags=subprocess.CREATE_NO_WINDOW)
            rows = json.loads(result.stdout.decode("utf-8-sig"))
            unavailable = page_only and rows == {"status": "page_unavailable"}
            if unavailable:
                deadline = min(started+60, max(deadline, time.monotonic()+2))
            # A navigation can publish the destination shell before its
            # sidebar. Never substitute a different anchor or reissue a step.
            peer_pending = (page_only and (row_peer or column_peer or list_peer)
                            and rows == {"status": "unverified_peer"})
            retry = rows == [] or unavailable or peer_pending
            if op!="inspect" or not (page_edits or page_only) or not retry or time.monotonic()>=deadline:
                return rows
            time.sleep(.55 if unavailable else .35)
            timeout = max(1, min(20, started+60-time.monotonic()))
    except (subprocess.TimeoutExpired, ValueError):
        return {"status": "unverified"}


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    sub = p.add_subparsers(dest="op", required=True)
    sub.add_parser("windows")
    inspect = sub.add_parser("inspect")
    inspect.add_argument("window", type=int)
    inspect.add_argument("--label", default="")
    inspect.add_argument("--page-edits", action="store_true")
    inspect.add_argument("--page-only", action="store_true")
    inspect.add_argument("--row-peer", default="")
    inspect.add_argument("--column-peer", default="")
    inspect.add_argument("--list-peer", default="")
    step = sub.add_parser("step")
    step.add_argument("window", type=int)
    step.add_argument("target")
    step.add_argument("expect", choices=EXPECT)
    for k in ["action", "why", "name", "role", "label"]:
        step.add_argument("--"+k, required=k in ("action", "why"), default="")
    step.add_argument("--box", type=int, nargs=4)
    step.add_argument("--result-label", default="")
    step.add_argument("--row-peer", default="")
    step.add_argument("--column-peer", default="")
    step.add_argument("--preserve-query", action="store_true")
    step.add_argument("--list-peer", default="")
    step.add_argument("--seconds", type=int, default=45)
    sys.stdout.reconfigure(encoding="utf-8")
    print(json.dumps(run(**vars(p.parse_args())), ensure_ascii=False))
