# ACCESS MCP SERVER v2 - SESSION STATE
**Last Updated**: YYYY-MM-DD HH:MM:SS PST  
**Active Instance**: [Claude Desktop | Claude Code]  
**Session ID**: YYYYMMDD-HHMM

---

## 🎯 CURRENT STATUS
**Phase**: [Foundation | Phase 1 | Phase 2 | Phase 3 | Phase 4 | Phase 5]  
**Task**: [Brief description of what we're working on]  
**Progress**: [X/Y tools complete | Specific milestone]  
**Blockers**: [None | List any blockers]

---

## ✅ LAST COMPLETED (Since Last Transfer)
- [HH:MM] [Action completed]
- [HH:MM] [Action completed]
- [HH:MM] [Action completed]

---

## 🔄 NEXT ACTIONS (For Receiving Instance)
**Immediate**: [Single clear task]  
**Then**: [Follow-up task]  
**Context**: [Essential info for next task]  
**Verification**: [How to verify success]

---

## ⚠️ CRITICAL INFO
- [Any critical constraints or requirements]
- All logging MUST use ILogger → stderr only
- Connection strings in appsettings.json, NOT hardcoded
- CallToolResult requires Type = "text" on all ContentBlocks
- Build: `.\scripts\build.ps1` | Test: `.\scripts\test.ps1`

---

## 📁 MODIFIED FILES (This Session)
- [path/to/file.cs] ([NEW | MODIFIED | DELETED], [line count], [brief description])
- [path/to/file.cs] ([NEW | MODIFIED | DELETED], [line count], [brief description])

---

## 🐛 KNOWN ISSUES
[None currently | List issues]
- [Issue description] - Affects: [scope] - Needs: [resolution approach]

---

## 💡 DECISIONS MADE
1. [Decision with rationale]
2. [Decision with rationale]
3. [Decision with rationale]

---

## 📝 HANDOFF NOTES
[Add any specific context the next instance needs to know]

---

## 🔧 INSTANCE-SPECIFIC NOTES

### For Claude Desktop:
- Has full conversation history
- Can read/write all files  
- Primary for architecture decisions
- Owns final code review

### For Claude Code:
- Terminal access for build/test
- File editing in VS Code
- Quick iteration on implementation
- Owns compilation verification

---

_Next instance: Read this file first, acknowledge receipt, update "Active Instance" and "Last Updated" headers_