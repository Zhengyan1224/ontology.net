using OntologyPlatform.SchemaScanner;

namespace OracleScannerPlugin;

public class OracleScannerPlugin : IScannerPlugin
{
    public string ProviderName => "oracle";

    public ISchemaScanner CreateScanner() => new OracleSchemaScanner();
}
