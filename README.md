
# fileDen

<p align="center">
  <img src="branding/fileDen-logo.png" alt="fileDen Logo" width="180">
</p>

<h3 align="center">Your Files. Your Device. Your Control.</h3>

<p align="center">
  A free, privacy-focused Android file conversion and management application.
</p>

<p align="center">
  <a href="https://github.com/SPradhan-code/fileDen/releases">
    <img src="https://img.shields.io/github/v/release/SPradhan-code/fileDen?display_name=tag&style=for-the-badge" alt="Latest Release">
  </a>
  <img src="https://img.shields.io/badge/Platform-Android-3DDC84?style=for-the-badge&logo=android&logoColor=white" alt="Android">
  <img src="https://img.shields.io/badge/Framework-.NET%2010-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10">
  <img src="https://img.shields.io/badge/Price-Free-success?style=for-the-badge" alt="Free">
</p>

<p align="center">
  <a href="#features">Features</a> •
  <a href="#download">Download</a> •
  <a href="#supported-file-conversions">Conversions</a> •
  <a href="#interactive-architecture">Architecture</a> •
  <a href="#project-structure">Structure</a> •
  <a href="#installation-and-build">Build</a>
</p>

---

## About fileDen

**fileDen** is a free Android application designed to make everyday file conversion and file management easier.

It provides multiple conversion utilities in one application, allowing users to convert images, documents, spreadsheets, text files, and archives.

Beyond conversion, fileDen includes a local conversion history system, saved output management, file sharing, and automatic GitHub release checking.

### Our Philosophy

- Free to use.
- No advertisements.
- No subscriptions.
- No unnecessary cloud file uploads.
- Privacy-conscious local file management.
- Simple and practical user experience.

---

## Features

### File Conversion

- Image format conversion.
- PDF page extraction.
- Office document text extraction.
- Spreadsheet conversion.
- CSV and JSON conversion.
- Text document export.
- ZIP archive utilities.

### Conversion History

- Automatically records conversion activities.
- Search previous conversions.
- Filter by Today, This Week, and All.
- View conversion status.
- Access previously generated outputs.
- Delete individual history records.
- Clear all history.
- Automatic 30-day history retention.

### File Management

- Open generated files.
- Export files using Android's Storage Access Framework.
- Share converted files.
- Keep original files untouched.
- Manage generated files locally.

### Update Checker

- Checks GitHub Releases when the application starts.
- Detects newer available versions.
- Displays update information.
- Provides direct APK download access.
- Handles update-check errors without interrupting normal app usage.

---

## Download

Get the latest version from the official GitHub Releases page.

<p align="center">
  <a href="https://github.com/SPradhan-code/fileDen/releases">
    <img src="https://img.shields.io/badge/DOWNLOAD%20FILEDEN-Latest%20Release-2ea44f?style=for-the-badge&logo=github" alt="Download fileDen">
  </a>
</p>

