Set shell = CreateObject("WScript.Shell")
Set fso = CreateObject("Scripting.FileSystemObject")

appDir = fso.GetParentFolderName(WScript.ScriptFullName)
appExe = appDir & "\CBT.Web.exe"

shell.Run """" & appExe & """", 0, False
WScript.Sleep 3000
shell.Run "http://localhost:5000", 1, False
