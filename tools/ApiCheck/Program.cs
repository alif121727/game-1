using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;

namespace ApiCheck;

// Reads Assembly-CSharp.dll locally (nothing is uploaded) and reports the real
// v1.2.36 API names so the mod can be adapted to this exact build.
internal static class Program
{
    private static MetadataReader _r = null!;
    private static readonly Dictionary<string, List<TypeDefinitionHandle>> BySimple = new();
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
        Index();

        Console.WriteLine("Assembly : " + Path.GetFileName(path));
        Console.WriteLine("Version  : " + _r.GetAssemblyDefinition().Version);
        Console.WriteLine("Types    : " + BySimple.Count);
        Console.WriteLine();

        Console.WriteLine("-- Types --");
        foreach (string t in new[]
        {
            "PlayerMgr", "BattleData", "UnitProperty", "UnitConfig", "UnitType",
            "Wand", "UIReroll", "SpellConfig", "RelicConfig", "SetConfig",
            "ActivateGirlConfig", "DataMgr", "WorldData", "GameConstManaged",
            "UIPlayerDataMgr", "TakeDamageInfo", "ItemDropType"
        })
            CheckType(t);

        Console.WriteLine();
        Console.WriteLine("-- Methods --");
        CheckMethod("UnitProperty", "FinalTakeDamage");
        CheckMethod("UnitProperty", "InvincibleRegister");
        CheckMethod("UnitProperty", "InvincibleUnregister");
        CheckMethod("PlayerMgr", "ChangeCoin");
        CheckMethod("PlayerMgr", "ChangeKey");
        CheckMethod("PlayerMgr", "ChangeAncientBlood");
        CheckMethod("UIReroll", "GetCostFinal");
        CheckMethod("UIPlayerDataMgr", "UpdateCoin");
        CheckMethod("UIPlayerDataMgr", "UpdateKey");
        CheckMethod("UIPlayerDataMgr", "UpdateAncientBlood");

        Console.WriteLine();
        Console.WriteLine("-- Properties --");
        CheckProperty("UnitProperty", "IsInvincible");
        CheckProperty("PlayerMgr", "Inst");
        CheckProperty("PlayerMgr", "PlayerPpt");
        CheckProperty("PlayerMgr", "BaData");
        CheckProperty("DataMgr", "selectedWorldData");

        Console.WriteLine();
        Console.WriteLine("-- Fields --");
        foreach (string f in new[] { "id", "unitType", "maxHP", "currentHP" })
            CheckField("UnitConfig", f);

        Console.WriteLine();
        Console.WriteLine("-- Search: where do these live? --");
        foreach (string name in new[]
        {
            "coinCount", "keyCount", "ancientBloodCount",
            "CurrentMP", "MaxMP", "WandCoolDown", "WandShootInterval",
            "InitialPools", "poolOfSpellID", "poolOfRelic",
            "isSpellPoolHaveCommon", "setUnlockedSets", "FindSet3",
            "activateGirlActivatedIDs2", "canSetUpgrade", "selectedWorldData"
        })
            Search(name);

        Console.WriteLine();
        Console.WriteLine("-- Members of key types (filtered) --");
        Dump("Wand", "mp|mana|cool|interval|charge|shoot");
        Dump("BattleData", "coin|key|pool|spell|relic|wand|bag|potion|mp|level|stage");
        Dump("WorldData", "set|unlock|girl|blood|gallery|research|talent|npc|story");
        Dump("DataMgr", "world|setting|battle|data");
        Dump("UIReroll", "cost|coin|reroll|spell");

