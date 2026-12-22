#!/usr/bin/env bash
# Packs bam.generators.decorators.runtime (netstandard2.0 + net10.0) into the project's own bin/Release/.
# (Not ~/.bam/build/pack: that folder is shared by every checkout, so the newest package there could be another
# checkout's build; bamtk#330.)
# Pass --push with NUGET_API_KEY set to push the package to nuget.org.
set -euo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
project="$here/bam.generators.decorators.runtime/bam.generators.decorators.runtime.csproj"
out="$here/bam.generators.decorators.runtime/bin/Release"
version="$(dotnet msbuild "$project" -getProperty:PackageVersion -p:Configuration=Release -nologo | tr -d '[:space:]')"

dotnet pack "$project" -c Release -nologo -o "$out"
package="$out/bam.generators.decorators.runtime.$version.nupkg"
[ -f "$package" ] || { echo "pack-runtime: expected $package was not produced" >&2; exit 1; }
echo "packed: $package"

if [ "${1:-}" = "--push" ]; then
  : "${NUGET_API_KEY:?NUGET_API_KEY is not set}"
  dotnet nuget push "$package" --api-key "$NUGET_API_KEY" --source https://api.nuget.org/v3/index.json --skip-duplicate
fi
