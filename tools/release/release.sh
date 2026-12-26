#!/bin/zsh
# Makes both downloads from finished builds: release.sh <version> <folder with mac/ and windows/> <out folder>
# The builds come from Setup.ReleaseMac and Setup.ReleaseWindows (run Unity with -executeMethod Unstrung.EditorTools.Setup.ReleaseMac).
# Build from a copy of the project (Assets, Packages, ProjectSettings, Library), after running prepare.py on the copy. Close Unity before copying.
# Needs makensis (brew install makensis) and Python with dmgbuild and pillow (set PY to that python).
set -e
V=$1 B=${2:A} O=${3:A} H=${0:A:h}; PY=${PY:-python3}; mkdir -p $O; A=$(mktemp -d)
$PY $H/art.py $A
mac() {
  xattr -cr $B/mac/UNSTRUNG.app; codesign --force --deep -s - $B/mac/UNSTRUNG.app; codesign --verify --deep --strict $B/mac/UNSTRUNG.app
  rm -f $O/UNSTRUNG-Mac.dmg; $PY -m dmgbuild -s $H/dmg.py -D app=$B/mac/UNSTRUNG.app -D art=$A UNSTRUNG $O/UNSTRUNG-Mac.dmg
}
windows() { makensis -V2 -DVERSION=$V -DSRC=$B/windows -DOUT=$O/UNSTRUNG-Windows-Setup.exe -DICON=$A/app.ico -DSIDE=$A/side.bmp $H/installer.nsi }
mac & M=$!; windows & W=$!; wait $M; wait $W; rm -r $A; (cd $O; shasum -a 256 UNSTRUNG-Mac.dmg UNSTRUNG-Windows-Setup.exe; ls -lh)
