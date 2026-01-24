@echo off
echo ========================================================
echo  GENERANDO NUEVA VERSION DE SGA PARA EL CLIENTE
echo ========================================================
echo.

echo 1. Construyendo Frontend (Sitio Web)...
cd client-web
call npm run build:portable
if %errorlevel% neq 0 (
    echo ERROR: Fallo al construir el frontend.
    pause
    exit /b %errorlevel%
)
cd ..

echo.
echo 2. Actualizando archivos estaticos en el Backend...
rmdir /s /q SGA\wwwroot 2>nul
mkdir SGA\wwwroot
xcopy /E /I /Y client-web\out SGA\wwwroot >nul

echo.
echo 3. Compilando Ejecutable Portatil...
dotnet publish SGA\SGA.csproj -c Release -r win-x64 --self-contained -o "%USERPROFILE%\Desktop\SGA_Actualizacion" /p:PublishSingleFile=true
if %errorlevel% neq 0 (
    echo ERROR: Fallo al compilar el ejecutable.
    pause
    exit /b %errorlevel%
)

echo.
echo ========================================================
echo  ACTUALIZACION COMPLETADA
echo ========================================================
echo.
echo Los archivos para el cliente estan en tu Escritorio, carpeta:
echo  SGA_Actualizacion
echo.
echo INSTRUCCIONES PARA EL CLIENTE:
echo 1. Enviale el contenido de esa carpeta (SGA.exe y wwwroot).
echo 2. Que el cliente REEMPLACE los archivos en su carpeta.
echo 3. MUY IMPORTANTE: Que NO borre ni sobrescriba el archivo "app.db".
echo    (Ese archivo contiene todos sus datos y no se incluye en la actualizacion).
echo.
pause
