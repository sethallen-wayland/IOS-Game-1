# Meridian on the Fjell engine.
#   make            build/meridian (Linux) or build/Meridian.app (Mac), with the game beside it
#   make run        play it
#   make shot       draw a frame without a window into build/tmp/meridian.png
#   make models     make the models again from their Blender scripts (art/blender) into art/models
#   make app        (Mac) the app with SDL and .NET inside, zipped to build/Meridian-mac.zip
E = engine
OS := $(shell uname -s)
CXX = clang++
ARCH := $(shell uname -m)
SIMD := $(if $(filter x86_64,$(ARCH)),-mavx2 -mfma,)
SDL_CFLAGS := $(shell sdl2-config --cflags)
ifeq ($(OS),Darwin)
FLAGS = -std=c++20 -O2 -g $(SIMD) -Wall -Wextra -Wno-unused-function -mmacosx-version-min=13.0 -MMD -MP $(SDL_CFLAGS)
LIBS = $(shell sdl2-config --libs) -framework Metal -framework QuartzCore -framework Cocoa
BOARD = build/o/board.o build/o/sketch.o build/o/board_mtl.o
OUT = build/Meridian.app/Contents
BIN = $(OUT)/MacOS/meridian
RES = $(OUT)/Resources
SHADERS = $(RES)/shaders/board.metal
else
FLAGS = -std=c++20 -O2 -g $(SIMD) -Wall -Wextra -Wno-unused-function -MMD -MP -I$(E)/engine/platform/linux -include $(E)/engine/platform/linux/compat.h $(SDL_CFLAGS)
LIBS = $(shell sdl2-config --libs) -lvulkan -ldl -lpthread
BOARD = build/o/board.o build/o/sketch.o build/o/board_vk.o
OUT = build
BIN = build/meridian
RES = build
SHADERS = $(patsubst $(E)/engine/board/glsl/%,$(RES)/shaders/%.spv,$(wildcard $(E)/engine/board/glsl/*.vert $(E)/engine/board/glsl/*.frag))
endif
HOST = build/o/host.o build/o/dotnet.o build/o/sound.o $(if $(filter Darwin,$(OS)),build/o/gesture_mac.o,)
GAME_SRC = $(wildcard Meridian.Fjell/*.cs) $(wildcard ../godot/Meridian.Core/*.cs) $(wildcard ../godot/game/Strings*.cs) ../godot/game/PediaData.cs

all: $(BIN) $(SHADERS) $(RES)/game/Meridian.Fjell.dll art
$(BIN): $(HOST) $(BOARD)
	@mkdir -p $(dir $@)
	$(CXX) $^ $(LIBS) -o $@
build/o/%.o: host/%.cpp
	@mkdir -p build/o
	$(CXX) $(FLAGS) -c $< -o $@
build/o/%.o: $(E)/engine/board/%.cpp
	@mkdir -p build/o
	$(CXX) $(FLAGS) -c $< -o $@
build/o/gesture_mac.o: host/gesture_mac.mm host/gesture.h
	@mkdir -p build/o
	$(CXX) $(FLAGS) -fobjc-arc -c $< -o $@
build/o/board_mtl.o: $(E)/engine/board/board.mm
	@mkdir -p build/o
	$(CXX) $(FLAGS) -fobjc-arc -c $< -o $@
$(RES)/shaders/%.spv: $(E)/engine/board/glsl/% $(E)/engine/board/glsl/frame.glsl
	@mkdir -p $(RES)/shaders
	glslc --target-env=vulkan1.3 -O $< -o $@
$(RES)/shaders/board.metal: $(E)/engine/board/metal/board.metal
	@mkdir -p $(RES)/shaders
	cp $< $@
$(RES)/game/Meridian.Fjell.dll: $(GAME_SRC) Meridian.Fjell/Meridian.Fjell.csproj
	dotnet publish -c Release Meridian.Fjell -o $(RES)/game --nologo -v q
art:
	@mkdir -p $(RES)/art/fonts $(RES)/art/models
	@cp ../godot/game/art/ui/fonts/*.ttf $(RES)/art/fonts/
	@cp art/models/*.glb $(RES)/art/models/ 2>/dev/null || true
	@mkdir -p $(RES)/art/sfx && cp ../godot/game/audio/sfx/*.wav $(RES)/art/sfx/
	@mkdir -p $(RES)/art/ambient && cp ../godot/game/audio/ambient/*.ogg $(RES)/art/ambient/
# The models, made again from their Blender scripts (needs Blender; the results are kept in art/models)
models:
	blender -b --factory-startup --python art/blender/build.py -- all art/models
run: all
	$(BIN) $(ARGS)
shot: all
	@mkdir -p build/tmp
	$(BIN) --headless --frames=3 --size=1600x900 --shot=build/tmp/meridian.png $(ARGS)
# A Mac app that stands on its own (SDL and .NET inside), zipped: build/Meridian-mac.zip
app: all
	sh mac/bundle.sh
# Records computer-only matches with the rules alone (Meridian.Parity), then replays them inside the engine.
replay: all
	dotnet run -c Release --project ../godot/Meridian.Parity -- record build/traces 6
	$(BIN) --headless --frames=1 --replay=build/traces
clean:
	rm -rf build
.PHONY: all art models run shot replay app clean
-include $(HOST:.o=.d) $(BOARD:.o=.d)
