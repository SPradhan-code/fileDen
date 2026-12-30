package org.fileden.lok;

import android.app.Activity;
import android.content.pm.ApplicationInfo;
import android.content.res.AssetManager;
import android.os.Build;
import android.util.Log;

import org.libreoffice.kit.Document;
import org.libreoffice.kit.LibreOfficeKit;
import org.libreoffice.kit.Office;

import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.nio.ByteBuffer;

public final class LokBridge {
    private static final String TAG = "FileDenLokBridge";
    private static final String UNPACK_MARKER = ".lok_unpack_v1";

    private static Office office = null;
    private static boolean initialized = false;
    private static int filesExtractedLastRun = 0;

    private LokBridge() {
    }

    public static synchronized String initialize(Activity activity) {
        if (initialized && office != null) {
            return "OK:already_initialized";
        }
        if (activity == null) {
            return "ERR:activity is null";
        }

        long startMs = System.currentTimeMillis();
        try {
            ApplicationInfo appInfo = activity.getApplicationInfo();
            String dataDir = appInfo.dataDir;
            String nativeLibDir = appInfo.nativeLibraryDir;
            AssetManager assets = activity.getAssets();

            Log.i(TAG, "initialize() dataDir=" + dataDir + " nativeLibDir=" + nativeLibDir + " abi=" + Build.SUPPORTED_ABIS[0]);

            File marker = new File(dataDir, UNPACK_MARKER);
            File udk = new File(dataDir, "program/udkapi.rdb");
            File off = new File(dataDir, "program/offapi.rdb");
            File oovba = new File(dataDir, "program/oovbaapi.rdb");
            File fonts = new File(dataDir, "etc/fonts/fonts.conf");

            boolean needsExtract = !marker.exists() || !udk.exists() || !off.exists() || !oovba.exists() || !fonts.exists();
            filesExtractedLastRun = 0;
            if (needsExtract) {
                Log.i(TAG, "Extracting unpack assets into " + dataDir);
                int count = copyAssetDir(assets, "unpack", dataDir);
                filesExtractedLastRun = count;
                if (count <= 0) {
                    return "ERR:Failed to extract unpack assets (0 files copied)";
                }
                if (!udk.exists() || !off.exists() || !oovba.exists()) {
                    return "ERR:Missing required RDB files after extraction (copied=" + count
                            + ", udk=" + udk.exists() + ", off=" + off.exists() + ", oovba=" + oovba.exists() + ")";
                }
                try (FileOutputStream fos = new FileOutputStream(marker)) {
                    fos.write(("extracted=" + count + "\n").getBytes("UTF-8"));
                }
                Log.i(TAG, "Extracted " + count + " files from assets/unpack");
            } else {
                Log.i(TAG, "unpack assets already present, skipping extraction");
            }

            LibreOfficeKit.init(activity);
            ByteBuffer handle = LibreOfficeKit.getLibreOfficeKitHandle();
            if (handle == null) {
                return "ERR:LibreOfficeKit.getLibreOfficeKitHandle() returned null (check nativeLibraryDir=" + nativeLibDir + ")";
            }

            office = new Office(handle);
            initialized = true;
            long elapsed = System.currentTimeMillis() - startMs;
            String msg = "OK:initialized|elapsedMs=" + elapsed + "|extracted=" + filesExtractedLastRun
                    + "|nativeLibs=" + countSoFiles(nativeLibDir);
            Log.i(TAG, msg);
            return msg;
        } catch (Throwable t) {
            Log.e(TAG, "initialize() failed", t);
            return "ERR:" + t.getClass().getSimpleName() + ": " + t.getMessage();
        }
    }

    public static synchronized String convert(String inputPath, String outputPath, String format, String filterOptions) {
        if (!initialized || office == null) {
            return "ERR:LibreOfficeKit is not initialized";
        }
        if (inputPath == null || inputPath.isEmpty()) {
            return "ERR:inputPath is empty";
        }
        if (outputPath == null || outputPath.isEmpty()) {
            return "ERR:outputPath is empty";
        }
        String fmt = (format == null || format.isEmpty()) ? "pdf" : format;
        String opts = (filterOptions == null) ? "" : filterOptions;

        File inFile = new File(inputPath);
        if (!inFile.exists() || inFile.length() == 0) {
            return "ERR:Input file missing or empty: " + inputPath;
        }

        File outFile = new File(outputPath);
        File outParent = outFile.getParentFile();
        if (outParent != null && !outParent.exists() && !outParent.mkdirs()) {
            return "ERR:Failed to create output directory: " + outParent.getAbsolutePath();
        }
        if (outFile.exists() && !outFile.delete()) {
            Log.w(TAG, "Could not delete previous output file: " + outputPath);
        }

        long startMs = System.currentTimeMillis();
        Document document = null;
        try {
            Log.i(TAG, "documentLoad: " + inputPath + " (" + inFile.length() + " bytes)");
            document = office.documentLoad(inputPath);
            if (document == null) {
                String lokErr = safeGetOfficeError();
                return "ERR:documentLoad returned null for " + inFile.getName()
                        + (lokErr.isEmpty() ? "" : " | lokError=" + lokErr);
            }

            int docType = -1;
            try {
                docType = document.getDocumentType();
            } catch (Throwable ignored) {
            }

            Log.i(TAG, "saveAs: " + outputPath + " fmt=" + fmt + " docType=" + docType);
            document.saveAs(outputPath, fmt, opts);

            if (!outFile.exists() || outFile.length() == 0) {
                String lokErr = safeGetOfficeError();
                return "ERR:saveAs produced missing/empty file"
                        + (lokErr.isEmpty() ? "" : " | lokError=" + lokErr);
            }

            boolean validPdf = true;
            if ("pdf".equalsIgnoreCase(fmt)) {
                validPdf = hasPdfHeader(outFile);
                if (!validPdf) {
                    return "ERR:Output file does not start with %PDF- header (" + outFile.length() + " bytes)";
                }
            }

            long elapsed = System.currentTimeMillis() - startMs;
            String ok = "OK:" + outFile.getAbsolutePath() + "|" + outFile.length() + "|" + elapsed + "|" + docType;
            Log.i(TAG, "Conversion succeeded: " + ok);
            return ok;
        } catch (Throwable t) {
            Log.e(TAG, "convert() failed", t);
            String lokErr = safeGetOfficeError();
            return "ERR:" + t.getClass().getSimpleName() + ": " + t.getMessage()
                    + (lokErr.isEmpty() ? "" : " | lokError=" + lokErr);
        } finally {
            if (document != null) {
                try {
                    document.destroy();
                } catch (Throwable t) {
                    Log.w(TAG, "document.destroy() threw", t);
                }
            }
        }
    }

