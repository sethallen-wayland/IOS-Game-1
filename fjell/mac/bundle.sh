#!/bin/sh
# Makes build/Meridian.app stand on its own on any Mac: SDL and the .NET runtime go inside it, then it is signed ad hoc
# and zipped to build/Meridian-mac.zip. Run by `make app` on a Mac, after `make`.
set -e
cd "$(dirname "$0")/.."
APP=build/Meridian.app; OUT=$APP/Contents
mkdir -p "$OUT/Frameworks"

# SDL, from Homebrew, beside the program
SDL=$(sdl2-config --prefix)/lib/libSDL2-2.0.0.dylib
cp -L "$SDL" "$OUT/Frameworks/"
chmod u+w "$OUT/Frameworks/libSDL2-2.0.0.dylib"
install_name_tool -id @rpath/libSDL2-2.0.0.dylib "$OUT/Frameworks/libSDL2-2.0.0.dylib"
old=$(otool -L "$OUT/MacOS/meridian" | awk '/libSDL2/ {print $1}')
install_name_tool -change "$old" @executable_path/../Frameworks/libSDL2-2.0.0.dylib "$OUT/MacOS/meridian"

# the .NET runtime the game's rules run on (only the parts a framework-dependent program needs)
DR=${DOTNET_ROOT:-$(dirname "$(python3 -c 'import os,shutil;print(os.path.realpath(shutil.which("dotnet")))')")}
fxr=$(ls -d "$DR"/host/fxr/* | sort -V | tail -1)
rt=$(ls -d "$DR"/shared/Microsoft.NETCore.App/8.* | sort -V | tail -1)
rm -rf "$OUT/Resources/dotnet"
mkdir -p "$OUT/Resources/dotnet/host/fxr" "$OUT/Resources/dotnet/shared/Microsoft.NETCore.App"
cp -R "$fxr" "$OUT/Resources/dotnet/host/fxr/"
cp -R "$rt" "$OUT/Resources/dotnet/shared/Microsoft.NETCore.App/"
echo "bundled SDL $(basename "$SDL"), .NET host $(basename "$fxr"), runtime $(basename "$rt")"

cat > "$OUT/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
  <key>CFBundleName</key><string>Meridian</string>
  <key>CFBundleDisplayName</key><string>Meridian</string>
  <key>CFBundleIdentifier</key><string>com.meridian.fjell</string>
  <key>CFBundleExecutable</key><string>meridian</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>0.1</string>
  <key>CFBundleVersion</key><string>1</string>
  <key>LSMinimumSystemVersion</key><string>13.0</string>
  <key>NSHighResolutionCapable</key><true/>
</dict></plist>
PLIST

codesign --force --deep -s - "$APP"
rm -f build/Meridian-mac.zip
ditto -c -k --keepParent "$APP" build/Meridian-mac.zip
ls -lh build/Meridian-mac.zip
