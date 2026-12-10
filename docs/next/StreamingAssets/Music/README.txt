Music for Gabalio's Den, composed by Egecan Aktan. Drop an mp3 here named after its place and it plays there, looping.
The game fetches a track the first time its place is entered, so tracks add nothing to the first download.

hall      the Hall (home screen)
crypt     the Crypt
library   the Hex Library
forge     the Ossuary Forge   (until it has a track: the Deep's)
court     the Shadow Court    (until it has a track: the Library's)
deep      the Deep
boss      any boss fight
keeper    the First Keeper    (falls back to boss)
ultimate  the secret boss     (falls back to boss)
yard      the Training Yard   (falls back to hall)
credits   the credits         (plays once through, never loops)

The credits track is the one that does not loop. It starts with the credits and keeps playing to its end after the player leaves them,
over the Hall and its menus; the den's own music takes over, with the usual cross-fade, when a descent or the Training Yard begins.
Mute silences it without ending it. A game with no credits.mp3 shows the credits in silence.

tracks.txt lists the files, each with its length in seconds; the editor rewrites it on load and before every build.
The game needs the length before the browser can tell it (a phone may not know it until the track has started), so the
credits song ends when its own length has passed, not when the browser has not yet said how long it is.
Instrumental, loopable tracks of 1.5 to 3 minutes at about -15 LUFS sit level with the others.
