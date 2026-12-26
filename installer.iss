[Setup]
AppName=SLIPI CONTROL
AppVersion=0.1.0
DefaultDirName={autopf}\SLIPI CONTROL
DefaultGroupName=SLIPI CONTROL
OutputBaseFilename=SLIPI_CONTROL_Setup
SetupIconFile=slipi.ico
UninstallDisplayIcon={app}\SLIPI_CONTROL.exe
ArchitecturesInstallIn64BitMode=x64compatible

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: recursesubdirs

[Icons]
Name: "{group}\SLIPI CONTROL"; Filename: "{app}\SLIPI_CONTROL.exe"
Name: "{autodesktop}\SLIPI CONTROL"; Filename: "{app}\SLIPI_CONTROL.exe"
