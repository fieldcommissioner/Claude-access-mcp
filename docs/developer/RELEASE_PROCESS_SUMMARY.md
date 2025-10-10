# Release Process - Quick Reference

**Version:** 1.1.0 | **Last Updated:** 2025-10-10

---

## Quick Release Steps

### 1. Pre-Release
```bash
dotnet test                                      # All tests pass
dotnet build --configuration Release             # Build succeeds
pwsh ./scripts/mcp-build.ps1 &&  pwsh ./scripts/Restart-MCPServer.ps1  # Test via Claude Code
```

### 2. Version & Changelog
```powershell
pwsh ./scripts/Update-Version.ps1 -NewVersion "1.1.0"              # Update 8 files
pwsh ./scripts/Generate-Changelog.ps1 -Since "v1.0.5" -Output file # Generate changelog
git add -A && git commit -m "chore: bump version to 1.1.0"
```

### 3. Tag & Push
```bash
git tag v1.1.0 -a -m "Release v1.1.0 - Description"
git push origin master --tags  # Triggers automated release workflow
```

### 4. Verify Release
- GitHub Actions completes successfully
- Both packages uploaded (MCPB + Claude Code)
- Release notes generated correctly
- Test installations in both clients

---

## Automated Packaging (v1.1.0+)

**Triggered by:** Tag push (`v*.*.*`)

**Creates:**
1. **MCPB Package** (.mcpb) - Claude Desktop
   - Binary + dependencies + **llm_context.md**
2. **Claude Code Package** (.zip) - Claude Code
   - Binary + dependencies + .mcp.json + INSTALLATION.md + **llm_context.md**

**Both packages ship with llm_context.md for AI assistant guidance!**

---

## Scripts

| Script | Purpose |
|--------|---------|
| `Update-Version.ps1` | Update version in 8 files automatically |
| `Generate-Changelog.ps1` | Generate CHANGELOG.md from git commits |
| `.github/workflows/release.yml` | Automated multi-platform packaging |

---

## Release Checklist

- [ ] ✅ Tests pass (492/492)
- [ ] 📝 Version updated
- [ ] 📋 CHANGELOG.md updated
- [ ] 🏷️ Tag created and pushed
- [ ] ⚙️ GitHub Actions succeeded
- [ ] 📦 Both packages verified
- [ ] ✔️ Installations tested

---

**See Also:**
- [development_context.md](../../.claude/development_context.md) - Full development guide with detailed release process
- [VERSION_MANAGEMENT.md](VERSION_MANAGEMENT.md) - Version management details
