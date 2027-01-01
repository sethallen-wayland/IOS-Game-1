#pragma once
// Starts .NET inside this program and finds the game's entry points in Meridian.Fjell.dll.
#include <string>
struct Dotnet {
    // `dll` is the game's assembly; beside it must be its .runtimeconfig.json. The runtime is looked for in DOTNET_ROOT, then in
    // a `dotnet` folder beside the program (or in the Mac app's Resources), then where .NET is usually installed.
    bool start(const std::string& dll, const std::string& exeDir, std::string& err);
    // A static method marked [UnmanagedCallersOnly]: "Namespace.Type, Assembly" and its name.
    void* method(const std::string& type, const std::string& name, std::string& err);
    std::string root, dllPath;
private:
    void* load = nullptr;   // load_assembly_and_get_function_pointer_fn
};
