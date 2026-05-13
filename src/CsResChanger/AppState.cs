using BetterResChanger.Core;
using BetterResChanger.Core.Models;

namespace BetterResChanger;

/// <summary>Mutable in-memory config with persistence.</summary>
public sealed class AppState
{
    private readonly ConfigRepository _repository;

    public AppState(ConfigRepository repository, AppConfig config)
    {
        _repository = repository;
        Config = config;
    }

    public AppConfig Config { get; }

    public void Save() => _repository.Save(Config);
}
