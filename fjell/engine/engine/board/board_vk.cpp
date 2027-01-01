// The board drawn with Vulkan: on Linux, and anywhere else without Metal. See board.h.
// One frame is in flight at a time; the board draws a few thousand copies, so this is not where time goes.
#ifndef __APPLE__
#include "board.h"
#include <vulkan/vulkan.h>
#include <SDL.h>
#include <SDL_vulkan.h>
#include <algorithm>
#include <chrono>
#include <cmath>
#include <cstdio>
#include <cstring>
#include <fstream>
#include <map>

namespace board {
float4x4 sunView(float3 sun, float3 at, float reach, int mapSize);

namespace {
constexpr int kShadow = 2048;
constexpr VkFormat kHdr = VK_FORMAT_R16G16B16A16_SFLOAT, kDepth = VK_FORMAT_D32_SFLOAT, kOut = VK_FORMAT_R8G8B8A8_UNORM;

struct FrameData {
    float4x4 viewProj, shadowMat, invViewProj;
    float4 eye, sun, sunColor, sky, ground, fog, fogEnd, horizon, zenith, veilRect, grade, misc;
};
struct DrawPush { uint32_t surface; float rough, metal, pad; };

#define VK(x) do { VkResult r_ = (x); if (r_ != VK_SUCCESS) { fprintf(stderr, "board: %s failed (%d) at line %d\n", #x, int(r_), __LINE__); } } while (0)

struct Buffer { VkBuffer b = VK_NULL_HANDLE; VkDeviceMemory m = VK_NULL_HANDLE; size_t size = 0; void* map = nullptr; };
struct Image { VkImage i = VK_NULL_HANDLE; VkDeviceMemory m = VK_NULL_HANDLE; VkImageView v = VK_NULL_HANDLE; int w = 0, h = 0, mips = 1; VkFormat f = VK_FORMAT_UNDEFINED; };
struct Mesh { Buffer verts, index; uint32_t count = 0; int picture = -1; Surface surface = Solid; float rough = 0.8f, metal = 0; bool live = false; };
struct Picture { Image img; VkDescriptorSet set = VK_NULL_HANDLE; };
}  // namespace

class VkBoard : public Board {
public:
    SDL_Window* win = nullptr;
    VkInstance inst = VK_NULL_HANDLE; VkPhysicalDevice phys = VK_NULL_HANDLE; VkDevice dev = VK_NULL_HANDLE; VkQueue queue = VK_NULL_HANDLE; uint32_t family = 0;
    VkSurfaceKHR surface = VK_NULL_HANDLE; VkSwapchainKHR swap = VK_NULL_HANDLE; std::vector<VkImage> swapImages; VkExtent2D swapSize{0, 0}; VkFormat swapFormat = VK_FORMAT_B8G8R8A8_UNORM;
    VkSemaphore acquired = VK_NULL_HANDLE, finished = VK_NULL_HANDLE;
    VkCommandPool pool = VK_NULL_HANDLE; VkCommandBuffer cmd = VK_NULL_HANDLE; VkFence fence = VK_NULL_HANDLE;
    VkPhysicalDeviceMemoryProperties memProps{}; std::string gpuName;
    VkSampler linearRepeat = VK_NULL_HANDLE, linearClamp = VK_NULL_HANDLE, shadowCmp = VK_NULL_HANDLE;
    VkDescriptorSetLayout frameLayout = VK_NULL_HANDLE, pictureLayout = VK_NULL_HANDLE, uiLayout = VK_NULL_HANDLE;
    VkPipelineLayout litLayout = VK_NULL_HANDLE, uiPipeLayout = VK_NULL_HANDLE;
    VkPipeline pSolid = VK_NULL_HANDLE, pCutout = VK_NULL_HANDLE, pBlend = VK_NULL_HANDLE, pShadow = VK_NULL_HANDLE, pShadowCut = VK_NULL_HANDLE, pSky = VK_NULL_HANDLE, pPost = VK_NULL_HANDLE, pUi = VK_NULL_HANDLE;
    VkDescriptorPool descPool = VK_NULL_HANDLE; VkDescriptorSet frameSet = VK_NULL_HANDLE, sceneSet = VK_NULL_HANDLE, uiSet = VK_NULL_HANDLE;
    Image shadow, hdrMs, depthMs, hdr, out, veilImg, font, sheet, white;
    Buffer frameBuf, copyBuf, uiBuf, readBuf;
    std::vector<Mesh> meshes; std::vector<Picture> pictures;
    struct Batch { int mesh; uint32_t first, count; bool faded; };
    std::vector<Batch> batches; std::vector<Copy> copies;
    int W = 0, H = 0, builtW = 0, builtH = 0, builtSamples = 0; bool veilOn = false, hasFrame = false;
    std::string dir; Stats st;

    ~VkBoard() override;
    bool init(void* window, const std::string& shaderDir, std::string& err);

    // ---- memory
    uint32_t memType(uint32_t bits, VkMemoryPropertyFlags want) {
        for (uint32_t i = 0; i < memProps.memoryTypeCount; i++) if ((bits & (1u << i)) && (memProps.memoryTypes[i].propertyFlags & want) == want) return i;
        return 0;
    }
    Buffer buffer(size_t n, VkBufferUsageFlags use, bool host) {
        Buffer b; b.size = std::max<size_t>(n, 16);
        VkBufferCreateInfo ci{VK_STRUCTURE_TYPE_BUFFER_CREATE_INFO}; ci.size = b.size; ci.usage = use; ci.sharingMode = VK_SHARING_MODE_EXCLUSIVE;
        VK(vkCreateBuffer(dev, &ci, nullptr, &b.b));
        VkMemoryRequirements r; vkGetBufferMemoryRequirements(dev, b.b, &r);
        VkMemoryAllocateInfo ai{VK_STRUCTURE_TYPE_MEMORY_ALLOCATE_INFO}; ai.allocationSize = r.size;
        ai.memoryTypeIndex = memType(r.memoryTypeBits, host ? VK_MEMORY_PROPERTY_HOST_VISIBLE_BIT | VK_MEMORY_PROPERTY_HOST_COHERENT_BIT : VK_MEMORY_PROPERTY_DEVICE_LOCAL_BIT);
        VK(vkAllocateMemory(dev, &ai, nullptr, &b.m)); VK(vkBindBufferMemory(dev, b.b, b.m, 0));
        if (host) VK(vkMapMemory(dev, b.m, 0, VK_WHOLE_SIZE, 0, &b.map));
        return b;
    }
    void free(Buffer& b) { if (b.b) { vkDestroyBuffer(dev, b.b, nullptr); vkFreeMemory(dev, b.m, nullptr); } b = Buffer{}; }
    Image image(int w, int h, VkFormat f, VkImageUsageFlags use, int mips = 1, int samples = 1) {
        Image im; im.w = w; im.h = h; im.f = f; im.mips = mips;
        VkImageCreateInfo ci{VK_STRUCTURE_TYPE_IMAGE_CREATE_INFO}; ci.imageType = VK_IMAGE_TYPE_2D; ci.format = f; ci.extent = {uint32_t(w), uint32_t(h), 1};
        ci.mipLevels = uint32_t(mips); ci.arrayLayers = 1; ci.samples = VkSampleCountFlagBits(samples); ci.tiling = VK_IMAGE_TILING_OPTIMAL; ci.usage = use; ci.initialLayout = VK_IMAGE_LAYOUT_UNDEFINED;
        VK(vkCreateImage(dev, &ci, nullptr, &im.i));
        VkMemoryRequirements r; vkGetImageMemoryRequirements(dev, im.i, &r);
        VkMemoryAllocateInfo ai{VK_STRUCTURE_TYPE_MEMORY_ALLOCATE_INFO}; ai.allocationSize = r.size; ai.memoryTypeIndex = memType(r.memoryTypeBits, VK_MEMORY_PROPERTY_DEVICE_LOCAL_BIT);
        VK(vkAllocateMemory(dev, &ai, nullptr, &im.m)); VK(vkBindImageMemory(dev, im.i, im.m, 0));
        VkImageViewCreateInfo vi{VK_STRUCTURE_TYPE_IMAGE_VIEW_CREATE_INFO}; vi.image = im.i; vi.viewType = VK_IMAGE_VIEW_TYPE_2D; vi.format = f;
        bool depth = f == kDepth; vi.subresourceRange = {VkImageAspectFlags(depth ? VK_IMAGE_ASPECT_DEPTH_BIT : VK_IMAGE_ASPECT_COLOR_BIT), 0, uint32_t(mips), 0, 1};
        VK(vkCreateImageView(dev, &vi, nullptr, &im.v));
        return im;
    }
    void free(Image& im) { if (im.i) { vkDestroyImageView(dev, im.v, nullptr); vkDestroyImage(dev, im.i, nullptr); vkFreeMemory(dev, im.m, nullptr); } im = Image{}; }

