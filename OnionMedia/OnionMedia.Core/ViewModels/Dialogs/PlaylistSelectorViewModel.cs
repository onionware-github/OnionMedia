/*
 * Copyright (C) 2022 Jaden Phil Nebel (Onionware)
 *
 * This file is part of OnionMedia.
 * OnionMedia is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License as published by the Free Software Foundation, version 3.

 * OnionMedia is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with OnionMedia. If not, see <https://www.gnu.org/licenses/>.
 */

using CommunityToolkit.Mvvm.ComponentModel;
using OnionMedia.Core.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using YoutubeExplode.Common;
using YoutubeExplode.Videos;

namespace OnionMedia.Core.ViewModels.Dialogs
{
    public class PlaylistSelectorViewModel : ObservableObject
    {
        public PlaylistSelectorViewModel(IEnumerable<IVideo> videos)
        {
            if (videos == null)
                throw new ArgumentNullException(nameof(videos));
            if (!videos.Any(v => v != null))
                throw new ArgumentException("Parameter videos does not contain valid videos.", nameof(videos));

            Videos = new List<SelectableVideo>();
            foreach (var video in videos.Where(v => v != null))
            {
                Videos.Add(new SelectableVideo(video));
                Videos[^1].PropertyChanged += (o, e) => UpdateSelectedVideos();
            }
        }

        public IList<SelectableVideo> Videos { get; }

        public bool AnySelectedVideos => Videos.Any(v => v.IsSelected);
        public int AmountOfSelectedVideos => Videos.Count(v => v.IsSelected);

        public bool? SelectionState
        {
            get => selectionState;
            set
            {
                SetProperty(ref selectionState, value);
                if (value != null)
                {
                    Videos.ForEach(v => v.IsSelected = (bool)value);
                    return;
                }
            }
        }
        private bool? selectionState = true;

        private bool? GetSelectionState()
        {
            if (Videos.All(v => v.IsSelected))
                return true;

            if (Videos.Any(v => v.IsSelected))
                return null;
            return false;
        }

        private void UpdateSelectedVideos()
        {
            SelectionState = GetSelectionState();
            OnPropertyChanged(nameof(AnySelectedVideos));
            OnPropertyChanged(nameof(AmountOfSelectedVideos));
        }
    }

    public partial class SelectableVideo : ObservableObject, IVideo
    {
        public SelectableVideo() { }

        // Parses one line of 'yt-dlp --flat-playlist --dump-json'.
        public static SelectableVideo FromYtDlpJson(string json)
        {
            var entry = JsonSerializer.Deserialize(json, OnionMediaJsonContext.Default.FlatPlaylistEntry);
            if (entry == null)
                return null;

            return new SelectableVideo
            {
                Url = entry.Url,
                Title = entry.Title,
                Uploader = entry.Uploader,
                DurationAsFloatingNumber = entry.Duration,
                Thumbnails = entry.Thumbnails?
                    .Where(t => t?.Url != null)
                    .Select(t => new Thumbnail(t.Url, new Resolution(t.Width ?? 0, t.Height ?? 0)))
                    .ToList()
            };
        }

        public SelectableVideo(IVideo video)
        {
            if (video == null)
                throw new ArgumentNullException(nameof(video));

            Id = video.Id;
            Url = video.Url;
            Title = video.Title;
            Author = video.Author;
            Duration = video.Duration;
            Thumbnails = video.Thumbnails;

            if (Author?.Title != null)
                Uploader = Author.Title;
        }

        public VideoId Id { get; }

        public string Url { get; set; }

        public string Title { get; set; }

        public string Uploader { get; set; }

        public Author Author { get; }

        public double? DurationAsFloatingNumber { get; set; }

        public TimeSpan? Duration { get; }

        public Thumbnail Thumbnail => Thumbnails?.GetWithHighestResolution();

        public IReadOnlyList<Thumbnail> Thumbnails { get; set; }

        [ObservableProperty]
        private bool isSelected = true;
    }

    public sealed class FlatPlaylistEntry
    {
        [JsonPropertyName("url")] public string Url { get; set; }
        [JsonPropertyName("title")] public string Title { get; set; }
        [JsonPropertyName("uploader")] public string Uploader { get; set; }
        [JsonPropertyName("duration")] public double? Duration { get; set; }
        [JsonPropertyName("thumbnails")] public List<FlatThumbnail> Thumbnails { get; set; }
    }

    public sealed class FlatThumbnail
    {
        [JsonPropertyName("url")] public string Url { get; set; }
        [JsonPropertyName("width")] public int? Width { get; set; }
        [JsonPropertyName("height")] public int? Height { get; set; }
    }
}
