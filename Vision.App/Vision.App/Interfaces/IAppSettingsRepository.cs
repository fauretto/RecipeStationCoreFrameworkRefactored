using Vision.App.Models;

namespace Vision.App.Interfaces;

public interface IAppSettingsRepository
{
    AppSettings Load();
}
