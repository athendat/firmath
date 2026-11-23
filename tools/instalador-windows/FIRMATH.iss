; Instalador de FIRMATH para Windows (Inno Setup 6.6 o posterior).
;
; Envuelve el MSIX firmado con el certificado autofirmado de FIRMATH y lo instala solo para el usuario que lo ejecuta.
;
; Administrador, solo una vez por equipo: Windows solo acepta el certificado de un MSIX si está en el almacén del
; EQUIPO (Equipo local > Personas de confianza); el del usuario no sirve (0x800B0109). Si el equipo todavía no confía
; en él, el asistente pide permiso de administrador únicamente para registrarlo con certutil. A partir de ahí,
; cualquier usuario de ese equipo instala y actualiza FIRMATH sin administrador.
;
; El trabajo lo hace PrepareToInstall («Preparando la instalación») con instalar-paquete.ps1, extraído a una carpeta
; temporal: si algo falla, el asistente lo dice ahí y no deja nada a medias (ni desinstalador ni archivos).
;
; No se compila a mano: lo hace Generar-Instalador.ps1, que pasa estas definiciones:
;   /DVersion=X.Y.Z        versión numérica (la del archivo y la de Windows)
;   /DVersionApp=X.Y.Z-s   versión que se muestra (puede llevar sufijo)
;   /DMsix=<ruta>          MSIX firmado
;   /DCer=<ruta>           certificado público con el que se firmó
;   /DHuella=<SHA-1>       huella de ese certificado
;   /DVersionTextos=X.Y    versión de los textos legales (TextosLegales.Version de la app)
;   /DSalida=<carpeta>     dónde dejar el .exe

#ifndef Version
  #error Falta /DVersion. Use Generar-Instalador.ps1.
#endif
#ifndef VersionApp
  #define VersionApp Version
#endif
#ifndef Msix
  #error Falta /DMsix. Use Generar-Instalador.ps1.
#endif
#ifndef Cer
  #error Falta /DCer. Use Generar-Instalador.ps1.
#endif
#ifndef Huella
  #error Falta /DHuella. Use Generar-Instalador.ps1.
#endif
#ifndef VersionTextos
  #error Falta /DVersionTextos. Use Generar-Instalador.ps1.
#endif
#ifndef Salida
  #define Salida "salida"
#endif

#define NombrePaquete "ATHENDAT.FIRMATH"
#define Assets "..\..\src\Firmath.App.WinUI\Assets"
#define Img(Base) "imagenes\" + Base + "-100.png,imagenes\" + Base + "-125.png,imagenes\" + Base + "-150.png,imagenes\" + Base + "-175.png,imagenes\" + Base + "-200.png,imagenes\" + Base + "-225.png,imagenes\" + Base + "-250.png"

