# <img src="https://img.shields.io/badge/fileDen-Android-6657D9?style=for-the-badge&logo=android&logoColor=white" alt="fileDen Android" />

<p align="center">
  <strong>📁 A powerful, free Android file conversion experience.</strong>
  <br />
  Convert documents, spreadsheets, presentations, images and more — directly on your device.
  <br /><br />
  <a href="https://github.com/SPradhan-code/fileDen/releases/latest">
    <img src="https://img.shields.io/github/v/release/SPradhan-code/fileDen?style=for-the-badge&color=7C5CFC&label=LATEST%20RELEASE" alt="Latest Release" />
  </a>
  <img src="https://img.shields.io/badge/Android-7.0%2B-3DDC84?style=for-the-badge&logo=android&logoColor=white" alt="Android 7.0+" />
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10" />
  <img src="https://img.shields.io/badge/Architecture-ARM64-0078D4?style=for-the-badge" alt="ARM64" />
  <img src="https://img.shields.io/badge/Price-Free-16A34A?style=for-the-badge" alt="Free" />
</p>

<p align="center">
  <a href="https://github.com/SPradhan-code/fileDen/releases">Downloads</a> ·
  <a href="https://github.com/SPradhan-code/fileDen/issues">Report an Issue</a> ·
  <a href="https://github.com/SPradhan-code">Developer</a>
</p>

---

## ✨ Discover fileDen

**fileDen** is a native Android file conversion application built to make everyday document and media conversion convenient, accessible and privacy-conscious.

It combines Android's native file handling with **LibreOfficeKit** for Office document conversion, alongside dedicated conversion utilities for images, PDFs, text, CSV and JSON.

### The fileDen experience

| 📄 Documents | 📊 Spreadsheets | 🖼️ Media | 📦 Archives |
|---|---|---|---|
| DOC, DOCX, PPT, PPTX | XLS, XLSX, CSV, JSON | JPG, PNG, WEBP | ZIP |

**Core principles**

- 🔒 Local-first conversion for supported operations.
- ⚡ Batch file selection and conversion.
- 🎯 A visual conversion-wheel interface.
- 📂 Android-native file selection and export.
- 🆓 Free to use, without advertisements or subscriptions.

---

## 🚀 Features

### 1. Office document conversion

Powered by LibreOfficeKit, fileDen supports conversion of:

| Input format | Available output |
|---|---|
| DOC | PDF |
| DOCX | PDF, TXT, text-based PDF |
| PPT | PDF |
| PPTX | PDF, TXT, text-based PDF |
| XLS | PDF |
| XLSX | PDF, CSV, JSON |

Office-to-PDF conversion uses the LibreOffice document engine rather than simply changing the file extension.

### 2. Excel conversion controls

- XLS and XLSX document-to-PDF conversion.
- Original pagination mode.
- One-page-per-worksheet mode for Excel PDF output.
- XLS normalization and compatibility handling for oversized merged ranges.

### 3. Image conversion

| Input | Supported output |
|---|---|
| JPG / JPEG | PNG, WEBP, PDF |
| PNG | JPG, WEBP, PDF |
| WEBP | JPG, PNG, PDF |

Adjustable image quality is available where supported by the selected output format.

### 4. PDF utilities

- Convert PDF pages into PNG images.
- Convert PDF pages into JPG images.
- Export generated page images in a ZIP archive.

### 5. Text and data conversion

- TXT → PDF
- TXT → ZIP
- CSV → JSON
- JSON → CSV
- XLSX → CSV
- XLSX → JSON

### 6. ZIP archive utilities

- Inspect ZIP archive contents.
- Export a text listing of archive entries.
- Package selected files into ZIP output where applicable.

### 7. Batch conversion

- Select multiple files using Android's file picker.
- Display conversion formats compatible with the selected files.
- Process compatible files as a batch.
- Save batch output in ZIP format.
- View conversion progress.
- Request cancellation safely.

### 8. Conversion history

fileDen maintains local conversion history.

- View previous conversions.
- Search conversion records.
- Export saved conversion output.
- Delete individual history records.
- Clear history.
- Automatically clean up records and managed output files older than 30 days.

---

## 🧊 System architecture

The application is organized around a native Android interface, a conversion registry, dedicated processing services and a local storage layer.

