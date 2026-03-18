# LuxAI Record

LuxAI Record là ứng dụng desktop Windows dùng để điều khiển ghi âm bằng giọng nói. Hệ thống gồm một ứng dụng WPF để hiển thị UI và quản lý recording, cùng một voice backend Python để nhận diện lệnh như `Bắt đầu`, `Thu`, `Thu âm`, `Kết thúc`.

## Mục tiêu của project

- Ghi âm nhanh bằng điều khiển giọng nói
- Tối ưu cho remote control và workflow ít thao tác
- Giữ source code rõ ràng, dễ maintain, dễ scale
- Tách UI, audio capture, backend communication và system integration thành các module rõ trách nhiệm

## Kiến trúc tổng quan

### 1. Desktop app

- Công nghệ: WPF, .NET 9, NAudio
- Vai trò:
  - quản lý UI
  - liệt kê recording
  - phát audio
  - capture microphone
  - gửi audio chunk sang backend để nhận diện lệnh
  - lưu bản ghi MP3

### 2. Voice backend

- Công nghệ: Python, Flask, faster-whisper
- Vai trò:
  - nhận audio từ desktop app
  - chuyển giọng nói thành text
  - normalize transcript
  - map transcript thành command
  - trả kết quả để desktop app quyết định thực thi

## Cấu trúc thư mục

```text
.
├─ LuxAI.Record.sln
├─ README.md
├─ installer
│  ├─ LuxAI.Record.iss
│  ├─ LuxAI.Record.VoiceService.spec
│  ├─ README.md
│  └─ build-installer-assets.ps1
└─ src
   ├─ LuxAIRecordDesktop
   │  ├─ App.xaml
   │  ├─ App.xaml.cs
   │  ├─ LuxAI.Record.Desktop.csproj
   │  ├─ Assets
   │  ├─ Core
   │  ├─ Features
   │  ├─ Infrastructure
   │  ├─ Presentation
   │  └─ Shell
   └─ LuxAIRecordVoiceService
      ├─ server.py
      ├─ settings.py
      ├─ requirements.txt
      ├─ services
      ├─ utils
      ├─ start-voice-service.ps1
      └─ start-voice-service.bat
```

## Yêu cầu môi trường

### Desktop

- Windows 10/11
- .NET SDK 9.0
- Internet cho lần `restore` đầu tiên của NuGet

### Voice backend

- Python 3.10+
- Internet cho lần cài `requirements.txt` đầu tiên

## Chạy project local

### 1. Chạy voice backend

Mở PowerShell tại thư mục project:

```powershell
cd D:\ProjectLuxAIRecord\src\LuxAIRecordVoiceService
powershell -ExecutionPolicy Bypass -File .\start-voice-service.ps1
```

Backend mặc định chạy tại:

```text
http://127.0.0.1:8765
```

Health check:

```powershell
Invoke-WebRequest http://127.0.0.1:8765/health
```

### 2. Chạy desktop app

Mở terminal khác:

```powershell
cd D:\ProjectLuxAIRecord\src\LuxAIRecordDesktop
dotnet restore
dotnet run
```

Hoặc mở solution trong Visual Studio:

```text
LuxAI.Record.sln
```

## Flow voice control hiện tại

Flow hiện tại đã được tối ưu theo hướng remote control:

1. Mở app là microphone vào trạng thái lắng nghe ngay
2. Người dùng không cần bấm `Bật mic`
3. Khi nói một trong các lệnh sau, app bắt đầu ghi âm:
   - `Bắt đầu`
   - `Thu`
   - `Thu âm`
4. Khi nói lệnh kết thúc, app xử lý lưu file theo logic hiện tại
5. Sau khi lưu xong, app quay lại trạng thái listening

## Quy tắc microphone selection

Project đã được refactor để toàn bộ flow voice command và recording bám theo **đúng microphone được chọn trong Settings**.

### Hành vi mong muốn

- Nếu chọn microphone mặc định của Windows, app sẽ dùng device mặc định hiện tại
- Nếu chọn một microphone cụ thể, app chỉ được phép dùng đúng device đó
- App không được fallback âm thầm sang microphone khác khi user đã chọn mic riêng
- Khi đổi microphone trong Settings, stream cũ phải được giải phóng và stream mới được tạo lại ngay