| Version | Release highlights | Download |
|---|---|---|
| **v1.1.1** | Automatic update checker and all v1.1.0 features | [Download v1.1.1](https://github.com/SPradhan-code/fileDen/releases/tag/v1.1.1) |
| **v1.1.0** | Conversion history, search, filters, and saved outputs | [Download v1.1.0](https://github.com/SPradhan-code/fileDen/releases/tag/v1.1.0) |
| **v1.0.0** | Initial application release | [Download v1.0.0](https://github.com/SPradhan-code/fileDen/releases/tag/v1.0.0) |

**Installation:** Open the selected release, download its APK asset, and install it on your Android device. Android may require permission to install applications from your chosen download source.

---

## App Preview

The repository currently includes the official application logo. Add actual application screenshots to `docs/images/` to complete this gallery.

| Home Screen | Conversion Screen | History Screen |
|---|---|---|
| Add screenshot | Add screenshot | Add screenshot |

Suggested screenshot locations:

```text
docs/
└── images/
    ├── home-screen.png
    ├── conversion-screen.png
    ├── conversion-result.png
    └── history-screen.png
```

After adding the images, replace the gallery above with:

```html
<p align="center">
  <img src="docs/images/home-screen.png" width="220" alt="fileDen Home Screen">
  <img src="docs/images/conversion-screen.png" width="220" alt="Conversion Screen">
  <img src="docs/images/history-screen.png" width="220" alt="History Screen">
</p>
```

---

## Supported File Conversions

fileDen provides multiple conversion operations through its conversion system.

| Input Format | Output Format | Functionality |
|---|---|---|
| JPG / JPEG | PNG, WEBP, PDF, JPG | Image conversion |
| PNG | JPG, WEBP, PDF, PNG | Image conversion |
| WEBP | JPG, PNG, PDF, WEBP | Image conversion |
| PDF | PNG ZIP, JPG ZIP | Extract PDF pages as images |
| DOCX | TXT, PDF | Text extraction and export |
| PPTX | TXT, PDF | Presentation text extraction |
| XLSX | CSV, JSON | Spreadsheet data conversion |
| CSV | JSON | Structured data conversion |
| JSON | CSV | Structured data conversion |
| TXT | PDF, ZIP | Text export and archive |
| ZIP | TXT | Archive content listing |
| Other supported fallback inputs | ZIP | File packaging |

**Important limitations:**

- DOCX and PPTX conversion extracts text; original formatting and layout are not preserved.
- XLSX conversion currently processes the first worksheet.
- PDF conversion exports pages as images inside ZIP archives.
- ZIP-to-TXT generates a file listing rather than extracting file contents.
- Unsupported file formats may use the ZIP packaging fallback instead of semantic conversion.

---

# Interactive Architecture

Explore the expandable diagrams below to understand how fileDen works internally.

The diagrams use Mermaid, which GitHub renders directly in Markdown. Expand each section to inspect the architecture and workflow.

## 1. Overall Application Architecture

<details open>
<summary><strong>Click to explore the complete application architecture</strong></summary>

```mermaid
flowchart TB

    USER(["User"])

    subgraph ANDROID["Android Application"]
        UI["MainActivity<br/>User Interface"]
        PICKER["Android File Picker"]
        REGISTRY["Conversion Registry"]
        HISTORY_UI["History Activity"]
        UPDATE["Update Check Service"]
    end

    subgraph ENGINE["Conversion Processing"]
        IMAGE["Image Conversion"]
        PDF["PDF Processing"]
        OFFICE["Office Document Processing"]
        DATA["CSV / JSON / Spreadsheet"]
        ARCHIVE["ZIP / Text Utilities"]
    end

    subgraph STORAGE["Local Storage"]
        DATABASE[("SQLite History Database")]
        OUTPUTS["Generated Output Files"]
        EXPORT["Android Storage Access Framework"]
    end

    GITHUB["GitHub Releases API"]

    USER --> UI
    UI --> PICKER
    PICKER --> REGISTRY

    REGISTRY --> IMAGE
    REGISTRY --> PDF
    REGISTRY --> OFFICE
    REGISTRY --> DATA
    REGISTRY --> ARCHIVE

    IMAGE --> OUTPUTS
    PDF --> OUTPUTS
    OFFICE --> OUTPUTS
    DATA --> OUTPUTS
    ARCHIVE --> OUTPUTS

    REGISTRY --> DATABASE
    OUTPUTS --> HISTORY_UI
    DATABASE --> HISTORY_UI

    HISTORY_UI --> EXPORT

    UI --> UPDATE
    UPDATE --> GITHUB

    classDef user fill:#dbeafe,stroke:#2563eb,color:#111827
    classDef app fill:#ede9fe,stroke:#7c3aed,color:#111827
    classDef engine fill:#dcfce7,stroke:#16a34a,color:#111827
    classDef storage fill:#fef3c7,stroke:#d97706,color:#111827
    classDef external fill:#fee2e2,stroke:#dc2626,color:#111827

    class USER user
    class UI,PICKER,REGISTRY,HISTORY_UI,UPDATE app
    class IMAGE,PDF,OFFICE,DATA,ARCHIVE engine
    class DATABASE,OUTPUTS,EXPORT storage
    class GITHUB external
```

### Architecture Explanation

| Component | Responsibility |
|---|---|
| MainActivity | Main application interface |
| File Picker | Selects input files |
| Conversion Registry | Routes files to conversion handlers |
| Conversion Engines | Perform supported conversion operations |
| SQLite Database | Stores conversion history metadata |
| History Activity | Displays and manages conversion history |
| History File Service | Manages generated output files |
| Update Check Service | Checks GitHub for newer releases |
| Android Storage Access Framework | Allows users to export files |

</details>

## 2. File Conversion Workflow

<details>
<summary><strong>Click to explore the conversion process</strong></summary>

```mermaid
flowchart TD

    START(["Start"])
    SELECT["Select Input File"]
    FORMAT["Choose Output Format"]
    VALIDATE{"Input Valid?"}

    ROUTE["Conversion Registry"]

    IMAGE["Image Handler"]
    PDF["PDF Handler"]
    DOC["DOCX / PPTX Handler"]
    SHEET["XLSX / CSV / JSON Handler"]
    TEXT["TXT / ZIP Handler"]

    PROCESS["Process File"]
    RESULT{"Conversion Result"}

    SUCCESS["Successful Conversion"]
    PARTIAL["Partial Conversion"]
    FAILED["Failed Conversion"]
    CANCELLED["Cancelled Conversion"]

    SAVE["Save Generated Output"]
    RECORD["Record Conversion History"]
    OPEN["Open / Export / Share"]

    START --> SELECT
    SELECT --> FORMAT
    FORMAT --> VALIDATE

    VALIDATE -- No --> FAILED
    VALIDATE -- Yes --> ROUTE

    ROUTE --> IMAGE
    ROUTE --> PDF
    ROUTE --> DOC
    ROUTE --> SHEET
    ROUTE --> TEXT

    IMAGE --> PROCESS
    PDF --> PROCESS
    DOC --> PROCESS
    SHEET --> PROCESS
    TEXT --> PROCESS

    PROCESS --> RESULT

    RESULT --> SUCCESS
    RESULT --> PARTIAL
    RESULT --> FAILED
    RESULT --> CANCELLED

    SUCCESS --> SAVE
    PARTIAL --> SAVE

    SAVE --> RECORD
    FAILED --> RECORD
    CANCELLED --> RECORD

    RECORD --> OPEN
```

### Conversion Workflow

1. The user selects an input file.
2. The user chooses the desired output format.
3. The application validates the input.
4. The conversion registry selects the appropriate handler.
5. The selected handler processes the file.
6. The application records the conversion result.
7. Generated output can be opened, exported, or shared.

</details>

## 3. Conversion History Architecture

<details>
<summary><strong>Click to explore history management</strong></summary>

```mermaid
flowchart TD

    CONVERSION["Conversion Operation"]

    STATUS{"Conversion Status"}

    SUCCESS["Success"]
    PARTIAL["Partial Success"]
    FAILED["Failure"]
    CANCELLED["Cancelled"]

    MODEL["Conversion History Item"]

    DB[("SQLite Database")]
    FILES["Private App Output Storage"]

    SCREEN["History Screen"]

    SEARCH["Search History"]
    FILTER["Today / This Week / All"]
    DELETE["Delete Individual Record"]
    CLEAR["Clear All History"]
    RETENTION["30-Day Retention"]

    OPEN["Open Output"]
    SHARE["Share Output"]
    EXPORT["Export Output"]

    CONVERSION --> STATUS

    STATUS --> SUCCESS
    STATUS --> PARTIAL
    STATUS --> FAILED
    STATUS --> CANCELLED

    SUCCESS --> MODEL
    PARTIAL --> MODEL
    FAILED --> MODEL
    CANCELLED --> MODEL

    MODEL --> DB
    MODEL --> FILES

    DB --> SCREEN

    SCREEN --> SEARCH
    SCREEN --> FILTER
    SCREEN --> DELETE
    SCREEN --> CLEAR
    SCREEN --> RETENTION

    FILES --> OPEN
    FILES --> SHARE
    FILES --> EXPORT

    DELETE --> DB
    CLEAR --> DB
    RETENTION --> DB
```

### History Capabilities

- Local conversion metadata storage.
- Search and filtering.
- Individual record deletion.
- Clear-all functionality.
- 30-day retention policy.
- Access to previously generated files.
- Open, export, and share actions.

</details>

## 4. Automatic Update Checker

<details>
<summary><strong>Click to explore the update-checking mechanism</strong></summary>

```mermaid
flowchart TD

    START(["Application Starts"])

    SERVICE["UpdateCheckService"]

    API["GitHub Latest Release API"]

    RESPONSE{"API Response Available?"}

    COMPARE["Compare Installed Version"]

    NEWER{"New Version Available?"}

    DIALOG["Display Update Dialog"]

    DOWNLOAD["Open GitHub APK Download"]

    NORMAL["Continue Normal Application Usage"]

    ERROR["Log Update Check Error"]

    START --> SERVICE
    SERVICE --> API
    API --> RESPONSE

    RESPONSE -- No --> ERROR
    ERROR --> NORMAL

    RESPONSE -- Yes --> COMPARE
    COMPARE --> NEWER

    NEWER -- No --> NORMAL
    NEWER -- Yes --> DIALOG

    DIALOG --> DOWNLOAD
    DOWNLOAD --> NORMAL
```

### Update Checker Features

- Checks the latest GitHub release.
- Reads release version and notes.
- Compares installed and available versions.
- Validates GitHub APK download URLs.
- Opens the download link when requested.
- Does not block the application if the update check fails.

**Note:** Update checks happen when the application starts. Background notifications while the application is closed are not currently implemented.

</details>

---

## Project Structure

The repository is organized into multiple application, core, engine, and platform projects.

```text
fileDen/
│
├── branding/
│   └── fileDen-logo.png
│
├── src/
│   │
│   ├── Filee.Android/
│   │   ├── MainActivity.cs
│   │   ├── HistoryActivity.cs
│   │   ├── Models/
│   │   │   └── ConversionHistoryItem.cs
│   │   │
│   │   ├── Services/
│   │   │   ├── ConversionRegistry.cs
│   │   │   ├── HistoryDatabaseService.cs
│   │   │   ├── HistoryFileService.cs
│   │   │   └── UpdateCheckService.cs
│   │   │
│   │   └── Resources/
│   │       ├── drawable/
│   │       ├── layout/
│   │       ├── mipmap-*/
│   │       ├── values/
│   │       └── xml/
│   │
│   ├── Filee.App/
│   ├── Filee.Cli/
│   ├── Filee.Core/
│   ├── Filee.Engines/
│   ├── Filee.ExplorerMenu/
│   ├── Filee.Platform.Linux/
│   ├── Filee.Platform.MacOS/
│   ├── Filee.Platform.Windows/
│   └── Filee.Setup/
│
├── .gitignore
├── LICENSE
└── README.md
```

### Important Android Source Files

| File | Purpose |
|---|---|
| `MainActivity.cs` | Main Android application interface |
| `HistoryActivity.cs` | Conversion history interface |
| `ConversionHistoryItem.cs` | History data model |
| `ConversionRegistry.cs` | Conversion routing |
| `HistoryDatabaseService.cs` | SQLite history database |
| `HistoryFileService.cs` | Generated file management |
| `UpdateCheckService.cs` | GitHub update checking |
| `Resources/` | Android layouts, icons, and resources |

---

## Technology Stack

| Technology | Usage |
|---|---|
| C# | Application development |
| .NET 10 | Application framework |
| .NET for Android | Android application platform |
| SQLite | Local conversion history |
| Android Storage Access Framework | File export |
| Android FileProvider | Secure file opening and sharing |
| Git and GitHub | Source control and releases |
| Mermaid | Architecture and workflow diagrams |

---

## Installation and Build

### Requirements

- .NET 10 SDK
- .NET Android workload
- Android SDK
- Android-compatible development environment
- Visual Studio or Visual Studio Code

### 1. Clone Repository

```bash
git clone https://github.com/SPradhan-code/fileDen.git
```

### 2. Enter Project Directory

```bash
cd fileDen
```

### 3. Install Android Workload

```bash
dotnet workload install android
```

### 4. Restore Dependencies

```powershell
dotnet restore .\src\Filee.Android\Filee.Android.csproj
```

### 5. Build Android Project

```powershell
dotnet build .\src\Filee.Android\Filee.Android.csproj -c Release
```

### 6. Publish Android Application

```powershell
dotnet publish .\src\Filee.Android\Filee.Android.csproj -c Release -f net10.0-android
```

The publish output is normally available under:

```text
src/Filee.Android/bin/Release/net10.0-android/publish/
```

### Release Signing

For a signed release APK:

- Use your own protected Android signing keystore.
- Keep signing credentials outside the Git repository.
- Never commit `.jks`, `.keystore`, or passwords.
- Verify the APK signature before publishing.

---

## Privacy and Security

fileDen is designed around local file processing and user-controlled file management.

### Privacy Principles

- No account registration required for core conversion features.
- No cloud upload of files as part of the core conversion workflow.
- Conversion history stored locally.
- Generated files managed on the device.
- Original input files remain untouched.
- GitHub is contacted for release update information.

### Security Considerations

- Uses Android's file access mechanisms.
- Uses FileProvider for supported file sharing.
- Validates supported GitHub APK download URLs.
- Does not include signing credentials in the repository.

---

## Release History

| Release | Major Changes |
|---|---|
| v1.0.0 | Initial Android application release |
| v1.1.0 | Conversion history, search, filters, saved outputs, and retention |
| v1.1.1 | GitHub-based update checker and improved update handling |

See the complete [GitHub Releases](https://github.com/SPradhan-code/fileDen/releases) page.

---

## Future Development

Potential improvements for future versions include:

- More document conversion formats.
- Multiple-sheet spreadsheet conversion.
- Improved document formatting preservation.
- Batch conversion improvements.
- Better conversion diagnostics.
- More detailed file information.
- Additional accessibility improvements.
- Expanded automated testing.

These are possible future enhancements, not features currently promised in the released versions.

---

## Contributing

Contributions, bug reports, and suggestions are welcome.

When reporting an issue, include:

1. Application version.
2. Android version.
3. Device model.
4. Input file format.
5. Desired output format.
6. Steps to reproduce the issue.
7. Relevant error messages (without private file contents).

Please avoid submitting generated build folders, signing credentials, personal files, or sensitive information.

---

## License

This project is distributed under the license included in the repository.

See [LICENSE](LICENSE) for details.

---

<p align="center">
  <strong>fileDen — Your Files. Your Device. Your Control.</strong>
</p>

<p align="center">
  <a href="https://github.com/SPradhan-code/fileDen">
    GitHub Repository
  </a>
  •
  <a href="https://github.com/SPradhan-code/fileDen/releases">
    Download Releases
  </a>
  •
  <a href="https://github.com/SPradhan-code/fileDen/issues">
    Report an Issue
  </a>
</p>
