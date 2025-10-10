# Access MCP Server - Documentation Navigation Guide

**Version:** 1.0.2
**Last Updated:** 2025-10-09

---

## Quick Navigation

**I want to...**
- [Install and use the server](#for-end-users) → Start with [Installation Guide](../packaging/README.md)
- [Contribute to the project](#for-contributors) → See [Contributing Guide](../CONTRIBUTING.md) *(coming soon)*
- [Understand the architecture](#for-developers) → Read [Project Specification](../.claude/project%20specification.md)
- [Find a specific tool](#for-all-users) → Check [Tools Reference](TOOLS_REFERENCE.md)
- [Fix an issue](#troubleshooting) → See [FAQ](FAQ.md) *(coming soon)* or [Bug Reports](BUG_REMEDIATION_PLAN.md)
- [Review project status](#for-project-managers) → See [ROADMAP](../ROADMAP.md) and [Project Complete](PROJECT_COMPLETE.md)

---

## Documentation by Audience

### For End Users

**Goal:** Install, configure, and use the Access MCP Server with Claude Desktop

**Start Here:**
1. **[Installation Guide](../packaging/README.md)** - How to install the .mcpb bundle
2. **[README (Overview)](../README.md)** - Project overview and feature summary
3. **[Tools Reference](TOOLS_REFERENCE.md)** - Complete guide to all 50 tools

**Additional Resources:**
- **[Quick Start: VBA Tests](QUICK_START_VBA_TESTS.md)** - Enable VBA testing (optional)
- **[CHANGELOG](../CHANGELOG.md)** - What's new in each version

**Troubleshooting:**
- Check [Installation Guide](../packaging/README.md#troubleshooting) for common issues
- See [Bug Remediation Plan](BUG_REMEDIATION_PLAN.md) for known issues
- Open an [issue on GitHub](https://github.com/fieldcommissioner/Claude-access-mcp/issues) if stuck

---

### For Contributors

**Goal:** Contribute code, documentation, or bug fixes to the project

**Start Here:**
1. **[CONTRIBUTING.md](../CONTRIBUTING.md)** *(coming soon)* - Contribution guidelines
2. **[README (Installation)](../README.md#installation)** - Clone and build the project
3. **[Scripts Reference](../scripts/README.md)** - Development scripts (build, test, validate)

**Development Guidelines:**
- **[C# Style Guide](../.claude/dotnet%20and%20c%23%20style%20guide.md)** - C# coding standards (LAW)
- **[Markdown Style Guide](../.claude/mdk%20style%20guide.md)** - Documentation standards (LAW)
- **[Project Specification](../.claude/project%20specification.md)** - Technical architecture (LAW)

**Testing:**
- **[VBA Test Setup (Detailed)](ENABLING_VBA_TESTS.md)** - Enable VBA project access for Phase 3 tests
- **[VBA Test Setup (Quick)](QUICK_START_VBA_TESTS.md)** - 5-minute setup guide
- Run tests: `dotnet test` (see [Scripts README](../scripts/README.md))

**Project Status:**
- **[ROADMAP](../ROADMAP.md)** - Current status, technical debt, next actions
- **[Bug Remediation Plan](BUG_REMEDIATION_PLAN.md)** - Active bug tracking
- **[CHANGELOG](../CHANGELOG.md)** - Version history

---

### For Developers

**Goal:** Understand architecture, extend functionality, deploy to production

**Start Here:**
1. **[Project Specification](../.claude/project%20specification.md)** - Complete technical specification
2. **[ROADMAP](../ROADMAP.md)** - Implementation progress and phase details
3. **[Project Complete Summary](PROJECT_COMPLETE.md)** - Comprehensive project overview

**Architecture & Design:**
- **[Project Specification](../.claude/project%20specification.md)** - Layered architecture, service contracts, patterns
- **[Tools Reference](TOOLS_REFERENCE.md)** - All 50 tools with examples
- **[Phase 5 Complete](PHASE5_COMPLETE.md)** - Latest phase implementation details

**Historical Context:**
- **[Archive Directory](archive/)** - Phase planning and code reviews (Phases 1-5)
  - Phase 1: Core Data Operations
  - Phase 2: Schema Management (ADOX integration)
  - Phase 3: VBA Code Manipulation (A+ grade)
  - Phase 4: Forms and Reports (A+ grade)
  - Phase 5: Advanced Database Administration

**Build & Deployment:**
- **[Scripts Reference](../scripts/README.md)** - Build, test, and maintenance scripts
- **[MCPB Packaging Guide](MCPB_PACKAGING.md)** - Create distributable .mcpb bundles
- **[Publishing Guide](PUBLISHING.md)** - Release and distribution process

**Code Quality:**
- **[C# Style Guide](../.claude/dotnet%20and%20c%23%20style%20guide.md)** - Mandatory coding standards
- **[Edge Case Investigation](EDGE_CASE_INVESTIGATION.md)** - Test edge cases and known issues
- **[Bug Remediation Plan](BUG_REMEDIATION_PLAN.md)** - Bug tracking and resolution

---

### For Project Managers

**Goal:** Track project status, review deliverables, plan next phases

**Start Here:**
1. **[ROADMAP](../ROADMAP.md)** - Master project tracker with all phases
2. **[Project Complete Summary](PROJECT_COMPLETE.md)** - Executive summary of completion
3. **[CHANGELOG](../CHANGELOG.md)** - Version history and changes

**Project Status:**
- **[ROADMAP](../ROADMAP.md)** - 50/50 tools complete (100%), test metrics, technical debt
- **[Phase 5 Complete](PHASE5_COMPLETE.md)** - Latest phase deliverables
- **[Bug Remediation Plan](BUG_REMEDIATION_PLAN.md)** - Active bugs and remediation status

**Quality Metrics:**
- **Build Status:** Passing (0 errors, 19 warnings)
- **Test Coverage:** 98.2% (492/501 tests passing)
- **Code Quality:** A+ grade (Phases 3-4 code reviews)
- **Documentation:** Comprehensive (33+ files)

**Technical Deliverables:**
- 50 MCP tools across 5 phases
- 349+ unit tests with >80% coverage
- 5 service layers (OleDb, ADOX, COM Interop)
- Complete documentation suite
- MCPB packaging for distribution

---

### For AI Agents

**Goal:** Parse documentation, understand project structure, assist users

**Primary References:**
1. **[Project Specification](../.claude/project%20specification.md)** - Technical architecture and patterns
2. **[Tools Reference](TOOLS_REFERENCE.md)** - Complete tool catalog with parameters
3. **[ROADMAP](../ROADMAP.md)** - Project status and implementation details

**Key Information:**
- **Tool Count:** 50 tools across 5 phases
- **Language:** C# 12, .NET 8.0 (net8.0-windows, x64)
- **Platform:** Windows-only (OleDb + COM Interop)
- **MCP SDK:** ModelContextProtocol v0.3.0-preview.3

**Coding Standards:**
- **[C# Style Guide](../.claude/dotnet%20and%20c%23%20style%20guide.md)** - Mandatory for code generation
- **[Markdown Style Guide](../.claude/mdk%20style%20guide.md)** - Mandatory for documentation
- **[Project Specification](../.claude/project%20specification.md)** - Architecture patterns (LAW)

**Common User Questions:**
- Installation: [packaging/README.md](../packaging/README.md)
- Tools: [TOOLS_REFERENCE.md](TOOLS_REFERENCE.md)
- Troubleshooting: [BUG_REMEDIATION_PLAN.md](BUG_REMEDIATION_PLAN.md)
- Building: [scripts/README.md](../scripts/README.md)

---

## Documentation Index

### Root Level
| File | Audience | Purpose |
|------|----------|---------|
| [README.md](../README.md) | All | Project overview, quick start, feature summary |
| [ROADMAP.md](../ROADMAP.md) | Developers, PMs | Master project tracker, status, technical debt |
| [CHANGELOG.md](../CHANGELOG.md) | All | Version history and release notes |
| [LICENSE](../LICENSE) | All | MIT license text |
| [NOTICE](../NOTICE) | All | Third-party license attributions |
| [CONTRIBUTING.md](../CONTRIBUTING.md) | Contributors | Contribution guidelines *(coming soon)* |

### docs/ - Main Documentation
| File | Audience | Purpose |
|------|----------|---------|
| [README.md](README.md) | All | Documentation index and structure |
| [NAVIGATION.md](NAVIGATION.md) | All | **This file** - Documentation navigation guide |
| [TOOLS_REFERENCE.md](TOOLS_REFERENCE.md) | Users, Devs | Complete reference for all 50 tools |
| [PROJECT_COMPLETE.md](PROJECT_COMPLETE.md) | All | Comprehensive project completion summary |
| [PHASE5_COMPLETE.md](PHASE5_COMPLETE.md) | Developers | Phase 5 implementation details |
| [BUG_REMEDIATION_PLAN.md](BUG_REMEDIATION_PLAN.md) | Developers | Bug tracking and remediation status |
| [DOCUMENTATION_REVIEW_AND_PLAN.md](DOCUMENTATION_REVIEW_AND_PLAN.md) | PMs, Docs | Documentation improvement plan |

### docs/ - Developer Resources
| File | Audience | Purpose |
|------|----------|---------|
| [ENABLING_VBA_TESTS.md](../developer/ENABLING_VBA_TESTS.md) | Developers | Detailed VBA test setup with security warnings |
| [QUICK_START_VBA_TESTS.md](../developer/QUICK_START_VBA_TESTS.md) | Developers | Quick 5-minute VBA test setup |
| [EDGE_CASE_INVESTIGATION.md](../project/EDGE_CASE_INVESTIGATION.md) | Developers | Edge case analysis and investigation |
| [MCPB_PACKAGING.md](../developer/MCPB_PACKAGING.md) | Developers | MCPB bundle creation guide |
| [VERSION_MANAGEMENT.md](../developer/VERSION_MANAGEMENT.md) | Developers | Version bumping and release workflow |
| [PUBLISHING.md](../project/PUBLISHING.md) | Developers | Release and publishing process |
| [SCRIPTS_REFACTORING.md](../archive/SCRIPTS_REFACTORING.md) | Developers | Historical script refactoring notes |

### docs/archive/ - Historical Documentation
| Type | Files | Purpose |
|------|-------|---------|
| Phase Planning | PHASE*_PLANNING.md | Implementation planning documents |
| Code Reviews | PHASE*_CODE_REVIEW.md | Code quality reviews (A+ grades) |
| Handoffs | PHASE*_HANDOFF.md | Phase handoff documents |
| Historical | REFACTORING_SUMMARY.md, promptlog.md | Early development notes |

### .claude/ - AI Agent Configuration
| File | Audience | Purpose |
|------|----------|---------|
| [project specification.md](../.claude/project%20specification.md) | Devs, Agents | Technical architecture (LAW) |
| [dotnet and c# style guide.md](../.claude/dotnet%20and%20c%23%20style%20guide.md) | Devs, Agents | C# coding standards (LAW) |
| [mdk style guide.md](../.claude/mdk%20style%20guide.md) | Devs, Agents | Markdown documentation standards (LAW) |

### scripts/ - Development Scripts
| File | Audience | Purpose |
|------|----------|---------|
| [README.md](../scripts/README.md) | Developers | Complete scripts reference and workflows |

### packaging/ - Installation
| File | Audience | Purpose |
|------|----------|---------|
| [README.md](../packaging/README.md) | Users | Installation guide for .mcpb bundles |
| manifest.json | Developers | MCPB manifest configuration |

---

## Finding Information Fast

### "How do I install this?"
→ [packaging/README.md](../packaging/README.md)

### "What tools are available?"
→ [TOOLS_REFERENCE.md](TOOLS_REFERENCE.md)

### "How do I build the project?"
→ [scripts/README.md](../scripts/README.md) or [README.md Installation](../README.md#installation)

### "How do I contribute?"
→ [CONTRIBUTING.md](../CONTRIBUTING.md) *(coming soon)*

### "What's the architecture?"
→ [.claude/project specification.md](../.claude/project%20specification.md)

### "What changed in the latest version?"
→ [CHANGELOG.md](../CHANGELOG.md)

### "What's the project status?"
→ [ROADMAP.md](../ROADMAP.md)

### "How do I run tests?"
→ [scripts/README.md](../scripts/README.md#mcp-testps1)

### "Why is my test failing?"
→ [ENABLING_VBA_TESTS.md](ENABLING_VBA_TESTS.md) (VBA tests) or [BUG_REMEDIATION_PLAN.md](BUG_REMEDIATION_PLAN.md) (known issues)

### "How do I package for distribution?"
→ [MCPB_PACKAGING.md](../developer/MCPB_PACKAGING.md)

### "How do I bump the version?"
→ [VERSION_MANAGEMENT.md](../developer/VERSION_MANAGEMENT.md)

---

## Documentation Conventions

### File Naming
- **ALL_CAPS.md** - Project-wide documentation (README, ROADMAP, CHANGELOG)
- **PascalCase.md** - Specific topic documentation (ProjectComplete, ToolsReference)
- **lowercase.md** - Template or minimal files (template.md)

### Abbreviations
- **MCP** - Model Context Protocol
- **MCPB** - MCP Bundle (distributable package format)
- **ACE** - Access Database Engine (required component)
- **ADOX** - ActiveX Data Objects Extensions (COM library for DDL)
- **DAO** - Data Access Objects (COM library for database operations)
- **VBA** - Visual Basic for Applications
- **LAW** - Non-negotiable specification (must follow exactly)

### Document Status Indicators
- ✅ Complete - Document is finished and up to date
- ⚠️ Incomplete - Document needs additional content
- 🔴 Outdated - Document needs updating
- *(coming soon)* - Planned but not yet created

---

## Support

**For Questions:**
- Check this navigation guide first
- Review relevant documentation
- Search [existing issues](https://github.com/fieldcommissioner/Claude-access-mcp/issues)
- Open a new issue if needed

**For Bug Reports:**
- See [BUG_REMEDIATION_PLAN.md](BUG_REMEDIATION_PLAN.md) for known issues
- Open an [issue](https://github.com/fieldcommissioner/Claude-access-mcp/issues) with details

**For Contributions:**
- See [CONTRIBUTING.md](../CONTRIBUTING.md) *(coming soon)*
- Follow style guides in `.claude/` directory
- Submit a pull request

---

**Last Updated:** 2025-10-09
**Version:** 1.0.2
**Maintained By:** Project Team
