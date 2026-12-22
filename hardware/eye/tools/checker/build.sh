#!/bin/bash
# Builds the checker and keeps a copy of the source it was built from under ../builds/<the dll's hash>/, outside this
# project's folder, so the next build doesn't compile the copies as duplicate types.
# The dll's hash also embeds the pdb's path, so it is specific to the folder and the machine it was built on: a build
# here won't hash to 2aae01dd0636a0cf, the build every run in ../../runs/ names, though the source of that build is
# the same but for the route check's order list, which it read from a local folder of its own.
cd "$(dirname "$0")" && dotnet build check.csproj -c Release -o bin 2>&1 | grep -E " error |Build succeeded" || exit 1
H=$(sha256sum bin/check.dll | cut -c1-16); mkdir -p ../builds/$H && cp *.cs *.csproj ../builds/$H/ && echo "checker $H, source kept in tools/builds/$H"