### Ghi chú kỹ thuật

- Persistence lưu cả `SelectedMicrophoneDeviceId` và `SelectedMicrophoneDisplayName`
- Listening và recording dùng chung một đường khởi tạo capture source
- Nếu microphone đã chọn bị mất kết nối, app chuyển sang trạng thái lỗi thay vì tự ý dùng mic mặc định

## Các command chính

### Start command

- `Bắt đầu`
- `Thu`
- `Thu âm`

### Stop command

- Giữ theo logic hiện tại của backend mapping

## Build installer

### 1. Publish asset cho installer

```powershell
cd D:\ProjectLuxAIRecord
powershell -ExecutionPolicy Bypass -File .\installer\build-installer-assets.ps1
```

### 2. Compile Inno Setup

Mở file sau bằng Inno Setup Compiler:

```text
installer\LuxAI.Record.iss
```

Hoặc chạy:

```powershell
"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\LuxAI.Record.iss
```

## Các module quan trọng

### Desktop

- `Core/Models`: model dùng cho UI và domain object đơn giản
- `Core/ViewModels`: orchestration logic của app
- `Features`: dialog, settings, UI feature-specific
- `Infrastructure/Audio`: capture, playback, input device resolution
- `Infrastructure/Backend`: gọi voice backend và quản lý process backend
- `Infrastructure/System`: tray, startup, OS integration
- `Shell`: cửa sổ chính và wiring ở mức app shell

### Voice backend

- `server.py`: entrypoint Flask
- `settings.py`: cấu hình runtime
- `services/whisper_transcription.py`: speech-to-text
- `services/command_matching.py`: map transcript sang command
- `utils/text_normalization.py`: normalize text trước khi matching

## Output và dữ liệu local

### File ghi âm

Mặc định được lưu tại:

```text
%LocalAppData%\LuxAI Record\Recordings
```

### User settings

Được lưu tại:

```text
%LocalAppData%\LuxAI Record\user_settings.json
```

## Troubleshooting

### Backend không kết nối được

- Kiểm tra backend đã chạy tại `127.0.0.1:8765`
- Kiểm tra firewall hoặc port đang bị process khác chiếm
- Dùng nút `Kiểm tra kết nối` trong Settings

### App không nhận lệnh giọng nói

- Kiểm tra đúng microphone đã được chọn trong Settings
- Kiểm tra microphone có còn kết nối hay không
- Nếu đã chọn mic cụ thể và thiết bị bị rút ra, app sẽ không tự fallback sang mic khác
- Mở lại Settings và chọn lại microphone hợp lệ

### `dotnet restore` hoặc `dotnet build` lỗi

- Kiểm tra máy có internet để tải NuGet package ở lần đầu
- Kiểm tra .NET SDK 9 đã được cài đúng chưa

### Script backend không chạy

- Kiểm tra `python` đã có trong `PATH`
- Kiểm tra PowerShell execution policy
- Kiểm tra thư mục `.venv` có bị lỗi hoặc thiếu package không

## Coding conventions

- C#: `PascalCase` cho type, file, property, method
- Python: `snake_case` cho module, function, utility
- Namespace desktop: `LuxAI.Record.Desktop.*`
- Thư mục source đặt theo bounded responsibility thay vì trộn UI và infrastructure

## Lưu ý phát triển

- Không thêm fallback microphone ngầm nếu user đã chọn mic cụ thể
- Mọi thay đổi liên quan audio input cần đảm bảo listening và recording dùng cùng source
- Khi đổi flow voice control, giữ nguyên logic stop nếu không thật sự cần đổi
- Ưu tiên maintainability, tách trách nhiệm rõ, hạn chế coupling giữa UI và audio engine

## Tài liệu liên quan

- Installer guide: [installer/README.md](./installer/README.md)
- Voice backend API: [src/LuxAIRecordVoiceService/API.md](./src/LuxAIRecordVoiceService/API.md)