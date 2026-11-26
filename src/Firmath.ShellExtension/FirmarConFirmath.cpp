// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

// «Firmar con FIRMATH» en el menú contextual del Explorador: el moderno de Windows 11 y, con el mismo comando, el
// clásico («Mostrar más opciones» y Windows 10).
//
// Es lo mínimo que exige Windows: una clase COM con IExplorerCommand en una DLL nativa que el paquete MSIX registra
// (com:SurrogateServer + desktop4:FileExplorerContextMenus). No tiene lógica de FIRMATH: solo lanza la app con
// --firmar "ruta" mediante su AUMID; la app hace todo lo demás (ver IntegracionConElExplorador).
//
// El CLSID debe coincidir con el de Package.appxmanifest.

#include <windows.h>
#include <shobjidl_core.h>
#include <shlwapi.h>
#include <appmodel.h>
#include <wrl/module.h>
#include <wrl/implements.h>
#include <wrl/client.h>
#include <string>

using Microsoft::WRL::ClassicCom;
using Microsoft::WRL::ComPtr;
using Microsoft::WRL::InProc;
using Microsoft::WRL::Module;
using Microsoft::WRL::RuntimeClass;
using Microsoft::WRL::RuntimeClassFlags;

extern "C" IMAGE_DOS_HEADER __ImageBase;

namespace
{
    // Id de la aplicación en Package.appxmanifest (<Application Id="App">).
    constexpr wchar_t IdDeLaAplicacion[] = L"App";

    // Si la selección es un solo PDF del sistema de archivos. Solo mira el nombre (sin tocar el disco): el
    // Explorador llama a GetState mientras construye el menú y tiene que ser instantáneo.
    bool EsUnSoloPdf(IShellItemArray* elementos)
    {
        DWORD cuantos = 0;
        if (!elementos || FAILED(elementos->GetCount(&cuantos)) || cuantos != 1)
        {
            return false;
        }

        ComPtr<IShellItem> elemento;
        PWSTR ruta = nullptr;
        if (FAILED(elementos->GetItemAt(0, &elemento)) || FAILED(elemento->GetDisplayName(SIGDN_FILESYSPATH, &ruta)))
        {
            return false;
        }

        const bool esPdf = _wcsicmp(PathFindExtensionW(ruta), L".pdf") == 0;
        CoTaskMemFree(ruta);
        return esPdf;
    }

    // La carpeta del paquete (donde está esta DLL), terminada en barra.
    std::wstring CarpetaDelPaquete()
    {
        wchar_t ruta[MAX_PATH]{};
        const auto largo = GetModuleFileNameW(reinterpret_cast<HMODULE>(&__ImageBase), ruta, ARRAYSIZE(ruta));
        std::wstring carpeta(ruta, largo);
        return carpeta.substr(0, carpeta.find_last_of(L'\\') + 1);
    }
}

class __declspec(uuid("8A0AB267-D11B-42DD-8E61-1C3D570969B1")) FirmarConFirmath final
    : public RuntimeClass<RuntimeClassFlags<ClassicCom>, IExplorerCommand>
{
public:
    // Los métodos que construyen el menú deben ser instantáneos: nada de disco ni de red.
    IFACEMETHODIMP GetTitle(IShellItemArray*, PWSTR* titulo) override
    {
        return SHStrDupW(L"Firmar con FIRMATH", titulo);
    }

    IFACEMETHODIMP GetIcon(IShellItemArray*, PWSTR* icono) override
    {
        return SHStrDupW((CarpetaDelPaquete() + L"Assets\\AppIcon.ico").c_str(), icono);
    }

    IFACEMETHODIMP GetToolTip(IShellItemArray*, PWSTR* ayuda) override
    {
        *ayuda = nullptr;
        return E_NOTIMPL;
    }

    IFACEMETHODIMP GetCanonicalName(GUID* nombre) override
    {
        *nombre = __uuidof(FirmarConFirmath);
        return S_OK;
    }

    // Siempre activo (no es un ajuste), para un solo PDF: la app firma un documento cada vez. El manifiesto lo
    // registra para todos los archivos ("*") porque con ".pdf" Windows lo ata a la asociación de FIRMATH y solo sale
    // si FIRMATH es la app predeterminada de los PDF; aquí se oculta para lo que no es un PDF.
    IFACEMETHODIMP GetState(IShellItemArray* elementos, BOOL, EXPCMDSTATE* estado) override
    {
        *estado = EsUnSoloPdf(elementos) ? ECS_ENABLED : ECS_HIDDEN;
        return S_OK;
    }

    IFACEMETHODIMP GetFlags(EXPCMDFLAGS* opciones) override
    {
        *opciones = ECF_DEFAULT;
        return S_OK;
    }

    IFACEMETHODIMP EnumSubCommands(IEnumExplorerCommand** subcomandos) override
    {
        *subcomandos = nullptr;
        return E_NOTIMPL;
    }

    // Lanza la app del paquete con --firmar "ruta". Si ya está abierta, la app redirige la activación a su ventana.
    IFACEMETHODIMP Invoke(IShellItemArray* elementos, IBindCtx*) override
    {
        if (!elementos)
        {
            return E_INVALIDARG;
        }

        ComPtr<IShellItem> elemento;
        HRESULT hr = elementos->GetItemAt(0, &elemento);
        PWSTR ruta = nullptr;
        if (SUCCEEDED(hr))
        {
            hr = elemento->GetDisplayName(SIGDN_FILESYSPATH, &ruta);
        }

        if (FAILED(hr))
        {
            return hr;
        }

        const std::wstring argumentos = L"--firmar \"" + std::wstring(ruta) + L"\"";
        CoTaskMemFree(ruta);

        // El sustituto COM corre con la identidad del paquete: su nombre de familia da el AUMID de la app.
        wchar_t familia[PACKAGE_FAMILY_NAME_MAX_LENGTH + 1]{};
        UINT32 largo = ARRAYSIZE(familia);
        const LONG error = GetCurrentPackageFamilyName(&largo, familia);
        if (error != ERROR_SUCCESS)
        {
            return HRESULT_FROM_WIN32(error);
        }

        const std::wstring aumid = std::wstring(familia) + L"!" + IdDeLaAplicacion;
        ComPtr<IApplicationActivationManager> activador;
        hr = CoCreateInstance(CLSID_ApplicationActivationManager, nullptr, CLSCTX_LOCAL_SERVER, IID_PPV_ARGS(&activador));
        if (SUCCEEDED(hr))
        {
            // La ventana de la app puede pasar al primer plano: el usuario acaba de elegir el comando.
            CoAllowSetForegroundWindow(activador.Get(), nullptr);
            DWORD proceso = 0;
            hr = activador->ActivateApplication(aumid.c_str(), argumentos.c_str(), AO_NONE, &proceso);
        }

        return hr;
    }
};

CoCreatableClass(FirmarConFirmath)

STDAPI DllGetClassObject(_In_ REFCLSID clsid, _In_ REFIID riid, _Outptr_ LPVOID FAR* objeto)
{
    return Module<InProc>::GetModule().GetClassObject(clsid, riid, objeto);
}

STDAPI DllCanUnloadNow()
{
    return Module<InProc>::GetModule().Terminate() ? S_OK : S_FALSE;
}

BOOL APIENTRY DllMain(HMODULE modulo, DWORD motivo, LPVOID)
{
    if (motivo == DLL_PROCESS_ATTACH)
    {
        DisableThreadLibraryCalls(modulo);
    }

    return TRUE;
}
