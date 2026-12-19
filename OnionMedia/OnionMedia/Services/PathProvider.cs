/*
 * Copyright (C) 2022 Jaden Phil Nebel (Onionware)
 *
 * This file is part of OnionMedia.
 * OnionMedia is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License as published by the Free Software Foundation, version 3.

 * OnionMedia is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with OnionMedia. If not, see <https://www.gnu.org/licenses/>.
 */

using OnionMedia.Core.Services;
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using Windows.ApplicationModel;
using Windows.Storage;

namespace OnionMedia.Services;

sealed class PathProvider : IPathProvider
{
    private const int AppModelErrorNoPackage = 15700;
    private const int ErrorInsufficientBuffer = 122;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref uint packageFullNameLength, IntPtr packageFullName);

    internal static bool HasPackageIdentity
    {
        get
        {
            uint packageFullNameLength = 0;
            int result = GetCurrentPackageFullName(ref packageFullNameLength, IntPtr.Zero);
            if (result == AppModelErrorNoPackage)
                return false;
            if (result == ErrorInsufficientBuffer || result == 0)
                return true;

            throw new Win32Exception(result);
        }
    }

    internal static string UnpackagedDataPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OnionMedia");

    public string InstallPath => HasPackageIdentity ? Package.Current.InstalledLocation.Path : AppContext.BaseDirectory;
    public string LocalPath => HasPackageIdentity ? ApplicationData.Current.LocalFolder.Path : UnpackagedDataPath;
    public string LocalCache => HasPackageIdentity ? ApplicationData.Current.LocalCacheFolder.Path : Path.Combine(UnpackagedDataPath, "LocalCache");
    public string Tempdir => Path.GetTempPath() + @"\Onionmedia";
    public string ConverterTempdir => Tempdir + @"\Converter";
    public string DownloaderTempdir => Tempdir + @"\Downloader";
    public string ExternalBinariesDir => InstallPath + @"\ExternalBinaries\ffmpeg+yt-dlp\binaries\";
    public string FFmpegPath => ExternalBinariesDir + "ffmpeg.exe";
    public string YtDlPath => ExternalBinariesDir + "yt-dlp.exe";
    public string LicensesDir => InstallPath + @"\licenses\";
}