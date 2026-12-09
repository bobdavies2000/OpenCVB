@echo off

where python >nul 2>&1
if errorlevel 1 (
	echo ERROR: Python is not installed or not on PATH.
	echo Install from https://www.python.org/downloads/ and check "Add Python to PATH".
	SET /P ok="Press Enter to continue after reviewing the log."
	exit /b 1
)
python --version

where dotnet >nul 2>&1
if errorlevel 1 (
	echo ERROR: .NET is not installed or not on PATH.
	echo Install .NET 8.0 from https://dotnet.microsoft.com/download/dotnet/8.0
	SET /P ok="Press Enter to continue after reviewing the log."
	exit /b 1
)
dotnet --list-runtimes | findstr /C:"Microsoft.NETCore.App 8." >nul 2>&1
if errorlevel 1 (
	echo ERROR: .NET 8.0 runtime is not installed.
	echo Install from https://dotnet.microsoft.com/download/dotnet/8.0
	SET /P ok="Press Enter to continue after reviewing the log."
	exit /b 1
)
dotnet --list-runtimes | findstr /C:"Microsoft.WindowsDesktop.App 8." >nul 2>&1
if errorlevel 1 (
	echo ERROR: .NET 8.0 Windows Desktop runtime is not installed.
	echo Install from https://dotnet.microsoft.com/download/dotnet/8.0
	SET /P ok="Press Enter to continue after reviewing the log."
	exit /b 1
)

call "C:\Program Files\Microsoft Visual Studio\18\Community\VC\Auxiliary\Build\vcvarsall.bat" x86_amd64

@echo off

if not exist librealsense (
	"c:\Program Files\Git\bin\git.exe" clone "https://github.com/IntelRealSense/librealsense"
)


if not exist zed-sdk (
	"c:\Program Files\Git\bin\git.exe" clone "https://github.com/stereolabs/zed-sdk.git"
)

rem if not exist OpenCV (
rem 	"c:\Program Files\Git\bin\git.exe" clone "https://github.com/opencv/opencv.git"
rem 	cd OpenCV
rem 	"c:\Program Files\Git\bin\git.exe" clone "https://github.com/opencv/opencv_contrib.git"	
rem 	cd ..\
rem ) 

if not exist OrbbecSDK (
	"c:\Program Files\Git\bin\git.exe" clone "https://github.com/orbbec/OrbbecSDK.git"
) 

if not exist OrbbecSDK_CSharp (
	"c:\Program Files\Git\bin\git.exe" clone "https://github.com/orbbec/OrbbecSDK_CSharp.git"
) 

rem if not exist OakD\depthai-core (
rem 	cd OakD
rem 	git.exe clone "https://github.com/luxonis/depthai-core.git"
rem 	cd depthai-core
rem 	git.exe submodule update --init --recursive
rem 	cd ..\..\
rem )

rem if not exist opencv\Build (
rem 	cmake -S OpenCV -B OpenCV/Build -G "Visual Studio 18 2026" -A x64 -DBUILD_PERF_TESTS=NO -DBUILD_TESTS=NO -DBUILD_opencv_python_tests=NO -DOPENCV_EXTRA_MODULES_PATH=OpenCV/OpenCV_Contrib/Modules
rem 	msbuild.exe OpenCV/Build/OpenCV.slnx /p:Configuration=Debug
rem 	msbuild.exe OpenCV/Build/OpenCV.slnx /p:Configuration=Release
rem 	cd OpenCV/Build
rem 	cmake --install .
rem 	cd ../../
rem )

if not exist librealsense\Build (
	cmake -DBUILD_CSHARP_BINDINGS=ON -S librealsense -B librealsense/Build
	msbuild.exe librealsense/Build/realsense2.slnx /p:Configuration=Debug
	msbuild.exe librealsense/Build/realsense2.slnx /p:Configuration=Release
	msbuild.exe librealsense/Build/wrappers/RealsenseWrappers.slnx /p:Configuration=Release
	msbuild.exe librealsense/Build/wrappers/RealsenseWrappers.slnx /p:Configuration=Debug
)

if not exist OrbbecSDK_CSharp\Build (
	cmake -S OrbbecSDK_CSharp -B OrbbecSDK_CSharp/Build -DCMAKE_CONFIGURATION_TYPES=Debug;Release; -DCMAKE_INSTALL_PREFIX=OrbbecSDK/Build
	msbuild.exe OrbbecSDK_CSharp/Build/ob_csharp.slnx /p:Configuration=Debug
	msbuild.exe OrbbecSDK_CSharp/Build/ob_csharp.slnx /p:Configuration=Release
)

if not exist zed-sdk\Build (
	cmake -S OrbbecSDK_CSharp -B OrbbecSDK_CSharp/Build -DCMAKE_CONFIGURATION_TYPES=Debug;Release; -DCMAKE_INSTALL_PREFIX=OrbbecSDK/Build
	msbuild.exe OrbbecSDK_CSharp/Build/ob_csharp.slnx /p:Configuration=Debug
	msbuild.exe OrbbecSDK_CSharp/Build/ob_csharp.slnx /p:Configuration=Release
)

rem if not exist OakD\depthai-core\Build (
rem 	echo Building Oak-D camera support...
rem 	mkdir OakD\depthai-core\Build
rem 	cd OakD\depthai-core\Build
rem 	cmake .. -G "Visual Studio 18 2026" -A x64 -DDEPTHAI_BUILD_EXAMPLES=OFF -DBUILD_SHARED_LIBS=OFF -DDEPTHAI_SANITIZE=OFF -DOpenCV_DIR=..\..\..\opencv\Build
rem 	cmake --build . --config Release --target depthai-core depthai-resources XLink
rem 	cmake --build . --config Debug --target depthai-core depthai-resources XLink
rem 	echo Oak-D camera support built successfully.
rem 	cd ..\..\..\
rem ) else if not exist OakD\depthai-core\Build\Release\depthai-core.lib (
rem 	echo Building Oak-D camera support ^(depthai-core not yet built^)...
rem 	cmake OakD\depthai-core\Build -DOpenCV_DIR="%CD%\opencv\Build" -DDEPTHAI_BUILD_EXAMPLES=OFF -DBUILD_SHARED_LIBS=OFF -DDEPTHAI_SANITIZE=OFF
rem 	cmake --build OakD\depthai-core\Build --config Release --target depthai-core depthai-resources XLink
rem 	cmake --build OakD\depthai-core\Build --config Debug --target depthai-core depthai-resources XLink
rem 	echo Oak-D camera support built successfully.
rem )

echo.
echo ========================================
echo Camera Support Installation Summary
echo ========================================
echo.
echo Oak-D Camera (Luxonis):
echo   - should not require any additional setup
echo.
echo StereoLabs ZED Camera:
echo   - Run: powershell -ExecutionPolicy Bypass -File ZED_SDK\Install-ZedSdk.ps1
echo   - Or: https://download.stereolabs.com/zedsdk/5.3/cu12/win
echo   - OpenCVB uses ZED SDK 5.3 + Stereolabs.zed NuGet 5.3 (CUDA 12 build matches CUDA 12.x)
echo.
echo Intel RealSense Camera:
echo   - librealsense is built automatically with C# bindings
echo.
echo Orbbec Gemini Camera:
echo   - OrbbecSDK and OrbbecSDK_CSharp are built automatically
echo.
SET /P ok="Press Enter to continue after reviewing the log."