    // ---- one-off work on the queue
    VkCommandBuffer once() {
        VkCommandBufferAllocateInfo ai{VK_STRUCTURE_TYPE_COMMAND_BUFFER_ALLOCATE_INFO}; ai.commandPool = pool; ai.level = VK_COMMAND_BUFFER_LEVEL_PRIMARY; ai.commandBufferCount = 1;
        VkCommandBuffer c; VK(vkAllocateCommandBuffers(dev, &ai, &c));
        VkCommandBufferBeginInfo bi{VK_STRUCTURE_TYPE_COMMAND_BUFFER_BEGIN_INFO}; bi.flags = VK_COMMAND_BUFFER_USAGE_ONE_TIME_SUBMIT_BIT; vkBeginCommandBuffer(c, &bi);
        return c;
    }
    void done(VkCommandBuffer c) {
        vkEndCommandBuffer(c);
        VkSubmitInfo si{VK_STRUCTURE_TYPE_SUBMIT_INFO}; si.commandBufferCount = 1; si.pCommandBuffers = &c;
        VK(vkQueueSubmit(queue, 1, &si, VK_NULL_HANDLE)); vkQueueWaitIdle(queue); vkFreeCommandBuffers(dev, pool, 1, &c);
    }
    static void barrier(VkCommandBuffer c, VkImage i, VkImageLayout from, VkImageLayout to, VkImageAspectFlags aspect = VK_IMAGE_ASPECT_COLOR_BIT, uint32_t mip = 0, uint32_t mips = VK_REMAINING_MIP_LEVELS) {
        VkImageMemoryBarrier2 b{VK_STRUCTURE_TYPE_IMAGE_MEMORY_BARRIER_2};
        b.srcStageMask = VK_PIPELINE_STAGE_2_ALL_COMMANDS_BIT; b.srcAccessMask = VK_ACCESS_2_MEMORY_WRITE_BIT;
        b.dstStageMask = VK_PIPELINE_STAGE_2_ALL_COMMANDS_BIT; b.dstAccessMask = VK_ACCESS_2_MEMORY_READ_BIT | VK_ACCESS_2_MEMORY_WRITE_BIT;
        b.oldLayout = from; b.newLayout = to; b.srcQueueFamilyIndex = b.dstQueueFamilyIndex = VK_QUEUE_FAMILY_IGNORED; b.image = i;
        b.subresourceRange = {aspect, mip, mips, 0, 1};
        VkDependencyInfo d{VK_STRUCTURE_TYPE_DEPENDENCY_INFO}; d.imageMemoryBarrierCount = 1; d.pImageMemoryBarriers = &b;
        vkCmdPipelineBarrier2(c, &d);
    }
    void fill(Image& im, const void* data, size_t bytes, bool makeMips) {
        Buffer s = buffer(bytes, VK_BUFFER_USAGE_TRANSFER_SRC_BIT, true); memcpy(s.map, data, bytes);
        VkCommandBuffer c = once();
        barrier(c, im.i, VK_IMAGE_LAYOUT_UNDEFINED, VK_IMAGE_LAYOUT_TRANSFER_DST_OPTIMAL);
        VkBufferImageCopy r{}; r.imageSubresource = {VK_IMAGE_ASPECT_COLOR_BIT, 0, 0, 1}; r.imageExtent = {uint32_t(im.w), uint32_t(im.h), 1};
        vkCmdCopyBufferToImage(c, s.b, im.i, VK_IMAGE_LAYOUT_TRANSFER_DST_OPTIMAL, 1, &r);
        if (makeMips && im.mips > 1) {
            int w = im.w, h = im.h;
            for (int m = 1; m < im.mips; m++) {
                barrier(c, im.i, VK_IMAGE_LAYOUT_TRANSFER_DST_OPTIMAL, VK_IMAGE_LAYOUT_TRANSFER_SRC_OPTIMAL, VK_IMAGE_ASPECT_COLOR_BIT, uint32_t(m - 1), 1);
                VkImageBlit b{}; b.srcSubresource = {VK_IMAGE_ASPECT_COLOR_BIT, uint32_t(m - 1), 0, 1}; b.srcOffsets[1] = {w, h, 1};
                int nw = std::max(1, w / 2), nh = std::max(1, h / 2);
                b.dstSubresource = {VK_IMAGE_ASPECT_COLOR_BIT, uint32_t(m), 0, 1}; b.dstOffsets[1] = {nw, nh, 1};
                vkCmdBlitImage(c, im.i, VK_IMAGE_LAYOUT_TRANSFER_SRC_OPTIMAL, im.i, VK_IMAGE_LAYOUT_TRANSFER_DST_OPTIMAL, 1, &b, VK_FILTER_LINEAR);
                barrier(c, im.i, VK_IMAGE_LAYOUT_TRANSFER_SRC_OPTIMAL, VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL, VK_IMAGE_ASPECT_COLOR_BIT, uint32_t(m - 1), 1);
                w = nw; h = nh;
            }
            barrier(c, im.i, VK_IMAGE_LAYOUT_TRANSFER_DST_OPTIMAL, VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL, VK_IMAGE_ASPECT_COLOR_BIT, uint32_t(im.mips - 1), 1);
        } else {
            barrier(c, im.i, VK_IMAGE_LAYOUT_TRANSFER_DST_OPTIMAL, VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL);
        }
        done(c); free(s);
    }
    Buffer deviceBuffer(const void* data, size_t bytes, VkBufferUsageFlags use) {
        Buffer b = buffer(bytes, use | VK_BUFFER_USAGE_TRANSFER_DST_BIT, false);
        Buffer s = buffer(bytes, VK_BUFFER_USAGE_TRANSFER_SRC_BIT, true); memcpy(s.map, data, bytes);
        VkCommandBuffer c = once(); VkBufferCopy r{0, 0, bytes}; vkCmdCopyBuffer(c, s.b, b.b, 1, &r); done(c); free(s);
        return b;
    }
    VkDescriptorSet pictureSet(const Image& im) {
        VkDescriptorSetAllocateInfo ai{VK_STRUCTURE_TYPE_DESCRIPTOR_SET_ALLOCATE_INFO}; ai.descriptorPool = descPool; ai.descriptorSetCount = 1; ai.pSetLayouts = &pictureLayout;
        VkDescriptorSet s; VK(vkAllocateDescriptorSets(dev, &ai, &s));
        VkDescriptorImageInfo ii{linearRepeat, im.v, VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL};
        VkWriteDescriptorSet w{VK_STRUCTURE_TYPE_WRITE_DESCRIPTOR_SET}; w.dstSet = s; w.dstBinding = 0; w.descriptorCount = 1; w.descriptorType = VK_DESCRIPTOR_TYPE_COMBINED_IMAGE_SAMPLER; w.pImageInfo = &ii;
        vkUpdateDescriptorSets(dev, 1, &w, 0, nullptr);
        return s;
    }

