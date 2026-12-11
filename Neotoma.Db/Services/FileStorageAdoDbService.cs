using System.Data.Common;
using System.Runtime.CompilerServices;
using Gaia.Helpers;
using Gaia.Models;
using Microsoft.Extensions.Logging;
using Neotoma.Contract.Helpers;
using Neotoma.Contract.Models;
using Neotoma.Contract.Services;
using Neotoma.Db.Helpers;
using Nestor.Db.Helpers;
using Nestor.Db.Models;
using Nestor.Db.Services;

namespace Neotoma.Db.Services;

public sealed class FileStorageAdoDbService
    : AdoDbService<NeotomaGetRequest, NeotomaPostRequest, NeotomaGetResponse, NeotomaPostResponse>,
        IFileStorageDbService,
        IFileStorageDbCache
{
    public FileStorageAdoDbService(IAdoDatabaseFactory factory, ILoggerFactory logger)
        : base(factory, logger.CreateLogger<FileStorageAdoDbService>()) { }

    public override ConfiguredValueTaskAwaitable<Result<NeotomaGetResponse>> GetAsync(
        NeotomaGetRequest request,
        CancellationToken ct
    )
    {
        return GetCore(request, ct).ConfigureAwait(false);
    }

    public ConfiguredValueTaskAwaitable UpdateAsync(NeotomaPostRequest source, CancellationToken ct)
    {
        return TaskHelper.ConfiguredCompletedTask;
    }

    public ConfiguredValueTaskAwaitable UpdateAsync(NeotomaGetResponse source, CancellationToken ct)
    {
        return TaskHelper.ConfiguredCompletedTask;
    }

    protected override ConfiguredValueTaskAwaitable ExecuteAsync(
        Guid idempotentId,
        NeotomaPostResponse response,
        NeotomaPostRequest request,
        CancellationToken ct
    )
    {
        return ExecuteCore(request, ct).ConfigureAwait(false);
    }

    private async ValueTask ExecuteCore(NeotomaPostRequest request, CancellationToken ct)
    {
        var database = await Factory.CreateAsync(ct);

        await database.ExecuteAsync(
            async command =>
            {
                await CreateAsync(command, request.Creates, ct);
                var deleteIds = new List<Guid>(request.Deletes);

                foreach (var dir in request.DeleteDirs)
                {
                    var ids = await GetIdsByPatternAsync(command, ct, dir + "/")
                        .ConfigureAwait(false);

                    deleteIds.AddRange(ids);
                }

                await command.ExecuteNonQueryAsync(
                    deleteIds.ToArray().CreateDeleteFileObjectsQuery(),
                    ct
                );
            },
            ct
        );
    }

    private async ValueTask<Result<NeotomaGetResponse>> GetCore(
        NeotomaGetRequest request,
        CancellationToken ct
    )
    {
        var database = await Factory.CreateAsync(ct);

        return await database.ExecuteAsync(
            async command =>
            {
                var response = new NeotomaGetResponse();

                if (request.IsGetAll)
                {
                    Logger.StartGetAllFileObjects();

                    var fileObjects = await command
                        .ReadFileObjectsAsync(FileObjectsExt.SelectQuery, ct)
                        .ToArrayAsync();

                    response.All = fileObjects
                        .GroupBy(x => Path.GetDirectoryName(x.Path).ThrowIfNull())
                        .ToDictionary(x => x.Key, x => x.Select(y => y.ToFileObject()).ToArray());

                    Logger.EndGetAllFileObjects((uint)response.All.Count);
                }

                if (request.GetInfo.Length != 0)
                {
                    Logger.StartGetInfo(request.GetInfo);

                    foreach (var dir in request.GetInfo)
                    {
                        var files = await command
                            .ReadFileObjectsAsync(
                                new(
                                    $"{FileObjectsExt.SelectQuery} WHERE Path LIKE @Path",
                                    [new QueryParameter("@Path", dir + "/%")]
                                ),
                                ct
                            )
                            .ToArrayAsync();

                        response.Info[dir] = files.Select(x => x.ToFileObjectInfo()).ToArray();
                    }

                    Logger.EndGetInfo(request.GetInfo);
                }

                if (request.GetData.Length != 0)
                {
                    Logger.StartGetData(request.GetData);
                    var dataDocuments = new List<FileObjectEntity>();

                    foreach (var id in request.GetData)
                    {
                        var document = await command.GetFileObjectsByIdAsync(id, ct);

                        if (document is null)
                        {
                            response.ValidationErrors.Add(
                                new NotFoundValidationError(id.ToString())
                            );

                            continue;
                        }

                        dataDocuments.Add(document);
                    }

                    response.Data = dataDocuments.Select(x => x.ToFileObjectData()).ToArray();
                    Logger.EndGetData(request.GetData);
                }

                return response;
            },
            ct
        );
    }

    private async ValueTask<Guid[]> GetIdsByPatternAsync(
        DbCommand command,
        CancellationToken ct,
        params string[] patterns
    )
    {
        if (patterns.Length == 0)
        {
            return [];
        }

        if (patterns.Length == 1)
        {
            var items = await command
                .ReadFileObjectsAsync(
                    new SqlQuery(
                        $"{FileObjectsExt.SelectIdsQuery} WHERE Path LIKE @Path;",
                        new QueryParameter("@Path", $"{patterns[0]}%")
                    ),
                    ct
                )
                .ToArrayAsync();

            return items.Select(x => x.Id).ToArray();
        }

        var items2 = await command
            .ReadFileObjectsAsync(
                new SqlQuery(
                    $"{FileObjectsExt.SelectIdsQuery} WHERE {patterns.Select(x => $"Path LIKE {x}%").JoinString(" OR ")};",
                    patterns.Select((x, i) => new QueryParameter($"@Path{i}", $"{x}%")).ToArray()
                ),
                ct
            )
            .ToArrayAsync();

        return items2.Select(x => x.Id).ToArray();
    }

    private async ValueTask CreateAsync(
        DbCommand command,
        Dictionary<string, FileObject[]> creates,
        CancellationToken ct
    )
    {
        if (creates.Count == 0)
        {
            return;
        }

        var entities = new FileObjectEntity[creates.Values.Sum(x => x.Length)];
        var index = 0;

        foreach (var create in creates)
        {
            foreach (var file in create.Value)
            {
                entities[index] = file.ToFileObjectEntity(create.Key);
                index++;
            }
        }

        if (entities.Length != 0)
        {
            await command.ExecuteNonQueryAsync(entities.CreateInsertQuery(), ct);
        }
    }
}
