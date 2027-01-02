using Newtonsoft.Json;
using System.Linq;
using UAssetAPI.CustomVersions;
using UAssetAPI.JSON;
using UAssetAPI.UnrealTypes;
using UAssetAPI.ExportTypes;

namespace UAssetAPI.ExportTypes
{
    /// <summary>
    /// A string table. Holds Key->SourceString pairs of text.
    /// </summary>
    public class FStringTable : TMap<FString, FString>
    {
        [JsonProperty]
        public FString TableNamespace;

        public FStringTable(FString tableNamespace) : base()
        {
            TableNamespace = tableNamespace;
        }

        public FStringTable() : base()
        {

        }
    }

    /// <summary>
    /// Export data for a string table. See <see cref="FStringTable"/>.
    /// </summary>
    public class StringTableExport : NormalExport
    {
        [JsonProperty]
        public FStringTable Table;

        /// <summary>
        /// Translator notes by key, the entries that have one (UE 5.8+, FFortniteMainBranchObjectVersion.AddDevNotesToFText): a third
        /// string of every entry, after its key and source string. Null in a package that does not store them.
        /// </summary>
        [JsonProperty]
        [JsonConverter(typeof(TMapJsonConverter<FString, FString>))]
        public TMap<FString, FString> DevNotes;

        // FStringTable::Serialize (StringTableCore.cpp)
        private static bool StoresDevNotes(UAsset asset) => asset.GetCustomVersion<FFortniteMainBranchObjectVersion>() >= FFortniteMainBranchObjectVersion.AddDevNotesToFText && !asset.IsFilterEditorOnly;

        public StringTableExport(Export super) : base(super)
        {

        }

        public StringTableExport(FStringTable data, UAsset asset, byte[] extras) : base(asset, extras)
        {
            Table = data;
        }

        public StringTableExport()
        {

        }

        public override void Read(AssetBinaryReader reader, int nextStarting)
        {
            base.Read(reader, nextStarting);

            Table = new FStringTable(reader.ReadFString());

            bool storesDevNotes = StoresDevNotes(reader.Asset);
            DevNotes = storesDevNotes ? new TMap<FString, FString>() : null;
            int numEntries = reader.ReadInt32();
            for (int i = 0; i < numEntries; i++)
            {
                FString key = reader.ReadFString();
                Table.Add(key, reader.ReadFString());
                if (!storesDevNotes) continue;
                FString notes = reader.ReadFString();
                if (!string.IsNullOrEmpty(notes?.Value)) DevNotes.Add(key, notes);
            }
        }

        public override void Write(AssetBinaryWriter writer)
        {
            base.Write(writer);

            writer.Write(Table.TableNamespace);
            writer.Write(Table.Count);
            for (int i = 0; i < Table.Count; i++)
            {
                FString key = Table.Keys.ElementAt(i);
                writer.Write(key);
                writer.Write(Table[i]);
                if (StoresDevNotes(writer.Asset)) writer.Write(DevNotes != null && DevNotes.TryGetValue(key, out FString notes) ? notes : null);
            }
        }
    }
}