```mermaid
flowchart TB
    A["📱 fileDen Android Application"]

    subgraph UI["01 · Presentation Layer"]
        B["Main Activity"]
        C["Conversion Wheel"]
        D["File Picker / Export"]
        E["History Interface"]
    end

    subgraph CORE["02 · Conversion Layer"]
        F["Conversion Registry"]
        G["Image & PDF Engine"]
        H["Text / CSV / JSON Engine"]
        I["ZIP Processing"]
        J["LibreOfficeKit Bridge"]
    end

    subgraph STORAGE["03 · Local Storage Layer"]
        K["Temporary Processing Files"]
        L["SQLite History Database"]
        M["Saved Conversion Outputs"]
    end

    subgraph PLATFORM["04 · Android Platform"]
        N["Storage Access Framework"]
        O["Native Android APIs"]
        P["ARM64 Native Libraries"]
    end

    A --> UI
    B --> F
    C --> F
    D --> N
    E --> L
    F --> G
    F --> H
    F --> I
    F --> J
    G --> K
    H --> K
    I --> K
    J --> P
    K --> M
    F --> O
    E --> M
```

### Conversion lifecycle

```mermaid
flowchart TD
    A(["Start"]) --> B["Select one or more files"]
    B --> C["Detect file formats"]
    C --> D["Find compatible conversions"]
    D --> E["Choose output format"]
    E --> F["Configure conversion options"]
    F --> G["Process files locally"]
    G --> H{"Conversion successful?"}
    H -->|Yes| I["Save conversion output"]
    H -->|Partial| J["Report successful and failed files"]
    H -->|No| K["Display error"]
    I --> L["Record conversion history"]
    J --> L
    L --> M["Export using Android file picker"]
    M --> N(["Complete"])
    K --> N
```

---

## 🛠️ Technology stack

| Technology | Purpose |
|---|---|
| C# | Application development |
| .NET 10 | Application framework |
| .NET for Android | Android platform integration |
| Android SDK | Native Android APIs |
| LibreOfficeKit | Office document conversion |
| Java / JNI | Native interoperability |
| SQLite | Local conversion history |
| Android Storage Access Framework | File selection and export |
| Git LFS | Large native library storage |

### Native processing

The Android application bundles ARM64 native components, including LibreOfficeKit and its supporting libraries.

The native library `liblo-native-code.so` is stored through Git Large File Storage (Git LFS).

---

## 📲 Application specifications

| Specification | Value |
|---|---|
| Application | fileDen |
| Package ID | `com.spradhan.fileden` |
| Current documented version | 1.2.0 |
| Android version code | 4 |
| Framework | .NET 10 |
| Target framework | `net10.0-android` |
| Minimum Android version | Android 7.0 (API 24) |
| Target Android API | 36 |
| Supported architecture | ARM64 |
| Package format | APK |
| Interface | Native Android UI |

---

## 🔄 Application update system

fileDen includes a GitHub-based update checker.

```mermaid
sequenceDiagram
    participant App as Installed fileDen
    participant API as GitHub Releases API
    participant User as User
    participant Android as Android Installer

    App->>API: Check latest release
    API-->>App: Release version and APK asset
    App->>App: Compare installed and latest versions
    alt Newer version available
        App->>User: Display update notification and release notes
        User->>App: Select Download APK
        App->>Android: Open official APK download
        Android->>User: Request installation approval
        User->>Android: Approve installation
        Android-->>App: Install updated application
    else Already up to date
        App->>App: Continue normally
    end
```

**Important update behaviour**

- Updates are checked against the latest GitHub Release.
- The application compares the installed version with the published version.
- A newer release triggers an update notification.
- Users can select **Later** or **Download APK**.
- Android requires the user's installation approval.
- Updates are not silently installed.

Changes made by the developer in VS Code do not automatically modify an installed copy on another person's device. Users receive the published update through the release process.

---

## 🏗️ Build from source

### Requirements

- Windows, macOS or Linux development environment.
- .NET 10 SDK.
- .NET Android workload.
- Git.
- Git LFS.
- Android SDK and required build tools.

### 1. Clone the repository

```bash
git lfs install
git clone https://github.com/SPradhan-code/fileDen.git
cd fileDen
git lfs pull
```

