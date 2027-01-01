// The board drawn with Metal, on the Mac. See board.h; each step matches board_vk.cpp, and the shaders are engine/board/metal/board.metal,
// compiled when the board starts (the offline compiler needs Xcode, which the build does not).
#ifdef __APPLE__
#import <Metal/Metal.h>
#import <QuartzCore/QuartzCore.h>
#include <SDL.h>
#include <SDL_metal.h>
#include "board.h"
#include <chrono>
#include <cmath>
#include <fstream>
#include <sstream>

namespace board {
float4x4 sunView(float3 sun, float3 at, float reach, int mapSize);

namespace {
constexpr int kShadow = 2048;
struct FrameData {
    float4x4 viewProj, shadowMat, invViewProj;
    float4 eye, sun, sunColor, sky, ground, fog, fogEnd, horizon, zenith, veilRect, grade, misc;
};
struct DrawPush { uint32_t surface; float rough, metal, pad; };
struct MMesh { id<MTLBuffer> verts, index; uint32_t count = 0; int picture = -1; Surface surface = Solid; float rough = 0.8f, metal = 0; bool live = false; };
}  // namespace

class MtlBoard : public Board {
public:
    SDL_Window* win = nullptr; SDL_MetalView view = nullptr; CAMetalLayer* layer = nil;
    id<MTLDevice> dev; id<MTLCommandQueue> queue;
    id<MTLRenderPipelineState> pSolid, pCutout, pBlend, pShadow, pShadowCut, pSky, pPost, pUi;
    id<MTLDepthStencilState> dsWrite, dsTest, dsNone, dsShadow;
    id<MTLTexture> shadow, hdrMs, depthMs, hdr, out, veilTex, font, sheet, white;
    id<MTLBuffer> frameBuf, copyBuf, uiBuf;
    std::vector<MMesh> meshes; std::vector<id<MTLTexture>> pictures;
    struct Batch { int mesh; uint32_t first, count; bool faded; };
    std::vector<Batch> batches; std::vector<Copy> copies;
    int W = 0, H = 0, builtW = 0, builtH = 0, builtSamples = -1; bool veilOn = false, hasFrame = false;
    Veil veil; Stats st; std::vector<uint8_t> last;

    id<MTLTexture> tex(MTLPixelFormat f, int w, int h, MTLTextureUsage use, int mips = 1, int samples = 1, MTLStorageMode mode = MTLStorageModePrivate) {
        MTLTextureDescriptor* d = [MTLTextureDescriptor new];
        d.textureType = samples > 1 ? MTLTextureType2DMultisample : MTLTextureType2D; d.pixelFormat = f; d.width = NSUInteger(w); d.height = NSUInteger(h);
        // Intel Macs have no memory shared by the CPU and the GPU for textures: there a texture the CPU reads is managed,
        // and made ready for the CPU by a blit after each frame (see draw)
        if (mode == MTLStorageModeShared && !dev.hasUnifiedMemory) mode = MTLStorageModeManaged;
        d.mipmapLevelCount = NSUInteger(mips); d.sampleCount = NSUInteger(samples); d.usage = use; d.storageMode = mode;
        return [dev newTextureWithDescriptor:d];
    }
    void upload(id<MTLTexture> t, const void* data, size_t rowBytes, int w, int h, bool mips) {
        id<MTLBuffer> b = [dev newBufferWithBytes:data length:rowBytes * size_t(h) options:MTLResourceStorageModeShared];
        id<MTLCommandBuffer> c = [queue commandBuffer]; id<MTLBlitCommandEncoder> e = [c blitCommandEncoder];
        [e copyFromBuffer:b sourceOffset:0 sourceBytesPerRow:rowBytes sourceBytesPerImage:rowBytes * size_t(h) sourceSize:MTLSizeMake(NSUInteger(w), NSUInteger(h), 1)
                toTexture:t destinationSlice:0 destinationLevel:0 destinationOrigin:MTLOriginMake(0, 0, 0)];
        if (mips && t.mipmapLevelCount > 1) [e generateMipmapsForTexture:t];
        [e endEncoding]; [c commit]; [c waitUntilCompleted];
    }
    id<MTLBuffer> deviceBuffer(const void* data, size_t n) {
        id<MTLBuffer> b = [dev newBufferWithLength:std::max<size_t>(n, 16) options:MTLResourceStorageModePrivate];
        id<MTLBuffer> from = [dev newBufferWithBytes:data length:n options:MTLResourceStorageModeShared];
        id<MTLCommandBuffer> c = [queue commandBuffer]; id<MTLBlitCommandEncoder> e = [c blitCommandEncoder];
        [e copyFromBuffer:from sourceOffset:0 toBuffer:b destinationOffset:0 size:n]; [e endEncoding]; [c commit]; [c waitUntilCompleted];
        return b;
    }

