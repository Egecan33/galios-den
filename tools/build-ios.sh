#!/bin/sh
# Exports the iOS Xcode project to build/ios.
#
#   tools/build-ios.sh
#
# Optional environment:
#   GALIOSDEN_APPLE_TEAM_ID   your ten-character Apple Developer team, for automatic signing
#   GALIOSDEN_VERSION         the version shown in the store (default 1.0.0)
#   GALIOSDEN_BUILD_NUMBER    the build number; must go up with every upload (default 1)
#   UNITY_EDITOR_HOME         the editor's folder, if it is not where Unity Hub puts it
#
# Needs the "iOS Build Support" module of the project's Unity version, and
# Xcode to turn the exported project into an app. See docs/MOBILE.md.

. "$(dirname "$0")/mobile-common.sh"

need_editor
need_module "iOSSupport" "iOS Build Support"
need_closed_project

if ! xcode-select -p >/dev/null 2>&1 || [ ! -d "/Applications/Xcode.app" ]; then
    say "Note: Xcode was not found in /Applications. Unity can still export the project,"
    say "but you need Xcode (free, from the Mac App Store) to build and upload it."
fi

run_build iOS GaliosDen.Editor.MobileBuild.BuildIOS ios

say ""
say "Done: build/ios/Unity-iPhone.xcodeproj"
say "Next: open it in Xcode, choose your team under Signing & Capabilities,"
say "then Product > Archive and Distribute App > App Store Connect."
