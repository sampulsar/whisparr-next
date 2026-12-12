using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.ImportLists.Exceptions;
using NzbDrone.Core.ImportLists.ImportListMovies;

namespace NzbDrone.Core.ImportLists.Tpdb.Feed
{
    public class TpdbFeedParser : IParseImportListResponse
    {
        public virtual IList<ImportListMovie> ParseResponse(ImportListResponse importListResponse)
        {
            var movies = new List<ImportListMovie>();

            if (!PreProcess(importListResponse) || importListResponse.Content.IsNullOrWhiteSpace())
            {
                return movies;
            }

            var days = ParseDays(importListResponse);

            if (days == null)
            {
                return movies;
            }

            var seen = new HashSet<string>();

            foreach (var day in days)
            {
                var groups = (day.Performers ?? new List<TpdbFeedGroup>())
                    .Concat(day.Sites ?? new List<TpdbFeedGroup>());

                foreach (var scene in groups.SelectMany(g => g.Scenes ?? new List<TpdbFeedScene>()))
                {
                    // A scene can appear under several favourite performers and sites on the same day.
                    if (scene.Id.IsNullOrWhiteSpace() || !seen.Add(scene.Id))
                    {
                        continue;
                    }

                    movies.Add(MapListMovie(scene, day.Date));
                }
            }

            return movies;
        }

        protected ImportListMovie MapListMovie(TpdbFeedScene scene, string fallbackDate)
        {
            var movie = new ImportListMovie
            {
                TpdbId = scene.Id,
                Title = scene.Title
            };

            var date = scene.Date.IsNotNullOrWhiteSpace() ? scene.Date : fallbackDate;

            if (date.IsNotNullOrWhiteSpace() && DateTime.TryParse(date, out var releaseDate))
            {
                movie.Year = releaseDate.Year;
            }

            return movie;
        }

        private static List<TpdbFeedDay> ParseDays(ImportListResponse importListResponse)
        {
            var token = JToken.Parse(importListResponse.Content);

            if (token.Type == JTokenType.Object)
            {
                var statusCode = (int)importListResponse.HttpResponse.StatusCode;
                var message = token.Value<string>("message");

                if (message.IsNullOrWhiteSpace())
                {
                    throw new ImportListException(importListResponse, "ThePornDB returned no feed data [{0}]", statusCode);
                }

                throw new ImportListException(importListResponse, "ThePornDB returned an error [{0}]: {1}", statusCode, message);
            }

            return token.ToObject<List<TpdbFeedDay>>();
        }

        protected virtual bool PreProcess(ImportListResponse listResponse)
        {
            if (listResponse.HttpResponse.StatusCode != System.Net.HttpStatusCode.OK)
            {
                throw new ImportListException(listResponse,
                    "ThePornDB API call resulted in an unexpected StatusCode [{0}]",
                    listResponse.HttpResponse.StatusCode);
            }

            return true;
        }
    }
}
