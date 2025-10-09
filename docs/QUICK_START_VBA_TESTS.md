# Quick Start: Running Phase 3 VBA Tests

⚠️ **DEVELOPMENT ONLY** - See [ENABLING_VBA_TESTS.md](ENABLING_VBA_TESTS.md) for full security details

## Prerequisites

- Microsoft Access 2016+ installed
- Development machine only (NOT production!)

## Enable VBA Access (5 minutes)

1. Open Microsoft Access
2. Go to: **File → Options → Trust Center → Trust Center Settings**
3. Select: **Macro Settings**
4. Check: ☑ **"Trust access to the VBA project object model"**
5. Click **OK** twice
6. Close Access

## Run Tests

```bash
# All tests (including Phase 3)
dotnet test

# Only Phase 3 VBA tests
dotnet test --filter "FullyQualifiedName~Phase3IntegrationTests"
```

## Expected Results

```
Test Run Successful.
Total tests: 501
     Passed: 501
    Skipped: 0
 Total time: ~15-20 seconds
```

## Disable After Testing

1. Open Access
2. **File → Options → Trust Center → Trust Center Settings**
3. **Macro Settings**
4. Uncheck: ☐ "Trust access to the VBA project object model"
5. Click **OK** twice

---

**Full documentation:** [ENABLING_VBA_TESTS.md](ENABLING_VBA_TESTS.md)
