#!/usr/bin/env bash
# Rockpedia - Setup Validation Script
# This script checks if all required tools are installed

set -e

echo "🎸 Rockpedia Setup Validation"
echo "==============================="
echo ""

# Check .NET SDK
echo "Checking .NET SDK..."
if command -v dotnet &> /dev/null; then
    DOTNET_VERSION=$(dotnet --version)
    echo "✅ .NET SDK installed: $DOTNET_VERSION"
    if [[ "$DOTNET_VERSION" == 10.* ]]; then
        echo "   ✅ .NET 10 detected"
    else
        echo "   ⚠️  Warning: .NET 10 is recommended, found $DOTNET_VERSION"
    fi
else
    echo "❌ .NET SDK not found. Please install from https://dotnet.microsoft.com/"
    exit 1
fi
echo ""

# Check Docker
echo "Checking Docker..."
if command -v docker &> /dev/null; then
    DOCKER_VERSION=$(docker --version)
    echo "✅ Docker installed: $DOCKER_VERSION"
else
    echo "❌ Docker not found. Please install from https://www.docker.com/get-started"
    exit 1
fi
echo ""

# Check Supabase CLI
echo "Checking Supabase CLI..."
if command -v supabase &> /dev/null; then
    SUPABASE_VERSION=$(supabase --version)
    echo "✅ Supabase CLI installed: $SUPABASE_VERSION"
else
    echo "❌ Supabase CLI not found. Install with:"
    echo "   - macOS: brew install supabase/tap/supabase"
    echo "   - npm: npm i -g supabase"
    exit 1
fi
echo ""

# Check dotnet-ef tool
echo "Checking dotnet-ef tool..."
if dotnet tool list -g | grep -q dotnet-ef; then
    EF_VERSION=$(dotnet tool list -g | grep dotnet-ef | awk '{print $2}')
    echo "✅ dotnet-ef installed: $EF_VERSION"
else
    echo "❌ dotnet-ef not found. Install with:"
    echo "   dotnet tool install --global dotnet-ef"
    exit 1
fi
echo ""

# Check if solution builds
echo "Checking if solution builds..."
if dotnet build --verbosity quiet > /dev/null 2>&1; then
    echo "✅ Solution builds successfully"
else
    echo "❌ Solution build failed. Run 'dotnet build' for details."
    exit 1
fi
echo ""

echo "==============================="
echo "✨ All checks passed!"
echo ""
echo "Next steps:"
echo "1. Run: ./dev/dev-start.sh"
echo "2. Configure user secrets (see README.md)"
echo "3. Run: cd src/Rockpedia.Api && dotnet ef database update"
echo "4. Run: cd src/Rockpedia.Api && dotnet run -- seed"
echo "5. Run: cd src/Rockpedia.Web && dotnet run"
echo ""
