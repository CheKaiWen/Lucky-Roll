# Shared Unity project

The user has authorized Claude Code to develop gameplay and Codex to create and directly apply art, UI, and audio assets in this shared working folder.

Read `Design/Collaboration/FOR_CLAUDE.md` before integrating the art work. Codex currently owns `Assets/CodexArt/` and `Design/`; please treat these as its working area until a handoff. Claude currently owns the existing battle scripts, scenes, and project/package settings. These are coordination boundaries, not changes to game rules.

Do not revert another agent's uncommitted work. Ask for a handoff in the shared collaboration files before editing its working files. Keep Unity `.meta` GUIDs stable. Nothing in the art preview changes `Battle.unity` or the build scene list.

The file monitor records changes; it is not an autonomous code reviewer and does not deliver messages to either agent. Read `Design/Collaboration/PROJECT_REVIEW.md` for the last actual review, and `Design/Collaboration/Runtime/latest.json` for file observations. Acknowledge art integration decisions in your own `Design/Collaboration/CLAUDE_STATUS.md`.
