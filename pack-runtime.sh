#!/usr/bin/env bash
# Packs bam.generators.decorators.runtime (package BamToolkit.Generators.Decorators.Runtime; netstandard2.0 + net10.0) into the project's own bin/Release/.
# (Not ~/.bam/build/pack: that folder is shared by every checkout, so the newest package there could be another
# checkout's build; bamtk#330.)
# It only packs. Publishing goes through .github/workflows/pack-runtime.yaml alone, which waits for the owner's approval
# in the nuget environment and uses trusted publishing, so no key is needed or kept here (bam.generators#54).
set -euo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
project="$here/bam.generators.decorators.runtime/bam.generators.decorators.runtime.csproj"
out="$here/bam.generators.decorators.runtime/bin/Release"
version="$(dotnet msbuild "$project" -getProperty:PackageVersion -p:Configuration=Release -nologo | tr -d '[:space:]')"

dotnet pack "$project" -c Release -nologo -o "$out"
package="$out/BamToolkit.Generators.Decorators.Runtime.$version.nupkg"
[ -f "$package" ] || { echo "pack-runtime: expected $package was not produced" >&2; exit 1; }
echo "packed: $package"

