using Gaia.Helpers;
using Gaia.Services;
using Neotoma.Contract.Models;
using Neotoma.Helpers;
using Nestor.Db.Helpers;
using Zeus.Services;

namespace Neotoma.Services;

public sealed class CheckHashBackgroundService : BackgroundService
{
    public CheckHashBackgroundService(
        DirectoryInfo dbsDirectory,
        GuidDatabaseFactory factory,
        ILogger<CheckHashBackgroundService> logger,
        IHashService<byte[], string> hashService
    )
    {
        _dbsDirectory = dbsDirectory;
        _factory = factory;
        _logger = logger;
        _hashService = hashService;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        try
        {
            if (!_dbsDirectory.Exists)
            {
                return;
            }

            var files = _dbsDirectory.GetFiles("*.litedb");

            foreach (var file in files)
            {
                if (!Guid.TryParse(file.GetFileNameWithoutExtension(), out var id))
                {
                    continue;
                }

                var database = _factory.Create(id);

                await database.ExecuteAsync(
                    async command =>
                    {
                        var documents = await command
                            .ReadFileObjectsAsync(FileObjectsExt.SelectQuery, ct)
                            .ToArrayAsync();

                        if (documents.Length == 0)
                        {
                            return;
                        }

                        foreach (var document in documents)
                        {
                            var hash = _hashService.ComputeHash(document.Data);
                            document.Hash = hash;

                            await command.ExecuteNonQueryAsync(
                                new[] { document }.CreateUpdateFileObjectsQuery(),
                                ct
                            );

                            _logger.AddHashToFile(document.Id, hash, id);
                        }
                    },
                    ct
                );
            }
        }
        catch (Exception e)
        {
            _logger.LogError(e, $"{nameof(CheckHashBackgroundService)} error");
        }
    }

    private readonly DirectoryInfo _dbsDirectory;
    private readonly GuidDatabaseFactory _factory;
    private readonly ILogger<CheckHashBackgroundService> _logger;
    private readonly IHashService<byte[], string> _hashService;
}
