; Instalador de FIRMATH para Windows (Inno Setup 6.6 o posterior).
;
; Envuelve el MSIX firmado con el certificado autofirmado de FIRMATH y lo instala solo para el usuario que lo ejecuta.
;
; Administrador, solo una vez por equipo: Windows solo acepta el certificado de un MSIX si está en el almacén del
; EQUIPO (Equipo local > Personas de confianza); el del usuario no sirve (0x800B0109). Si el equipo todavía no confía
; en él, el asistente pide permiso de administrador únicamente para registrarlo con certutil. A partir de ahí,
; cualquier usuario de ese equipo instala y actualiza FIRMATH sin administrador.
;
; Al arrancar (InitializeSetup), antes de enseñar nada y sin tocar el equipo, comprueba los requisitos y la versión de
; FIRMATH instalada para el usuario, y decide: instalar, actualizar, reparar (misma versión) o parar. Nunca instala una
; versión anterior a la instalada. Cada motivo para parar tiene su código de salida (ver README.md).
;
; El trabajo lo hace PrepareToInstall («Preparando la instalación») con instalar-paquete.ps1, extraído a una carpeta
; temporal: si algo falla, el asistente lo dice ahí y no deja nada a medias (ni desinstalador ni archivos).
;
; No se compila a mano: lo hace Generar-Instalador.ps1, que pasa estas definiciones:
;   /DVersion=X.Y.Z          versión numérica (la del archivo y la de Windows)
;   /DVersionApp=X.Y.Z-s     versión que se muestra (puede llevar sufijo)
;   /DVersionPaquete=X.Y.Z.W versión del paquete MSIX (Identity/@Version), la que se compara con la instalada
;   /DTamanoPaquete=<bytes>  lo que ocupa el paquete instalado (archivos descomprimidos)
;   /DTamanoMsix=<bytes>     lo que ocupa el .msix (se extrae a la carpeta temporal)
;   /DMsix=<ruta>            MSIX firmado
;   /DCer=<ruta>             certificado público con el que se firmó
;   /DHuella=<SHA-1>         huella de ese certificado
;   /DVersionTextos=X.Y      versión de los textos legales (TextosLegales.Version de la app)
;   /DSalida=<carpeta>       dónde dejar el .exe

#ifndef Version
  #error Falta /DVersion. Use Generar-Instalador.ps1.
#endif
#ifndef VersionApp
  #define VersionApp Version
#endif
#ifndef VersionPaquete
  #error Falta /DVersionPaquete. Use Generar-Instalador.ps1.
#endif
#ifndef TamanoPaquete
  #error Falta /DTamanoPaquete. Use Generar-Instalador.ps1.
#endif
#ifndef TamanoMsix
  #error Falta /DTamanoMsix. Use Generar-Instalador.ps1.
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
#define Editor "ATHENDAT S.R.L."
#define Assets "..\..\src\Firmath.App.WinUI\Assets"
; Imágenes de imagenes\ (generar-imagenes.py), una por escala de DPI: Inno elige la que mejor encaja.
#define Img(Base) "imagenes\" + Base + "-100.png,imagenes\" + Base + "-125.png,imagenes\" + Base + "-150.png,imagenes\" + Base + "-175.png,imagenes\" + Base + "-200.png,imagenes\" + Base + "-225.png,imagenes\" + Base + "-250.png"

