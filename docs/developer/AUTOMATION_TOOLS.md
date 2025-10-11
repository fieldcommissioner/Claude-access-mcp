# Automation Tools

This document describes the automation tools available for maintaining the Access MCP Server project.

## Tool Count Validation Test

**Location:** `tests/MS.Access.MCP.Server.Tests/McpSchemaValidationTests.cs`

**Test Method:** `ToolCount_ShouldMatchRoadmap()`

### Purpose

Automatically validates that the tool count documented in ROADMAP.md matches the actual number of implemented MCP tools. This prevents documentation drift and ensures the roadmap stays accurate.

### How It Works

1. **Reads ROADMAP.md** - Parses the markdown file to extract the tool count from the progress table
2. **Counts Actual Tools** - Uses reflection to count all methods decorated with `[McpServerTool]` attribute
3. **Compares and Validates** - Asserts that both counts match

### Example Output

```
✅ PASS: ToolCount_ShouldMatchRoadmap
   Expected: 68
   Actual: 68
```

### When It Fails

The test will fail in these scenarios:

1. **New tools added but roadmap not updated**
   ```
   Expected roadmap count: 68
   Actual implementation count: 70
   ❌ FAIL: Roadmap is out of date. Update ROADMAP.md tool count to 70.
   ```

2. **Roadmap updated incorrectly**
   ```
   Expected roadmap count: 72
   Actual implementation count: 68
   ❌ FAIL: Roadmap count is ahead of implementation.
   ```

### Running the Test

```powershell
# Run just this test
dotnet test --filter "FullyQualifiedName~ToolCount_ShouldMatchRoadmap"

# Run all schema validation tests
dotnet test --filter "FullyQualifiedName~McpSchemaValidationTests"
```

### Integration with CI/CD

This test runs automatically as part of the full test suite. Any tool count mismatch will cause CI builds to fail, preventing roadmap drift.

---

## Roadmap Update Script

**Location:** `scripts/Update-Roadmap.ps1`

### Purpose

Automates common ROADMAP.md maintenance tasks including version updates, phase completions, tool count changes, and milestone additions.

### Parameters

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `-NewVersion` | string | No | New version number to update to (e.g., "1.3.0") |
| `-MarkPhaseComplete` | string | No | Phase to mark as complete (e.g., "6.4") |
| `-UpdateToolCount` | switch | No | Flag to update tool count |
| `-NewToolCount` | int | Conditional* | New tool count (*required when `-UpdateToolCount` specified) |
| `-AddMilestone` | switch | No | Flag to add a new milestone |
| `-MilestoneText` | string | Conditional* | Milestone text (*required when `-AddMilestone` specified) |
| `-UpdateLastModified` | switch | No | Update "Last Updated" date to today |

### Usage Examples

#### 1. Version Bump

Update all version references in ROADMAP.md:

```powershell
.\scripts\Update-Roadmap.ps1 -NewVersion "1.3.0" -UpdateLastModified
```

**Changes:**
- Updates `**Version:** 1.2.0` → `**Version:** 1.3.0`
- Updates `**Current Version:** 1.2.0` → `**Current Version:** 1.3.0`
- Updates all `v1.2.0` references → `v1.3.0`
- Updates "Last Updated" date

#### 2. Mark Phase Complete

Mark a phase as 100% complete:

```powershell
.\scripts\Update-Roadmap.ps1 -MarkPhaseComplete "6.4"
```

**Changes:**
- Updates `**Status:** 🟡 IN PROGRESS` → `**Status:** ✅ **100% COMPLETE**`
- Changes phase status indicators

#### 3. Update Tool Count

Update the tool count in the progress table:

```powershell
.\scripts\Update-Roadmap.ps1 -UpdateToolCount -NewToolCount 72
```

**Changes:**
- Updates `| **TOTAL** | ... | **68/68** |` → `| **TOTAL** | ... | **72/72** |`
- Updates tool count mentions in milestone text
- Updates test assertion references

#### 4. Add Milestone

Add a new entry to Recent Milestones:

```powershell
.\scripts\Update-Roadmap.ps1 -AddMilestone -MilestoneText "**2025-10-15:** 🎉 **Phase 6.4 COMPLETE** - New reporting features (4 tools)"
```

**Changes:**
- Adds milestone to top of Recent Milestones section
- Maintains chronological order (newest first)

#### 5. Combined Updates

Multiple operations in one command:

```powershell
.\scripts\Update-Roadmap.ps1 `
    -NewVersion "1.3.0" `
    -UpdateToolCount -NewToolCount 72 `
    -AddMilestone -MilestoneText "**2025-10-15:** 🎉🎉🎉 **v1.3.0 RELEASE** - 4 new reporting tools (72 total)" `
    -UpdateLastModified
```

### Safety Features

#### Automatic Backup

The script automatically creates a backup before making changes:

```
Created backup: C:\...\ROADMAP.md.bak
```

