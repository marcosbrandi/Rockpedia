# Contributing to Rockpedia

Thank you for your interest in contributing to Rockpedia! This document provides guidelines and instructions for contributing to the project.

## Development Setup

Please see the [README.md](README.md) for detailed setup instructions. Make sure you have:

- .NET 10 SDK
- Docker Desktop
- Supabase CLI
- dotnet-ef tool

You can validate your setup by running:
```bash
./dev/validate-setup.sh
```

## Code Structure

- `src/Rockpedia.Web/` - Blazor WebAssembly frontend
- `src/Rockpedia.Shared.UI/` - Reusable Razor components
- `src/Rockpedia.Shared.Models/` - Shared data models and enums
- `src/Rockpedia.Api/` - Backend API with EF Core

## Making Changes

1. **Fork the repository** and create a new branch from `main`
2. **Make your changes** following the coding conventions below
3. **Test your changes** locally
4. **Commit your changes** with clear commit messages
5. **Push to your fork** and submit a pull request

## Coding Conventions

### C# / .NET
- Follow [Microsoft C# Coding Conventions](https://docs.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions)
- Use meaningful variable and method names
- Add XML documentation comments for public APIs
- Keep methods focused and small

### Blazor / Razor
- Component names should be PascalCase
- Use code-behind files (`.razor.cs`) for complex logic
- Keep razor markup clean and readable

### Database / EF Core
- Always create migrations for schema changes
- Test migrations locally before committing
- Use descriptive migration names

## Testing

Before submitting a PR:
1. Ensure the solution builds: `dotnet build`
2. Test locally with Supabase: `./dev/dev-start.sh`
3. Verify migrations work: `dotnet ef database update`
4. Test the seeder: `dotnet run -- seed`
5. Test the UI manually

## Pull Request Process

1. Update the README.md with details of changes if applicable
2. Ensure your PR description clearly describes the problem and solution
3. Reference any related issues in your PR description
4. Wait for review and address any feedback

## Reporting Issues

When reporting issues, please include:
- Clear description of the problem
- Steps to reproduce
- Expected vs actual behavior
- Environment details (.NET version, OS, etc.)
- Screenshots if applicable

## Feature Requests

We welcome feature requests! Please:
- Check if the feature has already been requested
- Describe the feature and its benefits clearly
- Explain how it fits with the project goals

## Questions?

Feel free to open an issue for questions or reach out to the maintainers.

Thank you for contributing! 🎸