    std::string src;
    id<MTLLibrary> lib;
    bool compile(const std::string& dir, std::string& err) {
        std::ifstream f(dir + "/board.metal"); std::stringstream ss; ss << f.rdbuf(); src = ss.str();
        if (src.empty()) { err = "missing " + dir + "/board.metal"; return false; }
        MTLCompileOptions* o = [MTLCompileOptions new]; o.languageVersion = MTLLanguageVersion2_4;
        NSError* e = nil; lib = [dev newLibraryWithSource:[NSString stringWithUTF8String:src.c_str()] options:o error:&e];
        if (!lib) { err = e.localizedDescription.UTF8String; return false; }
        return pipelines(err);
    }
    enum Blend { NoBlend, AlphaBlend };
    id<MTLRenderPipelineState> make(const char* vs, const char* fs, MTLPixelFormat color, bool depth, Blend b, int samples, bool mesh, std::string& err) {
        MTLRenderPipelineDescriptor* p = [MTLRenderPipelineDescriptor new];
        p.vertexFunction = [lib newFunctionWithName:[NSString stringWithUTF8String:vs]];
        if (fs) p.fragmentFunction = [lib newFunctionWithName:[NSString stringWithUTF8String:fs]];
        if (mesh) {
            MTLVertexDescriptor* v = [MTLVertexDescriptor new];
            v.attributes[0].format = MTLVertexFormatFloat3; v.attributes[0].offset = 0; v.attributes[0].bufferIndex = 0;
            v.attributes[1].format = MTLVertexFormatFloat3; v.attributes[1].offset = 16; v.attributes[1].bufferIndex = 0;
            v.attributes[2].format = MTLVertexFormatFloat2; v.attributes[2].offset = 32; v.attributes[2].bufferIndex = 0;
            v.attributes[3].format = MTLVertexFormatUChar4Normalized; v.attributes[3].offset = 40; v.attributes[3].bufferIndex = 0;
            v.attributes[4].format = MTLVertexFormatFloat; v.attributes[4].offset = 44; v.attributes[4].bufferIndex = 0;
            v.layouts[0].stride = sizeof(Vertex);
            p.vertexDescriptor = v;
        }
        if (color != MTLPixelFormatInvalid) p.colorAttachments[0].pixelFormat = color;
        if (depth) p.depthAttachmentPixelFormat = MTLPixelFormatDepth32Float;
        p.rasterSampleCount = NSUInteger(samples);
        if (b == AlphaBlend) {
            auto a = p.colorAttachments[0]; a.blendingEnabled = YES;
            a.sourceRGBBlendFactor = MTLBlendFactorSourceAlpha; a.destinationRGBBlendFactor = MTLBlendFactorOneMinusSourceAlpha;
            a.sourceAlphaBlendFactor = MTLBlendFactorOne; a.destinationAlphaBlendFactor = MTLBlendFactorOneMinusSourceAlpha;
        }
        NSError* e = nil; id<MTLRenderPipelineState> s = [dev newRenderPipelineStateWithDescriptor:p error:&e];
        if (!s) err = std::string(vs) + ": " + (e ? e.localizedDescription.UTF8String : "failed");
        return s;
    }
    bool pipelines(std::string& err) {
        const auto H16 = MTLPixelFormatRGBA16Float, O = MTLPixelFormatRGBA8Unorm, N = MTLPixelFormatInvalid; int s = samples;
        pSolid = make("litVS", "litFS", H16, true, NoBlend, s, true, err); pCutout = pSolid;
        pBlend = make("litVS", "litFS", H16, true, AlphaBlend, s, true, err);
        pShadow = make("shadowVS", nullptr, N, true, NoBlend, 1, true, err); pShadowCut = make("shadowVS", "shadowFS", N, true, NoBlend, 1, true, err);
        pSky = make("fullVS", "skyFS", H16, true, NoBlend, s, false, err);
        pPost = make("fullVS", "postFS", O, false, NoBlend, 1, false, err);
        pUi = make("uiVS", "uiFS", O, false, AlphaBlend, 1, false, err);
        return err.empty();
    }
    bool init(void* window, const std::string& dir, std::string& err) {
        win = static_cast<SDL_Window*>(window);
        dev = MTLCreateSystemDefaultDevice(); if (!dev) { err = "no Metal device"; return false; }
        queue = [dev newCommandQueue];
        if (win) { view = SDL_Metal_CreateView(win); layer = (__bridge CAMetalLayer*)SDL_Metal_GetLayer(view); layer.device = dev; layer.pixelFormat = MTLPixelFormatBGRA8Unorm; layer.framebufferOnly = NO; }
        MTLDepthStencilDescriptor* d = [MTLDepthStencilDescriptor new];
        d.depthCompareFunction = MTLCompareFunctionGreaterEqual; d.depthWriteEnabled = YES; dsWrite = [dev newDepthStencilStateWithDescriptor:d];
        d.depthWriteEnabled = NO; dsTest = [dev newDepthStencilStateWithDescriptor:d];
        d.depthCompareFunction = MTLCompareFunctionAlways; dsNone = [dev newDepthStencilStateWithDescriptor:d];
        d.depthCompareFunction = MTLCompareFunctionLessEqual; d.depthWriteEnabled = YES; dsShadow = [dev newDepthStencilStateWithDescriptor:d];
        uint32_t one = 0xffffffffu; uint8_t full = 255; uint16_t seen = 0xffff;
        white = tex(MTLPixelFormatRGBA8Unorm, 1, 1, MTLTextureUsageShaderRead); upload(white, &one, 4, 1, 1, false);
        font = tex(MTLPixelFormatR8Unorm, 1, 1, MTLTextureUsageShaderRead); upload(font, &full, 1, 1, 1, false);
        sheet = white;
        veilTex = tex(MTLPixelFormatRG8Unorm, 1, 1, MTLTextureUsageShaderRead); upload(veilTex, &seen, 2, 1, 1, false);
        shadow = tex(MTLPixelFormatDepth32Float, kShadow, kShadow, MTLTextureUsageShaderRead | MTLTextureUsageRenderTarget);
        frameBuf = [dev newBufferWithLength:sizeof(FrameData) options:MTLResourceStorageModeShared];
        copyBuf = [dev newBufferWithLength:1 << 20 options:MTLResourceStorageModeShared];
        uiBuf = [dev newBufferWithLength:1 << 20 options:MTLResourceStorageModeShared];
        if (!compile(dir, err)) return false;
        builtSamples = samples; builtW = builtH = 0;
        st.gpu = dev.name.UTF8String;
        return true;
    }
    void targets() {
        if (W == builtW && H == builtH && samples == builtSamples) return;
        if (samples != builtSamples) { std::string e; pipelines(e); }
        const auto RT = MTLTextureUsageRenderTarget;
        hdrMs = samples > 1 ? tex(MTLPixelFormatRGBA16Float, W, H, RT, 1, samples, MTLStorageModePrivate) : nil;
        depthMs = tex(MTLPixelFormatDepth32Float, W, H, RT, 1, samples, MTLStorageModePrivate);
        hdr = tex(MTLPixelFormatRGBA16Float, W, H, RT | MTLTextureUsageShaderRead);
        out = tex(MTLPixelFormatRGBA8Unorm, W, H, RT | MTLTextureUsageShaderRead, 1, 1, MTLStorageModeShared);
        builtW = W; builtH = H; builtSamples = samples;
    }

