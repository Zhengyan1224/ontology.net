using MongoDB.Driver;
using MongoDB.Bson;
using OntologyPlatform.Models;

namespace OntologyPlatform.SchemaScanner;

public class MongoSchemaScanner : NoSqlScannerBase
{
    public override string Provider => "mongodb";

    public override async Task<List<TableSchema>> ScanAsync(DataSourceConfig source, CancellationToken ct = default)
    {
        var client = new MongoClient(source.ConnectionString);
        var dbName = MongoUrl.Create(source.ConnectionString).DatabaseName;
        if (string.IsNullOrEmpty(dbName))
            throw new InvalidOperationException("MongoDB connection string must include a database name");

        var db = client.GetDatabase(dbName);
        var collections = await db.ListCollectionNamesAsync(cancellationToken: ct);
        var collectionNames = await collections.ToListAsync(ct);

        var tables = new List<TableSchema>();
        foreach (var collectionName in collectionNames)
        {
            var collection = db.GetCollection<BsonDocument>(collectionName);
            var sampleDocs = await collection.Aggregate()
                .Sample(100)
                .ToListAsync(ct);

            var columns = InferColumns(sampleDocs);
            tables.Add(new TableSchema
            {
                TableName = collectionName,
                Description = "MongoDB collection",
                Columns = columns,
                ForeignKeys = [],
                SourceDataSource = source.Name
            });
        }

        return tables;
    }

    public override async Task<bool> TestConnectionAsync(DataSourceConfig source, CancellationToken ct = default)
    {
        try
        {
            var client = new MongoClient(source.ConnectionString);
            await client.ListDatabaseNamesAsync(cancellationToken: ct);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static List<ColumnSchema> InferColumns(List<BsonDocument> samples)
    {
        if (samples.Count == 0) return [];

        var fieldTypes = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        var fieldSamples = new Dictionary<string, List<BsonValue>>(StringComparer.OrdinalIgnoreCase);

        foreach (var doc in samples)
        {
            FlattenDocument("", doc, fieldTypes, fieldSamples);
        }

        var columns = new List<ColumnSchema>();
        foreach (var kvp in fieldTypes)
        {
            var types = kvp.Value;
            var dataType = types.Count == 1 ? types.First() : "mixed";
            var note = dataType == "mixed"
                ? $"Observed types: {string.Join(", ", types.OrderBy(t => t))}"
                : null;

            columns.Add(new ColumnSchema
            {
                Name = kvp.Key,
                DataType = dataType,
                IsPrimaryKey = kvp.Key == "_id",
                Note = note
            });
        }

        return columns;
    }

    private static void FlattenDocument(string prefix, BsonDocument doc, Dictionary<string, HashSet<string>> fieldTypes, Dictionary<string, List<BsonValue>> fieldSamples)
    {
        foreach (var element in doc)
        {
            var fieldName = string.IsNullOrEmpty(prefix) ? element.Name : $"{prefix}.{element.Name}";
            var value = element.Value;

            if (value.IsBsonDocument)
            {
                FlattenDocument(fieldName, value.AsBsonDocument, fieldTypes, fieldSamples);
            }
            else
            {
                if (!fieldTypes.ContainsKey(fieldName))
                    fieldTypes[fieldName] = new HashSet<string>();
                fieldTypes[fieldName].Add(MapBsonType(value.BsonType));
            }
        }
    }

    private static string MapBsonType(BsonType type) => type switch
    {
        BsonType.String => "string",
        BsonType.Int32 or BsonType.Int64 => "int",
        BsonType.Double or BsonType.Decimal128 => "double",
        BsonType.Boolean => "bool",
        BsonType.DateTime => "datetime",
        BsonType.Array => "json",
        BsonType.Document => "json",
        BsonType.ObjectId => "string",
        BsonType.Null => "null",
        _ => "string"
    };
}
