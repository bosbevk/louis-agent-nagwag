#!/bin/bash
# N14(b): builds the checker and keeps a copy of the source it was built from under builds/<the dll's hash>/
cd "$(dirname "$0")/src" && dotnet build -c Release -o ../bin 2>&1 | grep -E " error |Build succeeded" || exit 1
H=$(sha256sum ../bin/check.dll | cut -c1-16); mkdir -p ../builds/$H && cp *.cs *.csproj ../builds/$H/ && echo "checker $H, source kept in builds/$H"
