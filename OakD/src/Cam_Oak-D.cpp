#include <algorithm>
#include <chrono>
#include <cstring>
#include <memory>
#include <stdexcept>
#include <string>
#include <vector>

#include "depthai/depthai.hpp"
#include "depthai/pipeline/datatype/StereoDepthConfig.hpp"
#include "depthai/pipeline/node/StereoDepth.hpp"

using namespace std;

constexpr float FPS = 30.0f;

static std::vector<dai::DeviceInfo> devList;
static int devIndex = -1;

static void copySpan(dai::span<uint8_t> bytes, std::vector<uint8_t>& dst) {
	dst.assign(bytes.begin(), bytes.end());
}

class OakDCamera
{
public:
	std::unique_ptr<dai::Pipeline> pipeline;
	std::shared_ptr<dai::Device> device;
	std::vector<uint8_t> rgb, leftView, rightView, depth16u, disparity;
	int rgbRows = 0, rgbCols = 0;
	int leftRows = 0, leftCols = 0;
	int rightRows = 0, rightCols = 0;
	int depthRows = 0, depthCols = 0;
	int disparityRows = 0, disparityCols = 0;
	dai::CalibrationHandler deviceCalib;
	double imuTimeStamp = 0;
	bool firstTs = false;
	std::chrono::time_point<std::chrono::steady_clock, std::chrono::steady_clock::duration> baseTs;
	int captureRows, captureCols;
	float maxDisparity = 1;

	float intrinsics[9]{};
	float extrinsicsRGBtoLeft[12]{};
	float extrinsicsLeftToRight[12]{};

	std::shared_ptr<dai::MessageQueue> qLeft;
	std::shared_ptr<dai::MessageQueue> qRight;
	std::shared_ptr<dai::MessageQueue> qIMU;
	std::shared_ptr<dai::MessageQueue> qDepth;
	std::shared_ptr<dai::MessageQueue> qRGB;
	std::shared_ptr<dai::MessageQueue> qDisparity;

	dai::IMUReportAccelerometer acceleroValues;
	dai::IMUReportGyroscope gyroValues;

	OakDCamera(int _cols, int _rows, int deviceIndex)
	{
		captureRows = _rows;
		captureCols = _cols;

		if (devList.empty()) {
			devList = dai::Device::getAllAvailableDevices();
		}
		if (deviceIndex < 0 || deviceIndex >= static_cast<int>(devList.size())) {
			throw std::runtime_error("Oak device index out of range");
		}

		device = std::make_shared<dai::Device>(devList[deviceIndex], dai::UsbSpeed::SUPER);
		pipeline = std::make_unique<dai::Pipeline>(device);

		auto pipeIMU = pipeline->create<dai::node::IMU>();
		pipeIMU->enableIMUSensor(dai::IMUSensor::ACCELEROMETER_RAW, 480);
		pipeIMU->enableIMUSensor(dai::IMUSensor::GYROSCOPE_RAW, 400);
		pipeIMU->setBatchReportThreshold(1);
		pipeIMU->setMaxBatchReports(10);
		qIMU = pipeIMU->out.createOutputQueue(50, false);

		auto pipeRGB = pipeline->create<dai::node::Camera>()->build(dai::CameraBoardSocket::CAM_A);
		auto pipeLeft = pipeline->create<dai::node::Camera>()->build(dai::CameraBoardSocket::CAM_B);
		auto pipeRight = pipeline->create<dai::node::Camera>()->build(dai::CameraBoardSocket::CAM_C);
		auto pipeStereo = pipeline->create<dai::node::StereoDepth>();

		auto* outRGB = pipeRGB->requestOutput({captureCols, captureRows}, dai::ImgFrame::Type::BGR888i, dai::ImgResizeMode::CROP, FPS);
		auto* outLeft = pipeLeft->requestOutput({captureCols, captureRows}, dai::ImgFrame::Type::GRAY8, dai::ImgResizeMode::CROP, FPS);
		auto* outRight = pipeRight->requestOutput({captureCols, captureRows}, dai::ImgFrame::Type::GRAY8, dai::ImgResizeMode::CROP, FPS);

		pipeStereo->build(*outLeft, *outRight, dai::node::StereoDepth::PresetMode::DEFAULT);
		pipeStereo->initialConfig->setMedianFilter(dai::StereoDepthConfig::MedianFilter::KERNEL_7x7);
		pipeStereo->setLeftRightCheck(true);
		pipeStereo->setExtendedDisparity(false);
		pipeStereo->setSubpixel(false);

		qDepth = pipeStereo->depth.createOutputQueue();
		qDisparity = pipeStereo->disparity.createOutputQueue();
		qRGB = outRGB->createOutputQueue();
		qLeft = outLeft->createOutputQueue();
		qRight = outRight->createOutputQueue();

		pipeline->start();

		deviceCalib = device->readCalibration();
		baseTs = std::chrono::time_point<std::chrono::steady_clock, std::chrono::steady_clock::duration>();

		int maxIntDisparity = pipeStereo->initialConfig->getMaxDisparity();
		maxDisparity = static_cast<float>(maxIntDisparity);
	}