**To restore from backup:**
```powershell
Copy-Item 'ROADMAP.md.bak' 'ROADMAP.md' -Force
```

#### Change Summary

The script provides a detailed summary of all changes:

```
=== Update Summary ===
✓ Updated version: 1.2.0 → 1.3.0
✓ Updated tool count: 68 → 72
✓ Added milestone entry
✓ Updated last modified date to 2025-10-15
```

#### Validation

The script validates:
- ROADMAP.md file exists
- Required parameters provided (e.g., `-NewToolCount` when `-UpdateToolCount` specified)
- Regex patterns match expected roadmap structure

### Error Handling

If the script encounters an error:

1. **Backup is preserved** - Original content safe in `.bak` file
2. **Error message displayed** - Clear description of what went wrong
3. **Changes rolled back** - Partial changes not committed

### Best Practices

1. **Always review changes** - Use `git diff` after running the script
2. **Commit separately** - Don't mix automated updates with manual changes
3. **Test before commit** - Run the tool count validation test after updates
4. **Use with CI/CD** - Incorporate into release workflows

---

## Workflow Integration

### Release Workflow

Typical release workflow using these automation tools:

1. **Complete implementation and tests**
   ```bash
   # All code complete, tests passing
   dotnet test --configuration Release
   ```

2. **Update roadmap automatically**
   ```powershell
   .\scripts\Update-Roadmap.ps1 `
       -NewVersion "1.3.0" `
       -MarkPhaseComplete "6.4" `
       -UpdateToolCount -NewToolCount 72 `
       -AddMilestone -MilestoneText "**$(Get-Date -Format 'yyyy-MM-dd'):** 🎉 **v1.3.0 RELEASE** - Phase 6.4 complete (4 new tools)" `
       -UpdateLastModified
   ```

3. **Validate tool count matches**
   ```bash
   dotnet test --filter "FullyQualifiedName~ToolCount_ShouldMatchRoadmap"
   ```

4. **Review and commit**
   ```bash
   git diff ROADMAP.md
   git add ROADMAP.md
   git commit -m "docs: Update ROADMAP.md for v1.3.0 release"
   ```

5. **Version bump and release**
   ```bash
   # Update .csproj version, build, tag, push
   ```

### CI/CD Integration

Add tool count validation to CI pipeline:

```yaml
# .github/workflows/test.yml
- name: Validate Roadmap Tool Count
  run: |
    dotnet test --filter "FullyQualifiedName~ToolCount_ShouldMatchRoadmap" --logger "console;verbosity=detailed"
```

This ensures:
- **Documentation stays current** - Automated validation on every commit
- **Pull requests verified** - Roadmap must match implementation
- **Release quality** - Can't ship with inaccurate documentation

---

## Future Enhancements

Potential improvements to automation:

1. **Version Bump Script** - Automated `.csproj` version updates
2. **Changelog Generation** - Auto-generate from git commits (already exists: `Generate-Changelog.ps1`)
3. **Release Notes Template** - Automated release notes creation
4. **Documentation Coverage** - Validate all tools documented in TOOLS_REFERENCE.md
5. **Cross-Reference Validation** - Ensure consistency across ROADMAP, CHANGELOG, README

---

## Troubleshooting

### Test Fails: "ROADMAP.md not found"

**Problem:** Test can't locate ROADMAP.md

**Solution:** Ensure working directory is project root:
```bash
cd "C:\path\to\Claude-Access-MCP"
dotnet test
```

### Script Fails: "Cannot find TOTAL line"

**Problem:** Regex pattern doesn't match roadmap structure

**Solution:** Verify ROADMAP.md format:
```markdown
| **TOTAL** | **✅ 100%** | **68/68** | **68/68** | **✅ 100%** (658/658+) |
```

The pattern requires:
- Bold "TOTAL" with `**`
- Checkmark emoji ✅
- Tool counts in `**68/68**` format

### Script Succeeds but Changes Wrong Lines

**Problem:** Multiple matches for pattern

**Solution:**
1. Review `ROADMAP.md.bak` - backup has original content
2. Restore: `Copy-Item ROADMAP.md.bak ROADMAP.md -Force`
3. Refine script regex patterns
4. Submit issue/PR with improved patterns

---

## Contributing

To improve these automation tools:

1. **Test additions** - Add more validation tests to `McpSchemaValidationTests.cs`
2. **Script enhancements** - Improve `Update-Roadmap.ps1` with new features
3. **Documentation** - Update this guide with new capabilities
4. **CI/CD integration** - Add automated checks to GitHub Actions workflows

**Submit PRs to:** `https://github.com/fieldcommissioner/Claude-access-mcp`

---

**Last Updated:** 2025-10-11
**Version:** 1.0.0
**Automation Coverage:**
- ✅ Tool count validation (test)
- ✅ Roadmap updates (script)
- ⏳ Version bumping (planned)
- ⏳ Documentation coverage (planned)
