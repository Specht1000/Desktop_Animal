#!/bin/sh
# Tests and a smoke run of the Mac/Linux app on a virtual X screen. Needs: .NET 8 SDK, xvfb, imagemagick.
# usage (from the project root): tests/linux.sh <output folder>
set -e
out="${1:?output folder}"
mkdir -p "$out"
dotnet test tests --nologo
dotnet build app/cross -c Release --nologo -v q
export DESKTOPANIMAL_DATA="$(mktemp -d)" DESKTOPANIMAL_SMOKE_WAIT=8
Xvfb :99 -screen 0 1280x720x24 >/dev/null 2>&1 &
xvfb=$!
export DISPLAY=:99
sleep 2
dotnet app/cross/bin/Release/net8.0/DesktopAnimal.dll --smoke "$out" > "$out/smoke.txt" 2>&1 &
app=$!
sleep 16
import -window root "$out/screen.png"
status=0
wait $app || status=$?
kill $xvfb
cat "$out/smoke.txt"
exit $status
