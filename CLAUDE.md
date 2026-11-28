# CLAUDE.md

@AGENTS.md

## Claude Code specifics

- Shared instructions live in `AGENTS.md` (imported above). Edit that file, not this one, so Copilot and Claude stay in sync.
- Nested folders have their own `AGENTS.md` and a `CLAUDE.md` that imports it. Claude loads them when you work in that folder.
- Skills: `.claude/skills/` (shared with Copilot). Subagents: `.claude/agents/` (Copilot uses `.github/agents/`, which has the same roles).
- MCP: the Aspire server from `.mcp.json` is enabled in `.claude/settings.json`.