    // ---- pipelines
    VkShaderModule module(const std::string& name, std::string& err) {
        std::ifstream f(dir + "/" + name + ".spv", std::ios::binary);
        std::vector<char> code((std::istreambuf_iterator<char>(f)), std::istreambuf_iterator<char>());
        if (code.empty()) { err = "missing shader " + dir + "/" + name + ".spv"; return VK_NULL_HANDLE; }
        VkShaderModuleCreateInfo ci{VK_STRUCTURE_TYPE_SHADER_MODULE_CREATE_INFO}; ci.codeSize = code.size(); ci.pCode = reinterpret_cast<const uint32_t*>(code.data());
        VkShaderModule m; VK(vkCreateShaderModule(dev, &ci, nullptr, &m)); return m;
    }
    enum Blend { NoBlend, AlphaBlend };
    struct PipeDesc { std::string vs, fs; VkPipelineLayout layout; VkFormat color = VK_FORMAT_UNDEFINED; bool depth = true, depthWrite = true; VkCompareOp cmp = VK_COMPARE_OP_GREATER_OR_EQUAL;
                      Blend blend = NoBlend; VkCullModeFlags cull = VK_CULL_MODE_BACK_BIT; int samples = 1; bool mesh = false; bool bias = false; };
    VkPipeline pipeline(const PipeDesc& d, std::string& err) {
        VkShaderModule vs = module(d.vs, err), fs = d.fs.empty() ? VK_NULL_HANDLE : module(d.fs, err);
        if (!vs || (!d.fs.empty() && !fs)) return VK_NULL_HANDLE;
        VkPipelineShaderStageCreateInfo stages[2] = {{VK_STRUCTURE_TYPE_PIPELINE_SHADER_STAGE_CREATE_INFO}, {VK_STRUCTURE_TYPE_PIPELINE_SHADER_STAGE_CREATE_INFO}};
        stages[0].stage = VK_SHADER_STAGE_VERTEX_BIT; stages[0].module = vs; stages[0].pName = "main";
        stages[1].stage = VK_SHADER_STAGE_FRAGMENT_BIT; stages[1].module = fs; stages[1].pName = "main";
        VkVertexInputBindingDescription bind{0, sizeof(Vertex), VK_VERTEX_INPUT_RATE_VERTEX};
        VkVertexInputAttributeDescription attrs[5] = {{0, 0, VK_FORMAT_R32G32B32_SFLOAT, 0}, {1, 0, VK_FORMAT_R32G32B32_SFLOAT, 16}, {2, 0, VK_FORMAT_R32G32_SFLOAT, 32},
                                                      {3, 0, VK_FORMAT_R8G8B8A8_UNORM, 40}, {4, 0, VK_FORMAT_R32_SFLOAT, 44}};
        VkPipelineVertexInputStateCreateInfo vi{VK_STRUCTURE_TYPE_PIPELINE_VERTEX_INPUT_STATE_CREATE_INFO};
        if (d.mesh) { vi.vertexBindingDescriptionCount = 1; vi.pVertexBindingDescriptions = &bind; vi.vertexAttributeDescriptionCount = 5; vi.pVertexAttributeDescriptions = attrs; }
        VkPipelineInputAssemblyStateCreateInfo ia{VK_STRUCTURE_TYPE_PIPELINE_INPUT_ASSEMBLY_STATE_CREATE_INFO}; ia.topology = VK_PRIMITIVE_TOPOLOGY_TRIANGLE_LIST;
        VkPipelineViewportStateCreateInfo vp{VK_STRUCTURE_TYPE_PIPELINE_VIEWPORT_STATE_CREATE_INFO}; vp.viewportCount = 1; vp.scissorCount = 1;
        VkPipelineRasterizationStateCreateInfo rs{VK_STRUCTURE_TYPE_PIPELINE_RASTERIZATION_STATE_CREATE_INFO}; rs.polygonMode = VK_POLYGON_MODE_FILL; rs.cullMode = d.cull;
        rs.frontFace = VK_FRONT_FACE_COUNTER_CLOCKWISE; rs.lineWidth = 1; if (d.bias) { rs.depthBiasEnable = VK_TRUE; rs.depthBiasConstantFactor = 1.5f; rs.depthBiasSlopeFactor = 2.0f; }
        VkPipelineMultisampleStateCreateInfo ms{VK_STRUCTURE_TYPE_PIPELINE_MULTISAMPLE_STATE_CREATE_INFO}; ms.rasterizationSamples = VkSampleCountFlagBits(d.samples);
        VkPipelineDepthStencilStateCreateInfo ds{VK_STRUCTURE_TYPE_PIPELINE_DEPTH_STENCIL_STATE_CREATE_INFO}; ds.depthTestEnable = d.depth; ds.depthWriteEnable = d.depthWrite; ds.depthCompareOp = d.cmp;
        VkPipelineColorBlendAttachmentState ba{}; ba.colorWriteMask = 0xf;
        if (d.blend == AlphaBlend) { ba.blendEnable = VK_TRUE; ba.srcColorBlendFactor = VK_BLEND_FACTOR_SRC_ALPHA; ba.dstColorBlendFactor = VK_BLEND_FACTOR_ONE_MINUS_SRC_ALPHA; ba.colorBlendOp = VK_BLEND_OP_ADD;
                                     ba.srcAlphaBlendFactor = VK_BLEND_FACTOR_ONE; ba.dstAlphaBlendFactor = VK_BLEND_FACTOR_ONE_MINUS_SRC_ALPHA; ba.alphaBlendOp = VK_BLEND_OP_ADD; }
        VkPipelineColorBlendStateCreateInfo cb{VK_STRUCTURE_TYPE_PIPELINE_COLOR_BLEND_STATE_CREATE_INFO}; cb.attachmentCount = d.color != VK_FORMAT_UNDEFINED ? 1 : 0; cb.pAttachments = &ba;
        VkDynamicState dyn[] = {VK_DYNAMIC_STATE_VIEWPORT, VK_DYNAMIC_STATE_SCISSOR};
        VkPipelineDynamicStateCreateInfo dy{VK_STRUCTURE_TYPE_PIPELINE_DYNAMIC_STATE_CREATE_INFO}; dy.dynamicStateCount = 2; dy.pDynamicStates = dyn;
        VkPipelineRenderingCreateInfo ri{VK_STRUCTURE_TYPE_PIPELINE_RENDERING_CREATE_INFO};
        if (d.color != VK_FORMAT_UNDEFINED) { ri.colorAttachmentCount = 1; ri.pColorAttachmentFormats = &d.color; }
        ri.depthAttachmentFormat = d.depth || d.color == VK_FORMAT_UNDEFINED ? kDepth : VK_FORMAT_UNDEFINED;
        VkGraphicsPipelineCreateInfo ci{VK_STRUCTURE_TYPE_GRAPHICS_PIPELINE_CREATE_INFO}; ci.pNext = &ri;
        ci.stageCount = fs ? 2 : 1; ci.pStages = stages; ci.pVertexInputState = &vi; ci.pInputAssemblyState = &ia; ci.pViewportState = &vp; ci.pRasterizationState = &rs;
        ci.pMultisampleState = &ms; ci.pDepthStencilState = &ds; ci.pColorBlendState = &cb; ci.pDynamicState = &dy; ci.layout = d.layout;
        VkPipeline p = VK_NULL_HANDLE; VkResult r = vkCreateGraphicsPipelines(dev, VK_NULL_HANDLE, 1, &ci, nullptr, &p);
        if (r != VK_SUCCESS) err = "pipeline " + d.vs + "/" + d.fs + " failed";
        vkDestroyShaderModule(dev, vs, nullptr); if (fs) vkDestroyShaderModule(dev, fs, nullptr);
        return p;
    }
    void dropPipelines() {
        for (VkPipeline* p : {&pSolid, &pCutout, &pBlend, &pShadow, &pShadowCut, &pSky, &pPost, &pUi}) { if (*p) vkDestroyPipeline(dev, *p, nullptr); *p = VK_NULL_HANDLE; }
    }
    bool pipelines(std::string& err) {
        dropPipelines(); int s = samples;
        pSolid = pipeline({"lit.vert", "lit.frag", litLayout, kHdr, true, true, VK_COMPARE_OP_GREATER_OR_EQUAL, NoBlend, VK_CULL_MODE_BACK_BIT, s, true}, err);
        pCutout = pipeline({"lit.vert", "lit.frag", litLayout, kHdr, true, true, VK_COMPARE_OP_GREATER_OR_EQUAL, NoBlend, VK_CULL_MODE_NONE, s, true}, err);
        pBlend = pipeline({"lit.vert", "lit.frag", litLayout, kHdr, true, false, VK_COMPARE_OP_GREATER_OR_EQUAL, AlphaBlend, VK_CULL_MODE_NONE, s, true}, err);
        pShadow = pipeline({"shadow.vert", "", litLayout, VK_FORMAT_UNDEFINED, true, true, VK_COMPARE_OP_LESS_OR_EQUAL, NoBlend, VK_CULL_MODE_NONE, 1, true, true}, err);
        pShadowCut = pipeline({"shadow.vert", "shadow.frag", litLayout, VK_FORMAT_UNDEFINED, true, true, VK_COMPARE_OP_LESS_OR_EQUAL, NoBlend, VK_CULL_MODE_NONE, 1, true, true}, err);
        pSky = pipeline({"full.vert", "sky.frag", litLayout, kHdr, false, false, VK_COMPARE_OP_ALWAYS, NoBlend, VK_CULL_MODE_NONE, s, false}, err);
        pPost = pipeline({"full.vert", "post.frag", litLayout, kOut, false, false, VK_COMPARE_OP_ALWAYS, NoBlend, VK_CULL_MODE_NONE, 1, false}, err);
        pUi = pipeline({"ui.vert", "ui.frag", uiPipeLayout, kOut, false, false, VK_COMPARE_OP_ALWAYS, AlphaBlend, VK_CULL_MODE_NONE, 1, false}, err);
        return err.empty();
    }