### 2. Install the Android workload

```bash
dotnet workload install android
```

### 3. Restore dependencies

```bash
dotnet restore ./src/Filee.Android/Filee.Android.csproj
```

### 4. Build the Android application

PowerShell:

```powershell
dotnet build .\src\Filee.Android\Filee.Android.csproj `
  -c Release `
  -p:RuntimeIdentifier=android-arm64 `
  -p:AndroidPackageFormat=apk `
  -p:AndroidEnableMarshalMethods=false `
  -p:PublishTrimmed=false `
  -p:RunAOTCompilation=false
```

**Important:** Keep `AndroidEnableMarshalMethods=false` for the current JNI integration. Do not remove the native library or its supporting files from the project.

### 5. Install on a connected device

With Android Debug Bridge (ADB) configured:

```powershell
adb devices
```

Then install the APK generated by your build configuration:

```powershell
adb install -r "PATH_TO_GENERATED_APK"
```

---

## 📥 Download fileDen

Get the latest published version from GitHub:

<p align="center">
  <a href="https://github.com/SPradhan-code/fileDen/releases/latest">
    <img src="https://img.shields.io/badge/⬇%20Download-fileDen%20for%20Android-6657D9?style=for-the-badge" alt="Download fileDen" />
  </a>
</p>

### Installation

1. Open the GitHub Releases page.
2. Download the signed APK.
3. Open the APK on your Android device.
4. Allow installation from the source if Android asks.
5. Install and launch fileDen.

Only download installation packages from the official repository.

---

## 🔐 Privacy and security

fileDen is designed around local processing.

- Supported conversion operations run on the device.
- Files are accessed through Android's Storage Access Framework.
- Conversion history is stored locally.
- No account is required for core conversion functionality.
- The optional update checker communicates with GitHub to check for releases.

The application does not need to upload documents to a conversion server for its supported local conversion workflows.

---

## ⚠️ Known limitations

- The current published application targets ARM64 Android devices.
- Office conversion fidelity can vary with document complexity and source formatting.
- Native LibreOfficeKit components make the installation package comparatively large.
- Native-library compatibility should be validated on newer Android versions and devices, including Android 16 16 KB memory-page configurations.
- Some image output formats use lossy compression.
- Not every possible Office document feature is guaranteed to render identically to its original desktop application.
- Android may require users to approve installation of downloaded updates.

---

## 🗺️ Version history

| Version | Milestone |
|---|---|
| 1.0.0 | Initial Android application foundation |
| 1.1.0 | Expanded conversion functionality and application improvements |
| **1.2.0** | **LibreOfficeKit-powered Office-to-PDF integration, Excel conversion improvements, native integration and application refinements** |

### v1.2.0 highlights

- LibreOfficeKit integration.
- DOC and DOCX to PDF.
- PPT and PPTX to PDF.
- XLS and XLSX to PDF.
- Excel pagination options.
- Excel merged-range normalization improvements.
- Native JNI integration fixes.
- Improved conversion handling.
- Application icon and branding refinements.

---

## 👨‍💻 Developer

<p align="center">
  <strong>Souti Pradhan</strong>
  <br />
  Developer and creator of the fileDen Android application.
  <br /><br />
  <a href="https://github.com/SPradhan-code">
    <img src="https://img.shields.io/badge/GitHub-Souti%20Pradhan-181717?style=for-the-badge&logo=github" alt="Developer GitHub" />
  </a>
</p>

---

## 🤝 Contributions and issues

Suggestions, bug reports and improvement ideas are welcome.

- [Report a bug](https://github.com/SPradhan-code/fileDen/issues)
- [Request a feature](https://github.com/SPradhan-code/fileDen/issues)
- [Browse the source code](https://github.com/SPradhan-code/fileDen)

Please include your Android version, device architecture, file format and steps to reproduce when reporting a conversion issue.

---

## 📄 License

This project is distributed under the MIT License.

See the [LICENSE](LICENSE) file for the applicable license and copyright notices.

---

<p align="center">
  <strong>fileDen · Convert freely. Work locally. Stay in control.</strong>
  <br />
  <sub>Free Android file conversion · Version 1.2.0</sub>
</p>
