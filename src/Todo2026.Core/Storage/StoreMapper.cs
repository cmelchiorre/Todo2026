using System.Globalization;
using LiteDB;
using Todo2026.Core.Domain;

namespace Todo2026.Core.Storage;

public static class StoreMapper
{
    // A new mapper per store (never BsonMapper.Global): strings are stored exactly as written (DC-06).
    public static BsonMapper Create()
    {
        var mapper = new BsonMapper
        {
            TrimWhitespace = false,
            EmptyStringToNull = false,
            SerializeNullValues = false,
            EnumAsInteger = false,
        };

        mapper.RegisterType<DateOnly>(
            value => new BsonValue(value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            value => DateOnly.ParseExact(value.AsString, "yyyy-MM-dd", CultureInfo.InvariantCulture));

        mapper.Entity<Item>().Id(x => x.Id, autoId: false);
        mapper.Entity<Tag>().Id(x => x.Id, autoId: false);
        mapper.Entity<BacklogOrder>().Id(x => x.Id, autoId: false);

        return mapper;
    }
}
