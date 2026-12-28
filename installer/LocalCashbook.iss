; The installer for Windows. It needs no administrator, because everything goes into the folders of one Windows account.
;
;   dotnet publish src/LocalCashbook.App --configuration Release --runtime win-x64 --self-contained --output app
;   ISCC.exe /DApp=..\app installer\LocalCashbook.iss

#ifndef App
  #error Say where the published application is, for example with /DApp=..\app
#endif
#define Program App + "\LocalCashbook.exe"
#define Version GetStringFileInfo(Program, "ProductVersion")
; Without the number of the commit, which comes after a plus sign.
#define Version Copy(Version, 1, Pos("+", Version + "+") - 1)
#define Site "https://github.com/TzyProgrammer/LocalCashbook"

[Setup]
; Never change this number. Windows uses it to recognize an earlier version.
AppId={{08E23E12-92B4-46DE-A1F5-A36D5E257B1C}
AppName=LocalCashbook
AppVersion={#Version}
AppVerName=LocalCashbook {#Version}
AppPublisher=Tzy Programmer
AppPublisherURL={#Site}
AppSupportURL={#Site}/issues
AppUpdatesURL={#Site}/releases
AppCopyright=Copyright (c) 2026 Tarich Ziad
VersionInfoVersion={#GetVersionNumbersString(Program)}

PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; The oldest one that .NET 10 runs on.
MinVersion=10.0.14393
DefaultDirName={autopf}\LocalCashbook
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
UninstallDisplayIcon={app}\LocalCashbook.exe

; The application has a sign with this name while it is open.
AppMutex=LocalCashbook
CloseApplications=no

OutputBaseFilename=LocalCashbook-{#Version}-win-x64-setup
Compression=lzma2/max
SolidCompression=yes
SetupIconFile=..\src\LocalCashbook.App\Assets\icon.ico
WizardStyle=modern dynamic windows11
; The blue of the cashbook, instead of the pictures of Inno Setup.
WizardImageFile=
WizardImageBackColor=#1E2C7A
WizardSmallImageFile=

[Messages]
; Only where the standard text does not say what the owner wants to know.
SetupWindowTitle=Install %1
WizardSelectTasks=Install LocalCashbook
SelectTasksDesc=Only for your own Windows account, so it needs no administrator.
SelectTasksLabel2=Afterwards, you can open it from the Start menu. An earlier version is updated, and your cashbook stays exactly as it is.
FinishedHeadingLabel=LocalCashbook is installed
FinishedLabelNoIcons=You can open it from the Start menu.
FinishedLabel=You can open it from the Start menu.
ClickFinish=Click Finish to close this window.
ExitSetupMessage=LocalCashbook is not installed yet. Stop now?
SetupAppRunningError=LocalCashbook is still open.%n%nClose it first, and then click OK.
UninstallAppRunningError=LocalCashbook is still open.%n%nClose it first, and then click OK.
ConfirmUninstall=Remove %1 from this computer?%n%nYour cashbook and its backups are not deleted.
UninstalledAll=%1 has been removed.%n%nYour cashbook and its backups are still in the folder AppData\Local\LocalCashbook. Install the application again at any time to open them.
UninstalledMost=%1 has been removed, except for some files that could not be deleted. You can delete those yourself.%n%nYour cashbook and its backups are still in the folder AppData\Local\LocalCashbook.

[Tasks]
Name: "desktop"; Description: "Also make a shortcut on the desktop"; Flags: unchecked

[Files]
Source: "{#App}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\LocalCashbook"; Filename: "{app}\LocalCashbook.exe"
Name: "{autodesktop}\LocalCashbook"; Filename: "{app}\LocalCashbook.exe"; Tasks: desktop

[Run]
Filename: "{app}\LocalCashbook.exe"; Description: "Open LocalCashbook now"; Flags: nowait postinstall skipifsilent

; There is no [UninstallDelete] on purpose: the ledger and its backups in AppData\Local\LocalCashbook belong to the owner.

[Code]
{ No page with a summary comes after the first one, so its button already starts the work. }
procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpSelectTasks then
    WizardForm.NextButton.Caption := SetupMessage(msgButtonInstall);
end;
