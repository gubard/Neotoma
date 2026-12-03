using Neotoma.Contract.Models;
using Nestor.Db.LiteDb.Models;
using Nestor.Db.Models;

[assembly: LiteDb(typeof(FileObjectEntity), nameof(FileObjectEntity.Id), false)]
[assembly: LiteDbSourceEntity(typeof(FileObjectEntity), nameof(FileObjectEntity.Id))]
[assembly: Ado(typeof(FileObjectEntity), nameof(FileObjectEntity.Id), false)]
[assembly: AdoSourceEntity(typeof(FileObjectEntity), nameof(FileObjectEntity.Id))]
