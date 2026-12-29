#include <Windows.h>

DWORD WINAPI LoadAllDependencies(LPVOID lpParam) {
    HMODULE telluriumHandle = LoadLibraryW(L"Tellurium.dll");
    if (!telluriumHandle) {
        MessageBoxA(NULL, "Tellurium.dll has failed to load.", "Game Crash", MB_OK | MB_ICONERROR);
        ExitProcess(1);
    }
    HMODULE memPatcherHandle = LoadLibraryW(L"Memory.dll");
    if (!memPatcherHandle) {
        MessageBoxA(NULL, "Memory.dll has failed to load.", "Game Crash", MB_OK | MB_ICONERROR);
        ExitProcess(1);
    }
    while (FindWindowA("UnrealWindow", nullptr)) {
        Sleep(500);
    }
    Sleep(3000);
    HMODULE erbiumClientHandle = LoadLibraryW(L"ErbiumClient.dll");
    if (!erbiumClientHandle) {
        MessageBoxA(NULL, "ErbiumClient.dll has failed to load.", "Game Crash", MB_OK | MB_ICONERROR);
        ExitProcess(1);
    }
}

BOOL APIENTRY DllMain( HMODULE hModule, DWORD  ul_reason_for_call, LPVOID lpReserved)
{
    if (ul_reason_for_call == DLL_PROCESS_ATTACH) {
        CreateThread(NULL, NULL, &LoadAllDependencies, NULL, NULL, NULL);
    }
    return TRUE;
}

extern "C" __declspec(dllexport) int ExportedFunction() {
    return 0;
}

