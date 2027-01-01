#pragma once
#include <vector>
#include "../shaders/shared.h"
// The flat layer drawn over a picture: words, panels and small pictures, in points. Drawn by the renderer and by the board alike.
struct UiFrame { std::vector<UiVertex> verts; float2 size{1, 1}; };
