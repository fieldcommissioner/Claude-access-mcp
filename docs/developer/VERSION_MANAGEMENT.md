# Version Management

This document describes how to manage version numbers across the Access MCP Server project.

## Overview

Version numbers and metadata (dates, status) are maintained consistently across multiple files:
- `src/MS.Access.MCP.Server/MS.Access.MCP.Server.csproj` - .NET assembly version
- `packaging/manifest.json` - MCP package manifest
- `ROADMAP.md` - Version header, last updated date, footer metadata
- `README.md` - Version badge, quick stats, footer metadata
- `CONTRIBUTING.md` - Footer metadata
- `VERSION_MANAGEMENT.md` - Footer metadata (this file)
- `CHANGELOG.md` - Version comparison links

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

## Automated Version Management (v1.1.0+)

### Version Updates: Update-Version.ps1

The `Update-Version.ps1` script automatically updates version numbers, dates, and metadata across all project files.

```powershell
# Dry run (preview changes without modifying files)
.\scripts\Update-Version.ps1 -NewVersion "1.0.6" -DryRun

# Apply changes with today's date (auto-detected)
.\scripts\Update-Version.ps1 -NewVersion "1.0.6"

# Apply changes with specific date
.\scripts\Update-Version.ps1 -NewVersion "1.0.6" -Date "2025-10-15"

# Apply changes with explicit previous version
.\scripts\Update-Version.ps1 -NewVersion "1.0.6" -PreviousVersion "1.0.5"

# Review changes
git diff

# Commit changes
git add -A
git commit -m "chore: bump version to 1.0.6"

# Tag release
git tag v1.0.6 -a -m "Release v1.0.6"
git push origin master --tags
```

### What the Script Updates

The script automatically updates 8 categories of files:

1. **Assembly Version** (.csproj)
   - `<Version>` property
   - `<FileVersion>` property

2. **Package Manifest** (manifest.json)
   - `"version"` field

3. **ROADMAP.md**
   - Version header (line 3)
   - "Last Updated" date (line 4)
   - Footer version and date

4. **README.md**
   - Version badge (shields.io badge URL)
   - Quick Stats version line
   - Footer "Last Updated" and version

5. **CONTRIBUTING.md**
   - Footer "Last Updated" and version

6. **VERSION_MANAGEMENT.md** (this file)
   - Footer "Last Updated" and "Current Version"

7. **CHANGELOG.md**
   - Version comparison links (when previous version is known)

8. **Other Markdown Files**
   - Scans for version/date references (alerts if found)

### Manual Update (Not Recommended)

**WARNING:** Manual updates are error-prone and can lead to version inconsistencies. Always use the script unless absolutely necessary.

If you must manually update versions, update ALL of these locations:

1. **Update .csproj:**
   ```xml
   <Version>1.0.5</Version>
   <FileVersion>1.0.5.0</FileVersion>
   ```

2. **Update manifest.json:**
   ```json
   "version": "1.0.5"
   ```

3. **Update ROADMAP.md** (3 locations):
   ```markdown
   **Version:** 1.0.5 (line 3)
   **Last Updated:** 2025-10-10 (line 4)
   **Version:** 1.0.5 (footer, near end of file)
   ```

4. **Update README.md** (3 locations):
   ```markdown
   [![Version](https://img.shields.io/badge/version-1.0.5-blue)]()
   **Version:** 1.0.5 (Production Ready)
   **Last Updated:** 2025-10-10 (footer)
   ```

5. **Update CONTRIBUTING.md** (footer):
   ```markdown
   **Last Updated:** 2025-10-10
   **Version:** 1.0.5
   ```

6. **Update VERSION_MANAGEMENT.md** (footer):
   ```markdown
   **Last Updated:** 2025-10-10
   **Current Version:** 1.1.0
   ```