[Setup]
; No cambiar AppId: es lo que hace que una versión nueva actualice la instalada.
AppId={{6F1B7C0E-3D5A-4C8E-9B52-FA11A7E0C0DE}
AppName=FIRMATH
AppVersion={#VersionApp}
AppVerName=FIRMATH {#VersionApp}
AppPublisher={#Editor}
AppPublisherURL=https://athendat.cu
AppSupportURL=https://firmath.cu
AppUpdatesURL=https://firmath.cu
AppCopyright=© 2026 {#Editor}
AppComments=Firma digital de documentos PDF con certificados de XETID, la autoridad cubana comprobada, sin conexión.
VersionInfoVersion={#Version}
VersionInfoTextVersion={#VersionApp}
VersionInfoProductName=FIRMATH
VersionInfoProductVersion={#Version}
VersionInfoProductTextVersion={#VersionApp}
VersionInfoCompany={#Editor}
VersionInfoDescription=Instalador de FIRMATH
VersionInfoCopyright=© 2026 {#Editor}
VersionInfoOriginalFileName=FIRMATH-Setup-{#VersionApp}.exe

; El instalador corre sin administrador; solo eleva certutil, y solo si el equipo aún no confía en el certificado.
PrivilegesRequired=lowest
; La app vive en el paquete MSIX; esta carpeta solo guarda el desinstalador y su icono (unos pocos MB).
DefaultDirName={localappdata}\Programs\FIRMATH
; La bienvenida dice qué va a pasar (instalar, actualizar de X a Y o reparar): Inno la oculta por omisión.
DisableWelcomePage=no
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
UsePreviousAppDir=no
; Entrada de Configuración > Aplicaciones: el tamaño es el del paquete instalado, no el de esta carpeta.
UninstallDisplayName=FIRMATH
UninstallDisplayIcon={app}\FIRMATH.ico
UninstallDisplaySize={#TamanoPaquete}

; Requisitos: Windows 10 2004 (19041) o posterior, de 64 bits (x64, o ARM64 con emulación de x64, es decir,
; Windows 11). El MSIX lleva el Windows App SDK incluido, que empaquetado así no funciona en versiones anteriores.
; MinVersion solo para a Windows 7 y 8.x (con el mensaje WindowsVersionNotSupported de abajo, código de salida 1). La
; compilación 19041 y la arquitectura se comprueban en InitializeSetup, con un mensaje claro y su propio código de
; salida; por eso no se usa ArchitecturesAllowed.
MinVersion=10.0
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

; Sigue el modo claro u oscuro de Windows, con los colores de los temas Papel y Papel nocturno de la app.
WizardStyle=modern dynamic
WizardBackColor=#F8F5EE
WizardBackColorDynamicDark=#14161F
WizardImageFile={#Img("asistente-claro")}
WizardImageFileDynamicDark={#Img("asistente-oscuro")}
; Sin icono en la cabecera de las páginas interiores: el logo ya está en la barra de título y en el panel lateral.
WizardSmallImageFile=
WizardSmallImageFileDynamicDark=
WizardImageStretch=no
ShowLanguageDialog=no

; Textos legales (Términos, Privacidad y Descargo, generados desde docs\legal con generar-textos.py): hay que
; aceptarlos para instalar. «No los acepto» viene marcado y no deja seguir. Con /SILENT o /VERYSILENT no se ven, así
; que el instalador no registra la aceptación y la app los pide al abrirla por primera vez.
LicenseFile=textos-legales.rtf

[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Messages]
; La bienvenida, el título y el final cambian según se instale, actualice o repare: los pone el código.
es.SetupAppTitle=Instalar FIRMATH
es.SetupWindowTitle=Instalar FIRMATH
es.WindowsVersionNotSupported=FIRMATH necesita Windows 10 (versión 2004 o posterior) o Windows 11. Este equipo tiene una versión de Windows anterior.
es.WizardLicense=Textos legales
es.LicenseLabel=Lea los textos legales de FIRMATH antes de instalarla.
es.LicenseLabel3=FIRMATH es gratuita y de código abierto (licencia AGPL-3.0). Para instalarla, lea y acepte los Términos y condiciones, la Política de privacidad y el Descargo de responsabilidad (versión {#VersionTextos}).
es.LicenseAccepted=He leído y &acepto los textos legales
es.LicenseNotAccepted=&No los acepto
es.WizardPreparing=Instalando FIRMATH
es.PreparingDesc=Espere mientras el asistente instala FIRMATH en su cuenta de Windows.
es.FinishedHeadingLabel=FIRMATH está listo
es.ConfirmUninstall=¿Desea desinstalar FIRMATH de su cuenta de Windows?%n%nSus documentos firmados (carpeta FIRMATH\Firmados) no se borran. Los ajustes y los certificados recordados en FIRMATH sí se eliminan.
es.UninstalledAll=FIRMATH se ha desinstalado de su cuenta de Windows.

[Files]
; dontcopy: se extraen a la carpeta temporal cuando hacen falta y no quedan en el disco.
Source: "{#Msix}"; DestName: "FIRMATH.msix"; Flags: dontcopy nocompression
Source: "{#Cer}"; DestName: "FIRMATH.cer"; Flags: dontcopy
Source: "instalar-paquete.ps1"; Flags: dontcopy
Source: "imagenes\athendat-*.png"; Flags: dontcopy
Source: "{#Assets}\AppIcon.ico"; DestDir: "{app}"; DestName: "FIRMATH.ico"; Flags: ignoreversion

[Run]
Filename: "{win}\explorer.exe"; Parameters: "shell:AppsFolder\{code:Aumid}"; Description: "Abrir FIRMATH"; \
  Flags: postinstall nowait skipifsilent; Check: HayAumid

[Code]
const
  NombreDelPaquete = '{#NombrePaquete}';
  PaqueteDeDesarrollo = '05b84b88-70bb-4a5a-ac94-4dc4afb1537e';
  HuellaDelCertificado = '{#Huella}';
  VersionNueva = '{#VersionPaquete}';
  VersionVisible = '{#VersionApp}';
  TamanoPaquete = '{#TamanoPaquete}';
  TamanoMsix = '{#TamanoMsix}';
  // Margen de espacio libre además del paquete: Windows necesita algo para registrarlo y la app, para sus datos.
  MargenDeEspacio = 200;  // MB
  SitioDeAthendat = 'https://athendat.cu';
  ERROR_CANCELLED = 1223;

  // Códigos de salida propios (los de Inno van del 0 al 8). Documentados en README.md.
  SALIDA_CANCELADO = 2;            // el usuario no quiso seguir (el mismo que usa Inno al cancelar)
  SALIDA_VERSION_MAS_NUEVA = 10;   // hay instalada una versión más nueva: no se instala una anterior
  SALIDA_WINDOWS_ANTIGUO = 11;     // Windows anterior a 10 2004 (compilación 19041)
  SALIDA_ARQUITECTURA = 12;        // ni x64 ni ARM64 con emulación de x64
  SALIDA_DIRECTIVA = 13;           // una directiva no deja instalar aplicaciones fuera de Microsoft Store
  SALIDA_SIN_ESPACIO = 14;         // no hay espacio libre suficiente
  SALIDA_PAQUETE_DESARROLLO = 15;  // está instalado el paquete de desarrollo de FIRMATH
  SALIDA_SIN_CONSULTA = 16;        // no se pudo averiguar qué hay instalado (Windows PowerShell)
  SALIDA_CERTIFICADO = 17;         // no se pudo confiar en el certificado (no se concedió administrador...)
  SALIDA_PAQUETE = 18;             // Windows rechazó el paquete

  MODO_INSTALAR = 0;
  MODO_ACTUALIZAR = 1;
  MODO_REPARAR = 2;

var
  FamiliaDelPaquete: String;
  VersionInstalada: String;
  Modo: Integer;
  CodigoDeSalida: Integer;

procedure ExitProcess(Codigo: Cardinal); external 'ExitProcess@kernel32.dll stdcall';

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

// «0.1.1.0» -> «0.1.1»: el cuarto número del paquete siempre es 0 y no dice nada al usuario.
function VersionCorta(const Version: String): String;
begin
  Result := Version;
  if (Length(Result) > 2) and (Copy(Result, Length(Result) - 1, 2) = '.0') then
    Result := Copy(Result, 1, Length(Result) - 2);
end;

function Megas(const Bytes: Int64): String;
begin
  Result := IntToStr(Integer(Bytes div (1024 * 1024))) + ' MB';
end;

// Para la instalación antes de empezar: lo explica (también con /SILENT y /VERYSILENT, salvo /SUPPRESSMSGBOXES), lo
// deja en el registro y guarda el código de salida, que DeinitializeSetup devuelve al terminar.
procedure Parar(const Codigo: Integer; const Titulo, Texto: String);
begin
  Log('No se instala (código ' + IntToStr(Codigo) + '): ' + Titulo + ' ' + Texto);
  CodigoDeSalida := Codigo;
  SuppressibleTaskDialogMsgBox(Titulo, Texto, mbCriticalError, MB_OK, [], 0, IDOK);
end;

function DirectivaBloquea: Boolean;
var
  Valor: Cardinal;
begin
  Result := False;
  // «Permitir que se instalen todas las aplicaciones de confianza» desactivada por directiva: solo Microsoft Store.
  if RegQueryDWordValue(HKLM, 'SOFTWARE\Policies\Microsoft\Windows\Appx', 'AllowAllTrustedApps', Valor) and
     (Valor = 0) then
    Result := True;
  // «Impedir que los usuarios sin privilegios de administrador instalen aplicaciones empaquetadas»: FIRMATH se instala
  // para el usuario, sin elevar.
  if RegQueryDWordValue(HKLM, 'SOFTWARE\Policies\Microsoft\Windows\Appx', 'BlockNonAdminUserInstall', Valor) and
     (Valor = 1) then
    Result := True;
end;

// Pregunta a Windows qué hay instalado para este usuario. Devuelve False si no se pudo averiguar.
function ConsultarInstalado(var Desarrollo: Boolean): Boolean;
var
  Codigo: Integer;
  Archivo: String;
  Lineas: TArrayOfString;
begin
  ExtractTemporaryFile('instalar-paquete.ps1');
  Archivo := ExpandConstant('{tmp}\consulta.txt');
  Result := Ayudante('-Consultar -Resultado "' + Archivo + '"', Codigo) and (Codigo = 0) and
    LoadStringsFromFile(Archivo, Lineas) and (GetArrayLength(Lineas) >= 2);
  if Result then
  begin
    VersionInstalada := Trim(Lineas[0]);
    Desarrollo := Trim(Lineas[1]) = '1';
    Log('FIRMATH instalado: «' + VersionInstalada + '»; paquete de desarrollo: ' + Lineas[1] +
      '; este instalador: ' + VersionNueva);
  end
  else
    Log('No se pudo consultar qué hay instalado (código ' + IntToStr(Codigo) + ').');
end;

function HayEspacio(var Texto: String): Boolean;
var
  Libre, Total, Paquete, Msix, Necesario: Int64;
  Sistema, Temporal: String;
begin
  Result := True;
  Paquete := StrToInt64(TamanoPaquete);
  Msix := StrToInt64(TamanoMsix);
  // El paquete se instala en la unidad de Windows (WindowsApps) y el .msix se extrae antes a la carpeta temporal.
  Sistema := ExtractFileDrive(ExpandConstant('{win}'));
  Temporal := ExtractFileDrive(ExpandConstant('{tmp}'));
  Necesario := Paquete + Int64(MargenDeEspacio) * 1024 * 1024;
  if CompareText(Sistema, Temporal) = 0 then
    Necesario := Necesario + Msix
  else if GetSpaceOnDisk64(Temporal + '\', Libre, Total) and (Libre < Msix) then
  begin
    Result := False;
    Texto := 'La unidad ' + Temporal + ' (carpeta temporal) necesita ' + Megas(Msix) + ' libres y tiene ' +
      Megas(Libre) + '.';
    Exit;
  end;
  if GetSpaceOnDisk64(Sistema + '\', Libre, Total) and (Libre < Necesario) then
  begin
    Result := False;
    Texto := 'FIRMATH necesita unos ' + Megas(Necesario) + ' libres en la unidad ' + Sistema + ' y ahora hay ' +
      Megas(Libre) + '.';
  end;
end;

function InitializeSetup: Boolean;
var
  Windows: TWindowsVersion;
  Desarrollo: Boolean;
  Instalada, Nueva: Int64;
  Texto: String;
begin
  Result := False;
  CodigoDeSalida := 0;
  Modo := MODO_INSTALAR;

  // 1. Requisitos del equipo. Nada de esto toca el equipo.
  if not IsX64Compatible then
  begin
    Parar(SALIDA_ARQUITECTURA, 'FIRMATH no es compatible con este equipo',
      'FIRMATH necesita Windows de 64 bits: un procesador x64 (Intel o AMD), o un procesador ARM64 con Windows 11. ' +
      'Este equipo tiene Windows de 32 bits, o ARM64 con Windows 10.');
    Exit;
  end;
  GetWindowsVersionEx(Windows);
  if (Windows.Major = 10) and (Windows.Build < 19041) then
  begin
    Parar(SALIDA_WINDOWS_ANTIGUO, 'Hay que actualizar Windows',
      'FIRMATH necesita Windows 10 versión 2004 (mayo de 2020) o posterior, o Windows 11. Este equipo tiene ' +
      'Windows 10 compilación ' + IntToStr(Windows.Build) + '.' + #13#10#13#10 +
      'Actualice Windows desde Configuración > Windows Update y vuelva a ejecutar el instalador.');
    Exit;
  end;
  if DirectivaBloquea then
  begin
    Parar(SALIDA_DIRECTIVA, 'Este equipo no permite instalar FIRMATH',
      'Una directiva de su organización solo permite instalar aplicaciones desde Microsoft Store, o impide que ' +
      'los usuarios las instalen en su cuenta.' + #13#10#13#10 +
      'Pida al administrador del equipo que permita instalar aplicaciones de confianza ' +
      '(directivas «AllowAllTrustedApps» y «BlockNonAdminUserInstall»).');
    Exit;
  end;

  // Con «Ejecutar como administrador» (o credenciales de otra cuenta en el UAC al abrirlo), FIRMATH se instalaría en
  // la cuenta del administrador, no en la de quien lo pidió.
  if IsAdmin and not WizardSilent then
    if MsgBox('El instalador se está ejecutando como administrador, con la cuenta «' + GetUserNameString +
      '».' + #13#10#13#10 +
      'FIRMATH se instala solo para la cuenta que ejecuta el instalador, así que quedará instalado en esa cuenta. ' +
      'Para instalarlo en otra, cancele y ejecute el instalador desde ella con doble clic, sin «Ejecutar como ' +
      'administrador»: si hace falta, Windows pedirá el permiso él mismo.' + #13#10#13#10 +
      '¿Continuar con la cuenta «' + GetUserNameString + '»?', mbConfirmation, MB_YESNO) <> IDYES then
    begin
      CodigoDeSalida := SALIDA_CANCELADO;
      Exit;
    end;

  // 2. Qué hay instalado para este usuario.
  if not ConsultarInstalado(Desarrollo) then
  begin
    Parar(SALIDA_SIN_CONSULTA, 'No se pudo comprobar la versión instalada',
      'El instalador usa Windows PowerShell para preguntárselo a Windows y no ha podido ejecutarlo. Vuelva a ' +
      'intentarlo; si sigue fallando, reinicie el equipo.');
    Exit;
  end;
  if Desarrollo then
  begin
    Parar(SALIDA_PAQUETE_DESARROLLO, 'Hay una versión de desarrollo de FIRMATH',
      'En esta cuenta está instalada la versión que se usa para programar FIRMATH. No puede convivir con la ' +
      'versión normal, porque las dos añaden ' +
      '«Firmar con FIRMATH» al Explorador de archivos y Windows solo admite una.' + #13#10#13#10 +
      'Desinstálela y vuelva a ejecutar el instalador. En PowerShell:' + #13#10 +
      'Get-AppxPackage ' + PaqueteDeDesarrollo + ' | Remove-AppxPackage -PreserveApplicationData');
    Exit;
  end;
  if VersionInstalada <> '' then
  begin
    if not StrToVersion(VersionInstalada, Instalada) or not StrToVersion(VersionNueva, Nueva) then
    begin
      Parar(SALIDA_SIN_CONSULTA, 'No se pudo comprobar la versión instalada',
        'Windows devolvió una versión que el instalador no entiende: «' + VersionInstalada + '».');
      Exit;
    end;
    if ComparePackedVersion(Instalada, Nueva) > 0 then
    begin
      Parar(SALIDA_VERSION_MAS_NUEVA, 'Ya tiene una versión más nueva de FIRMATH',
        'En su cuenta está instalado FIRMATH ' + VersionCorta(VersionInstalada) + ', más nuevo que el ' +
        VersionVisible + ' de este instalador. No se instala una versión anterior encima de una más nueva.' + #13#10#13#10 +
        'No hace falta hacer nada: siga usando la versión que tiene.');
      Exit;
    end;
    if ComparePackedVersion(Instalada, Nueva) = 0 then
      Modo := MODO_REPARAR
    else
      Modo := MODO_ACTUALIZAR;
  end;

  // 3. Espacio libre.
  if not HayEspacio(Texto) then
  begin
    Parar(SALIDA_SIN_ESPACIO, 'No hay espacio suficiente en el disco',
      Texto + #13#10#13#10 + 'Libere espacio (por ejemplo, con Configuración > Sistema > Almacenamiento) y vuelva ' +
      'a ejecutar el instalador.');
    Exit;
  end;

  case Modo of
    MODO_ACTUALIZAR: Log('Se actualizará FIRMATH ' + VersionInstalada + ' a ' + VersionNueva + '.');
    MODO_REPARAR: Log('Ya está instalado FIRMATH ' + VersionNueva + ': se ofrece repararlo.');
  else
    Log('FIRMATH no está instalado: instalación nueva.');
  end;
  Result := True;
end;

// Al terminar, si hubo que parar, se devuelve el código propio en lugar del genérico de Inno (1 o 7). Inno no tiene
// forma de fijarlo, así que se termina el proceso con ExitProcess tras borrar la carpeta temporal (no queda nada
// instalado en ese punto). El instalador «.exe» exterior devuelve el mismo código.
procedure DeinitializeSetup;
begin
  if CodigoDeSalida <> 0 then
  begin
    Log('Código de salida: ' + IntToStr(CodigoDeSalida));
    DelTree(ExpandConstant('{tmp}'), True, True, True);
    ExitProcess(CodigoDeSalida);
  end;
end;

{ Crédito «Desarrollado por Athendat» en la franja inferior de todas las páginas, como en la Bienvenida de la app. }

procedure AbrirAthendat(Sender: TObject);
var
  Codigo: Integer;
begin
  ShellExecAsOriginalUser('open', SitioDeAthendat, '', '', SW_SHOWNORMAL, ewNoWait, Codigo);
end;

// generar-imagenes.py deja el isotipo en 14, 18, 21, 25, 28, 32 y 35 px: el más cercano a 14 px escalados.
function TamanoDelIsotipo: Integer;
var
  Px: Integer;
begin
  Px := ScaleY(14);
  if Px < 16 then Result := 14
  else if Px < 20 then Result := 18
  else if Px < 23 then Result := 21
  else if Px < 27 then Result := 25
  else if Px < 30 then Result := 28
  else if Px < 34 then Result := 32
  else Result := 35;
end;

procedure CrearCredito;
var
  Isotipo: TBitmapImage;
  Desarrollado, Athendat: TNewStaticText;
  Tema, Archivo: String;
  Lado, Centro, Izquierda: Integer;
begin
  if IsDarkInstallMode then Tema := 'oscuro' else Tema := 'claro';
  Lado := TamanoDelIsotipo;
  Archivo := 'athendat-' + Tema + '-' + IntToStr(Lado) + '.png';
  ExtractTemporaryFile(Archivo);

  // Centrado en vertical con los botones y con el mismo margen a la izquierda que ellos a la derecha.
  Centro := WizardForm.CancelButton.Top + WizardForm.CancelButton.Height div 2;
  Izquierda := WizardForm.ClientWidth - (WizardForm.CancelButton.Left + WizardForm.CancelButton.Width);

  Isotipo := TBitmapImage.Create(WizardForm);
  Isotipo.Parent := WizardForm;
  Isotipo.BackColor := clNone;
  Isotipo.PngImage.LoadFromFile(ExpandConstant('{tmp}\') + Archivo);
  Isotipo.SetBounds(Izquierda, Centro - Lado div 2, Lado, Lado);

  Desarrollado := TNewStaticText.Create(WizardForm);
  Desarrollado.Parent := WizardForm;
  Desarrollado.Caption := 'Desarrollado por';
  Desarrollado.Left := Isotipo.Left + Lado + ScaleX(6);
  Desarrollado.Top := Centro - Desarrollado.Height div 2;

  Athendat := TNewStaticText.Create(WizardForm);
  Athendat.Parent := WizardForm;
  Athendat.Caption := 'Athendat';
  Athendat.Font.Style := [fsBold];
  Athendat.StyleElements := Athendat.StyleElements - [seFont];
  if IsDarkInstallMode then
    Athendat.Font.Color := StrToColor('#4CC9F0')
  else
    Athendat.Font.Color := StrToColor('#3A0CA3');
  Athendat.Cursor := crHand;
  Athendat.Hint := 'Abrir ' + SitioDeAthendat + ' en el navegador';
  Athendat.ShowHint := True;
  Athendat.OnClick := @AbrirAthendat;
  Athendat.Left := Desarrollado.Left + Desarrollado.Width + ScaleX(4);
  Athendat.Top := Centro - Athendat.Height div 2;
end;

procedure InitializeWizard;
begin
  CrearCredito;
  case Modo of
    MODO_ACTUALIZAR:
      begin
        WizardForm.Caption := 'Actualizar FIRMATH';
        WizardForm.WelcomeLabel1.Caption := 'Actualizar FIRMATH';
        WizardForm.WelcomeLabel2.Caption :=
          'Se actualizará FIRMATH ' + VersionCorta(VersionInstalada) + ' a ' + VersionVisible + '. Sus ajustes y ' +
          'certificados se conservan.' + #13#10#13#10 +
          'Si FIRMATH está abierto, se cerrará para actualizarlo: guarde antes lo que esté haciendo.';
      end;
    MODO_REPARAR:
      begin
        WizardForm.Caption := 'Reparar FIRMATH';
        WizardForm.WelcomeLabel1.Caption := 'Reparar FIRMATH';
        WizardForm.WelcomeLabel2.Caption :=
          'FIRMATH ' + VersionVisible + ' ya está instalado en su cuenta de Windows.' + #13#10#13#10 +
          'Si no funciona bien (no se abre, o falta «Firmar con FIRMATH» en el Explorador de archivos), puede ' +
          'repararlo: se vuelve a instalar el mismo paquete. Sus ajustes y certificados se conservan.' + #13#10#13#10 +
          'Si no quiere cambiar nada, pulse Cancelar.';
      end;
  else
    begin
      WizardForm.Caption := 'Instalar FIRMATH';
      WizardForm.WelcomeLabel1.Caption := 'Le damos la bienvenida a FIRMATH';
      WizardForm.WelcomeLabel2.Caption :=
        'Este asistente instalará FIRMATH ' + VersionVisible + ' en su cuenta de Windows.' + #13#10#13#10 +
        'FIRMATH firma documentos PDF con su certificado digital (.p12 o .pfx) de XETID, la autoridad cubana comprobada, y ' +
        'verifica las firmas de los PDF que reciba. Todo ocurre en su equipo: los documentos no salen de él.' + #13#10#13#10 +
        'Si es la primera vez que se instala FIRMATH en este equipo, Windows pedirá permiso de administrador una ' +
        'sola vez, para confiar en el certificado de FIRMATH. Después, cualquier usuario del equipo puede ' +
        'instalarlo y actualizarlo sin ese permiso.';
    end;
  end;
end;

procedure CurPageChanged(CurPageID: Integer);
var
  Texto: String;
begin
  // Sin página «Listo para instalar», el botón de la página de textos legales es el que instala.
  if CurPageID = wpLicense then
    case Modo of
      MODO_ACTUALIZAR: WizardForm.NextButton.Caption := '&Actualizar';
      MODO_REPARAR: WizardForm.NextButton.Caption := '&Reparar';
    else
      WizardForm.NextButton.Caption := '&Instalar';
    end;

  if CurPageID = wpFinished then
  begin
    case Modo of
      MODO_ACTUALIZAR:
        Texto := 'FIRMATH se ha actualizado a la versión ' + VersionVisible + '. Sus ajustes y certificados siguen ' +
          'como estaban.';
      MODO_REPARAR:
        Texto := 'FIRMATH ' + VersionVisible + ' se ha reparado. Sus ajustes y certificados siguen como estaban.';
    else
      Texto := 'FIRMATH ' + VersionVisible + ' se ha instalado en su cuenta de Windows.';
    end;
    WizardForm.FinishedLabel.Caption := Texto + #13#10#13#10 + 'Lo encontrará en el menú Inicio. También puede ' +
      'firmar un PDF desde el Explorador de archivos: clic derecho sobre el archivo y «Firmar con FIRMATH».';
    WizardForm.AdjustLabelHeight(WizardForm.FinishedLabel);
    WizardForm.RunList.Top := WizardForm.FinishedLabel.Top + WizardForm.FinishedLabel.Height + ScaleY(12);
  end;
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
    TaskDialogMsgBox('Windows le pedirá permiso de administrador',
      'Es la primera vez que se instala FIRMATH en este equipo. Para que Windows acepte la aplicación, el equipo ' +
      'tiene que confiar en su certificado. Se hace una sola vez por equipo y requiere permiso de administrador.' + #13#10#13#10 +
      'Si su cuenta no es de administrador, pida a quien lo sea que escriba su contraseña. FIRMATH ' +
      'se instalará igualmente en su cuenta.', mbInformation, MB_OK, [], 0);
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

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Codigo: Integer;
  Resultado: String;
  Argumentos: String;
  Lineas: TArrayOfString;
begin
  Result := '';
  // Si antes falló y el usuario vuelve a intentarlo (Atrás y otra vez), se empieza de cero.
  CodigoDeSalida := 0;
  case Modo of
    MODO_ACTUALIZAR:
      begin
        WizardForm.PageNameLabel.Caption := 'Actualizando FIRMATH';
        WizardForm.PageDescriptionLabel.Caption := 'Espere mientras el asistente actualiza FIRMATH.';
      end;
    MODO_REPARAR:
      begin
        WizardForm.PageNameLabel.Caption := 'Reparando FIRMATH';
        WizardForm.PageDescriptionLabel.Caption := 'Espere mientras el asistente repara FIRMATH.';
      end;
  end;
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
    if Result <> '' then
    begin
      Log(Result);
      CodigoDeSalida := SALIDA_CERTIFICADO;
      Exit;
    end;
    Log('Certificado registrado en Equipo local > Personas de confianza.');
  end;

  // 2. El paquete, solo para este usuario.
  case Modo of
    MODO_ACTUALIZAR: Estado('Actualizando FIRMATH en su cuenta. Puede tardar un minuto...');
    MODO_REPARAR: Estado('Reparando FIRMATH en su cuenta. Puede tardar un minuto...');
  else
    Estado('Instalando FIRMATH en su cuenta. Puede tardar un minuto...');
  end;
  ExtractTemporaryFile('FIRMATH.msix');
  Resultado := ExpandConstant('{tmp}\resultado.txt');
  Argumentos := '-Msix "' + ExpandConstant('{tmp}') + '\FIRMATH.msix" -Resultado "' + Resultado + '"';
  if Modo = MODO_REPARAR then
    Argumentos := Argumentos + ' -Reparar';
  // Con el asistente visible, los textos legales se aceptaron en su página: el ayudante lo deja anotado para que la app
  // no los vuelva a pedir. En modo silencioso no se vieron, así que no se anota nada.
  if not WizardSilent then
    Argumentos := Argumentos + ' -VersionTextos {#VersionTextos}';
  if not Ayudante(Argumentos, Codigo) then
  begin
    Result := 'No se pudo ejecutar Windows PowerShell, que hace falta para instalar FIRMATH.';
    CodigoDeSalida := SALIDA_PAQUETE;
    Exit;
  end;
  if not LoadStringsFromFile(Resultado, Lineas) or (GetArrayLength(Lineas) < 2) then
  begin
    Result := 'La instalación terminó sin informar del resultado (código ' + IntToStr(Codigo) + ').';
    CodigoDeSalida := SALIDA_PAQUETE;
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
    CodigoDeSalida := SALIDA_PAQUETE;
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
