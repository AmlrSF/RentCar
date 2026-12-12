@echo off
dotnet publish RentCar.WinForms -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
pause
