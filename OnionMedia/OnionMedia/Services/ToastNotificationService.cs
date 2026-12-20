/*
 * Copyright (C) 2022 Jaden Phil Nebel (Onionware)
 *
 * This file is part of OnionMedia.
 * OnionMedia is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License as published by the Free Software Foundation, version 3.

 * OnionMedia is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with OnionMedia. If not, see <https://www.gnu.org/licenses/>.
 */

using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;
using OnionMedia.Core.Extensions;
using OnionMedia.Core.Models;
using OnionMedia.Core.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using YoutubeDLSharp.Metadata;

namespace OnionMedia.Services
{
    sealed class ToastNotificationService : IToastNotificationService
    {
        public void SendConversionDoneNotification(MediaItemModel mediafile, string filepath, string thumbnailpath)
        {
            var builder = CreateBuilder("conversionMsgs")
                .AddText("conversionDone".GetLocalized("Resources"))
                .AddText(mediafile.Title)
                .AddText(mediafile.FileTags.Artist);

            AddInlineImage(builder, thumbnailpath);
            builder
                .AddButton(new AppNotificationButton("playFile".GetLocalized("Resources"))
                    .AddArgument("action", "play")
                    .AddArgument("filepath", filepath))
                .AddButton(CreateOpenFolderButton(
                    "openFolder".GetLocalized("Resources"),
                    Path.GetDirectoryName(filepath) ?? string.Empty,
                    new[] { Path.GetFileName(filepath) }))
                .AddArgument("filenames", Path.GetFileName(filepath));

            Show(builder);
        }

        public void SendConversionsDoneNotification(uint amount)
        {
            var builder = CreateBuilder("conversionMsgs")
                .AddText("conversionDone".GetLocalized("Resources"))
                .AddText("filesConverted".GetLocalized("Resources").Replace("{0}", amount.ToString()));

            Show(builder);
        }

        public void SendDownloadDoneNotification(VideoData video, string path)
        {
            var builder = CreateBuilder("downloadMsgs")
                .AddText("downloadFinished".GetLocalized())
                .AddText(video.Title);

            if (!string.IsNullOrWhiteSpace(video.Uploader))
                builder.SetAttributionText(video.Uploader);
            AddInlineImage(builder, video.Thumbnail);
            builder
                .AddButton(new AppNotificationButton("playFile".GetLocalized())
                    .AddArgument("action", "play")
                    .AddArgument("filepath", path))
                .AddButton(CreateOpenFolderButton(
                    "openFolder".GetLocalized(),
                    Path.GetDirectoryName(path) ?? string.Empty,
                    new[] { Path.GetFileName(path) }))
                .AddArgument("filenames", Path.GetFileName(path));

            Show(builder);
        }

        public void SendDownloadsDoneNotification(string folderpath, uint amount, IEnumerable<string> filenames = null)
        {
            var builder = CreateBuilder("downloadMsgs")
                .AddText("downloadFinished".GetLocalized())
                .AddText($"{amount} {"videosDownloaded".GetLocalized()}");

            var fileNames = filenames?.Where(name => !string.IsNullOrWhiteSpace(name)).ToArray() ?? Array.Empty<string>();
            if (fileNames.Length > 0)
            {
                var targetFolder = Directory.Exists(folderpath)
                    ? folderpath
                    : Path.GetDirectoryName(folderpath);
                if (!string.IsNullOrEmpty(targetFolder))
                    builder.AddButton(CreateOpenFolderButton("openFolder".GetLocalized(), targetFolder, fileNames));
            }

            Show(builder);
        }

        private static AppNotificationBuilder CreateBuilder(string group)
            => new AppNotificationBuilder().SetGroup(group).SetTag("0");

        private static AppNotificationButton CreateOpenFolderButton(string label, string folderPath, IEnumerable<string> filenames)
            => new AppNotificationButton(label)
                .AddArgument("action", "open path")
                .AddArgument("folderpath", folderPath)
                .AddArgument("filenames", string.Join('\n', filenames));

        private static void AddInlineImage(AppNotificationBuilder builder, string imagePath)
        {
            if (Uri.TryCreate(imagePath, UriKind.Absolute, out var imageUri) &&
                imageUri.Scheme is "http" or "https" or "ms-appx" or "ms-appdata")
            {
                var xmlSafeUri = new Uri(imageUri.OriginalString.Replace("&", "&amp;"));
                builder.SetInlineImage(xmlSafeUri);
            }
        }

        private static void Show(AppNotificationBuilder builder)
        {
            try
            {
                AppNotificationManager.Default.Show(builder.BuildNotification());
            }
            catch (Exception ex)
            {
                Trace.TraceError($"Failed to show app notification: {ex}");
            }
        }
    }
}
