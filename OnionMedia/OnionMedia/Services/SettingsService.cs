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
using System.Text.Json;
using OnionMedia.Core;
using OnionMedia.Core.Services;
using Windows.Storage;

namespace OnionMedia.Services
{
    sealed class SettingsService : ISettingsService
    {
        private readonly object syncRoot = new();
        private readonly Dictionary<string, object> unpackagedSettings = LoadUnpackagedSettings();

        public object? GetSetting(string key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (!PathProvider.HasPackageIdentity)
            {
                lock (syncRoot)
                    return unpackagedSettings.TryGetValue(key, out var value) ? value : null;
            }

            return ApplicationData.Current.LocalSettings.Values[key] ?? null;
        }

        public void SetSetting(string key, object value)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (!PathProvider.HasPackageIdentity)
            {
                lock (syncRoot)
                {
                    unpackagedSettings[key] = value;
                    Directory.CreateDirectory(PathProvider.UnpackagedDataPath);
                    File.WriteAllText(SettingsFilePath, JsonSerializer.Serialize(unpackagedSettings, OnionMediaJsonContext.Default.DictionaryStringObject));
                }

                return;
            }

            ApplicationData.Current.LocalSettings.Values[key] = value;
        }

        private static string SettingsFilePath => Path.Combine(PathProvider.UnpackagedDataPath, "settings.json");

        private static Dictionary<string, object> LoadUnpackagedSettings()
        {
            if (!File.Exists(SettingsFilePath))
                return new Dictionary<string, object>();

            var storedSettings = JsonSerializer.Deserialize(File.ReadAllText(SettingsFilePath), OnionMediaJsonContext.Default.DictionaryStringJsonElement);
            var settings = new Dictionary<string, object>();
            if (storedSettings == null)
                return settings;

            foreach (var setting in storedSettings)
            {
                settings[setting.Key] = setting.Value.ValueKind switch
                {
                    JsonValueKind.String => setting.Value.GetString(),
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    JsonValueKind.Number when setting.Value.TryGetInt32(out var intValue) => intValue,
                    JsonValueKind.Number => setting.Value.GetDouble(),
                    JsonValueKind.Null => throw new JsonException($"Setting '{setting.Key}' cannot be null."),
                    _ => throw new JsonException($"Unsupported setting value for '{setting.Key}'.")
                };
            }

            return settings;
        }
    }
}
