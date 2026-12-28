WScript.Sleep 3000
Set WshShell = CreateObject("WScript.Shell")
WshShell.Run "powershell -NoProfile -WindowStyle Hidden -Command ""Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Search' -Name 'SearchboxTaskbarMode' -Value 0 -Type DWord; Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' -Name 'ShowTaskViewButton' -Value 0 -Type DWord""", 0, True
WshShell.Run """c:\Users\Ivan\Desktop\personalizacion barra de tareas\2-Barra_Tareas_Win11\TaskbarX\TaskbarX.exe"" -tbs=1 -hps=1 -hss=1 -as=cubiceaseinout -asp=300 -lr=250 -dtbsowm=0", 0, False
WshShell.Run """c:\Users\Ivan\Desktop\personalizacion barra de tareas\3-Menu_Win11_Nativo\RayquazaStartMenu.exe""", 0, False