    // ---- the pictures a frame is drawn into, remade when its size or smoothing changes
    void targets(std::string& err) {
        if (W == builtW && H == builtH && samples == builtSamples) return;
        vkDeviceWaitIdle(dev);
        for (Image* i : {&hdrMs, &depthMs, &hdr, &out}) free(*i);
        free(readBuf);
        int s = samples;
        if (s != builtSamples) { pipelines(err); }
        if (s > 1) hdrMs = image(W, H, kHdr, VK_IMAGE_USAGE_COLOR_ATTACHMENT_BIT | VK_IMAGE_USAGE_TRANSIENT_ATTACHMENT_BIT, 1, s);
        depthMs = image(W, H, kDepth, VK_IMAGE_USAGE_DEPTH_STENCIL_ATTACHMENT_BIT, 1, s);
        hdr = image(W, H, kHdr, VK_IMAGE_USAGE_COLOR_ATTACHMENT_BIT | VK_IMAGE_USAGE_SAMPLED_BIT);
        out = image(W, H, kOut, VK_IMAGE_USAGE_COLOR_ATTACHMENT_BIT | VK_IMAGE_USAGE_TRANSFER_SRC_BIT);
        readBuf = buffer(size_t(W) * size_t(H) * 4, VK_BUFFER_USAGE_TRANSFER_DST_BIT, true);
        VkDescriptorImageInfo ii{linearClamp, hdr.v, VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL};
        VkWriteDescriptorSet w{VK_STRUCTURE_TYPE_WRITE_DESCRIPTOR_SET}; w.dstSet = sceneSet; w.dstBinding = 0; w.descriptorCount = 1; w.descriptorType = VK_DESCRIPTOR_TYPE_COMBINED_IMAGE_SAMPLER; w.pImageInfo = &ii;
        vkUpdateDescriptorSets(dev, 1, &w, 0, nullptr);
        builtW = W; builtH = H; builtSamples = s;
    }
    void writeFrameSet() {
        VkDescriptorBufferInfo fb{frameBuf.b, 0, sizeof(FrameData)}, cb{copyBuf.b, 0, VK_WHOLE_SIZE};
        VkDescriptorImageInfo si{shadowCmp, shadow.v, VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL}, vi{linearRepeat, veilImg.v, VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL};
        VkWriteDescriptorSet w[4] = {{VK_STRUCTURE_TYPE_WRITE_DESCRIPTOR_SET}, {VK_STRUCTURE_TYPE_WRITE_DESCRIPTOR_SET}, {VK_STRUCTURE_TYPE_WRITE_DESCRIPTOR_SET}, {VK_STRUCTURE_TYPE_WRITE_DESCRIPTOR_SET}};
        for (int i = 0; i < 4; i++) { w[i].dstSet = frameSet; w[i].dstBinding = uint32_t(i); w[i].descriptorCount = 1; }
        w[0].descriptorType = VK_DESCRIPTOR_TYPE_UNIFORM_BUFFER; w[0].pBufferInfo = &fb;
        w[1].descriptorType = VK_DESCRIPTOR_TYPE_STORAGE_BUFFER; w[1].pBufferInfo = &cb;
        w[2].descriptorType = VK_DESCRIPTOR_TYPE_COMBINED_IMAGE_SAMPLER; w[2].pImageInfo = &si;
        w[3].descriptorType = VK_DESCRIPTOR_TYPE_COMBINED_IMAGE_SAMPLER; w[3].pImageInfo = &vi;
        vkUpdateDescriptorSets(dev, 4, w, 0, nullptr);
    }
    void writeUiSet() {
        VkDescriptorBufferInfo ub{uiBuf.b, 0, VK_WHOLE_SIZE};
        VkDescriptorImageInfo fi{linearClamp, font.v, VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL}, ai{linearClamp, sheet.v, VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL};
        VkWriteDescriptorSet w[3] = {{VK_STRUCTURE_TYPE_WRITE_DESCRIPTOR_SET}, {VK_STRUCTURE_TYPE_WRITE_DESCRIPTOR_SET}, {VK_STRUCTURE_TYPE_WRITE_DESCRIPTOR_SET}};
        for (int i = 0; i < 3; i++) { w[i].dstSet = uiSet; w[i].dstBinding = uint32_t(i); w[i].descriptorCount = 1; }
        w[0].descriptorType = VK_DESCRIPTOR_TYPE_STORAGE_BUFFER; w[0].pBufferInfo = &ub;
        w[1].descriptorType = VK_DESCRIPTOR_TYPE_COMBINED_IMAGE_SAMPLER; w[1].pImageInfo = &fi;
        w[2].descriptorType = VK_DESCRIPTOR_TYPE_COMBINED_IMAGE_SAMPLER; w[2].pImageInfo = &ai;
        vkUpdateDescriptorSets(dev, 3, w, 0, nullptr);
    }
    void grow(Buffer& b, size_t need, VkBufferUsageFlags use, bool frame) {
        if (b.size >= need) return;
        vkDeviceWaitIdle(dev); free(b); b = buffer(std::max(need, size_t(64 << 10)) * 2, use, true);
        if (frame) writeFrameSet(); else writeUiSet();
    }
    bool makeSwapchain();

    // ---- Board
    int addMesh(const MeshData& m) override {
        Mesh k; if (m.verts.empty() || m.index.empty()) return -1;
        k.verts = deviceBuffer(m.verts.data(), m.verts.size() * sizeof(Vertex), VK_BUFFER_USAGE_VERTEX_BUFFER_BIT);
        k.index = deviceBuffer(m.index.data(), m.index.size() * 4, VK_BUFFER_USAGE_INDEX_BUFFER_BIT);
        k.count = uint32_t(m.index.size()); k.picture = m.picture; k.surface = m.surface; k.rough = m.rough; k.metal = m.metal; k.live = true;
        for (size_t i = 0; i < meshes.size(); i++) if (!meshes[i].live) { meshes[i] = k; return int(i); }
        meshes.push_back(k); return int(meshes.size()) - 1;
    }
    void dropMesh(int i) override {
        if (i < 0 || i >= int(meshes.size()) || !meshes[size_t(i)].live) return;
        vkDeviceWaitIdle(dev); free(meshes[size_t(i)].verts); free(meshes[size_t(i)].index); meshes[size_t(i)] = Mesh{};
    }
    int addPicture(const std::vector<uint8_t>& rgba, int w, int h, bool srgb) override {
        (void)srgb;   // colours are made linear in the shader
        int mips = int(std::floor(std::log2(std::max(w, h)))) + 1;
        Picture p; p.img = image(w, h, VK_FORMAT_R8G8B8A8_UNORM, VK_IMAGE_USAGE_SAMPLED_BIT | VK_IMAGE_USAGE_TRANSFER_DST_BIT | VK_IMAGE_USAGE_TRANSFER_SRC_BIT, mips);
        fill(p.img, rgba.data(), size_t(w) * size_t(h) * 4, true); p.set = pictureSet(p.img);
        pictures.push_back(p); return int(pictures.size()) - 1;
    }
    void setFont(const std::vector<uint8_t>& a, int w, int h) override {
        vkDeviceWaitIdle(dev); free(font); font = image(w, h, VK_FORMAT_R8_UNORM, VK_IMAGE_USAGE_SAMPLED_BIT | VK_IMAGE_USAGE_TRANSFER_DST_BIT); fill(font, a.data(), size_t(w) * size_t(h), false); writeUiSet();
    }
    void setSheet(const std::vector<uint8_t>& a, int w, int h) override {
        vkDeviceWaitIdle(dev); free(sheet); sheet = image(w, h, VK_FORMAT_R8G8B8A8_UNORM, VK_IMAGE_USAGE_SAMPLED_BIT | VK_IMAGE_USAGE_TRANSFER_DST_BIT); fill(sheet, a.data(), size_t(w) * size_t(h) * 4, false); writeUiSet();
    }
    Veil veil;
    void setVeil(const Veil& v) override {
        veil = v; veilOn = v.w > 0 && v.h > 0 && v.rg.size() >= size_t(v.w) * size_t(v.h) * 2;
        if (!veilOn) return;
        vkDeviceWaitIdle(dev);
        if (veilImg.w != v.w || veilImg.h != v.h) { free(veilImg); veilImg = image(v.w, v.h, VK_FORMAT_R8G8_UNORM, VK_IMAGE_USAGE_SAMPLED_BIT | VK_IMAGE_USAGE_TRANSFER_DST_BIT); }
        fill(veilImg, v.rg.data(), size_t(v.w) * size_t(v.h) * 2, false); writeFrameSet();
    }
    void begin(int width, int height) override { W = std::max(1, width); H = std::max(1, height); batches.clear(); copies.clear(); }
    void put(int mesh, const Copy* c, size_t n) override {
        if (mesh < 0 || mesh >= int(meshes.size()) || !meshes[size_t(mesh)].live || !n) return;
        size_t solid = 0; for (size_t i = 0; i < n; i++) if (c[i].tint.w >= 0.999f) solid++;
        // The faded ones go in a batch of their own, drawn after everything solid.
        if (solid) { batches.push_back({mesh, uint32_t(copies.size()), uint32_t(solid), false}); for (size_t i = 0; i < n; i++) if (c[i].tint.w >= 0.999f) copies.push_back(c[i]); }
        if (solid < n) { batches.push_back({mesh, uint32_t(copies.size()), uint32_t(n - solid), true}); for (size_t i = 0; i < n; i++) if (c[i].tint.w < 0.999f) copies.push_back(c[i]); }
    }
    void draw(const Camera& cam, const Light& l, const UiFrame& ui) override;
    std::vector<uint8_t> readBack(int& w, int& h) override {
        w = builtW; h = builtH; std::vector<uint8_t> px;
        if (!hasFrame) return px;
        px.resize(size_t(w) * size_t(h) * 4); memcpy(px.data(), readBuf.map, px.size()); return px;
    }
    Stats stats() const override { return st; }

