using Newtonsoft.Json.Linq;
using UAssetAPI;
using UAssetAPI.UnrealTypes;
using System.Security.Cryptography;

public static class MenuPatch
{
    const string action = "CestusJump";
    public const string UI = "UI/Menus/OptionsMenu/OptionLists/Bindings_OptionsList";
    public const string Controls = "Blueprints/InputSystem/DefaultBindings_DA";

    public static void Generate(string source, string output)
    {
        Build(UI, "C5EDBA4669C34660774344281560866955EF65F5610FAECBB7BFDDD5575881B0",
            "B6FAE975C9BA571241C0E1B1C066745C09084CC558E42D449E7856E4E9CFCE3C", AddRow);
        Build(Controls, "6F5FA7E28267343552F1485B31A84D8B113C74C0D480FE41586776BBAAB7A2F5",
            "CFE81A25B94B508DF976F229BC73CD893D95F5F402D194FB21DF3A864E4C4CAB", AddAction);

        void Build(string relative, string headerHash, string dataHash, Action<JObject> edit)
        {
            var file = "QueensDomain/Content/" + relative + ".uasset";
            var src = Path.Combine(source, file);
            var dst = Path.Combine(output, file);
            static string Hash(string f) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f)));
            if (Hash(src) != headerHash || Hash(Path.ChangeExtension(src, ".uexp")) != dataHash)
                throw new InvalidDataException("Unsupported game asset: " + relative);
            if (File.Exists(dst) || File.Exists(Path.ChangeExtension(dst, ".uexp"))) throw new IOException("Use a fresh output root");
            var original = new UAsset(src, EngineVersion.VER_UE4_27);
            if (!original.VerifyBinaryEquality()) throw new InvalidDataException(src);
            var doc = JObject.Parse(original.SerializeJson());
            edit(doc);
            var names = (JArray)doc["NameMap"]!;
            names.Add(action);
            doc["Generations"]![0]!["ExportCount"] = doc["Exports"]!.Count();
            doc["Generations"]![0]!["NameCount"] = names.Count;
            doc["NamesReferencedFromExportDataCount"] = names.Count;
            Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
            UAsset.DeserializeJson(doc.ToString()).Write(dst);
            var check = new UAsset(dst, EngineVersion.VER_UE4_27);
            if (!check.VerifyBinaryEquality()) throw new InvalidDataException(dst);
            Console.WriteLine("Verified " + relative);
        }

    }

    static JToken Field(JToken obj, string name) => obj["Data"]!.Single(v => (string?)v["Name"] == name);
    static void AddRow(JObject doc)
    {
        var exports = (JArray)doc["Exports"]!;
        var row = exports.Single(x => (string?)x["ObjectName"] == "Jump").DeepClone();
        var oldSlot = (int)Field(row, "Slot")["Value"]!;
        var slot = exports[oldSlot - 1].DeepClone();
        var list = exports[(int)Field(slot, "Parent")["Value"]! - 1];
        var slots = (JArray)Field(list, "Slots")["Value"]!;
        var prior = slots.Single(x => (int)x["Value"]! == oldSlot);
        int rowIndex = exports.Count + 1, slotIndex = exports.Count + 2;
        row["ObjectName"] = action;
        Field(row, "ActionName")["Value"] = action;
        Field(row, "Slot")["Value"] = slotIndex;
        var label = Field(row, "Name");
        label["HistoryType"] = "None";
        label["Flags"] = 2;
        label["TableId"] = null;
        label["Value"] = null;
        label["CultureInvariantString"] = "Cestus Jump";
        slot["ObjectName"] = "CestusJumpSlot";
        ((JArray)doc["NameMap"]!).Add("CestusJumpSlot");
        Field(slot, "Content")["Value"] = rowIndex;
        // Preserve UE4 event-driven load order, including the widget/slot cycle.
        const string deps = "CreateBeforeSerializationDependencies";
        row[deps] = new JArray(slotIndex);
        slot[deps] = new JArray(rowIndex);
        ((JArray)list[deps]!).Add(slotIndex);
        var link = prior.DeepClone();
        link["Value"] = slotIndex;
        slots.Insert(slots.IndexOf(prior) + 1, link);
        for (int i = 0; i < slots.Count; ++i) slots[i]["Name"] = i.ToString();
        exports.Add(row);
        exports.Add(slot);
        ((JArray)doc["DependsMap"]!).Add(new JArray());
        ((JArray)doc["DependsMap"]!).Add(new JArray());
    }

    static void AddAction(JObject doc)
    {
        var map = (JArray)Field(doc["Exports"]![0]!, "ActionBindings")["Value"]!;
        JToken Entry(string key) => map.Single(pair => (string?)pair[0]!["Value"] == key);
        static JToken Key(JToken entry, int device, int index) =>
            entry[1]!["Value"]![device]!["Value"]![index]!["Value"]![0]!;
        var jump = Entry("Jump").DeepClone();
        jump[0]!["Value"] = action;
        Key(jump, 0, 0)["Value"] = "None";
        Key(jump, 1, 0)["Value"] = "None";
        map.Add(jump);
    }
}
