#!/bin/sh
# Shared by build-ios.sh and build-android.sh: finds the project and the Unity
# editor it was made with, and runs one batch-mode build method.
# Sourced, not run.

REPO="$(cd "$(dirname "$0")/.." && pwd)"
PROJECT="$REPO/unity"
VERSION="$(sed -n 's/^m_EditorVersion: //p' "$PROJECT/ProjectSettings/ProjectVersion.txt")"

# UNITY_EDITOR_HOME is the folder of one installed editor version. The default is
# where Unity Hub puts it on a Mac; set the variable for any other place.
EDITOR_HOME="${UNITY_EDITOR_HOME:-/Applications/Unity/Hub/Editor/$VERSION}"
UNITY="${UNITY_PATH:-$EDITOR_HOME/Unity.app/Contents/MacOS/Unity}"
ENGINES="$EDITOR_HOME/PlaybackEngines"

say() { printf '%s\n' "$*"; }
fail() { printf '%s\n' "$*" >&2; exit "${STATUS:-1}"; }

need_editor() {
    [ -n "$VERSION" ] || fail "Could not read the Unity version from unity/ProjectSettings/ProjectVersion.txt."
    [ -x "$UNITY" ] || fail "Unity $VERSION was not found at $UNITY.
Install it with Unity Hub, or set UNITY_EDITOR_HOME to the folder of that editor version."
}

# need_module <folder under PlaybackEngines> <the module's name in Unity Hub>
need_module() {
    [ -d "$ENGINES/$1" ] && return 0
    STATUS=2 fail "Unity $VERSION has no \"$2\" module, so this build cannot start.

  1. Open Unity Hub and go to Installs.
  2. Click the cog on $VERSION and choose Add modules.
  3. Tick \"$2\" and install it.

Then run this script again. docs/MOBILE.md has the whole list of what you need."
}

need_closed_project() {
    [ -e "$PROJECT/Temp/UnityLockfile" ] || return 0
    fail "The project is open in a Unity editor (unity/Temp/UnityLockfile exists).
Close that editor first: two Unity processes cannot share one project."
}

# run_build <Unity build target> <method> <log name>
run_build() {
    mkdir -p "$REPO/build/logs"
    LOG="$REPO/build/logs/$3.log"
    say "Building with Unity $VERSION. This takes several minutes; the log is build/logs/$3.log"
    "$UNITY" -batchmode -quit -projectPath "$PROJECT" -buildTarget "$1" -executeMethod "$2" -logFile "$LOG"
    CODE=$?
    grep "Galio's Den:" "$LOG" | sort -u
    if [ "$CODE" -ne 0 ]; then
        say ""
        say "The build failed (Unity exit code $CODE). The errors from the log:"
        grep -E "error CS|Error:|error:|Exception|FAILURE|BUILD FAILED" "$LOG" | sort -u | head -30
        exit "$CODE"
    fi
    if [ -n "$(git -C "$REPO" status --porcelain -- unity/ProjectSettings 2>/dev/null)" ]; then
        say ""
        say "Note: Unity rewrote files under unity/ProjectSettings during the build (git status shows them)."
        say "Look at the change before committing it; 'git checkout unity/ProjectSettings' discards it."
    fi
}
