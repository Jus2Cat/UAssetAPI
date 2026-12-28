using Newtonsoft.Json;
using UAssetAPI.CustomVersions;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI.UnrealTypes;

namespace UAssetAPI.ExportTypes
{
    /// <summary>ECurveTableMode: which curve every row of a curve table is.</summary>
    public enum ECurveTableMode : byte
    {
        Empty,
        SimpleCurves,
        RichCurves
    }

    /// <summary>
    /// Export for a curve table: a curve per row (UCurveTable::Serialize, CurveTable.cpp). The rows are kept as those of a data
    /// table are, each a FSimpleCurve or a FRichCurve under the row's name.
    /// </summary>
    public class CurveTableExport : NormalExport
    {
        [JsonProperty]
        public ECurveTableMode CurveTableMode;

        [JsonProperty]
        public UDataTable Table;

        public CurveTableExport(Export super) : base(super) { }

        public CurveTableExport() { }

        private static bool StoresMode(UAsset asset) => asset.GetCustomVersion<FFortniteMainBranchObjectVersion>() >= FFortniteMainBranchObjectVersion.ShrinkCurveTableSize;

        private FName RowType(UAsset asset) => FName.DefineDummy(asset, CurveTableMode == ECurveTableMode.SimpleCurves ? "SimpleCurve" : "RichCurve");

        public override void Read(AssetBinaryReader reader, int nextStarting)
        {
            base.Read(reader, nextStarting);

            Table = new UDataTable();
            int numRows = reader.ReadInt32();
            // before ShrinkCurveTableSize every curve was a rich one and the mode was not written
            CurveTableMode = StoresMode(reader.Asset) ? (ECurveTableMode)reader.ReadByte() : ECurveTableMode.RichCurves;
            FName parent = reader.Asset.GetParentClassExportName(out FName parentModulePath);
            for (int i = 0; i < numRows; i++)
            {
                var row = new StructPropertyData(reader.ReadFName(), RowType(reader.Asset));
                row.Ancestry.Initialize(null, parent, parentModulePath);
                row.Read(reader, false, 1);
                Table.Data.Add(row);
            }
        }

        public override void Write(AssetBinaryWriter writer)
        {
            base.Write(writer);

            writer.Write(Table.Data.Count);
            if (StoresMode(writer.Asset)) writer.Write((byte)CurveTableMode);
            foreach (StructPropertyData row in Table.Data)
            {
                row.StructType = RowType(writer.Asset);
                writer.Write(row.Name);
                row.Write(writer, false);
            }
        }
    }
}
