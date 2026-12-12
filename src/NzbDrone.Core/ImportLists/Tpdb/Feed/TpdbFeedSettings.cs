using FluentValidation;

namespace NzbDrone.Core.ImportLists.Tpdb.Feed
{
    public class TpdbFeedSettingsValidator : TpdbSettingsBaseValidator<TpdbFeedSettings>
    {
    }

    public class TpdbFeedSettings : TpdbSettingsBase<TpdbFeedSettings>
    {
        protected override AbstractValidator<TpdbFeedSettings> Validator => new TpdbFeedSettingsValidator();
    }
}