        Console.WriteLine();
        Console.WriteLine(_fails == 0 ? "RESULT: ALL CHECKS PASSED" : $"RESULT: {_fails} CHECK(S) FAILED");
        return _fails == 0 ? 0 : 1;
    }

    private static void Index()
    {
        foreach (TypeDefinitionHandle h in _r.TypeDefinitions)
        {
            TypeDefinition td = _r.GetTypeDefinition(h);
            string name = _r.GetString(td.Name);
            if (!BySimple.TryGetValue(name, out List<TypeDefinitionHandle>? list))
                BySimple[name] = list = new List<TypeDefinitionHandle>();
            list.Add(h);
        }
    }

    private static string TypeName(TypeDefinitionHandle h)
    {
        TypeDefinition td = _r.GetTypeDefinition(h);
        string name = _r.GetString(td.Name);
        TypeDefinitionHandle decl = td.GetDeclaringType();
        if (!decl.IsNil) return TypeName(decl) + "/" + name;
        string ns = _r.GetString(td.Namespace);
        return string.IsNullOrEmpty(ns) ? name : ns + "." + name;
    }

    private static TypeDefinitionHandle? TopLevel(string simple)
    {
        if (!BySimple.TryGetValue(simple, out List<TypeDefinitionHandle>? list)) return null;
        foreach (TypeDefinitionHandle h in list)
            if (_r.GetTypeDefinition(h).GetDeclaringType().IsNil) return h;
        return list[0];
    }

    private static void CheckType(string simple)
    {
        if (BySimple.ContainsKey(simple)) Console.WriteLine("OK   type " + simple);
        else Fail("MISSING type " + simple);
    }

    private static void CheckMethod(string type, string method)
    {
        TypeDefinitionHandle? h = TopLevel(type);
        if (h == null) { Fail("MISSING type " + type + " (needed for " + method + ")"); return; }

        TypeDefinition td = _r.GetTypeDefinition(h.Value);
        List<string> sigs = new();
        foreach (MethodDefinitionHandle mh in td.GetMethods())
        {
            MethodDefinition md = _r.GetMethodDefinition(mh);
            if (_r.GetString(md.Name) == method) sigs.Add(md.GetParameters().Count + " param(s)");
        }

        if (sigs.Count == 0) Fail("MISSING method " + type + "." + method);
        else Console.WriteLine("OK   method " + type + "." + method + "  [" + string.Join(" | ", sigs) + "]");
    }

    private static void CheckProperty(string type, string property)
    {
        TypeDefinitionHandle? h = TopLevel(type);
        if (h == null) { Fail("MISSING type " + type); return; }

        TypeDefinition td = _r.GetTypeDefinition(h.Value);
        foreach (PropertyDefinitionHandle ph in td.GetProperties())
        {
            if (_r.GetString(_r.GetPropertyDefinition(ph).Name) == property)
            {
                Console.WriteLine("OK   property " + type + "." + property);
                return;
            }
        }
        Fail("MISSING property " + type + "." + property);
    }

    private static void CheckField(string type, string field)
    {
        TypeDefinitionHandle? h = TopLevel(type);
        if (h == null) { Fail("MISSING type " + type); return; }

        TypeDefinition td = _r.GetTypeDefinition(h.Value);
        foreach (FieldDefinitionHandle fh in td.GetFields())
        {
            if (_r.GetString(_r.GetFieldDefinition(fh).Name) == field)
            {
                Console.WriteLine("OK   field " + type + "." + field);
                return;
            }
        }
        Fail("MISSING field " + type + "." + field);
    }

    private static void Search(string name)
    {
        List<string> hits = new();
        foreach (TypeDefinitionHandle h in _r.TypeDefinitions)
        {
            TypeDefinition td = _r.GetTypeDefinition(h);
            string t = TypeName(h);
            foreach (FieldDefinitionHandle fh in td.GetFields())
                if (_r.GetString(_r.GetFieldDefinition(fh).Name) == name) hits.Add(t + " [field]");
            foreach (PropertyDefinitionHandle ph in td.GetProperties())
                if (_r.GetString(_r.GetPropertyDefinition(ph).Name) == name) hits.Add(t + " [property]");
            foreach (MethodDefinitionHandle mh in td.GetMethods())
                if (_r.GetString(_r.GetMethodDefinition(mh).Name) == name) hits.Add(t + " [method]");
        }

        Console.WriteLine("  " + name + " -> " +
            (hits.Count == 0 ? "NOT FOUND" : string.Join(" | ", hits.Distinct())));
    }

    private static void Dump(string simple, string pattern)
    {
        TypeDefinitionHandle? h = TopLevel(simple);
        if (h == null) { Console.WriteLine("  " + simple + " -> TYPE NOT FOUND"); return; }

        TypeDefinition td = _r.GetTypeDefinition(h.Value);
        Regex rx = new(pattern, RegexOptions.IgnoreCase);
        List<string> items = new();

        foreach (FieldDefinitionHandle fh in td.GetFields())
        {
            string n = _r.GetString(_r.GetFieldDefinition(fh).Name);
            if (rx.IsMatch(n)) items.Add(n + ":field");
        }
        foreach (PropertyDefinitionHandle ph in td.GetProperties())
        {
            string n = _r.GetString(_r.GetPropertyDefinition(ph).Name);
            if (rx.IsMatch(n)) items.Add(n + ":prop");
        }

        Console.WriteLine("  " + simple + " -> " +
            (items.Count == 0 ? "(no match)" : string.Join(", ", items)));
    }

    private static void Fail(string message)
    {
        _fails++;
        Console.WriteLine("FAIL " + message);
    }
}
