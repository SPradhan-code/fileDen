\# fileDen



\*\*Offline Android File Conversion Utility\*\*



fileDen is an Android application that converts supported file formats directly on your device.



\## Features



\- Offline file conversion for supported formats.

\- Image conversion between JPG, PNG, and WEBP.

\- Image-to-PDF conversion.

\- PDF pages exported as PNG or JPG images in a ZIP archive.

\- DOCX and PPTX text extraction.

\- XLSX conversion to CSV and JSON.

\- CSV and JSON conversion.

\- TXT-to-PDF conversion.

\- ZIP archive inspection.

\- Batch file selection and conversion.

\- Conversion progress and cancellation.

\- Adjustable image quality.



\## Platform Requirements



\- Android 7.0 (API 24) or later.

\- Android application ID: `com.spradhan.fileden`



\## Build from Source



Install the .NET 10 SDK and the .NET Android workload.



Clone the repository:



```bash

git clone https://github.com/SPradhan-code/fileDen.git

cd fileDen

```



Build the Android project:



```powershell

dotnet build .\\src\\Filee.Android\\Filee.Android.csproj -c Release

```



\## Download



Download the latest signed APK from the \[GitHub Releases](https://github.com/SPradhan-code/fileDen/releases) page.



\## Important Limitations



\- DOCX and PPTX conversion extracts text; it does not preserve original document layouts, images, or formatting.

\- XLSX conversion currently processes only the first worksheet.

\- PDF pages are exported as images inside ZIP archives.

\- JPG and WEBP conversions may involve lossy compression.

\- Unsupported file types are packaged into ZIP archives rather than converted into other formats.



\## Privacy



Supported conversion operations are designed to run locally on your Android device. No account is required for the core conversion workflow.



\## License



This project is distributed under the MIT License. See \[LICENSE](LICENSE) for details.

