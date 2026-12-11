using Microsoft.Extensions.Logging;

namespace Neotoma.Db.Helpers;

public static partial class NeotomaDbLog
{
    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Start get all file objects"
    )]
    public static partial void StartGetAllFileObjects(this ILogger logger);

    [LoggerMessage(
        EventId = 2,
        Level = LogLevel.Information,
        Message = "End get all file objects {Count}"
    )]
    public static partial void EndGetAllFileObjects(this ILogger logger, uint count);

    [LoggerMessage(
        EventId = 3,
        Level = LogLevel.Information,
        Message = "Start get info for {Dirs}"
    )]
    public static partial void StartGetInfo(this ILogger logger, string[] dirs);

    [LoggerMessage(EventId = 4, Level = LogLevel.Information, Message = "End get info for {Dirs}")]
    public static partial void EndGetInfo(this ILogger logger, string[] dirs);

    [LoggerMessage(EventId = 5, Level = LogLevel.Information, Message = "Start get data for {Ids}")]
    public static partial void StartGetData(this ILogger logger, Guid[] ids);

    [LoggerMessage(EventId = 6, Level = LogLevel.Information, Message = "End get data for {Ids}")]
    public static partial void EndGetData(this ILogger logger, Guid[] ids);
}
