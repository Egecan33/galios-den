#!/bin/sh
# Builds the Android App Bundle for Google Play: build/android/galios-den.aab
#
#   GALIOSDEN_KEYSTORE=/path/outside/the/repo/upload.keystore \
#   GALIOSDEN_KEYSTORE_PASS=... GALIOSDEN_KEY_ALIAS=upload GALIOSDEN_KEY_PASS=... \
#   tools/build-android.sh
#
# The keystore and its passwords come from the environment only. Nothing about
# them is written to the repository; keep the keystore file outside it.
#
# Optional environment:
#   GALIOSDEN_APK=1           build an APK to install on a phone instead of the AAB
#   GALIOSDEN_VERSION         the version shown in the store (default 1.0.0)
#   GALIOSDEN_BUILD_NUMBER    the version code; must go up with every upload (default 1)
#   UNITY_EDITOR_HOME         the editor's folder, if it is not where Unity Hub puts it
#
# Needs the "Android Build Support" module of the project's Unity version, with
# its "OpenJDK" and "Android SDK & NDK Tools" parts. See docs/MOBILE.md.

. "$(dirname "$0")/mobile-common.sh"

need_editor
need_module "AndroidPlayer" "Android Build Support"
need_closed_project

for part in SDK NDK OpenJDK; do
    if [ ! -d "$ENGINES/AndroidPlayer/$part" ]; then
        say "Note: $part was not found inside the Android module. Unless Unity's Preferences"
        say "(External Tools) point at your own copy, add \"OpenJDK\" and \"Android SDK & NDK Tools\""
        say "under Android Build Support in Unity Hub."
        break
    fi
done

SET=0
MISSING=""
for name in GALIOSDEN_KEYSTORE GALIOSDEN_KEYSTORE_PASS GALIOSDEN_KEY_ALIAS GALIOSDEN_KEY_PASS; do
    eval "value=\${$name:-}"
    if [ -n "$value" ]; then SET=$((SET + 1)); else MISSING="$MISSING $name"; fi
done

if [ "$SET" -eq 0 ]; then
    say "No keystore in the environment: this build is signed with Android's debug key."
    say "It installs on your own phone, but Google Play will refuse it. For an upload set"
    say "GALIOSDEN_KEYSTORE, GALIOSDEN_KEYSTORE_PASS, GALIOSDEN_KEY_ALIAS and GALIOSDEN_KEY_PASS."
    say ""
elif [ "$SET" -lt 4 ]; then
    fail "The keystore is only half described. Not set:$MISSING"
elif [ ! -f "$GALIOSDEN_KEYSTORE" ]; then
    fail "No keystore file at $GALIOSDEN_KEYSTORE (GALIOSDEN_KEYSTORE)."
else
    case "$(cd "$(dirname "$GALIOSDEN_KEYSTORE")" && pwd)/" in
        "$REPO"/*) say "Warning: the keystore is inside the repository folder. Move it out so it can never be committed."; say "" ;;
    esac
fi

run_build Android GaliosDen.Editor.MobileBuild.BuildAndroid android

say ""
if [ "${GALIOSDEN_APK:-}" = "1" ]; then
    say "Done: build/android/galios-den.apk"
    say "Next: adb install -r build/android/galios-den.apk"
else
    say "Done: build/android/galios-den.aab"
    say "Next: upload it to a testing track in Google Play Console."
fi
