using NLog;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.ImportLists.Tpdb.Feed
{
    public class TpdbFeedImport : TpdbImportBase<TpdbFeedSettings>
    {
        private const string ApiBaseUrl = "https://api.theporndb.net/";

        private readonly IHttpRequestBuilderFactory _requestBuilder;

        public TpdbFeedImport(IHttpClient httpClient,
                              IImportListStatusService importListStatusService,
                              IConfigService configService,
                              IParsingService parsingService,
                              Logger logger)
            : base(httpClient, importListStatusService, configService, parsingService, logger)
        {
            _requestBuilder = new HttpRequestBuilder(ApiBaseUrl).CreateFactory();
        }

        public override string Name => "ThePornDB Feed";

        public override IImportListRequestGenerator GetRequestGenerator()
        {
            return new TpdbFeedRequestGenerator(RateLimit)
            {
                RequestBuilder = _requestBuilder,
                Settings = Settings,
                Logger = _logger
            };
        }

        public override IParseImportListResponse GetParser()
        {
            return new TpdbFeedParser();
        }
    }
}
