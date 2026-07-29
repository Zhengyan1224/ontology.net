namespace OntologyPlatform.SchemaScanner;

public interface IScannerPlugin
{
    string ProviderName { get; }
    ISchemaScanner CreateScanner();
}
