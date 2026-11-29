using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace MagicraftModMenu
{
    [BepInPlugin("alif.magicraft.modmenu", "Magicraft Mod Menu", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static Plugin Instance;
        internal static BepInEx.Logging.ManualLogSource Log;

        // ---- feature toggles (static so they survive scene loads) ----
        public static bool GodMode;
        public static bool InfiniteResources;
        public static bool InfiniteMana;
        public static bool NoCooldown;
        public static bool UnlimitedReroll;
        public static bool UnlockSpellsRelics;
        public static bool UnlockCharacters;

        private const int CheatCoins = 999999;
        private const int CheatKeys = 999;
        private const int CheatBlood = 999999;

        private bool _show = true;
        private Rect _win = new Rect(24f, 24f, 410f, 480f);
        private GUIStyle _winStyle, _togStyle, _lblStyle, _btnStyle;
        private float _lastToggle;

        private int _godRegs;
        private UnitProperty _godPpt;
        private object _lastWorld;

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            PatchAll(new Harmony("alif.magicraft.modmenu"));
            Log.LogInfo("Magicraft Mod Menu v1.0.0 loaded. Press F1 to toggle the menu.");
        }

        private void Update()
        {
            try
            {
                if (Input.GetKeyDown(KeyCode.F1)) TryToggle();
            }
            catch
            {
                // Project may run Input System only; OnGUI event path handles it.
            }

            if (GodMode) MaintainGodMode();
            if (InfiniteResources) MaintainResources();
            if (UnlockCharacters) MaintainCharacters();
        }

        // ------------------------------------------------------------------
        // Harmony setup (manual + defensive: missing targets only warn)
        // ------------------------------------------------------------------

        private static void PatchAll(Harmony h)
        {
            Patch(h, typeof(UnitProperty), "FinalTakeDamage", prefix: nameof(GodModePrefix));
            Patch(h, typeof(PlayerMgr), "ChangeCoin", prefix: nameof(NoSpendPrefix));
            Patch(h, typeof(PlayerMgr), "ChangeKey", prefix: nameof(NoSpendPrefix));
            Patch(h, typeof(PlayerMgr), "ChangeAncientBlood", prefix: nameof(NoSpendPrefix));
            PatchGetter(h, typeof(Wand), "CurrentMP", nameof(InfiniteManaGetter));
            PatchGetter(h, typeof(Wand), "WandCoolDown", nameof(NoCooldownGetter));
            PatchGetter(h, typeof(Wand), "WandShootInterval", nameof(NoCooldownGetter));
            Patch(h, typeof(UIReroll), "GetCostFinal", prefix: nameof(FreeRerollPrefix));
            Patch(h, typeof(BattleData), "InitialPools", postfix: nameof(InitialPoolsPostfix));
        }

        private static void PatchGetter(Harmony h, Type type, string property, string prefix)
        {
            Patch(h, type, "get_" + property, prefix: prefix);
        }

        private static void Patch(Harmony h, Type type, string method, string prefix = null, string postfix = null)
        {
            try
            {
                MethodInfo target = AccessTools.Method(type, method);
                if (target == null)
                {
                    Log.LogWarning("[ModMenu] target not found: " + type.Name + "." + method);
                    return;
                }

                HarmonyMethod pre = prefix == null ? null : new HarmonyMethod(Find(prefix));
                HarmonyMethod post = postfix == null ? null : new HarmonyMethod(Find(postfix));
                h.Patch(target, pre, post);
                Log.LogInfo("[ModMenu] patched " + type.Name + "." + method);
            }
            catch (Exception e)
            {
                Log.LogError("[ModMenu] patch failed " + type.Name + "." + method + ": " + e);
            }
        }

        private static MethodInfo Find(string name)
        {
            return typeof(Plugin).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        }

        // ------------------------------------------------------------------
        // Prefix / postfix patches
        // ------------------------------------------------------------------

        private static bool GodModePrefix(UnitProperty __instance)
        {
            if (!GodMode || __instance == null) return true;
            try { return __instance.unitCfg.unitType != UnitType.Player; }
            catch { return true; }
        }

        private static bool NoSpendPrefix(int value)
        {
            return !(InfiniteResources && value < 0);
        }

        private static bool InfiniteManaGetter(Wand __instance, ref float __result)
        {
            if (!InfiniteMana || __instance == null) return true;
            try { __result = __instance.MaxMP; return false; }
            catch { return true; }
        }

        private static bool NoCooldownGetter(ref float __result)
        {
            if (!NoCooldown) return true;
            __result = 0f;
            return false;
        }

        private static bool FreeRerollPrefix(ref int __result)
        {
            if (!UnlimitedReroll) return true;
            __result = 0;
            return false;
        }

        private static void InitialPoolsPostfix(BattleData __instance)
        {
            if (UnlockSpellsRelics && __instance != null) UnlockPools(__instance);
        }

        // ------------------------------------------------------------------
        // Feature logic
        // ------------------------------------------------------------------

        private void MaintainGodMode()
        {
            UnitProperty ppt = GetPlayerPpt();
            if (ppt == null)
            {
                _godPpt = null;
                _godRegs = 0;
                return;
            }

            if (!ReferenceEquals(ppt, _godPpt))
            {
                _godPpt = ppt;
                _godRegs = 0;
            }

            if (!ppt.IsInvincible)
            {
                try
                {
                    ppt.InvincibleRegister();
                    _godRegs++;
                }
                catch (Exception e)
                {
                    Log.LogWarning("[ModMenu] InvincibleRegister failed: " + e.Message);
                }
            }
        }

        private void ReleaseGod()
        {
            if (_godPpt != null)
            {
                try
                {
                    while (_godRegs > 0 && _godPpt.IsInvincible)
                    {
                        _godPpt.InvincibleUnregister();
                        _godRegs--;
                    }
                }
                catch (Exception e)
                {
                    Log.LogWarning("[ModMenu] InvincibleUnregister failed: " + e.Message);
                }
            }
            _godRegs = 0;
        }

        private void MaintainResources()
        {
            BattleData bd = GetBaData();
            if (bd != null)
            {
                bool changed = false;
                if (bd.coinCount < CheatCoins) { bd.coinCount = CheatCoins; changed = true; }
                if (bd.keyCount < CheatKeys) { bd.keyCount = CheatKeys; changed = true; }
                if (changed) RefreshCurrencyUI();
            }

            try
            {
                WorldData wd = DataMgr.selectedWorldData;
                if (wd != null && wd.ancientBloodCount < CheatBlood) wd.ancientBloodCount = CheatBlood;
            }
            catch { }
        }

        private void MaintainCharacters()
        {
            try
            {
                WorldData wd = DataMgr.selectedWorldData;
                if (wd == null) return;
                if (!ReferenceEquals(wd, _lastWorld))
                {
                    _lastWorld = wd;
                    ApplyUnlockCharacters();
                }
            }
            catch { }
        }

        private static void ApplyResourcesNow()
        {
            BattleData bd = GetBaData();
            if (bd != null)
            {
                bd.coinCount = Math.Max(bd.coinCount, CheatCoins);
                bd.keyCount = Math.Max(bd.keyCount, CheatKeys);
            }

            try
            {
                WorldData wd = DataMgr.selectedWorldData;
                if (wd != null) wd.ancientBloodCount = Math.Max(wd.ancientBloodCount, CheatBlood);
            }
            catch { }

            RefreshCurrencyUI();
        }

        private static void RefreshCurrencyUI()
        {
            try { UIPlayerDataMgr.Inst.UpdateCoin(); } catch { }
            try { UIPlayerDataMgr.Inst.UpdateKey(); } catch { }
            try { UIPlayerDataMgr.Inst.UpdateAncientBlood(); } catch { }
        }

        private static void ApplyUnlockCharacters()
        {
            try
            {
                WorldData wd = DataMgr.selectedWorldData;
                if (wd == null) return;

                if (SetConfig.list != null)
                {
                    foreach (SetConfig s in SetConfig.list)
                    {
                        if (s == null) continue;
                        if (!wd.setUnlockedSets.ContainsKey(s.id)) wd.setUnlockedSets[s.id] = 1;
                    }
                }

                wd.FindSet3 = true;
                wd.FindSet4 = true;
                wd.FindSet5 = true;
                wd.FindSet6 = true;
                wd.FindSet7 = true;
                wd.FindSet8 = true;
                wd.FindSet9 = true;
                wd.FindSet10 = true;
                wd.FindSet12 = true;
                wd.canSetUpgrade = true;

                if (ActivateGirlConfig.list != null)
                {
                    foreach (ActivateGirlConfig g in ActivateGirlConfig.list)
                    {
                        if (g == null) continue;
                        if (!wd.activateGirlActivatedIDs2.Contains(g.id)) wd.activateGirlActivatedIDs2.Add(g.id);
                    }
                }

                Log.LogInfo("[ModMenu] Unlocked all sets and activate-girls.");
            }
            catch (Exception e)
            {
                Log.LogWarning("[ModMenu] UnlockCharacters failed: " + e.Message);
            }
        }

        private static void UnlockPools(BattleData bd)
        {
            if (bd == null) return;
            try
            {
                if (SpellConfig.list != null && bd.poolOfSpellID != null)
                {
                    HashSet<int> have = new HashSet<int>(bd.poolOfSpellID);
                    foreach (SpellConfig s in SpellConfig.list)
                    {
                        if (s == null || s.dropType == ItemDropType.None) continue;
                        if (have.Add(s.id)) bd.poolOfSpellID.Add(s.id);
                    }
                }

                if (RelicConfig.list != null && bd.poolOfRelic != null)
                {
                    foreach (RelicConfig r in RelicConfig.list)
                    {
                        if (r == null) continue;
                        if (GameConstManaged.SpecialRelicList.Contains(r.id)) continue;
                        if (!bd.poolOfRelic.ContainsKey(r.id))
                        {
                            bd.poolOfRelic[r.id] = Math.Max(1, r.maxCount);
                        }
                    }
                }

                bd.isSpellPoolHaveCommon = true;
                bd.isSpellPoolHaveRare = true;
                bd.isSpellPoolHaveEpic = true;
                bd.isSpellPoolHaveSpecial = true;

                Log.LogInfo("[ModMenu] Unlocked all spells/relics into pools.");
            }
            catch (Exception e)
            {
                Log.LogWarning("[ModMenu] UnlockPools failed: " + e.Message);
            }
        }

        // ------------------------------------------------------------------
        // Safe accessors
        // ------------------------------------------------------------------

        private static UnitProperty GetPlayerPpt()
        {
            try
            {
                PlayerMgr pm = PlayerMgr.Inst;
                return pm == null ? null : pm.PlayerPpt;
            }
            catch { return null; }
        }

        private static BattleData GetBaData()
        {
            try
            {
                PlayerMgr pm = PlayerMgr.Inst;
                if (pm == null) return null;
                WorldData wd = DataMgr.selectedWorldData;
                if (wd == null) return null;
                return pm.BaData;
            }
            catch { return null; }
        }

        // ------------------------------------------------------------------
        // UI
        // ------------------------------------------------------------------

        private void TryToggle()
        {
            if (Time.unscaledTime - _lastToggle < 0.2f) return;
            _lastToggle = Time.unscaledTime;
            _show = !_show;
        }

        private void OnGUI()
        {
            Event e = Event.current;
            if (e != null && e.type == EventType.KeyDown && e.keyCode == KeyCode.F1)
            {
                TryToggle();
                e.Use();
            }

            if (!_show) return;
            EnsureStyles();
            _win = GUI.Window(0x4D43, _win, DrawWindow, "Magicraft Mod Menu  (F1)", _winStyle);
        }

        private void EnsureStyles()
        {
            if (_winStyle != null) return;
            _winStyle = new GUIStyle(GUI.skin.window) { fontSize = 15 };
            _togStyle = new GUIStyle(GUI.skin.toggle) { fontSize = 14 };
            _lblStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
            _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 13 };
        }

        private void DrawWindow(int id)
        {
            GUILayout.Space(4f);

            bool god = GUILayout.Toggle(GodMode, " God Mode", _togStyle);
            if (god != GodMode)
            {
                GodMode = god;
                if (!god) ReleaseGod();
            }

            bool res = GUILayout.Toggle(InfiniteResources, " Unlimited Resources (coin / key / blood)", _togStyle);
            if (res != InfiniteResources)
            {
                InfiniteResources = res;
                if (res) ApplyResourcesNow();
            }

            InfiniteMana = GUILayout.Toggle(InfiniteMana, " Infinite Mana", _togStyle);
            NoCooldown = GUILayout.Toggle(NoCooldown, " No Cooldown", _togStyle);
            UnlimitedReroll = GUILayout.Toggle(UnlimitedReroll, " Unlimited Reroll (free)", _togStyle);

            bool sr = GUILayout.Toggle(UnlockSpellsRelics, " Unlock All Spells & Relics", _togStyle);
            if (sr != UnlockSpellsRelics)
            {
                UnlockSpellsRelics = sr;
                if (sr) UnlockPools(GetBaData());
            }

            bool ch = GUILayout.Toggle(UnlockCharacters, " Unlock All Characters (sets + girls)", _togStyle);
            if (ch != UnlockCharacters)
            {
                UnlockCharacters = ch;
                if (ch) ApplyUnlockCharacters();
            }

            GUILayout.Space(6f);
            GUILayout.Label(StatusText(), _lblStyle);
            GUILayout.Space(4f);
            if (GUILayout.Button("Close (F1)", _btnStyle)) _show = false;

            GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
        }

        private static string StatusText()
        {
            BattleData bd = GetBaData();
            if (bd == null) return "Status: not in a run";
            return "Status: in run | coins " + bd.coinCount + " | keys " + bd.keyCount;
        }
    }
}
