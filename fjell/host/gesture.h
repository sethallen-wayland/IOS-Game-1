// Trackpad gestures the window system reports outside SDL (the Mac's pinch). Elsewhere these do nothing.
#pragma once
void gesture_start(void);
float gesture_pinch(void);   // how much the fingers spread since the last call (+0.1: 10% apart), then forgets it