    int addMesh(const MeshData& m) override {
        if (m.verts.empty() || m.index.empty()) return -1;
        MMesh k; k.verts = deviceBuffer(m.verts.data(), m.verts.size() * sizeof(Vertex)); k.index = deviceBuffer(m.index.data(), m.index.size() * 4);
        k.count = uint32_t(m.index.size()); k.picture = m.picture; k.surface = m.surface; k.rough = m.rough; k.metal = m.metal; k.live = true;
        for (size_t i = 0; i < meshes.size(); i++) if (!meshes[i].live) { meshes[i] = k; return int(i); }
        meshes.push_back(k); return int(meshes.size()) - 1;
    }
    void dropMesh(int i) override { if (i >= 0 && i < int(meshes.size())) meshes[size_t(i)] = MMesh{}; }
    int addPicture(const std::vector<uint8_t>& rgba, int w, int h, bool) override {
        int mips = int(std::floor(std::log2(std::max(w, h)))) + 1;
        id<MTLTexture> t = tex(MTLPixelFormatRGBA8Unorm, w, h, MTLTextureUsageShaderRead, mips); upload(t, rgba.data(), size_t(w) * 4, w, h, true);
        pictures.push_back(t); return int(pictures.size()) - 1;
    }
    void setFont(const std::vector<uint8_t>& a, int w, int h) override { font = tex(MTLPixelFormatR8Unorm, w, h, MTLTextureUsageShaderRead); upload(font, a.data(), size_t(w), w, h, false); }
    void setSheet(const std::vector<uint8_t>& a, int w, int h) override { sheet = tex(MTLPixelFormatRGBA8Unorm, w, h, MTLTextureUsageShaderRead); upload(sheet, a.data(), size_t(w) * 4, w, h, false); }
    void setVeil(const Veil& v) override {
        veil = v; veilOn = v.w > 0 && v.h > 0 && v.rg.size() >= size_t(v.w) * size_t(v.h) * 2; if (!veilOn) return;
        if (int(veilTex.width) != v.w || int(veilTex.height) != v.h) veilTex = tex(MTLPixelFormatRG8Unorm, v.w, v.h, MTLTextureUsageShaderRead);
        upload(veilTex, v.rg.data(), size_t(v.w) * 2, v.w, v.h, false);
    }
    void begin(int width, int height) override { W = std::max(1, width); H = std::max(1, height); batches.clear(); copies.clear(); }
    void put(int mesh, const Copy* c, size_t n) override {
        if (mesh < 0 || mesh >= int(meshes.size()) || !meshes[size_t(mesh)].live || !n) return;
        size_t solid = 0; for (size_t i = 0; i < n; i++) if (c[i].tint.w >= 0.999f) solid++;
        if (solid) { batches.push_back({mesh, uint32_t(copies.size()), uint32_t(solid), false}); for (size_t i = 0; i < n; i++) if (c[i].tint.w >= 0.999f) copies.push_back(c[i]); }
        if (solid < n) { batches.push_back({mesh, uint32_t(copies.size()), uint32_t(n - solid), true}); for (size_t i = 0; i < n; i++) if (c[i].tint.w < 0.999f) copies.push_back(c[i]); }
    }
    void drawBatches(id<MTLRenderCommandEncoder> e, bool shadowPass, bool faded) {
        for (const Batch& b : batches) {
            const MMesh& m = meshes[size_t(b.mesh)];
            if (shadowPass && (m.surface == Water || m.surface == Unlit || b.faded)) continue;
            if (!shadowPass && (b.faded || m.surface == Water) != faded) continue;
            [e setRenderPipelineState:shadowPass ? (m.surface == Cutout ? pShadowCut : pShadow) : faded ? pBlend : pSolid];
            if (!shadowPass) [e setCullMode:m.surface == Cutout || faded ? MTLCullModeNone : MTLCullModeBack];
            id<MTLTexture> pic = m.picture >= 0 && m.picture < int(pictures.size()) ? pictures[size_t(m.picture)] : white;
            [e setFragmentTexture:pic atIndex:2];
            DrawPush dp{uint32_t(m.surface), m.rough, m.metal, 0};
            [e setFragmentBytes:&dp length:sizeof dp atIndex:3];
            [e setVertexBuffer:m.verts offset:0 atIndex:0];
            [e drawIndexedPrimitives:MTLPrimitiveTypeTriangle indexCount:m.count indexType:MTLIndexTypeUInt32 indexBuffer:m.index indexBufferOffset:0 instanceCount:b.count baseVertex:0 baseInstance:b.first];
            if (!shadowPass) st.triangles += int(m.count / 3 * b.count);
        }
    }
    void draw(const Camera& cam, const Light& l, const UiFrame& ui) override {
        @autoreleasepool {
        auto t0 = std::chrono::steady_clock::now();
        id<CAMetalDrawable> drawable = nil;
        if (layer) { int dw, dh; SDL_Metal_GetDrawableSize(win, &dw, &dh); layer.drawableSize = CGSizeMake(dw, dh); drawable = [layer nextDrawable]; }
        targets();
        st.triangles = 0; st.copies = int(copies.size()); st.meshes = int(batches.size());
        FrameData fd{};
        float4x4 vp = simd_mul(cam.proj(float(W) / float(H)), cam.view());
        fd.viewProj = vp; fd.invViewProj = simd_inverse(vp);
        fd.shadowMat = sunView(l.sun, cam.at, shadowReach, kShadow);
        fd.eye = simd_make_float4(cam.eye, l.time); fd.sun = simd_make_float4(simd::normalize(l.sun), l.exposure); fd.sunColor = simd_make_float4(l.sunColor, 1.0f / kShadow);
        fd.sky = simd_make_float4(l.sky, 0); fd.ground = simd_make_float4(l.ground, 0); fd.fog = simd_make_float4(l.fogColor, l.fogStart); fd.fogEnd = {l.fogEnd, 0, 0, 0};
        fd.horizon = simd_make_float4(l.horizon, 0); fd.zenith = simd_make_float4(l.zenith, 0);
        fd.veilRect = {veil.origin.x, veil.origin.y, 1 / std::max(veil.size.x, 1e-3f), 1 / std::max(veil.size.y, 1e-3f)};
        fd.grade = simd_make_float4(l.grade, l.saturation); fd.misc = {l.contrast, veilOn ? 1.f : 0.f, 1.f / float(W), 1.f / float(H)};
        memcpy(frameBuf.contents, &fd, sizeof fd);
        size_t needC = std::max<size_t>(copies.size(), 1) * sizeof(Copy), needU = std::max<size_t>(ui.verts.size(), 1) * sizeof(UiVertex);
        if (copyBuf.length < needC) copyBuf = [dev newBufferWithLength:needC * 2 options:MTLResourceStorageModeShared];
        if (uiBuf.length < needU) uiBuf = [dev newBufferWithLength:needU * 2 options:MTLResourceStorageModeShared];
        if (!copies.empty()) memcpy(copyBuf.contents, copies.data(), copies.size() * sizeof(Copy));
        if (!ui.verts.empty()) memcpy(uiBuf.contents, ui.verts.data(), ui.verts.size() * sizeof(UiVertex));

        id<MTLCommandBuffer> cb = [queue commandBuffer];
        // 1. The sun's view
        {
            MTLRenderPassDescriptor* p = [MTLRenderPassDescriptor renderPassDescriptor];
            p.depthAttachment.texture = shadow; p.depthAttachment.loadAction = MTLLoadActionClear; p.depthAttachment.clearDepth = 1; p.depthAttachment.storeAction = MTLStoreActionStore;
            id<MTLRenderCommandEncoder> e = [cb renderCommandEncoderWithDescriptor:p];
            [e setDepthStencilState:dsShadow]; [e setCullMode:MTLCullModeNone]; [e setFrontFacingWinding:MTLWindingCounterClockwise]; [e setDepthBias:1.5f slopeScale:2.0f clamp:0.01f];
            [e setVertexBuffer:frameBuf offset:0 atIndex:1]; [e setVertexBuffer:copyBuf offset:0 atIndex:2];
            drawBatches(e, true, false);
            [e endEncoding];
        }
        // 2. The world
        {
            MTLRenderPassDescriptor* p = [MTLRenderPassDescriptor renderPassDescriptor];
            if (hdrMs) { p.colorAttachments[0].texture = hdrMs; p.colorAttachments[0].resolveTexture = hdr; p.colorAttachments[0].storeAction = MTLStoreActionMultisampleResolve; }
            else { p.colorAttachments[0].texture = hdr; p.colorAttachments[0].storeAction = MTLStoreActionStore; }
            p.colorAttachments[0].loadAction = MTLLoadActionClear; p.colorAttachments[0].clearColor = MTLClearColorMake(0, 0, 0, 1);
            p.depthAttachment.texture = depthMs; p.depthAttachment.loadAction = MTLLoadActionClear; p.depthAttachment.clearDepth = 0; p.depthAttachment.storeAction = MTLStoreActionDontCare;
            id<MTLRenderCommandEncoder> e = [cb renderCommandEncoderWithDescriptor:p];
            [e setVertexBuffer:frameBuf offset:0 atIndex:1]; [e setFragmentBuffer:frameBuf offset:0 atIndex:1]; [e setVertexBuffer:copyBuf offset:0 atIndex:2];
            [e setFrontFacingWinding:MTLWindingCounterClockwise];   // as in Vulkan: Metal takes clockwise unless told
            [e setFragmentTexture:shadow atIndex:0]; [e setFragmentTexture:veilTex atIndex:1];
            [e setDepthStencilState:dsNone]; [e setRenderPipelineState:pSky]; [e setCullMode:MTLCullModeNone];
            [e drawPrimitives:MTLPrimitiveTypeTriangle vertexStart:0 vertexCount:3];
            [e setDepthStencilState:dsWrite]; drawBatches(e, false, false);
            [e setDepthStencilState:dsTest]; drawBatches(e, false, true);
            [e endEncoding];
        }
        // 3. Colours a screen can show, and the flat layer
        {
            MTLRenderPassDescriptor* p = [MTLRenderPassDescriptor renderPassDescriptor];
            p.colorAttachments[0].texture = out; p.colorAttachments[0].loadAction = MTLLoadActionDontCare; p.colorAttachments[0].storeAction = MTLStoreActionStore;
            id<MTLRenderCommandEncoder> e = [cb renderCommandEncoderWithDescriptor:p];
            [e setRenderPipelineState:pPost]; [e setFragmentBuffer:frameBuf offset:0 atIndex:1]; [e setFragmentTexture:hdr atIndex:0];
            [e drawPrimitives:MTLPrimitiveTypeTriangle vertexStart:0 vertexCount:3];
            if (!ui.verts.empty()) {
                [e setRenderPipelineState:pUi]; float2 size = ui.size;
                [e setVertexBuffer:uiBuf offset:0 atIndex:0]; [e setVertexBytes:&size length:sizeof size atIndex:1];
                [e setFragmentTexture:font atIndex:0]; [e setFragmentTexture:sheet atIndex:1];
                [e drawPrimitives:MTLPrimitiveTypeTriangle vertexStart:0 vertexCount:ui.verts.size()];
            }
            [e endEncoding];
        }
        if (drawable) {
            // The window wants BGRA; a blit cannot swap channels, so draw the finished picture into it.
            MTLRenderPassDescriptor* p = [MTLRenderPassDescriptor renderPassDescriptor];
            p.colorAttachments[0].texture = drawable.texture; p.colorAttachments[0].loadAction = MTLLoadActionDontCare; p.colorAttachments[0].storeAction = MTLStoreActionStore;
            id<MTLRenderCommandEncoder> e = [cb renderCommandEncoderWithDescriptor:p];
            if (!pCopy) { std::string er; pCopy = make("fullVS", "copyFS", MTLPixelFormatBGRA8Unorm, false, NoBlend, 1, false, er); }
            [e setRenderPipelineState:pCopy]; [e setFragmentTexture:out atIndex:0];
            [e drawPrimitives:MTLPrimitiveTypeTriangle vertexStart:0 vertexCount:3];
            [e endEncoding]; [cb presentDrawable:drawable];
        }
        if (out.storageMode == MTLStorageModeManaged) { id<MTLBlitCommandEncoder> b = [cb blitCommandEncoder]; [b synchronizeResource:out]; [b endEncoding]; }
        [cb commit]; [cb waitUntilCompleted];
        hasFrame = true;
        st.gpuMs = std::chrono::duration<double, std::milli>(std::chrono::steady_clock::now() - t0).count();
        }
    }
    id<MTLRenderPipelineState> pCopy;
    std::vector<uint8_t> readBack(int& w, int& h) override {
        w = builtW; h = builtH; std::vector<uint8_t> px; if (!hasFrame) return px;
        px.resize(size_t(w) * size_t(h) * 4);
        [out getBytes:px.data() bytesPerRow:NSUInteger(w) * 4 fromRegion:MTLRegionMake2D(0, 0, NSUInteger(w), NSUInteger(h)) mipmapLevel:0];
        return px;
    }
    Stats stats() const override { return st; }
    ~MtlBoard() override { if (view) SDL_Metal_DestroyView(view); }
};

std::unique_ptr<Board> Board::make(void* window, const std::string& shaderDir, std::string& err) {
    auto b = std::make_unique<MtlBoard>();
    if (!b->init(window, shaderDir, err)) return nullptr;
    return b;
}
}  // namespace board
#endif
