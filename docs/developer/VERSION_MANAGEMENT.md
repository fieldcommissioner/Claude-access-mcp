# Version Management

This document describes how to manage version numbers across the Access MCP Server project.

## Overview

Version numbers are maintained consistently across multiple files:
- `src/MS.Access.MCP.Server/MS.Access.MCP.Server.csproj` - .NET assembly version
- `packaging/manifest.json` - MCP package manifest
- `ROADMAP.md` - Project roadmap header
- `README.md` - Main documentation

## Versioning Scheme

We follow [Semantic Versioning 2.0.0](https://semver.org/):
- **MAJOR.MINOR.PATCH** (e.g., `1.0.5`)
- **MAJOR:** Breaking changes to the API or significant architectural changes
- **MINOR:** New features, backward-compatible additions
- **PATCH:** Bug fixes, documentation updates, backward-compatible changes

### Current Version Strategy

- `1.0.x` - Initial production release with bug fixes and minor improvements
- `1.1.x` - LLM context document and enhanced Claude integration
- `1.2.x` - Audit trail and security enhancements
- `2.0.x` - Major architectural changes or breaking API changes

## Local Version Bump

### Using PowerShell Script

```powershell
# Dry run (preview changes)
.\scripts\Update-Version.ps1 -NewVersion "1.0.5" -DryRun

# Apply changes
.\scripts\Update-Version.ps1 -NewVersion "1.0.5"

# Review changes
git diff

# Commit changes
git add -A
git commit -m "chore: bump version to 1.0.5"

# Tag release
git tag v1.0.5
git push origin master --tags
```

### Manual Update (Not Recommended)

If you need to manually update versions:

1. **Update .csproj:**
   ```xml
   <Version>1.0.5</Version>
   <FileVersion>1.0.5.0</FileVersion>
   ```

2. **Update manifest.json:**
   ```json
   "version": "1.0.5"
   ```

3. **Update ROADMAP.md:**
   ```markdown
   **Version:** 1.0.5
   ```

4. **Update README.md:** (if version is mentioned)
   ```markdown
   Version 1.0.5
   ```

## GitHub Actions Workflow

For automated version bumping via GitHub Actions:

### Via Web UI

1. Go to **Actions** tab in GitHub
2. Select **Version Bump** workflow
3. Click **Run workflow**
4. Enter new version (e.g., `1.0.5`)
5. Choose whether to create PR or commit directly
6. Click **Run workflow**

### Via GitHub CLI

```bash
# Direct commit to current branch
gh workflow run version-bump.yml -f version=1.0.5 -f create_pr=false

# Create pull request
gh workflow run version-bump.yml -f version=1.0.5 -f create_pr=true
```

## Release Process

1. **Update version numbers:**
   ```powershell
   .\scripts\Update-Version.ps1 -NewVersion "1.0.5"
   ```

2. **Review and commit:**
   ```bash
   git diff
   git add -A
   git commit -m "chore: bump version to 1.0.5"
   ```

3. **Tag release:**
   ```bash
   git tag v1.0.5 -a -m "Release v1.0.5: Sprint 2 Test Suite Remediation Complete"
   git push origin master --tags
   ```

4. **Create GitHub Release:**
   - Go to **Releases** on GitHub
   - Click **Draft a new release**
   - Select tag `v1.0.5`
   - Generate release notes
   - Publish release

5. **Update project boards/issues:**
   - Close completed milestone
   - Update project board status
   - Link release in relevant issues

## Troubleshooting

### Version Mismatch

If you find versions out of sync:

```powershell
# Check current versions
Get-Content src\MS.Access.MCP.Server\MS.Access.MCP.Server.csproj | Select-String "Version"
Get-Content packaging\manifest.json | Select-String "version"
Get-Content ROADMAP.md | Select-String -Pattern "Version:"

# Run script to sync
.\scripts\Update-Version.ps1 -NewVersion "1.0.5"
```

### Script Fails

If the Update-Version.ps1 script fails:

1. Check PowerShell execution policy:
   ```powershell
   Get-ExecutionPolicy
   Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope CurrentUser
   ```

2. Validate version format (must be X.Y.Z):
   ```powershell
   "1.0.5" -match '^\d+\.\d+\.\d+$'  # Should return True
   ```

3. Check file permissions (ensure files are not read-only)

## Files Managed by Version Script

The `Update-Version.ps1` script automatically updates:

1. **src/MS.Access.MCP.Server/MS.Access.MCP.Server.csproj**
   - `<Version>1.0.5</Version>`
   - `<FileVersion>1.0.5.0</FileVersion>`

2. **packaging/manifest.json**
   - `"version": "1.0.5"`

3. **ROADMAP.md**
   - `**Version:** 1.0.5`

4. **README.md**
   - Any version references (if present)

## Best Practices

1. **Always use the script:** Ensures consistency across all files
2. **Test with -DryRun first:** Preview changes before applying
3. **Commit version bumps separately:** Don't mix version bumps with feature changes
4. **Tag after version bump:** Create git tag immediately after version commit
5. **Document releases:** Update ROADMAP.md and create GitHub release notes
6. **Follow semver:** Choose version numbers according to change significance

## References

- [Semantic Versioning 2.0.0](https://semver.org/)
- [GitHub Releases](https://docs.github.com/en/repositories/releasing-projects-on-github/managing-releases-in-a-repository)
- [.NET Assembly Versioning](https://learn.microsoft.com/en-us/dotnet/standard/library-guidance/versioning)

---

**Last Updated:** 2025-10-10
**Current Version:** 1.0.5
