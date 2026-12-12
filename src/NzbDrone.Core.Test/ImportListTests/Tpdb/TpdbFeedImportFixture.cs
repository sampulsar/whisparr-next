using System;
using System.Collections.Generic;
using System.Linq;
using DryIoc;
using FluentAssertions;
using Moq;
using Newtonsoft.Json;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Tpdb.Feed;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ImportListTests.Tpdb
{
    [TestFixture]
    public class TpdbFeedImportFixture : CoreTest
    {
        private List<(TimeSpan RateLimit, string Authorization, string Accept)> _requests;
        private string _failureBody;

        [SetUp]
        public void Setup()
        {
            _requests = new List<(TimeSpan, string, string)>();
            _failureBody = null;

            Mocker.GetMock<IHttpClient>()
                .Setup(v => v.Execute(It.IsAny<HttpRequest>()))
                .Returns<HttpRequest>(CreateResponse);
        }

        [Test]
        public void should_import_each_feed_scene_once()
        {
            var result = CreateImport().Fetch();

            result.AnyFailure.Should().BeFalse();
            result.Movies.Select(m => m.TpdbId).Should().Equal("scene-a", "scene-b", "scene-c");
            result.Movies.Should().OnlyContain(m => m.Year == 2021);
        }

        [Test]
        public void should_make_a_single_request()
        {
            CreateImport().Fetch();

            _requests.Should().HaveCount(1);
        }

        [TestCase(60, 1000)]
        [TestCase(120, 600)]
        public void should_apply_the_rate_limit(int requestsPerMinute, int expectedMilliseconds)
        {
            CreateImport(requestsPerMinute).Fetch();

            _requests.Should().OnlyContain(r => r.RateLimit == TimeSpan.FromMilliseconds(expectedMilliseconds));
        }

        [Test]
        public void should_send_expected_headers()
        {
            CreateImport().Fetch();

            _requests.Should().OnlyContain(r => r.Authorization == "Bearer api-key" && r.Accept == "application/json");
        }

        [Test]
        public void api_error_should_fail_fetch_with_tpdb_message()
        {
            _failureBody = "{\"message\":\"Unauthenticated.\"}";

            var result = CreateImport().Fetch();

            result.AnyFailure.Should().BeTrue();
            result.Movies.Should().BeEmpty();

            ExceptionVerification.ExpectedWarns(1);
            ExceptionVerification.ExpectedErrors(0);
        }

        [Test]
        public void api_error_should_fail_test_with_tpdb_message()
        {
            _failureBody = "{\"message\":\"Unauthenticated.\"}";

            var result = CreateImport().Test();

            result.IsValid.Should().BeFalse();
            result.Errors.Should().ContainSingle()
                .Which.ErrorMessage.Should().Contain("Unauthenticated.");

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void response_without_data_or_message_should_fail_with_status()
        {
            _failureBody = "{}";

            var result = CreateImport().Test();

            result.Errors.Should().ContainSingle()
                .Which.ErrorMessage.Should().Contain("ThePornDB returned no feed data [200]");

            ExceptionVerification.ExpectedWarns(1);
        }

        private IImportList CreateImport(int rateLimit = 60)
        {
            var import = (IImportList)Mocker.Container.Resolve<TpdbFeedImport>();
            var definition = (ImportListDefinition)import.DefaultDefinitions.Single();
            var settings = (TpdbFeedSettings)definition.Settings;

            settings.ApiKey = "api-key";
            settings.RateLimit = rateLimit;

            import.Definition = definition;

            return import;
        }

        private HttpResponse CreateResponse(HttpRequest request)
        {
            _requests.Add((request.RateLimit, request.Headers.GetSingleValue("Authorization"), request.Headers.GetSingleValue("Accept")));

            if (_failureBody != null)
            {
                return new HttpResponse(request, new HttpHeader(), _failureBody);
            }

            var body = JsonConvert.SerializeObject(new[]
            {
                new
                {
                    date = "2021-05-04",
                    performers = new[]
                    {
                        new
                        {
                            performer = new { id = "performer-1" },
                            scenes = new[]
                            {
                                new { id = "scene-a", title = "Scene A" },
                                new { id = "scene-b", title = "Scene B" }
                            }
                        }
                    },
                    sites = new[]
                    {
                        new
                        {
                            site = new { id = 1 },
                            scenes = new[]
                            {
                                new { id = "scene-b", title = "Scene B" },
                                new { id = "scene-c", title = "Scene C" }
                            }
                        }
                    }
                }
            });

            return new HttpResponse(request, new HttpHeader(), body);
        }
    }
}
