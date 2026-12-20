/*
 * Copyright (C) 2022 Jaden Phil Nebel (Onionware)
 *
 * This file is part of OnionMedia.
 * OnionMedia is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License as published by the Free Software Foundation, version 3.

 * OnionMedia is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with OnionMedia. If not, see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Windows.ApplicationModel.Resources;
using OnionMedia.Core.Services;

namespace OnionMedia.Services
{
    sealed class StringResourceService : IStringResourceService
    {
        private readonly ResourceManager resourceManager;

        public StringResourceService()
        {
            if (PathProvider.HasPackageIdentity)
                resourceManager = new ResourceManager();
            else
                resourceManager = new ResourceManager(Path.Combine(AppContext.BaseDirectory, "OnionMedia.pri"));
        }

        public string GetLocalized(string resourceName, string sectionName = null)
        {
            if (resourceName == null) throw new ArgumentNullException(nameof(resourceName));

            var resourceMap = resourceManager.MainResourceMap;
            if (sectionName != null)
            {
                var normalizedSectionName = sectionName.Trim('/', '\\');
                var sectionMap = resourceMap.TryGetSubtree(normalizedSectionName);
                var sectionCandidate = sectionMap?.TryGetValue(resourceName);
                if (sectionCandidate != null)
                    return sectionCandidate.ValueAsString;

                var sectionMapName = GetSectionMapName(normalizedSectionName);
                if (!String.Equals(sectionMapName, normalizedSectionName, StringComparison.Ordinal))
                {
                    sectionMap = resourceMap.TryGetSubtree(sectionMapName);
                    sectionCandidate = sectionMap?.TryGetValue(resourceName);
                    if (sectionCandidate != null)
                        return sectionCandidate.ValueAsString;
                }
            }

            var candidate = resourceMap.TryGetValue(resourceName);
            if (candidate != null)
                return candidate.ValueAsString;

            var resourcesMap = resourceMap.TryGetSubtree("Resources");
            candidate = resourcesMap?.TryGetValue(resourceName);
            if (candidate != null)
                return candidate.ValueAsString;

            throw new KeyNotFoundException($"Resource '{resourceName}' was not found in section '{sectionName ?? "Resources"}'.");
        }

        private static string GetSectionMapName(string sectionName)
        {
            var separatorIndex = Math.Max(sectionName.LastIndexOf('/'), sectionName.LastIndexOf('\\'));
            return sectionName[(separatorIndex + 1)..];
        }
    }
}
