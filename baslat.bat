@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"

echo ==========================================================
echo   MUZAYEDE - Acik Artirma Sistemi
echo   Veritabani : localhost  /  MuzayedeDB  (SQL Server)
echo   Adres      : http://localhost:5555
echo ==========================================================
echo.

rem ------------------------------------------------------------------
rem 1) .NET SDK var mi?  (once PATH, sonra Program Files, sonra kullanici klasoru)
rem ------------------------------------------------------------------
set "DOTNET="
where dotnet >nul 2>nul
if not errorlevel 1 set "DOTNET=dotnet"
if not defined DOTNET if exist "%ProgramFiles%\dotnet\dotnet.exe" set "DOTNET=%ProgramFiles%\dotnet\dotnet.exe"
if not defined DOTNET if exist "%ProgramFiles(x86)%\dotnet\dotnet.exe" set "DOTNET=%ProgramFiles(x86)%\dotnet\dotnet.exe"
if not defined DOTNET if exist "%USERPROFILE%\.dotnet\dotnet.exe" set "DOTNET=%USERPROFILE%\.dotnet\dotnet.exe"

if not defined DOTNET (
    echo [HATA] dotnet komutu bulunamadi.
    echo.
    echo   Cozum: Visual Studio kurulumunda "ASP.NET ve web gelistirme"
    echo          is yugunu secin ya da .NET 8 SDK indirin:
    echo          https://dotnet.microsoft.com/download
    echo.
    pause
    exit /b 1
)

rem ------------------------------------------------------------------
rem 2) Derle  (ilk calistirmada NuGet paketleri indirilebilir)
rem ------------------------------------------------------------------
echo 1) Derleniyor, lutfen bekleyin...
"%DOTNET%" build Muzayede.Web\Muzayede.Web.csproj --nologo -v q
if errorlevel 1 (
    echo.
    echo [HATA] Derleme basarisiz. Yukaridaki hatalari kontrol edin.
    echo        En yaygin neden: Veritabani/MuzayedeDB.sql SSMS'te calistirilmadi.
    pause
    exit /b 1
)

rem ------------------------------------------------------------------
rem 3) Tarayiciyi ac ve uygulamayi calistir
rem ------------------------------------------------------------------
if /i not "%~1"=="--tarayicisiz" start "" "http://localhost:5555"

echo.
echo 2) Uygulama calisiyor :  http://localhost:5555
echo    Durdurmak icin bu pencereyi kapatin (X).
echo.

"%DOTNET%" run --project Muzayede.Web --no-build -- --urls http://localhost:5555

echo.
echo Uygulama durdu.
pause
