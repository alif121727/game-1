using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace ApiCheck;

// Reads Assembly-CSharp.dll locally (nothing is uploaded) and checks that every
// type/member the mod menu patches still exists in this game build.
internal static class Program
{
    private static MetadataReader _r = null!;
    private static readonly Dictionary<string, TypeDefinitionHandle> Types = new();
    private static int _fails;

    private static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.WriteLine("Usage: ApiCheck <path to Magicraft_Data\\Managed\\Assembly-CSharp.dll>");
            return 2;
        }

        string path = args[0];
        if (!File.Exists(path))
        {
            Console.WriteLine("File not found: " + path);
            return 2;
        }

        using FileStream fs = File.OpenRead(path);
        using PEReader pe = new(fs);
        if (!pe.HasMetadata)
        {
            Console.WriteLine("Not a managed assembly: " + path);
            return 2;
        }

        _r = pe.GetMetadataReader();
        IndexTypes();

        Console.WriteLine("Assembly : " + Path.GetFileName(path));
        Console.WriteLine("Version  : " + _r.GetAssemblyDefinition().Version);
        Console.WriteLine("Types    : " + Types.Count);
        Console.WriteLine();

        Console.WriteLine("-- Types --");
        foreach (string t in new[]
        {
            "PlayerMgr", "BattleData", "UnitProperty", "UnitConfig", "UnitType",
            "Wand", "UIReroll", "SpellConfig", "RelicConfig", "SetConfig",
            "ActivateGirlConfig", "DataMgr", "WorldData", "GameConstManaged",
            "UIPlayerDataMgr", "TakeDamageInfo", "ItemDropType"
        })
        {
            CheckType(t);
        }

        Console.WriteLine();
        Console.WriteLine("-- Methods --");
        CheckMethod("UnitProperty", "FinalTakeDamage");
        CheckMethod("UnitProperty", "InvincibleRegister");
        CheckMethod("UnitProperty", "InvincibleUnregister");
        CheckMethod("PlayerMgr", "ChangeCoin");
        CheckMethod("PlayerMgr", "ChangeKey");
        CheckMethod("PlayerMgr", "ChangeAncientBlood");
        CheckMethod("Wand", "get_CurrentMP");
        CheckMethod("Wand", "get_MaxMP");
        CheckMethod("Wand", "get_WandCoolDown");
        CheckMethod("Wand", "get_WandShootInterval");
        CheckMethod("UIReroll", "GetCostFinal");
        CheckMethod("BattleData", "InitialPools");
        CheckMethod("UIPlayerDataMgr", "UpdateCoin");
        CheckMethod("UIPlayerDataMgr", "UpdateKey");
        CheckMethod("UIPlayerDataMgr", "UpdateAncientBlood");

        Console.WriteLine();
        Console.WriteLine("-- Properties --");
        CheckProperty("UnitProperty", "IsInvincible");
        CheckProperty("PlayerMgr", "Inst");
        CheckProperty("PlayerMgr", "PlayerPpt");
        CheckProperty("PlayerMgr", "BaData");
        CheckProperty("Wand", "CurrentMP");
        CheckProperty("Wand", "MaxMP");
        CheckProperty("Wand", "WandCoolDown");
        CheckProperty("Wand", "WandShootInterval");

        Console.WriteLine();
        Console.WriteLine("-- Fields --");
        foreach (string f in new[] { "id", "unitType", "maxHP", "currentHP" })
            CheckField("UnitConfig", f);

        foreach (string f in new[]
        {
            "coinCount", "keyCount", "poolOfSpellID", "poolOfRelic",
            "isSpellPoolHaveCommon", "isSpellPoolHaveRare",
            "isSpellPoolHaveEpic", "isSpellPoolHaveSpecial"
        })
            CheckField("BattleData", f);

        foreach (string f in new[]
        {
            "setUnlockedSets", "FindSet3", "FindSet4", "FindSet5", "FindSet6",
            "FindSet7", "FindSet8", "FindSet9", "FindSet10", "FindSet12",
            "canSetUpgrade", "activateGirlActivatedIDs2", "ancientBloodCount"
        })
            CheckField("WorldData", f);

        foreach (string f in new[] { "list", "id", "dropType" })
            CheckField("SpellConfig", f);
        foreach (string f in new[] { "list", "id", "maxCount" })
            CheckField("RelicConfig", f);
        foreach (string f in new[] { "list", "id" })
        {
            CheckField("SetConfig", f);
            CheckField("ActivateGirlConfig", f);
        }

        CheckField("GameConstManaged", "SpecialRelicList");
        CheckField("DataMgr", "selectedWorldData");

        Console.WriteLine();
        Console.WriteLine("-- Enum values --");
        CheckField("UnitType", "Player");
        CheckField("ItemDropType", "None");

        Console.WriteLine();
        if (_fails == 0)
        {
            Console.WriteLine("RESULT: ALL CHECKS PASSED");
            return 0;
        }

        Console.WriteLine($"RESULT: {_fails} CHECK(S) FAILED");
        return 1;
    }

    private static void IndexTypes()
    {
        foreach (TypeDefinitionHandle h in _r.TypeDefinitions)
        {
            TypeDefinition td = _r.GetTypeDefinition(h);
            string ns = _r.GetString(td.Namespace);
            string name = _r.GetString(td.Name);
            string full = string.IsNullOrEmpty(ns) ? name : ns + "." + name;
            Types[full] = h;
        }
    }

    private static void CheckType(string full)
    {
        if (Types.ContainsKey(full)) Console.WriteLine("OK   type " + full);
        else Fail("MISSING type " + full);
    }

    private static void CheckMethod(string type, string method)
    {
        if (!Types.TryGetValue(type, out TypeDefinitionHandle h))
        {
            Fail("MISSING type " + type + " (needed for " + method + ")");
            return;
        }

        TypeDefinition td = _r.GetTypeDefinition(h);
        List<string> sigs = new();
        foreach (MethodDefinitionHandle mh in td.GetMethods())
        {
            MethodDefinition md = _r.GetMethodDefinition(mh);
            if (_r.GetString(md.Name) == method)
                sigs.Add(md.GetParameters().Count + " param(s)");
        }

        if (sigs.Count == 0) Fail("MISSING method " + type + "." + method);
        else Console.WriteLine("OK   method " + type + "." + method + "  [" + string.Join(" | ", sigs) + "]");
    }

    private static void CheckProperty(string type, string property)
    {
        if (!Types.TryGetValue(type, out TypeDefinitionHandle h))
        {
            Fail("MISSING type " + type + " (needed for property " + property + ")");
            return;
        }

        TypeDefinition td = _r.GetTypeDefinition(h);
        foreach (PropertyDefinitionHandle ph in td.GetProperties())
        {
            PropertyDefinition pd = _r.GetPropertyDefinition(ph);
            if (_r.GetString(pd.Name) == property)
            {
                Console.WriteLine("OK   property " + type + "." + property);
                return;
            }
        }

        Fail("MISSING property " + type + "." + property);
    }

    private static void CheckField(string type, string field)
    {
        if (!Types.TryGetValue(type, out TypeDefinitionHandle h))
        {
            Fail("MISSING type " + type + " (needed for field " + field + ")");
            return;
        }

        TypeDefinition td = _r.GetTypeDefinition(h);
        foreach (FieldDefinitionHandle fh in td.GetFields())
        {
            FieldDefinition fd = _r.GetFieldDefinition(fh);
            if (_r.GetString(fd.Name) == field)
            {
                Console.WriteLine("OK   field " + type + "." + field);
                return;
            }
        }

        Fail("MISSING field " + type + "." + field);
    }

    private static void Fail(string message)
    {
        _fails++;
        Console.WriteLine("FAIL " + message);
    }
}