    public static synchronized void shutdown() {
        if (office != null) {
            try {
                office.destroy();
            } catch (Throwable t) {
                Log.w(TAG, "office.destroy() threw", t);
            }
            office = null;
        }
        initialized = false;
    }

    public static String getDiagnostics(Activity activity) {
        ApplicationInfo info = activity.getApplicationInfo();
        String dataDir = info.dataDir;
        String nativeDir = info.nativeLibraryDir;
        File dataLib = new File(dataDir, "lib");
        File udk = new File(dataDir, "program/udkapi.rdb");
        File off = new File(dataDir, "program/offapi.rdb");
        File oovba = new File(dataDir, "program/oovbaapi.rdb");
        File fonts = new File(dataDir, "etc/fonts/fonts.conf");
        return "ABI=" + (Build.SUPPORTED_ABIS.length > 0 ? Build.SUPPORTED_ABIS[0] : "?")
                + " | Android=" + Build.VERSION.RELEASE + " (API " + Build.VERSION.SDK_INT + ")"
                + "\ndataDir=" + dataDir
                + "\nnativeLibDir=" + nativeDir + " (.so count=" + countSoFiles(nativeDir) + ")"
                + "\ndataDir/lib exists=" + dataLib.exists() + " (.so count=" + countSoFiles(dataLib.getAbsolutePath()) + ")"
                + "\nRDBs: udk=" + udk.exists() + " off=" + off.exists() + " oovba=" + oovba.exists() + " fonts=" + fonts.exists()
                + "\ninitialized=" + initialized;
    }

    private static String safeGetOfficeError() {
        try {
            String err = office != null ? office.getError() : "";
            return err == null ? "" : err;
        } catch (Throwable t) {
            return "";
        }
    }

    private static int countSoFiles(String dirPath) {
        if (dirPath == null) return 0;
        File dir = new File(dirPath);
        if (!dir.exists() || !dir.isDirectory()) return 0;
        File[] files = dir.listFiles();
        if (files == null) return 0;
        int n = 0;
        for (File f : files) {
            if (f.getName().endsWith(".so")) n++;
        }
        return n;
    }

    private static boolean hasPdfHeader(File file) {
        if (file.length() < 5) return false;
        try (FileInputStream fis = new FileInputStream(file)) {
            byte[] header = new byte[5];
            int read = fis.read(header);
            return read == 5
                    && header[0] == '%'
                    && header[1] == 'P'
                    && header[2] == 'D'
                    && header[3] == 'F'
                    && header[4] == '-';
        } catch (IOException e) {
            return false;
        }
    }

    private static int copyAssetDir(AssetManager assets, String fromAssetPath, String targetDir) throws IOException {
        String[] entries = assets.list(fromAssetPath);
        if (entries == null || entries.length == 0) {
            return 0;
        }
        int copied = 0;
        for (String name : entries) {
            if (name.startsWith("._") || ".DS_Store".equals(name)) {
                continue;
            }
            String childAssetPath = fromAssetPath + "/" + name;
            String childTargetPath = targetDir + "/" + name;
            String[] subEntries = assets.list(childAssetPath);
            if (subEntries == null || subEntries.length == 0) {
                File parent = new File(targetDir);
                if (!parent.exists() && !parent.mkdirs()) {
                    throw new IOException("Could not create directory: " + targetDir);
                }
                copyAssetFile(assets, childAssetPath, childTargetPath);
                copied++;
            } else {
                copied += copyAssetDir(assets, childAssetPath, childTargetPath);
            }
        }
        return copied;
    }

    private static void copyAssetFile(AssetManager assets, String assetPath, String destPath) throws IOException {
        byte[] buffer = new byte[16384];
        try (InputStream in = assets.open(assetPath);
             OutputStream out = new FileOutputStream(destPath)) {
            int n;
            while ((n = in.read(buffer)) != -1) {
                out.write(buffer, 0, n);
            }
        }
    }
}