    void drawBatches(VkCommandBuffer c, bool shadowPass, bool faded) {
        for (const Batch& b : batches) {
            const Mesh& m = meshes[size_t(b.mesh)];
            if (shadowPass && (m.surface == Water || m.surface == Unlit || b.faded)) continue;
            if (!shadowPass && (b.faded || m.surface == Water) != faded) continue;   // water and faded copies come after the solid world
            VkPipeline p = shadowPass ? (m.surface == Cutout ? pShadowCut : pShadow) : faded ? pBlend : m.surface == Cutout ? pCutout : pSolid;
            vkCmdBindPipeline(c, VK_PIPELINE_BIND_POINT_GRAPHICS, p);
            int pic = m.picture >= 0 && m.picture < int(pictures.size()) ? m.picture : -1;
            VkDescriptorSet ps = pic >= 0 ? pictures[size_t(pic)].set : whiteSet;
            vkCmdBindDescriptorSets(c, VK_PIPELINE_BIND_POINT_GRAPHICS, litLayout, 1, 1, &ps, 0, nullptr);
            DrawPush dp{uint32_t(m.surface), m.rough, m.metal, 0};
            vkCmdPushConstants(c, litLayout, VK_SHADER_STAGE_VERTEX_BIT | VK_SHADER_STAGE_FRAGMENT_BIT, 0, sizeof dp, &dp);
            VkDeviceSize off = 0; vkCmdBindVertexBuffers(c, 0, 1, &m.verts.b, &off); vkCmdBindIndexBuffer(c, m.index.b, 0, VK_INDEX_TYPE_UINT32);
            vkCmdDrawIndexed(c, m.count, b.count, 0, 0, b.first);
            if (!shadowPass) { st.triangles += int(m.count / 3 * b.count); }
        }
    }
    VkDescriptorSet whiteSet = VK_NULL_HANDLE;
};

bool VkBoard::init(void* window, const std::string& shaderDir, std::string& err) {
    dir = shaderDir; win = static_cast<SDL_Window*>(window);
    std::vector<const char*> exts;
    if (win) { unsigned n = 0; SDL_Vulkan_GetInstanceExtensions(win, &n, nullptr); exts.resize(n); SDL_Vulkan_GetInstanceExtensions(win, &n, exts.data()); }
    VkApplicationInfo app{VK_STRUCTURE_TYPE_APPLICATION_INFO}; app.pApplicationName = "Fjell board"; app.apiVersion = VK_API_VERSION_1_3;
    VkInstanceCreateInfo ici{VK_STRUCTURE_TYPE_INSTANCE_CREATE_INFO}; ici.pApplicationInfo = &app; ici.enabledExtensionCount = uint32_t(exts.size()); ici.ppEnabledExtensionNames = exts.data();
    if (vkCreateInstance(&ici, nullptr, &inst) != VK_SUCCESS) { err = "no Vulkan 1.3"; return false; }
    if (win && !SDL_Vulkan_CreateSurface(win, inst, &surface)) { err = std::string("no surface: ") + SDL_GetError(); return false; }
    uint32_t n = 0; vkEnumeratePhysicalDevices(inst, &n, nullptr); std::vector<VkPhysicalDevice> all(n); vkEnumeratePhysicalDevices(inst, &n, all.data());
    if (all.empty()) { err = "no graphics device"; return false; }
    // Prefer a real card to a software one.
    int best = -1;
    for (size_t i = 0; i < all.size(); i++) {
        VkPhysicalDeviceProperties p; vkGetPhysicalDeviceProperties(all[i], &p);
        int score = p.deviceType == VK_PHYSICAL_DEVICE_TYPE_DISCRETE_GPU ? 3 : p.deviceType == VK_PHYSICAL_DEVICE_TYPE_INTEGRATED_GPU ? 2 : 1;
        if (p.apiVersion < VK_API_VERSION_1_3) continue;
        if (best < 0 || score > best) { best = score; phys = all[i]; gpuName = p.deviceName; }
    }
    if (!phys) { err = "no Vulkan 1.3 device"; return false; }
    vkGetPhysicalDeviceMemoryProperties(phys, &memProps);
    vkGetPhysicalDeviceQueueFamilyProperties(phys, &n, nullptr); std::vector<VkQueueFamilyProperties> fams(n); vkGetPhysicalDeviceQueueFamilyProperties(phys, &n, fams.data());
    for (uint32_t i = 0; i < n; i++) if (fams[i].queueFlags & VK_QUEUE_GRAPHICS_BIT) { family = i; break; }
    float prio = 1; VkDeviceQueueCreateInfo qi{VK_STRUCTURE_TYPE_DEVICE_QUEUE_CREATE_INFO}; qi.queueFamilyIndex = family; qi.queueCount = 1; qi.pQueuePriorities = &prio;
    VkPhysicalDeviceVulkan13Features f13{VK_STRUCTURE_TYPE_PHYSICAL_DEVICE_VULKAN_1_3_FEATURES}; f13.dynamicRendering = VK_TRUE; f13.synchronization2 = VK_TRUE;
    VkPhysicalDeviceFeatures2 f2{VK_STRUCTURE_TYPE_PHYSICAL_DEVICE_FEATURES_2}; f2.pNext = &f13;
    const char* devExt[] = {VK_KHR_SWAPCHAIN_EXTENSION_NAME};
    VkDeviceCreateInfo dci{VK_STRUCTURE_TYPE_DEVICE_CREATE_INFO}; dci.pNext = &f2; dci.queueCreateInfoCount = 1; dci.pQueueCreateInfos = &qi;
    dci.enabledExtensionCount = win ? 1 : 0; dci.ppEnabledExtensionNames = devExt;
    if (vkCreateDevice(phys, &dci, nullptr, &dev) != VK_SUCCESS) { err = "could not open the graphics device"; return false; }
    vkGetDeviceQueue(dev, family, 0, &queue);
    VkCommandPoolCreateInfo pci{VK_STRUCTURE_TYPE_COMMAND_POOL_CREATE_INFO}; pci.flags = VK_COMMAND_POOL_CREATE_RESET_COMMAND_BUFFER_BIT; pci.queueFamilyIndex = family;
    VK(vkCreateCommandPool(dev, &pci, nullptr, &pool));
    VkCommandBufferAllocateInfo cai{VK_STRUCTURE_TYPE_COMMAND_BUFFER_ALLOCATE_INFO}; cai.commandPool = pool; cai.level = VK_COMMAND_BUFFER_LEVEL_PRIMARY; cai.commandBufferCount = 1;
    VK(vkAllocateCommandBuffers(dev, &cai, &cmd));
    VkFenceCreateInfo fci{VK_STRUCTURE_TYPE_FENCE_CREATE_INFO}; VK(vkCreateFence(dev, &fci, nullptr, &fence));
    VkSemaphoreCreateInfo sci{VK_STRUCTURE_TYPE_SEMAPHORE_CREATE_INFO}; VK(vkCreateSemaphore(dev, &sci, nullptr, &acquired)); VK(vkCreateSemaphore(dev, &sci, nullptr, &finished));

    VkSamplerCreateInfo s{VK_STRUCTURE_TYPE_SAMPLER_CREATE_INFO}; s.magFilter = s.minFilter = VK_FILTER_LINEAR; s.mipmapMode = VK_SAMPLER_MIPMAP_MODE_LINEAR; s.maxLod = 16;
    s.addressModeU = s.addressModeV = s.addressModeW = VK_SAMPLER_ADDRESS_MODE_REPEAT; VK(vkCreateSampler(dev, &s, nullptr, &linearRepeat));
    s.addressModeU = s.addressModeV = s.addressModeW = VK_SAMPLER_ADDRESS_MODE_CLAMP_TO_EDGE; VK(vkCreateSampler(dev, &s, nullptr, &linearClamp));
    s.compareEnable = VK_TRUE; s.compareOp = VK_COMPARE_OP_LESS_OR_EQUAL; s.maxLod = 0; s.addressModeU = s.addressModeV = VK_SAMPLER_ADDRESS_MODE_CLAMP_TO_BORDER; s.borderColor = VK_BORDER_COLOR_FLOAT_OPAQUE_WHITE;
    VK(vkCreateSampler(dev, &s, nullptr, &shadowCmp));

    auto layout = [&](std::vector<VkDescriptorType> types, VkShaderStageFlags stages) {
        std::vector<VkDescriptorSetLayoutBinding> b(types.size());
        for (size_t i = 0; i < types.size(); i++) b[i] = {uint32_t(i), types[i], 1, stages, nullptr};
        VkDescriptorSetLayoutCreateInfo ci{VK_STRUCTURE_TYPE_DESCRIPTOR_SET_LAYOUT_CREATE_INFO}; ci.bindingCount = uint32_t(b.size()); ci.pBindings = b.data();
        VkDescriptorSetLayout l; VK(vkCreateDescriptorSetLayout(dev, &ci, nullptr, &l)); return l;
    };
    const VkShaderStageFlags VF = VK_SHADER_STAGE_VERTEX_BIT | VK_SHADER_STAGE_FRAGMENT_BIT;
    frameLayout = layout({VK_DESCRIPTOR_TYPE_UNIFORM_BUFFER, VK_DESCRIPTOR_TYPE_STORAGE_BUFFER, VK_DESCRIPTOR_TYPE_COMBINED_IMAGE_SAMPLER, VK_DESCRIPTOR_TYPE_COMBINED_IMAGE_SAMPLER}, VF);
    pictureLayout = layout({VK_DESCRIPTOR_TYPE_COMBINED_IMAGE_SAMPLER}, VF);
    uiLayout = layout({VK_DESCRIPTOR_TYPE_STORAGE_BUFFER, VK_DESCRIPTOR_TYPE_COMBINED_IMAGE_SAMPLER, VK_DESCRIPTOR_TYPE_COMBINED_IMAGE_SAMPLER}, VF);
    VkPushConstantRange pr{VF, 0, sizeof(DrawPush)};
    VkDescriptorSetLayout sets[2] = {frameLayout, pictureLayout};
    VkPipelineLayoutCreateInfo lci{VK_STRUCTURE_TYPE_PIPELINE_LAYOUT_CREATE_INFO}; lci.setLayoutCount = 2; lci.pSetLayouts = sets; lci.pushConstantRangeCount = 1; lci.pPushConstantRanges = &pr;
    VK(vkCreatePipelineLayout(dev, &lci, nullptr, &litLayout));
    VkPushConstantRange upr{VF, 0, 8}; lci.setLayoutCount = 1; lci.pSetLayouts = &uiLayout; lci.pPushConstantRanges = &upr; VK(vkCreatePipelineLayout(dev, &lci, nullptr, &uiPipeLayout));

    VkDescriptorPoolSize sizes[] = {{VK_DESCRIPTOR_TYPE_UNIFORM_BUFFER, 8}, {VK_DESCRIPTOR_TYPE_STORAGE_BUFFER, 8}, {VK_DESCRIPTOR_TYPE_COMBINED_IMAGE_SAMPLER, 4096}};
    VkDescriptorPoolCreateInfo dpi{VK_STRUCTURE_TYPE_DESCRIPTOR_POOL_CREATE_INFO}; dpi.maxSets = 4096; dpi.poolSizeCount = 3; dpi.pPoolSizes = sizes;
    VK(vkCreateDescriptorPool(dev, &dpi, nullptr, &descPool));
    auto alloc = [&](VkDescriptorSetLayout l) { VkDescriptorSetAllocateInfo ai{VK_STRUCTURE_TYPE_DESCRIPTOR_SET_ALLOCATE_INFO}; ai.descriptorPool = descPool; ai.descriptorSetCount = 1; ai.pSetLayouts = &l; VkDescriptorSet s_; VK(vkAllocateDescriptorSets(dev, &ai, &s_)); return s_; };
    frameSet = alloc(frameLayout); sceneSet = alloc(pictureLayout); uiSet = alloc(uiLayout);

    uint32_t one = 0xffffffffu; white = image(1, 1, VK_FORMAT_R8G8B8A8_UNORM, VK_IMAGE_USAGE_SAMPLED_BIT | VK_IMAGE_USAGE_TRANSFER_DST_BIT); fill(white, &one, 4, false); whiteSet = pictureSet(white);
    uint8_t full = 255; font = image(1, 1, VK_FORMAT_R8_UNORM, VK_IMAGE_USAGE_SAMPLED_BIT | VK_IMAGE_USAGE_TRANSFER_DST_BIT); fill(font, &full, 1, false);
    sheet = image(1, 1, VK_FORMAT_R8G8B8A8_UNORM, VK_IMAGE_USAGE_SAMPLED_BIT | VK_IMAGE_USAGE_TRANSFER_DST_BIT); fill(sheet, &one, 4, false);
    uint16_t seen = 0xffff; veilImg = image(1, 1, VK_FORMAT_R8G8_UNORM, VK_IMAGE_USAGE_SAMPLED_BIT | VK_IMAGE_USAGE_TRANSFER_DST_BIT); fill(veilImg, &seen, 2, false);
    shadow = image(kShadow, kShadow, kDepth, VK_IMAGE_USAGE_DEPTH_STENCIL_ATTACHMENT_BIT | VK_IMAGE_USAGE_SAMPLED_BIT);
    { VkCommandBuffer c = once(); barrier(c, shadow.i, VK_IMAGE_LAYOUT_UNDEFINED, VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL, VK_IMAGE_ASPECT_DEPTH_BIT); done(c); }
    frameBuf = buffer(sizeof(FrameData), VK_BUFFER_USAGE_UNIFORM_BUFFER_BIT, true);
    copyBuf = buffer(1 << 20, VK_BUFFER_USAGE_STORAGE_BUFFER_BIT, true);
    uiBuf = buffer(1 << 20, VK_BUFFER_USAGE_STORAGE_BUFFER_BIT, true);
    writeFrameSet(); writeUiSet();
    if (!pipelines(err)) return false;
    builtSamples = samples;
    builtSamples = -1;   // targets() makes the pictures on the first frame
    st.gpu = gpuName;
    if (win && !makeSwapchain()) { err = "no swapchain"; return false; }
    return true;
}

bool VkBoard::makeSwapchain() {
    vkDeviceWaitIdle(dev);
    VkSurfaceCapabilitiesKHR caps; vkGetPhysicalDeviceSurfaceCapabilitiesKHR(phys, surface, &caps);
    uint32_t n = 0; vkGetPhysicalDeviceSurfaceFormatsKHR(phys, surface, &n, nullptr); std::vector<VkSurfaceFormatKHR> fmts(n); vkGetPhysicalDeviceSurfaceFormatsKHR(phys, surface, &n, fmts.data());
    VkSurfaceFormatKHR fmt = fmts.empty() ? VkSurfaceFormatKHR{VK_FORMAT_B8G8R8A8_UNORM, VK_COLOR_SPACE_SRGB_NONLINEAR_KHR} : fmts[0];
    for (auto& f : fmts) if (f.format == VK_FORMAT_B8G8R8A8_UNORM || f.format == VK_FORMAT_R8G8B8A8_UNORM) { fmt = f; break; }
    swapFormat = fmt.format;
    int w, h; SDL_Vulkan_GetDrawableSize(win, &w, &h);
    swapSize = caps.currentExtent.width != 0xffffffffu ? caps.currentExtent : VkExtent2D{uint32_t(w), uint32_t(h)};
    VkSwapchainCreateInfoKHR ci{VK_STRUCTURE_TYPE_SWAPCHAIN_CREATE_INFO_KHR}; ci.surface = surface; ci.minImageCount = std::max(2u, caps.minImageCount);
    ci.imageFormat = fmt.format; ci.imageColorSpace = fmt.colorSpace; ci.imageExtent = swapSize; ci.imageArrayLayers = 1; ci.imageUsage = VK_IMAGE_USAGE_TRANSFER_DST_BIT | VK_IMAGE_USAGE_COLOR_ATTACHMENT_BIT;
    ci.preTransform = caps.currentTransform; ci.compositeAlpha = VK_COMPOSITE_ALPHA_OPAQUE_BIT_KHR; ci.presentMode = VK_PRESENT_MODE_FIFO_KHR; ci.clipped = VK_TRUE; ci.oldSwapchain = swap;
    VkSwapchainKHR made; if (vkCreateSwapchainKHR(dev, &ci, nullptr, &made) != VK_SUCCESS) return false;
    if (swap) vkDestroySwapchainKHR(dev, swap, nullptr);
    swap = made; vkGetSwapchainImagesKHR(dev, swap, &n, nullptr); swapImages.resize(n); vkGetSwapchainImagesKHR(dev, swap, &n, swapImages.data());
    return true;
}

void VkBoard::draw(const Camera& cam, const Light& l, const UiFrame& ui) {
    auto t0 = std::chrono::steady_clock::now();
    std::string err; targets(err); if (!err.empty()) fprintf(stderr, "board: %s\n", err.c_str());
    st.triangles = 0; st.copies = int(copies.size()); st.meshes = int(batches.size());
    // What the shaders know
    FrameData fd{};
    float4x4 flip = matrix_identity_float4x4; flip.columns[1].y = -1;   // Vulkan's y runs down the screen
    float4x4 vp = simd_mul(flip, simd_mul(cam.proj(float(W) / float(H)), cam.view()));
    fd.viewProj = vp; fd.invViewProj = simd_inverse(vp);
    fd.shadowMat = sunView(l.sun, cam.at, shadowReach, kShadow);
    fd.eye = simd_make_float4(cam.eye, l.time); fd.sun = simd_make_float4(simd::normalize(l.sun), l.exposure); fd.sunColor = simd_make_float4(l.sunColor, 1.0f / kShadow);
    fd.sky = simd_make_float4(l.sky, 0); fd.ground = simd_make_float4(l.ground, 0); fd.fog = simd_make_float4(l.fogColor, l.fogStart); fd.fogEnd = {l.fogEnd, 0, 0, 0};
    fd.horizon = simd_make_float4(l.horizon, 0); fd.zenith = simd_make_float4(l.zenith, 0);
    fd.veilRect = {veil.origin.x, veil.origin.y, 1 / std::max(veil.size.x, 1e-3f), 1 / std::max(veil.size.y, 1e-3f)};
    fd.grade = simd_make_float4(l.grade, l.saturation); fd.misc = {l.contrast, veilOn ? 1.f : 0.f, 1.f / float(W), 1.f / float(H)};
    memcpy(frameBuf.map, &fd, sizeof fd);
    grow(copyBuf, std::max<size_t>(copies.size(), 1) * sizeof(Copy), VK_BUFFER_USAGE_STORAGE_BUFFER_BIT, true);
    if (!copies.empty()) memcpy(copyBuf.map, copies.data(), copies.size() * sizeof(Copy));
    grow(uiBuf, std::max<size_t>(ui.verts.size(), 1) * sizeof(UiVertex), VK_BUFFER_USAGE_STORAGE_BUFFER_BIT, false);
    if (!ui.verts.empty()) memcpy(uiBuf.map, ui.verts.data(), ui.verts.size() * sizeof(UiVertex));

    uint32_t swapIndex = 0; bool present = false;
    if (win && swap) {
        int dw, dh; SDL_Vulkan_GetDrawableSize(win, &dw, &dh);
        if (uint32_t(dw) != swapSize.width || uint32_t(dh) != swapSize.height) makeSwapchain();
        VkResult r = vkAcquireNextImageKHR(dev, swap, UINT64_MAX, acquired, VK_NULL_HANDLE, &swapIndex);
        if (r == VK_ERROR_OUT_OF_DATE_KHR) { makeSwapchain(); r = vkAcquireNextImageKHR(dev, swap, UINT64_MAX, acquired, VK_NULL_HANDLE, &swapIndex); }
        present = r == VK_SUCCESS || r == VK_SUBOPTIMAL_KHR;
    }

    VkCommandBuffer c = cmd; vkResetCommandBuffer(c, 0);
    VkCommandBufferBeginInfo bi{VK_STRUCTURE_TYPE_COMMAND_BUFFER_BEGIN_INFO}; bi.flags = VK_COMMAND_BUFFER_USAGE_ONE_TIME_SUBMIT_BIT; vkBeginCommandBuffer(c, &bi);
    VkDescriptorSet fs = frameSet;
    auto viewport = [&](int w, int h) { VkViewport v{0, 0, float(w), float(h), 0, 1}; VkRect2D s{{0, 0}, {uint32_t(w), uint32_t(h)}}; vkCmdSetViewport(c, 0, 1, &v); vkCmdSetScissor(c, 0, 1, &s); };

    // 1. The sun's view
    barrier(c, shadow.i, VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL, VK_IMAGE_LAYOUT_DEPTH_ATTACHMENT_OPTIMAL, VK_IMAGE_ASPECT_DEPTH_BIT);
    {
        VkRenderingAttachmentInfo da{VK_STRUCTURE_TYPE_RENDERING_ATTACHMENT_INFO}; da.imageView = shadow.v; da.imageLayout = VK_IMAGE_LAYOUT_DEPTH_ATTACHMENT_OPTIMAL;
        da.loadOp = VK_ATTACHMENT_LOAD_OP_CLEAR; da.storeOp = VK_ATTACHMENT_STORE_OP_STORE; da.clearValue.depthStencil = {1, 0};
        VkRenderingInfo ri{VK_STRUCTURE_TYPE_RENDERING_INFO}; ri.renderArea = {{0, 0}, {kShadow, kShadow}}; ri.layerCount = 1; ri.pDepthAttachment = &da;
        vkCmdBeginRendering(c, &ri); viewport(kShadow, kShadow);
        vkCmdBindDescriptorSets(c, VK_PIPELINE_BIND_POINT_GRAPHICS, litLayout, 0, 1, &fs, 0, nullptr);
        drawBatches(c, true, false);
        vkCmdEndRendering(c);
    }
    barrier(c, shadow.i, VK_IMAGE_LAYOUT_DEPTH_ATTACHMENT_OPTIMAL, VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL, VK_IMAGE_ASPECT_DEPTH_BIT);

    // 2. The world, in light that can be brighter than white
    barrier(c, hdr.i, VK_IMAGE_LAYOUT_UNDEFINED, VK_IMAGE_LAYOUT_COLOR_ATTACHMENT_OPTIMAL);
    if (hdrMs.i) barrier(c, hdrMs.i, VK_IMAGE_LAYOUT_UNDEFINED, VK_IMAGE_LAYOUT_COLOR_ATTACHMENT_OPTIMAL);
    barrier(c, depthMs.i, VK_IMAGE_LAYOUT_UNDEFINED, VK_IMAGE_LAYOUT_DEPTH_ATTACHMENT_OPTIMAL, VK_IMAGE_ASPECT_DEPTH_BIT);
    {
        VkRenderingAttachmentInfo ca{VK_STRUCTURE_TYPE_RENDERING_ATTACHMENT_INFO}; ca.imageLayout = VK_IMAGE_LAYOUT_COLOR_ATTACHMENT_OPTIMAL; ca.loadOp = VK_ATTACHMENT_LOAD_OP_CLEAR;
        ca.clearValue.color = {{0, 0, 0, 1}};
        if (hdrMs.i) { ca.imageView = hdrMs.v; ca.storeOp = VK_ATTACHMENT_STORE_OP_DONT_CARE; ca.resolveMode = VK_RESOLVE_MODE_AVERAGE_BIT; ca.resolveImageView = hdr.v; ca.resolveImageLayout = VK_IMAGE_LAYOUT_COLOR_ATTACHMENT_OPTIMAL; }
        else { ca.imageView = hdr.v; ca.storeOp = VK_ATTACHMENT_STORE_OP_STORE; }
        VkRenderingAttachmentInfo da{VK_STRUCTURE_TYPE_RENDERING_ATTACHMENT_INFO}; da.imageView = depthMs.v; da.imageLayout = VK_IMAGE_LAYOUT_DEPTH_ATTACHMENT_OPTIMAL;
        da.loadOp = VK_ATTACHMENT_LOAD_OP_CLEAR; da.storeOp = VK_ATTACHMENT_STORE_OP_DONT_CARE; da.clearValue.depthStencil = {0, 0};
        VkRenderingInfo ri{VK_STRUCTURE_TYPE_RENDERING_INFO}; ri.renderArea = {{0, 0}, {uint32_t(W), uint32_t(H)}}; ri.layerCount = 1; ri.colorAttachmentCount = 1; ri.pColorAttachments = &ca; ri.pDepthAttachment = &da;
        vkCmdBeginRendering(c, &ri); viewport(W, H);
        vkCmdBindDescriptorSets(c, VK_PIPELINE_BIND_POINT_GRAPHICS, litLayout, 0, 1, &fs, 0, nullptr);
        vkCmdBindPipeline(c, VK_PIPELINE_BIND_POINT_GRAPHICS, pSky);
        vkCmdBindDescriptorSets(c, VK_PIPELINE_BIND_POINT_GRAPHICS, litLayout, 1, 1, &whiteSet, 0, nullptr);
        vkCmdDraw(c, 3, 1, 0, 0);
        drawBatches(c, false, false);
        drawBatches(c, false, true);
        vkCmdEndRendering(c);
    }
    barrier(c, hdr.i, VK_IMAGE_LAYOUT_COLOR_ATTACHMENT_OPTIMAL, VK_IMAGE_LAYOUT_SHADER_READ_ONLY_OPTIMAL);

    // 3. Into colours a screen can show, then the flat layer over them
    barrier(c, out.i, VK_IMAGE_LAYOUT_UNDEFINED, VK_IMAGE_LAYOUT_COLOR_ATTACHMENT_OPTIMAL);
    {
        VkRenderingAttachmentInfo ca{VK_STRUCTURE_TYPE_RENDERING_ATTACHMENT_INFO}; ca.imageView = out.v; ca.imageLayout = VK_IMAGE_LAYOUT_COLOR_ATTACHMENT_OPTIMAL;
        ca.loadOp = VK_ATTACHMENT_LOAD_OP_DONT_CARE; ca.storeOp = VK_ATTACHMENT_STORE_OP_STORE;
        VkRenderingInfo ri{VK_STRUCTURE_TYPE_RENDERING_INFO}; ri.renderArea = {{0, 0}, {uint32_t(W), uint32_t(H)}}; ri.layerCount = 1; ri.colorAttachmentCount = 1; ri.pColorAttachments = &ca;
        vkCmdBeginRendering(c, &ri); viewport(W, H);
        vkCmdBindPipeline(c, VK_PIPELINE_BIND_POINT_GRAPHICS, pPost);
        VkDescriptorSet two[2] = {frameSet, sceneSet}; vkCmdBindDescriptorSets(c, VK_PIPELINE_BIND_POINT_GRAPHICS, litLayout, 0, 2, two, 0, nullptr);
        vkCmdDraw(c, 3, 1, 0, 0);
        if (!ui.verts.empty()) {
            vkCmdBindPipeline(c, VK_PIPELINE_BIND_POINT_GRAPHICS, pUi);
            vkCmdBindDescriptorSets(c, VK_PIPELINE_BIND_POINT_GRAPHICS, uiPipeLayout, 0, 1, &uiSet, 0, nullptr);
            float2 size = ui.size; vkCmdPushConstants(c, uiPipeLayout, VK_SHADER_STAGE_VERTEX_BIT | VK_SHADER_STAGE_FRAGMENT_BIT, 0, 8, &size);
            vkCmdDraw(c, uint32_t(ui.verts.size()), 1, 0, 0);
        }
        vkCmdEndRendering(c);
    }
    barrier(c, out.i, VK_IMAGE_LAYOUT_COLOR_ATTACHMENT_OPTIMAL, VK_IMAGE_LAYOUT_TRANSFER_SRC_OPTIMAL);
    VkBufferImageCopy rc{}; rc.imageSubresource = {VK_IMAGE_ASPECT_COLOR_BIT, 0, 0, 1}; rc.imageExtent = {uint32_t(W), uint32_t(H), 1};
    vkCmdCopyImageToBuffer(c, out.i, VK_IMAGE_LAYOUT_TRANSFER_SRC_OPTIMAL, readBuf.b, 1, &rc);
    if (present) {
        VkImage si = swapImages[swapIndex];
        barrier(c, si, VK_IMAGE_LAYOUT_UNDEFINED, VK_IMAGE_LAYOUT_TRANSFER_DST_OPTIMAL);
        VkImageBlit b{}; b.srcSubresource = b.dstSubresource = {VK_IMAGE_ASPECT_COLOR_BIT, 0, 0, 1};
        b.srcOffsets[1] = {W, H, 1}; b.dstOffsets[1] = {int32_t(swapSize.width), int32_t(swapSize.height), 1};
        vkCmdBlitImage(c, out.i, VK_IMAGE_LAYOUT_TRANSFER_SRC_OPTIMAL, si, VK_IMAGE_LAYOUT_TRANSFER_DST_OPTIMAL, 1, &b, VK_FILTER_LINEAR);
        barrier(c, si, VK_IMAGE_LAYOUT_TRANSFER_DST_OPTIMAL, VK_IMAGE_LAYOUT_PRESENT_SRC_KHR);
    }
    vkEndCommandBuffer(c);
    VkPipelineStageFlags wait = VK_PIPELINE_STAGE_TRANSFER_BIT;
    VkSubmitInfo si{VK_STRUCTURE_TYPE_SUBMIT_INFO}; si.commandBufferCount = 1; si.pCommandBuffers = &c;
    if (present) { si.waitSemaphoreCount = 1; si.pWaitSemaphores = &acquired; si.pWaitDstStageMask = &wait; si.signalSemaphoreCount = 1; si.pSignalSemaphores = &finished; }
    VK(vkQueueSubmit(queue, 1, &si, fence));
    if (present) {
        VkPresentInfoKHR pi{VK_STRUCTURE_TYPE_PRESENT_INFO_KHR}; pi.waitSemaphoreCount = 1; pi.pWaitSemaphores = &finished; pi.swapchainCount = 1; pi.pSwapchains = &swap; pi.pImageIndices = &swapIndex;
        vkQueuePresentKHR(queue, &pi);
    }
    vkWaitForFences(dev, 1, &fence, VK_TRUE, UINT64_MAX); vkResetFences(dev, 1, &fence);
    hasFrame = true;
    st.gpuMs = std::chrono::duration<double, std::milli>(std::chrono::steady_clock::now() - t0).count();
}

VkBoard::~VkBoard() {
    if (!dev) { if (inst) vkDestroyInstance(inst, nullptr); return; }
    vkDeviceWaitIdle(dev);
    for (auto& m : meshes) { free(m.verts); free(m.index); }
    for (auto& p : pictures) free(p.img);
    for (Image* i : {&shadow, &hdrMs, &depthMs, &hdr, &out, &veilImg, &font, &sheet, &white}) free(*i);
    for (Buffer* b : {&frameBuf, &copyBuf, &uiBuf, &readBuf}) free(*b);
    dropPipelines();
    vkDestroyPipelineLayout(dev, litLayout, nullptr); vkDestroyPipelineLayout(dev, uiPipeLayout, nullptr);
    for (auto l : {frameLayout, pictureLayout, uiLayout}) vkDestroyDescriptorSetLayout(dev, l, nullptr);
    vkDestroyDescriptorPool(dev, descPool, nullptr);
    for (auto s : {linearRepeat, linearClamp, shadowCmp}) vkDestroySampler(dev, s, nullptr);
    vkDestroySemaphore(dev, acquired, nullptr); vkDestroySemaphore(dev, finished, nullptr); vkDestroyFence(dev, fence, nullptr);
    vkDestroyCommandPool(dev, pool, nullptr);
    if (swap) vkDestroySwapchainKHR(dev, swap, nullptr);
    vkDestroyDevice(dev, nullptr);
    if (surface) vkDestroySurfaceKHR(inst, surface, nullptr);
    vkDestroyInstance(inst, nullptr);
}

std::unique_ptr<Board> Board::make(void* window, const std::string& shaderDir, std::string& err) {
    auto b = std::make_unique<VkBoard>();
    if (!b->init(window, shaderDir, err)) return nullptr;
    return b;
}
}  // namespace board
#endif
