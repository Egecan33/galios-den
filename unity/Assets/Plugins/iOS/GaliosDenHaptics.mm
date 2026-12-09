// Galio's Den: the Taptic Engine for Haptics.cs.
// style 0 is the light tap on a Perfect, anything else the heavy thump on a hit taken.
// Called from Unity's main thread, which is the UIKit main thread.

#import <UIKit/UIKit.h>

extern "C" void GaliosDen_Haptic(int style)
{
    // One generator per style, made on first use and kept for the life of the app
    // (correct with and without ARC: they are never released).
    static UIImpactFeedbackGenerator* light = nil;
    static UIImpactFeedbackGenerator* heavy = nil;

    if (style == 0)
    {
        if (light == nil) light = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
        [light impactOccurred];
        [light prepare]; // keeps the engine warm for the next one
    }
    else
    {
        if (heavy == nil) heavy = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
        [heavy impactOccurred];
        [heavy prepare];
    }
}