[Setup]
; No cambiar AppId: es lo que hace que una versión nueva actualice la instalada.
AppId={{6F1B7C0E-3D5A-4C8E-9B52-FA11A7E0C0DE}
AppName=FIRMATH
AppVersion={#VersionApp}
AppVerName=FIRMATH {#VersionApp}
AppPublisher=ATHENDAT
AppCopyright=© ATHENDAT
AppComments=Firma digital de documentos PDF con certificados de las autoridades cubanas, sin conexión.
VersionInfoVersion={#Version}
VersionInfoProductName=FIRMATH
VersionInfoProductVersion={#Version}
VersionInfoCompany=ATHENDAT
VersionInfoDescription=Instalador de FIRMATH
VersionInfoCopyright=© ATHENDAT

; El instalador corre sin administrador; solo eleva certutil, y solo si el equipo aún no confía en el certificado.
PrivilegesRequired=lowest
; La app vive en el paquete MSIX; esta carpeta solo guarda el desinstalador y su icono (unos pocos MB).
DefaultDirName={localappdata}\Programs\FIRMATH
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
UsePreviousAppDir=no
UninstallDisplayName=FIRMATH
UninstallDisplayIcon={app}\FIRMATH.ico

; Windows 10 2004 (19041) o posterior, x64: el MSIX lleva el Windows App SDK incluido, que empaquetado así no
; funciona en versiones anteriores. En ARM64 se instala igualmente (x64 emulado).
MinVersion=10.0.19041
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

; Add-AppxPackage ya cierra FIRMATH si está abierto (-ForceApplicationShutdown).
CloseApplications=no

OutputDir={#Salida}
OutputBaseFilename=FIRMATH-Setup-{#VersionApp}
SetupIconFile={#Assets}\AppIcon.ico
; El MSIX ya va comprimido (es un ZIP): comprimirlo otra vez solo cuesta tiempo al generar y al instalar.
Compression=lzma2/fast
SolidCompression=no
SetupLogging=yes

WizardStyle=modern dynamic
WizardImageFile={#Img("asistente")}
WizardSmallImageFile={#Img("icono")}
WizardImageStretch=no
ShowLanguageDialog=no

; Textos legales (Términos, Privacidad y Descargo, generados desde docs\legal con generar-textos.py): hay que
; aceptarlos para instalar. «No los acepto» viene marcado y no deja seguir. Con /SILENT o /VERYSILENT no se ven, así
; que el instalador no registra la aceptación y la app los pide al abrirla por primera vez.
LicenseFile=textos-legales.rtf

[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Messages]
es.SetupWindowTitle=Instalar FIRMATH
es.WelcomeLabel1=Le damos la bienvenida a FIRMATH
es.WelcomeLabel2=Este asistente instalará FIRMATH [name/ver] en su cuenta de Windows.%n%nFIRMATH firma documentos PDF con su certificado digital (.p12 o .pfx) de las autoridades cubanas y verifica las firmas de los PDF que reciba. Todo ocurre en su equipo: el documento no sale de él.%n%nLa primera vez en este equipo, Windows pedirá permiso de administrador una única vez para confiar en el certificado de FIRMATH. Después, cualquier usuario del equipo puede instalarlo y actualizarlo sin ese permiso.%n%nSi FIRMATH está abierto, se cerrará para actualizarlo.
es.WizardLicense=Textos legales
es.LicenseLabel=Lea los textos legales de FIRMATH antes de instalarla.
es.LicenseLabel3=FIRMATH es gratuita y de código abierto (licencia AGPL-3.0). Para instalarla, lea y acepte los Términos y condiciones, la Política de privacidad y el Descargo de responsabilidad (versión {#VersionTextos}).
es.LicenseAccepted=He leído y &acepto los textos legales
es.LicenseNotAccepted=&No los acepto
es.PreparingDesc=El asistente está instalando FIRMATH en su cuenta de Windows.
es.FinishedHeadingLabel=FIRMATH está listo
es.FinishedLabelNoIcons=FIRMATH [name/ver] se ha instalado en su cuenta de Windows.%n%nLo encontrará en el menú Inicio. También puede firmar un PDF desde el Explorador de archivos: clic derecho sobre el archivo y «Firmar con FIRMATH».
es.FinishedLabel=FIRMATH [name/ver] se ha instalado en su cuenta de Windows.%n%nLo encontrará en el menú Inicio. También puede firmar un PDF desde el Explorador de archivos: clic derecho sobre el archivo y «Firmar con FIRMATH».
es.ConfirmUninstall=¿Desea desinstalar FIRMATH de su cuenta de Windows?%n%nSus documentos firmados (carpeta FIRMATH\Firmados) no se borran. Los ajustes y los certificados recordados en FIRMATH sí se eliminan.
es.UninstalledAll=FIRMATH se ha desinstalado de su cuenta de Windows.

[Files]
; dontcopy: se extraen a la carpeta temporal en PrepareToInstall y no quedan en el disco.
Source: "{#Msix}"; DestName: "FIRMATH.msix"; Flags: dontcopy nocompression
Source: "{#Cer}"; DestName: "FIRMATH.cer"; Flags: dontcopy
Source: "instalar-paquete.ps1"; Flags: dontcopy
Source: "{#Assets}\AppIcon.ico"; DestDir: "{app}"; DestName: "FIRMATH.ico"; Flags: ignoreversion

[Run]
Filename: "{win}\explorer.exe"; Parameters: "shell:AppsFolder\{code:Aumid}"; Description: "Abrir FIRMATH"; \
  Flags: postinstall nowait skipifsilent; Check: HayAumid

[Code]
const
  NombreDelPaquete = '{#NombrePaquete}';
  HuellaDelCertificado = '{#Huella}';
  ERROR_CANCELLED = 1223;

var
  FamiliaDelPaquete: String;

function RutaPowerShell: String;
begin
  Result := ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe');
end;

// Ejecuta instalar-paquete.ps1 (ya extraído en {tmp}). Las rutas van entre comillas dobles como argumentos de -File:
// Windows no admite comillas dobles en los nombres de archivo, así que no hay nada que escapar.
function Ayudante(const Argumentos: String; var Codigo: Integer): Boolean;
begin
  Result := Exec(RutaPowerShell, '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "' +
    ExpandConstant('{tmp}') + '\instalar-paquete.ps1" -Huella ' + HuellaDelCertificado + ' ' + Argumentos,
    '', SW_HIDE, ewWaitUntilTerminated, Codigo);
end;

function EquipoConfia: Boolean;
var
  Codigo: Integer;
begin
  Result := Ayudante('-SoloComprobar', Codigo) and (Codigo = 0);
end;

procedure Estado(const Texto: String);
begin
  WizardForm.PreparingLabel.Caption := Texto;
  WizardForm.PreparingLabel.Visible := True;
  WizardForm.Update;
end;

// Registra el certificado en el almacén del equipo con certutil elevado. Devuelve '' si queda registrado.
function ConfiarEnElCertificado: String;
var
  Codigo: Integer;
begin
  Result := '';
  if not WizardSilent then
    MsgBox('Es la primera vez que se instala FIRMATH en este equipo.' + #13#10#13#10 +
      'Para que Windows acepte la aplicación, el equipo tiene que confiar en su certificado. Esto se hace una sola ' +
      'vez por equipo y requiere permiso de administrador: Windows se lo pedirá a continuación.' + #13#10#13#10 +
      'Si su cuenta no es de administrador, pida a quien lo sea que escriba su contraseña. FIRMATH se instalará ' +
      'igualmente en su cuenta.', mbInformation, MB_OK);
  Estado('Esperando el permiso de administrador para confiar en el certificado de FIRMATH...');
  if not ShellExec('runas', ExpandConstant('{sys}\certutil.exe'),
      '-f -addstore TrustedPeople "' + ExpandConstant('{tmp}\FIRMATH.cer') + '"', '',
      SW_HIDE, ewWaitUntilTerminated, Codigo) then
  begin
    if Codigo = ERROR_CANCELLED then
      Result := 'No se concedió el permiso de administrador, así que este equipo todavía no confía en el ' +
        'certificado de FIRMATH y Windows no permite instalarlo.' + #13#10#13#10 +
        'Vuelva a ejecutar el instalador y acepte el permiso (o pida a un administrador que lo haga). Solo hace ' +
        'falta una vez por equipo.'
    else
      Result := 'No se pudo pedir el permiso de administrador (' + SysErrorMessage(Codigo) + ').';
    Exit;
  end;
  if (Codigo <> 0) or not EquipoConfia then
    Result := 'No se pudo registrar el certificado de FIRMATH en el equipo (certutil terminó con código ' +
      IntToStr(Codigo) + ').';
end;

function InitializeSetup: Boolean;
begin
  Result := True;
  // Con «Ejecutar como administrador» (o credenciales de otra cuenta en el UAC al abrirlo), FIRMATH se instalaría en
  // la cuenta del administrador, no en la de quien lo pidió.
  if IsAdmin and not WizardSilent then
    Result := MsgBox('El instalador se está ejecutando como administrador, con la cuenta «' + GetUserNameString +
      '».' + #13#10#13#10 +
      'FIRMATH se instala solo para la cuenta que ejecuta el instalador, así que quedará instalado en esa cuenta. ' +
      'Para instalarlo en otra, cancele y ejecute el instalador desde ella con doble clic, sin «Ejecutar como ' +
      'administrador»: si hace falta, Windows pedirá el permiso él mismo.' + #13#10#13#10 +
      '¿Continuar con la cuenta «' + GetUserNameString + '»?', mbConfirmation, MB_YESNO) = IDYES;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Codigo: Integer;
  Resultado: String;
  Aceptacion: String;
  Lineas: TArrayOfString;
begin
  Result := '';
  Estado('Preparando FIRMATH...');
  ExtractTemporaryFile('instalar-paquete.ps1');
  ExtractTemporaryFile('FIRMATH.cer');

  // 1. Confianza en el certificado: una vez por equipo.
  if EquipoConfia then
    Log('El equipo ya confía en el certificado ' + HuellaDelCertificado)
  else
  begin
    Log('El equipo no confía en el certificado ' + HuellaDelCertificado + ': se pide administrador para certutil.');
    Result := ConfiarEnElCertificado;
    if Result <> '' then Exit;
    Log('Certificado registrado en Equipo local > Personas de confianza.');
  end;

  // 2. El paquete, solo para este usuario.
  Estado('Instalando FIRMATH en su cuenta. Puede tardar un minuto...');
  ExtractTemporaryFile('FIRMATH.msix');
  Resultado := ExpandConstant('{tmp}\resultado.txt');
  // Con el asistente visible, los textos legales se aceptaron en su página: el ayudante lo deja anotado para que la app
  // no los vuelva a pedir. En modo silencioso no se vieron, así que no se anota nada.
  if WizardSilent then
    Aceptacion := ''
  else
    Aceptacion := ' -VersionTextos {#VersionTextos}';
  if not Ayudante('-Msix "' + ExpandConstant('{tmp}') + '\FIRMATH.msix" -Resultado "' + Resultado + '"' + Aceptacion,
      Codigo) then
  begin
    Result := 'No se pudo ejecutar Windows PowerShell, que hace falta para instalar FIRMATH.';
    Exit;
  end;
  if not LoadStringsFromFile(Resultado, Lineas) or (GetArrayLength(Lineas) < 2) then
  begin
    Result := 'La instalación terminó sin informar del resultado (código ' + IntToStr(Codigo) + ').';
    Exit;
  end;

  if (Codigo = 0) and (Lineas[0] = 'OK') then
  begin
    FamiliaDelPaquete := Lineas[1];
    Log('FIRMATH ' + Lineas[2] + ' instalado: ' + FamiliaDelPaquete);
  end
  else
  begin
    Result := Lineas[1];
    if GetArrayLength(Lineas) > 2 then
    begin
      Log('Error al instalar el paquete: ' + Lineas[2]);
      Result := Result + #13#10#13#10 + 'Detalle técnico: ' + Lineas[2];
    end;
  end;
end;

function HayAumid: Boolean;
begin
  Result := FamiliaDelPaquete <> '';
end;

function Aumid(Param: String): String;
begin
  Result := FamiliaDelPaquete + '!App';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Codigo: Integer;
begin
  // Solo el paquete de este usuario (cierra FIRMATH si está abierto). El certificado se queda en el equipo: otros
  // usuarios pueden tener FIRMATH instalado, y quitarlo requeriría administrador (ver README.md).
  if CurUninstallStep = usUninstall then
    Exec(RutaPowerShell, '-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command "Get-AppxPackage -Name ' +
      NombreDelPaquete + ' | Remove-AppxPackage"', '', SW_HIDE, ewWaitUntilTerminated, Codigo);
end;