7. **Update CHANGELOG.md** (comparison links):
   ```markdown
   [1.0.5]: https://github.com/fieldcommissioner/Claude-access-mcp/compare/v1.0.4...v1.0.5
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

## Release Process (Enhanced in v1.1.0)

### Quick Release Steps

1. **Update version numbers:**
   ```powershell
   .\scripts\Update-Version.ps1 -NewVersion "1.1.0"
   ```

2. **Generate changelog** (v1.1.0+):
   ```powershell
   .\scripts\Generate-Changelog.ps1 -Since "v1.0.5" -Output file
   ```

3. **Review and commit:**
   ```bash
   git diff
   git add -A
   git commit -m "chore: bump version to 1.1.0"
   ```

4. **Tag and push** (triggers automated release):
   ```bash
   git tag v1.1.0 -a -m "Release v1.1.0: Context Documents + Enhanced Releases"
   git push origin master --tags
   ```

5. **Automated packaging** (v1.1.0+):
   - GitHub Actions workflow triggered by tag push
   - Creates MCPB package (Claude Desktop) with llm_context.md
   - Creates Claude Code package (.zip) with llm_context.md
   - Uploads both packages to GitHub Release
   - Generates enhanced release notes

6. **Verify release:**
   - Check GitHub Actions completed successfully
   - Download and test both packages
   - Verify installations in Claude Desktop and Claude Code

### Detailed Documentation

See [RELEASE_PROCESS_SUMMARY.md](RELEASE_PROCESS_SUMMARY.md) for complete release workflow.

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

The `Update-Version.ps1` script automatically updates the following files:

### 1. src/MS.Access.MCP.Server/MS.Access.MCP.Server.csproj
- `<Version>1.0.5</Version>` - Semantic version
- `<FileVersion>1.0.5.0</FileVersion>` - Assembly file version

### 2. packaging/manifest.json
- `"version": "1.0.5"` - MCP package version

### 3. ROADMAP.md (3 updates)
- **Line 3:** `**Version:** 1.0.5 (Status)`
- **Line 4:** `**Last Updated:** 2025-10-10`
- **Footer:** Version and date in final metadata section

### 4. README.md (3 updates)
- **Badge:** `[![Version](https://img.shields.io/badge/version-1.0.5-blue)]()`
- **Quick Stats:** `**Version:** 1.0.5 (Production Ready)`
- **Footer:** `**Last Updated:** 2025-10-10` and `**Version:** 1.0.5`

### 5. CONTRIBUTING.md (2 updates)
- **Footer:** `**Last Updated:** 2025-10-10`
- **Footer:** `**Version:** 1.0.5`

### 6. docs/developer/VERSION_MANAGEMENT.md (2 updates)
- **Footer:** `**Last Updated:** 2025-10-10`
- **Footer:** `**Current Version:** 1.1.0`

### 7. CHANGELOG.md (1 update)
- **Comparison links:** Adds new version link when previous version is known
  ```markdown
  [1.0.5]: https://github.com/fieldcommissioner/Claude-access-mcp/compare/v1.0.4...v1.0.5
  ```

### 8. Additional Checks
- Scans `docs/project/PROJECT_COMPLETE.md` and `docs/project/PHASE5_COMPLETE.md`
- Warns if version/date references found (may need manual review)

## Best Practices

1. **Always use the script:** Ensures consistency across all 7+ files
2. **Test with -DryRun first:** Preview changes before applying them
   ```powershell
   .\scripts\Update-Version.ps1 -NewVersion "1.0.6" -DryRun
   ```
3. **Let the script detect dates:** Omit `-Date` parameter to use today's date automatically
4. **Let the script detect previous version:** The script auto-detects from git tags
5. **Commit version bumps separately:** Don't mix version bumps with feature changes
6. **Tag after version bump:** Create git tag immediately after version commit
7. **Document releases:** Update CHANGELOG.md with release notes for the new version
8. **Follow semver:** Choose version numbers according to change significance
9. **Review before committing:** Always run `git diff` after the script to verify changes

## Common Workflows

### Standard Version Bump (Patch)
```powershell
# 1. Run script with dry run first
.\scripts\Update-Version.ps1 -NewVersion "1.0.6" -DryRun

# 2. Apply changes if everything looks good
.\scripts\Update-Version.ps1 -NewVersion "1.0.6"

# 3. Review changes
git diff

# 4. Commit and tag
git add -A
git commit -m "chore: bump version to 1.0.6"
git tag v1.0.6 -a -m "Release v1.0.6: Bug fixes"
git push origin master --tags
```

### Minor Version Bump (New Features)
```powershell
# Update to next minor version
.\scripts\Update-Version.ps1 -NewVersion "1.1.0" -DryRun
.\scripts\Update-Version.ps1 -NewVersion "1.1.0"

git add -A
git commit -m "chore: bump version to 1.1.0"
git tag v1.1.0 -a -m "Release v1.1.0: LLM Context Document"
git push origin master --tags
```

### Major Version Bump (Breaking Changes)
```powershell
# Update to next major version
.\scripts\Update-Version.ps1 -NewVersion "2.0.0" -DryRun
.\scripts\Update-Version.ps1 -NewVersion "2.0.0"

git add -A
git commit -m "chore: bump version to 2.0.0 - BREAKING CHANGES"
git tag v2.0.0 -a -m "Release v2.0.0: Major architectural changes"
git push origin master --tags
```

## References

- [Semantic Versioning 2.0.0](https://semver.org/)
- [GitHub Releases](https://docs.github.com/en/repositories/releasing-projects-on-github/managing-releases-in-a-repository)
- [.NET Assembly Versioning](https://learn.microsoft.com/en-us/dotnet/standard/library-guidance/versioning)

---

**Last Updated:** 2025-10-10
**Current Version:** 1.1.0
