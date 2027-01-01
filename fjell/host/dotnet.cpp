#include "dotnet.h"
#include "dotnet/hostfxr.h"
#include "dotnet/coreclr_delegates.h"
#include <dlfcn.h>
#include <cstdlib>
#include <filesystem>
#include <vector>
namespace fs = std::filesystem;

#ifdef __APPLE__
static const char* kFxr = "libhostfxr.dylib";
#else
static const char* kFxr = "libhostfxr.so";
#endif

static std::string newestFxr(const fs::path& root) {
    fs::path d = root / "host" / "fxr"; std::error_code ec; if (!fs::is_directory(d, ec)) return "";
    std::string best;
    for (auto& e : fs::directory_iterator(d, ec)) { fs::path f = e.path() / kFxr; if (fs::exists(f, ec) && (best.empty() || e.path().filename().string() > fs::path(best).parent_path().filename().string())) best = f.string(); }
    return best;
}

bool Dotnet::start(const std::string& dll, const std::string& exeDir, std::string& err) {
    dllPath = dll;
    std::vector<fs::path> roots;
    if (const char* r = getenv("DOTNET_ROOT")) roots.push_back(r);
    roots.push_back(fs::path(exeDir) / "dotnet"); roots.push_back(fs::path(exeDir) / ".." / "Resources" / "dotnet");
    for (const char* p : {"/usr/lib/dotnet", "/usr/share/dotnet", "/usr/local/share/dotnet", "/opt/homebrew/opt/dotnet/libexec", "/usr/local/opt/dotnet/libexec"}) roots.push_back(p);
    std::string fxr;
    for (auto& r : roots) { fxr = newestFxr(r); if (!fxr.empty()) { root = fs::weakly_canonical(r).string(); break; } }
    if (fxr.empty()) { err = "could not find .NET (host/fxr) in a dotnet folder beside the game or in DOTNET_ROOT"; return false; }
    void* lib = dlopen(fxr.c_str(), RTLD_NOW | RTLD_LOCAL); if (!lib) { err = std::string("could not open ") + fxr + ": " + dlerror(); return false; }
    auto init = (hostfxr_initialize_for_runtime_config_fn)dlsym(lib, "hostfxr_initialize_for_runtime_config");
    auto get = (hostfxr_get_runtime_delegate_fn)dlsym(lib, "hostfxr_get_runtime_delegate");
    auto close = (hostfxr_close_fn)dlsym(lib, "hostfxr_close");
    if (!init || !get || !close) { err = "hostfxr is missing its entry points"; return false; }
    fs::path cfg = fs::path(dll).replace_extension(".runtimeconfig.json");
    hostfxr_initialize_parameters params{sizeof(hostfxr_initialize_parameters), nullptr, root.c_str()};
    hostfxr_handle h = nullptr;
    int rc = init(cfg.c_str(), &params, &h);
    if (rc < 0 || !h) { err = "could not start .NET from " + cfg.string() + " (" + std::to_string(rc) + ")"; if (h) close(h); return false; }
    rc = get(h, hdt_load_assembly_and_get_function_pointer, &load);
    close(h);
    if (rc < 0 || !load) { err = "could not reach the .NET loader (" + std::to_string(rc) + ")"; return false; }
    return true;
}

void* Dotnet::method(const std::string& type, const std::string& name, std::string& err) {
    void* f = nullptr;
    int rc = ((load_assembly_and_get_function_pointer_fn)load)(dllPath.c_str(), type.c_str(), name.c_str(), UNMANAGEDCALLERSONLY_METHOD, nullptr, &f);
    if (rc < 0 || !f) { err = "no method " + type + "::" + name + " (" + std::to_string(rc) + ")"; return nullptr; }
    return f;
}