	void storeImage(const std::shared_ptr<dai::ImgFrame>& frame, std::vector<uint8_t>& dst, int& rows, int& cols)
	{
		rows = static_cast<int>(frame->getHeight());
		cols = static_cast<int>(frame->getWidth());
		copySpan(frame->getData(), dst);
	}

	void storeDisparity(const std::shared_ptr<dai::ImgFrame>& frame)
	{
		disparityRows = static_cast<int>(frame->getHeight());
		disparityCols = static_cast<int>(frame->getWidth());
		auto bytes = frame->getData();
		auto type = frame->getType();
		if (type == dai::ImgFrame::Type::RAW16) {
			const auto* src = reinterpret_cast<const uint16_t*>(bytes.data());
			size_t count = bytes.size() / sizeof(uint16_t);
			disparity.resize(count);
			float scale = maxDisparity > 0 ? 255.0f / maxDisparity : 1.0f;
			for (size_t i = 0; i < count; i++) {
				float v = static_cast<float>(src[i]) * scale;
				if (v > 255.0f) v = 255.0f;
				disparity[i] = static_cast<uint8_t>(v);
			}
		} else {
			copySpan(bytes, disparity);
		}
	}

	void waitForFrame()
	{
		if (!pipeline || !qDepth || !qDisparity || !qRGB || !qLeft || !qRight) {
			return;
		}

		auto inDepth = qDepth->get<dai::ImgFrame>();
		auto inDisparity = qDisparity->get<dai::ImgFrame>();
		auto inRGB = qRGB->get<dai::ImgFrame>();
		auto inLeft = qLeft->get<dai::ImgFrame>();
		auto inRight = qRight->get<dai::ImgFrame>();

		storeImage(inDepth, depth16u, depthRows, depthCols);
		storeImage(inRGB, rgb, rgbRows, rgbCols);
		storeImage(inLeft, leftView, leftRows, leftCols);
		storeImage(inRight, rightView, rightRows, rightCols);
		storeDisparity(inDisparity);

		auto imuData = qIMU->tryGet<dai::IMUData>();
		if (imuData != nullptr)
		{
			for (const auto& imuPacket : imuData->packets) {
				acceleroValues = imuPacket.acceleroMeter;
				gyroValues = imuPacket.gyroscope;

				auto acceleroTs = acceleroValues.getTimestamp();
				auto gyroTs = gyroValues.getTimestamp();

				if (!firstTs) {
					baseTs = std::min(acceleroTs, gyroTs);
					firstTs = true;
				}
				imuTimeStamp = std::chrono::duration<double>(std::min(acceleroTs, gyroTs) - baseTs).count();
			}
		}
	}

	~OakDCamera()
	{
		if (pipeline) {
			pipeline->stop();
		}
		device.reset();
	}
};

extern "C" __declspec(dllexport) int* OakDRawDepth3D(OakDCamera* cPtr) { return (int*)cPtr->depth16u.data(); }
extern "C" __declspec(dllexport) int OakDDepthWidth(OakDCamera* cPtr) { return cPtr->depthCols; }
extern "C" __declspec(dllexport) int OakDDepthHeight(OakDCamera* cPtr) { return cPtr->depthRows; }
extern "C" __declspec(dllexport) int* OakDDisparity(OakDCamera* cPtr) { return (int*)cPtr->disparity.data(); }
extern "C" __declspec(dllexport) int OakDDisparityWidth(OakDCamera* cPtr) { return cPtr->disparityCols; }
extern "C" __declspec(dllexport) int OakDDisparityHeight(OakDCamera* cPtr) { return cPtr->disparityRows; }
extern "C" __declspec(dllexport) double OakDIMUTimeStamp(OakDCamera* cPtr) { return cPtr->imuTimeStamp; }
extern "C" __declspec(dllexport) int* OakDGyro(OakDCamera* cPtr) { return (int*)&cPtr->gyroValues.x; }
extern "C" __declspec(dllexport) int* OakDAccel(OakDCamera* cPtr) { return (int*)&cPtr->acceleroValues.x; }
extern "C" __declspec(dllexport) int* OakDColor(OakDCamera* cPtr) { return (int*)cPtr->rgb.data(); }
extern "C" __declspec(dllexport) void OakDWaitForFrame(OakDCamera* cPtr) {
	if (cPtr != nullptr) {
		cPtr->waitForFrame();
	}
}
extern "C" __declspec(dllexport) void OakDLaserOff(OakDCamera* cPtr) { (void)cPtr; }
extern "C" __declspec(dllexport) float OakDDisparityFactor(OakDCamera* cPtr) {
	return cPtr != nullptr && cPtr->maxDisparity > 0 ? 255.0f / cPtr->maxDisparity : 0.0f;
}
extern "C" __declspec(dllexport) int* OakDLeftImage(OakDCamera* cPtr) { return (int*)cPtr->leftView.data(); }
extern "C" __declspec(dllexport) int* OakDRightImage(OakDCamera* cPtr) { return (int*)cPtr->rightView.data(); }

