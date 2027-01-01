// Trackpad pinch on the Mac: SDL 2 does not report the system's magnify gesture, so the host watches for it itself.
#import <Cocoa/Cocoa.h>
#include "gesture.h"

static float pinchSum = 0;
static id monitor = nil;

void gesture_start(void)
{
    if (monitor) return;
    monitor = [NSEvent addLocalMonitorForEventsMatchingMask:NSEventMaskMagnify handler:^NSEvent*(NSEvent* e) {
        pinchSum += float(e.magnification);
        return e;
    }];
}

float gesture_pinch(void)
{
    float p = pinchSum; pinchSum = 0;
    return p;
}
