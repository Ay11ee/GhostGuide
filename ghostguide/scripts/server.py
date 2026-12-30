"""Optional local stdio adapter. Install mcp>=2,<3 in the Python environment."""
from mcp.server.mcpserver import MCPServer
from guide import run

app = MCPServer("GhostGuide", instructions="Guide the human one action at a time. Observe the requested window with read-only host tools. Never operate it. Reassess from fresh evidence after each action. Only verified is tool-confirmed.")


@app.tool()
def windows():
    """List visible desktop window titles and handles. Scope to the requested app."""
    return run("windows")


@app.tool()
def inspect_window(window: int, label: str = "", page_edits: bool = False, page_only: bool = False,
                   row_peer: str = "", column_peer: str = "", list_peer: str = ""):
    """Inspect one authorized window. label matches name or a Chromium button/link caption.
    page_edits restricts to Chromium web inputs, retrying empty results briefly.
    page_only requires label and checks the foreground main document, excluding browser controls and embedded pages.
    For duplicate links, page_only with row_peer requires an exact, unique visible link in the same group and row.
    Use column_peer instead for a unique visible link in the same sidebar and aligned column.
    For a wrapping filter list, use list_peer for an exact link in the same list. Only one peer is allowed.
    Compare non-null linkGroup values to choose peers. differentPage compares the declared link to this document.
    Scripted panels can override a link. Verify the actual transition using a known marker.
    preservesQuery checks the same endpoint with all current query values retained, not applied filter state.
    Skip reachable=false. Null means unchecked. Use label for foreground web checks.
    Check role and unique target, since a text child can have the same caption."""
    return run("inspect", window, label=label, page_edits=page_edits, page_only=page_only,
               row_peer=row_peer, column_peer=column_peer, list_peer=list_peer)


@app.tool()
def guide_step(window: int, target: str, action: str, why: str, expect: str,
               name: str = "", role: str = "", seconds: int = 45, label: str = "", box: list[int] | None = None,
               result_label: str = "", row_peer: str = "", column_peer: str = "", list_peer: str = "",
               preserve_query: bool = False):
    """Mark one current ref. Explain action (<=36 chars), why (<=60).
    Repeat the inspect label. Expect on/off/toggle/select/expand/collapse/focus or appears (unique new raw name + role).
    page verifies an HTTPS navigation in the same Chromium window. For a Hyperlink leave name empty.
    With page, supply result_label and role together for a known, unique visible destination control.
    Repeat row_peer, column_peer or list_peer exactly for page, appears or observe if used during inspection.
    With a peer, appears requires a new unique marker within the same main HTTPS page.
    To add a filter without dropping prior query parameters use preserve_query=True with page.
    Stop on filter_conflict. A destination with a delayed body may take up to 90 seconds. Do not click again while waiting.
    Only contentVerified=true confirms that marker. Never guess a marker or drop it on failure.
    For a web ListItem/Text/Button/TabItem supply a known exact public same-origin path in name, no query or fragment.
    A verified URL alone does not establish page contents. Reinspect before each step. Stop on blocked_page or unexpected_page.
    dialog/replace/return require exact destination title in name. replace is for a sibling modal replacing the old one. Reinspect returned window.
    Optional box from inspect speeds live identity checks.
    For a known safe control with an unknown outcome, expect=observe (no name, role or result_label).
    This only marks the control. needs_review requires a fresh look at the screen, never implies success.
    For owned_dialog inspect the returned window. For menu_visible or list_visible inspect the expanded choices.
    Do not downgrade a failed check to observe. If no reliable target, provide one verbal direction.
    Wait for user action. ESC cancels.
    """
    return run("step", window, target, action, why, expect, name, role, seconds, label, box,
               result_label=result_label, row_peer=row_peer, column_peer=column_peer, list_peer=list_peer,
               preserve_query=preserve_query)


if __name__ == "__main__":
    app.run()