extern "C" __declspec(dllexport)
int* OakDOpen(int captureWidth, int captureHeight, int deviceIndex)
{
	try {
		return reinterpret_cast<int*>(new OakDCamera(captureWidth, captureHeight, deviceIndex));
	}
	catch (...) {
		return nullptr;
	}
}

extern "C" __declspec(dllexport)
int* OakDintrinsics(OakDCamera* cPtr, int camera)
{
	std::vector<std::vector<float>> intrin;
	if (camera == 1)
	{
		intrin = cPtr->deviceCalib.getCameraIntrinsics(dai::CameraBoardSocket::CAM_A, cPtr->captureCols, cPtr->captureRows);
	}
	else {
		if (camera == 2)
			intrin = cPtr->deviceCalib.getCameraIntrinsics(dai::CameraBoardSocket::CAM_B, cPtr->captureCols, cPtr->captureRows);
		else
			intrin = cPtr->deviceCalib.getCameraIntrinsics(dai::CameraBoardSocket::CAM_C, cPtr->captureCols, cPtr->captureRows);
	}

	int i = 0;
	for (auto row : intrin) for (auto val : row) cPtr->intrinsics[i++] = val;
	return (int*)&cPtr->intrinsics;
}

extern "C" __declspec(dllexport)
int* OakDExtrinsicsRGBtoLeft(OakDCamera* cPtr)
{
	auto extrinsics = cPtr->deviceCalib.getCameraExtrinsics(dai::CameraBoardSocket::CAM_A, dai::CameraBoardSocket::CAM_B);

	for (auto i = 0; i < 3; i++) {
		cPtr->extrinsicsRGBtoLeft[i] = extrinsics[i][3];
	}

	int index = 3;
	for (auto i = 0; i < 3; i++) {
		for (auto j = 0; j < 3; j++)
		{
			cPtr->extrinsicsRGBtoLeft[index++] = extrinsics[i][j];
		}
	}

	return (int*)&cPtr->extrinsicsRGBtoLeft[0];
}

extern "C" __declspec(dllexport)
int* OakDExtrinsicsLeftToRight(OakDCamera* cPtr)
{
	auto extrinsics = cPtr->deviceCalib.getCameraExtrinsics(dai::CameraBoardSocket::CAM_B, dai::CameraBoardSocket::CAM_C);

	for (auto i = 0; i < 3; i++) {
		cPtr->extrinsicsLeftToRight[i] = extrinsics[i][3];
	}

	int index = 3;
	for (auto i = 0; i < 3; i++) {
		for (auto j = 0; j < 3; j++)
		{
			cPtr->extrinsicsLeftToRight[index++] = extrinsics[i][j];
		}
	}

	return (int*)&cPtr->extrinsicsLeftToRight[0];
}

extern "C" __declspec(dllexport) void OakDStop(OakDCamera* cPtr) {
	delete cPtr;
}

extern "C" __declspec(dllexport) int OakDDevices() {
	devList = dai::Device::getAllAvailableDevices();
	devIndex = -1;
	return static_cast<int>(devList.size());
}

extern "C" __declspec(dllexport) char* OakDNextDevice() {
	auto& devInfo = devList[++devIndex];
	std::shared_ptr<dai::Device> tempDevice = std::make_shared<dai::Device>(devInfo);
	auto calib = tempDevice->readCalibration();
	auto eeprom = calib.getEepromData();
	std::string productName = eeprom.productName;
	tempDevice.reset();

	char* c = _strdup(productName.c_str());
	return c;
}
