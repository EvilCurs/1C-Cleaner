@echo off
echo Создание самодостаточного EXE для Windows 10/11...
echo.

dotnet publish -c Release ^
  -r win-x64 ^
  --self-contained true ^
  -p:PublishSingleFile=true ^
  -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:IncludeAllContentForSelfExtract=true ^
  -p:PublishTrimmed=false ^
  -p:DebugType=none ^
  -p:DebugSymbols=false ^
  -o "publish"

echo.
echo Готово! EXE файл находится в папке "publish"
echo Размер файла будет ~100-120 МБ
echo Он будет работать на любом компьютере без установленного .NET!
echo.
pause