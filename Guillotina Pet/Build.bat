@echo off
set CSC="C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
%CSC% /target:winexe /resource:Assets\Guillotina_Idle.gif,Guillotina_Idle.gif /win32icon:Icon.ico /out:Guillotina.exe Script.cs
echo Compilation finished!
pause