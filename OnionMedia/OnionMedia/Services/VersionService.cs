/*
 * Copyright (C) 2022 Jaden Phil Nebel (Onionware)
 *
 * This file is part of OnionMedia.
 * OnionMedia is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License as published by the Free Software Foundation, version 3.

 * OnionMedia is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with OnionMedia. If not, see <https://www.gnu.org/licenses/>.
 */

using OnionMedia.Core.Models;
using OnionMedia.Core.Services;
using System;
using System.Reflection;
using Windows.ApplicationModel;

namespace OnionMedia.Services
{
    sealed class VersionService : IVersionService
    {
        public SoftwareVersion GetCurrentVersion()
        {
            if (PathProvider.HasPackageIdentity)
            {
                var packageVersion = Package.Current.Id.Version;
                return new(packageVersion.Major, packageVersion.Minor, packageVersion.Build, packageVersion.Revision);
            }

            var version = Assembly.GetEntryAssembly()?.GetName().Version ?? throw new InvalidOperationException("The app version is not available.");
            return new(
                checked((ushort)version.Major),
                checked((ushort)version.Minor),
                checked((ushort)Math.Max(version.Build, 0)),
                checked((ushort)Math.Max(version.Revision, 0)));
        }
    }
}
