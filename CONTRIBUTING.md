# Contributing to Access MCP Server

Thank you for your interest in contributing to the Access MCP Server project! This guide will help you get started.

## Table of Contents

1. [Code of Conduct](#code-of-conduct)
2. [Getting Started](#getting-started)
3. [Development Workflow](#development-workflow)
4. [Coding Standards](#coding-standards)
5. [Testing Guidelines](#testing-guidelines)
6. [Documentation Requirements](#documentation-requirements)
7. [Submitting Changes](#submitting-changes)
8. [Review Process](#review-process)

---

## Code of Conduct

This project adheres to a professional and inclusive environment:

- **Be respectful** - Treat all contributors with respect and kindness
- **Be collaborative** - Work together towards common goals
- **Be constructive** - Provide helpful feedback and suggestions
- **Be professional** - Keep discussions focused on technical matters

---

## Getting Started

### Prerequisites

Before contributing, ensure you have:

- **Windows 10/11 (64-bit)** or Windows Server 2016+
- **[.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)** (x64)
- **[Git](https://git-scm.com/downloads)** for version control
- **[Microsoft Access Database Engine 2016+](https://www.microsoft.com/download/details.aspx?id=54920)** (64-bit)
- **[Microsoft Access 2016+](https://www.microsoft.com/microsoft-365/access)** (optional, for VBA/Forms testing)
- **PowerShell 5.1+** (included with Windows)

### Initial Setup

1. **Fork the repository** on GitHub:
   - Visit https://github.com/fieldcommissioner/Claude-access-mcp
   - Click "Fork" in the top right

2. **Clone your fork**:
   ```bash
   git clone https://github.com/YOUR-USERNAME/Claude-access-mcp.git
   cd Claude-access-mcp
   ```

3. **Add upstream remote**:
   ```bash
   git remote add upstream https://github.com/fieldcommissioner/Claude-access-mcp.git
   ```

4. **Bootstrap the environment**:
   ```powershell
   .\scripts\bootstrap.ps1
   ```

5. **Verify installation**:
   ```powershell
   .\scripts\maintenance\verify-install.ps1 -Detailed
   ```

---

## Development Workflow

### 1. Create a Feature Branch

```bash
# Update master branch
git checkout master
git pull upstream master

# Create feature branch
git checkout -b feature/your-feature-name
```

**Branch naming conventions:**
- `feature/` - New features (e.g., `feature/add-export-tool`)
- `fix/` - Bug fixes (e.g., `fix/connection-leak`)
- `docs/` - Documentation updates (e.g., `docs/improve-readme`)
- `refactor/` - Code refactoring (e.g., `refactor/service-layer`)
- `test/` - Test improvements (e.g., `test/add-integration-tests`)

### 2. Make Your Changes

```powershell
# Build the project
.\scripts\mcp-build.ps1

# Run tests
.\scripts\mcp-test.ps1

# Validate MCP protocol
.\scripts\validate-mcp.ps1
```

### 3. Commit Your Changes

Follow the [Conventional Commits](https://www.conventionalcommits.org/) format:

```
<type>(<scope>): <subject>

<body>

<footer>
```

**Types:**
- `feat` - New feature
- `fix` - Bug fix
- `docs` - Documentation changes
- `refactor` - Code refactoring
- `test` - Test additions or fixes
- `chore` - Maintenance tasks

**Example:**
```bash
git add src/MS.Access.MCP.Server/Tools/MyNewTool.cs
git commit -m "feat(tools): Add export_table_to_csv tool

Implements tool to export Access tables to CSV format.
- Supports custom delimiters
- Handles null values
- Includes escaping for special characters

Closes #123"
```

### 4. Keep Your Branch Updated

```bash
# Fetch latest changes
git fetch upstream

# Rebase on master
git rebase upstream/master

# Resolve conflicts if any, then:
git rebase --continue
```

### 5. Push Your Changes

```bash
git push origin feature/your-feature-name
```

---

## Coding Standards

### Mandatory Specifications (LAW)

All code **MUST** adhere to these specifications:

1. **[.claude/project specification.md](.claude/project%20specification.md)** - Technical architecture and patterns
2. **[.claude/dotnet and c# style guide.md](.claude/dotnet%20and%20c%23%20style%20guide.md)** - C# coding standards
3. **[.claude/mdk style guide.md](.claude/mdk%20style%20guide.md)** - Markdown documentation standards

### Key C# Standards

- **Naming:**
  - PascalCase for classes, methods, properties
  - camelCase for parameters, local variables
  - _camelCase for private fields
  - SCREAMING_SNAKE_CASE for constants

- **Structure:**
  - One class per file
  - Namespace matches directory structure
  - Organize using statements alphabetically

- **Error Handling:**
  - Use CallToolResultFactory for tool results
  - Use ValidationHelper for parameter validation
  - Provide helpful error messages

- **COM Interop:**
  - Always dispose COM objects with Marshal.ReleaseComObject
  - Use dynamic for COM types (no PIAs)
  - Implement IDisposable for services managing COM objects

### Code Quality Requirements

- **Zero compiler errors** - Build must pass
- **Zero compiler warnings** - Except approved nullable warnings in COM code
- **No emojis** - Unless explicitly requested
- **XML documentation** - For all public APIs
- **Unit tests** - For all new functionality

---

## Testing Guidelines

### Test Requirements

- **All new features require tests** - Aim for >80% coverage
- **Bug fixes require regression tests** - Prevent recurrence
- **Integration tests** - For database operations
- **Unit tests** - For business logic

### Running Tests

```powershell
# Run all tests
.\scripts\mcp-test.ps1

# Run specific test filter
.\scripts\mcp-test.ps1 -Filter "YourTestName"

# Run with code coverage
dotnet test --collect:"XPlat Code Coverage"
```

### Test Organization

- **Unit tests:** `tests/MS.Access.MCP.Server.Tests/`
- **Integration tests:** `tests/MS.Access.MCP.Server.Tests/Integration/`
- **Test naming:** `MethodName_Scenario_ExpectedResult`

**Example:**
```csharp
[Fact]
public void ConnectDatabase_WithValidPath_ReturnsSuccess()
{
    // Arrange
    var service = new OleDbService(_logger, _registry);
    var dbPath = "C:\\test.accdb";

    // Act
    var result = service.Connect(dbPath);

    // Assert
    Assert.True(result.IsSuccess);
}
```

### VBA Test Setup (Optional)

To run Phase 3 VBA tests, you must enable VBA project access:

1. Open Microsoft Access
2. Go to **File → Options → Trust Center → Trust Center Settings**
3. Select **Macro Settings**
4. Check: **"Trust access to the VBA project object model"**
5. Click **OK** twice

See [docs/QUICK_START_VBA_TESTS.md](docs/QUICK_START_VBA_TESTS.md) for details.

---

## Documentation Requirements

### Code Documentation

- **XML comments** for all public classes, methods, and properties
- **Inline comments** for complex logic
- **README updates** for new features

**Example:**
```csharp
/// <summary>
/// Connects to an Access database using the specified path.
/// </summary>
/// <param name="databasePath">Absolute path to the Access database (.accdb or .mdb)</param>
/// <returns>CallToolResult with connection key on success</returns>
[McpServerTool("connect_database", "Connect to an Access database")]
public async Task<CallToolResult> ConnectDatabase(
    [McpToolParameter("databasePath")] string databasePath)
{
    // Implementation
}
```

### User-Facing Documentation

When adding new tools or features, update:

1. **[docs/TOOLS_REFERENCE.md](docs/TOOLS_REFERENCE.md)** - Add tool documentation
2. **[README.md](README.md)** - Update tool count and feature list
3. **[ROADMAP.md](ROADMAP.md)** - Update implementation status
4. **[CHANGELOG.md](CHANGELOG.md)** - Add to [Unreleased] section

### Markdown Standards

Follow **[.claude/mdk style guide.md](.claude/mdk%20style%20guide.md)**:

- Use ATX-style headers (`#`, `##`, `###`)
- One blank line before and after headers
- Use fenced code blocks with language specifiers
- Use tables for structured data
- Keep lines under 120 characters (when practical)

---

## Submitting Changes

### Pull Request Process

1. **Ensure all tests pass**:
   ```powershell
   .\scripts\mcp-build.ps1 -Configuration Release -Clean
   .\scripts\mcp-test.ps1 -Configuration Release
   .\scripts\validate-mcp.ps1 -Configuration Release
   ```

2. **Update documentation**:
   - Add/update XML comments
   - Update relevant markdown files
   - Update CHANGELOG.md [Unreleased] section

3. **Push to your fork**:
   ```bash
   git push origin feature/your-feature-name
   ```

4. **Create Pull Request**:
   - Go to https://github.com/fieldcommissioner/Claude-access-mcp/pulls
   - Click "New Pull Request"
   - Select your fork and branch
   - Fill in the PR template (see below)

### Pull Request Template

```markdown
## Description
Brief description of what this PR does.

## Type of Change
- [ ] Bug fix (non-breaking change which fixes an issue)
- [ ] New feature (non-breaking change which adds functionality)
- [ ] Breaking change (fix or feature that would cause existing functionality to not work as expected)
- [ ] Documentation update

## Testing
- [ ] All existing tests pass
- [ ] New tests added for new functionality
- [ ] Manual testing performed

## Checklist
- [ ] Code follows the project style guides
- [ ] Self-review of code completed
- [ ] XML comments added to new code
- [ ] Documentation updated (README, TOOLS_REFERENCE, etc.)
- [ ] CHANGELOG.md updated in [Unreleased] section
- [ ] No compiler errors or warnings
- [ ] Commit messages follow Conventional Commits format

## Related Issues
Closes #(issue number)
```

---

## Review Process

### What to Expect

1. **Automated Checks** - CI/CD will run build and tests
2. **Code Review** - Maintainers will review your code
3. **Feedback** - You may be asked to make changes
4. **Approval** - Once approved, your PR will be merged

### Review Criteria

- **Functionality** - Does it work as intended?
- **Code Quality** - Does it follow standards?
- **Testing** - Are there adequate tests?
- **Documentation** - Is it well-documented?
- **Performance** - Are there performance concerns?
- **Security** - Are there security issues?

### Responding to Feedback

- **Be responsive** - Address feedback promptly
- **Be open-minded** - Consider suggestions carefully
- **Ask questions** - If feedback is unclear, ask
- **Make requested changes** - Commit to your branch and push

---

## Common Contribution Areas

### Easy Contributions (Good First Issues)

- **Documentation improvements** - Fix typos, clarify instructions
- **Test coverage** - Add tests for existing code
- **Examples** - Add usage examples
- **Bug fixes** - Fix reported issues

### Medium Contributions

- **Tool enhancements** - Improve existing tools
- **Performance optimizations** - Speed improvements
- **Error handling** - Better error messages
- **Logging improvements** - Enhanced diagnostics

### Advanced Contributions

- **New tools** - Implement new MCP tools
- **Architecture changes** - Service layer improvements
- **Cross-cutting concerns** - Security, monitoring, etc.
- **Platform support** - Extend platform compatibility

---

## Getting Help

### Resources

- **[Documentation Navigation](docs/NAVIGATION.md)** - Find relevant docs quickly
- **[Project Specification](.claude/project%20specification.md)** - Understand architecture
- **[ROADMAP.md](ROADMAP.md)** - See project status and plans
- **[GitHub Issues](https://github.com/fieldcommissioner/Claude-access-mcp/issues)** - Report bugs, request features

### Questions

- **GitHub Discussions** - For general questions (coming soon)
- **GitHub Issues** - For bug reports and feature requests
- **Code Reviews** - For implementation questions

---

## License

By contributing, you agree that your contributions will be licensed under the [MIT License](LICENSE).

---

## Recognition

Contributors will be recognized in:
- GitHub contributors list
- CHANGELOG.md (for significant contributions)
- Project documentation (where appropriate)

Thank you for contributing to Access MCP Server!

---

**Last Updated:** 2025-10-09
**Version:** 1.0.2
