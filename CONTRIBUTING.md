# Contributing to XpBatteryEmulator

Thank you for your interest in contributing to XpBatteryEmulator! This document provides guidelines and information for contributors.

## Code of Conduct

- Be respectful and inclusive
- Provide constructive feedback
- Focus on what is best for the community and project

## Getting Started

### Prerequisites

- .NET 10 SDK
- Git
- A code editor (Visual Studio, VS Code, or Rider recommended)
- (Optional) X-Plane 11 or later for integration testing

### Setting Up Development Environment

1. Fork the repository on GitHub
2. Clone your fork locally:
   ```bash
   git clone https://github.com/YOUR_USERNAME/XpBatteryEmulator.git
   cd XpBatteryEmulator
   ```

3. Add the upstream repository:
   ```bash
   git remote add upstream https://github.com/ORIGINAL_OWNER/XpBatteryEmulator.git
   ```

4. Restore dependencies and build:
   ```bash
   dotnet restore
   dotnet build
   ```

5. Run tests to verify setup:
   ```bash
   dotnet test
   ```

## Development Workflow

### Creating a Feature Branch

```bash
git checkout -b feature/your-feature-name
```

Use prefixes:
- `feature/` - New features
- `fix/` - Bug fixes
- `docs/` - Documentation changes
- `test/` - Test additions or modifications
- `refactor/` - Code refactoring

### Making Changes

1. **Write Code** - Follow existing code style and conventions
2. **Add Tests** - All new code should have unit tests
3. **Update Documentation** - Update README.md, code comments, and TESTS.md as needed
4. **Format Code** - Run `dotnet format` before committing

### Testing

```bash
# Run all tests
dotnet test

# Run specific test class
dotnet test --filter "BatterySimulatorTests"

# Run with verbose output
dotnet test --verbosity normal
```

Ensure:
- All existing tests pass
- New code has test coverage
- Tests are deterministic and don't require external dependencies

### Code Style

- Use C# naming conventions (PascalCase for classes/methods, camelCase for private fields)
- Add XML documentation comments for public APIs
- Keep methods focused and single-purpose
- Follow SOLID principles
- Use meaningful variable and method names

### Commit Messages

Write clear, descriptive commit messages:

```
Add battery thermal runaway detection

- Implement thermal runaway threshold checking
- Add tests for extreme temperature scenarios
- Update documentation with thermal limits
```

Format:
- First line: Brief summary (50 chars or less)
- Blank line
- Detailed description with bullet points if needed

## Pull Request Process

1. **Update Your Branch**
   ```bash
   git fetch upstream
   git rebase upstream/main
   ```

2. **Push Your Changes**
   ```bash
   git push origin feature/your-feature-name
   ```

3. **Create Pull Request**
   - Go to GitHub and create a PR from your branch
   - Provide a clear description of changes
   - Reference any related issues

4. **Code Review**
   - Address reviewer feedback
   - Keep the PR focused on a single concern
   - Be responsive to comments

5. **CI Checks**
   - Ensure all CI checks pass
   - Build must succeed on all platforms
   - All tests must pass
   - Code formatting must be correct

## What to Contribute

### High Priority

- Bug fixes
- Additional battery models (different chemistries)
- Performance optimizations
- Additional unit tests
- Documentation improvements

### Welcome Contributions

- New thermal models
- X-Plane dataref expansions
- CLI improvements
- Integration tests
- Example configurations

### Ideas for Major Features

- GUI configuration interface
- Real-time monitoring dashboard
- Historical data logging and analysis
- Multiple battery chemistry support
- Advanced failure mode simulation
- Integration with other X-Plane systems

## Reporting Bugs

### Before Submitting

- Check existing issues to avoid duplicates
- Verify the bug in the latest version
- Collect relevant information (OS, .NET version, X-Plane version)

### Bug Report Template

```markdown
**Description**
Clear description of the bug

**Steps to Reproduce**
1. Step one
2. Step two
3. ...

**Expected Behavior**
What should happen

**Actual Behavior**
What actually happens

**Environment**
- OS: [e.g., Windows 11]
- .NET Version: [e.g., 10.0.2]
- X-Plane Version: [e.g., 12.1.0]
- Project Version: [e.g., 1.0.0]

**Additional Context**
Any other relevant information
```

## Feature Requests

Feature requests are welcome! Please provide:
- Clear use case
- Expected behavior
- Potential implementation approach (if you have ideas)
- Willingness to contribute the implementation

## Questions?

- Open a GitHub Discussion for general questions
- Use Issues for bugs and feature requests
- Check existing documentation first

## License

By contributing, you agree that your contributions will be licensed under the same license as the project.

## Recognition

Contributors will be acknowledged in the project README and release notes.

Thank you for contributing to XpBatteryEmulator! 🚁⚡
