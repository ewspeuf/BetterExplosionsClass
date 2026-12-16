using System;
using System.Collections.Generic;
using HarmonyLib;
using PugMod;
using Unity.Entities;
using Unity.NetCode;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterExplosionsClass
{
    internal static class ExplosionsMenu
    {
        private const int EXPLOSIONS_MENU_ID = 19943;
        private const string PUSH_BUTTON_OBJECT_NAME = "Go to Explosions settings";
        private static readonly RadicalMenu.MenuType ExplosionsMenuType = (RadicalMenu.MenuType)EXPLOSIONS_MENU_ID;

        private static readonly Dictionary<RadicalMenu.MenuType, RadicalMenu> MenusByType = new Dictionary<RadicalMenu.MenuType, RadicalMenu>();
        private static readonly List<ExplosionsOptionBase> ActiveOptions = new List<ExplosionsOptionBase>();

        private static RadicalOptionsMenu _explosionsMenu;
        private static RadicalOptionsMenuOption_PushMenu _goToExplosionsButton;
        private static RadicalMenu _gameplayMenu;
        private static bool _subscribedToOptions;

        internal static bool TryResolveMenu(RadicalMenu.MenuType type, out RadicalMenu menu)
        {
            return MenusByType.TryGetValue(type, out menu) && menu != null;
        }

        internal static bool CanEditSettings(bool inGame, bool hasLocalServer)
        {
            return !inGame || hasLocalServer;
        }

        internal static bool CanEditCurrentSession()
        {
            bool inGame = Manager.sceneHandler != null && Manager.sceneHandler.isInGame;
            bool hasLocalServer = false;
            var worlds = World.All;
            for (int i = 0; i < worlds.Count; i++)
            {
                World w = worlds[i];
                if (w != null && w.IsCreated && w.IsServer())
                {
                    hasLocalServer = true;
                    break;
                }
            }

            return CanEditSettings(inGame, hasLocalServer);
        }

        internal static void TryInitialize()
        {
            if (_explosionsMenu != null && _goToExplosionsButton != null)
            {
                return;
            }

            // Headless dedicated servers have no MenuManager / UI prefabs; exit cleanly.
            if (Manager.menu == null
                || Manager.menu.gameplayOptionsMenu == null
                || Manager.menu.uiOptionsMenuPrefab == null
                || Manager.menu.optionsMenu == null)
            {
                return;
            }

            try
            {
                BuildMenu();
                if (!_subscribedToOptions)
                {
                    BetterExplosionsOptions.OptionsChanged += RefreshAllOptions;
                    _subscribedToOptions = true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{BetterExplosionsMod.MOD_NAME}] Failed to build Gameplay Settings menu: {ex}");
            }
        }

        internal static void Cleanup()
        {
            if (_subscribedToOptions)
            {
                BetterExplosionsOptions.OptionsChanged -= RefreshAllOptions;
                _subscribedToOptions = false;
            }

            MenusByType.Clear();
            ActiveOptions.Clear();

            if (_gameplayMenu != null && _goToExplosionsButton != null && _gameplayMenu.menuOptions != null)
            {
                _gameplayMenu.menuOptions.Remove(_goToExplosionsButton);
            }

            if (_goToExplosionsButton != null)
            {
                Object.Destroy(_goToExplosionsButton.gameObject);
                _goToExplosionsButton = null;
            }

            if (_explosionsMenu != null)
            {
                Object.Destroy(_explosionsMenu.gameObject);
                _explosionsMenu = null;
            }

            _gameplayMenu = null;
        }

        internal static void RefreshAllOptions()
        {
            for (int i = 0; i < ActiveOptions.Count; i++)
            {
                if (ActiveOptions[i] != null)
                {
                    ActiveOptions[i].RefreshValueText();
                }
            }
        }

        private static void BuildMenu()
        {
            _gameplayMenu = Manager.menu.gameplayOptionsMenu;

            Transform gameplayScroll = _gameplayMenu.transform.Find("Options/Scroll");
            if (gameplayScroll == null)
            {
                gameplayScroll = _gameplayMenu.transform.Find("Options");
            }

            if (gameplayScroll == null)
            {
                Debug.LogWarning($"[{BetterExplosionsMod.MOD_NAME}] Could not find Options/Scroll in Gameplay Settings.");
                return;
            }

            // Remove any stale button left behind from a previous reload.
            Transform existingButton = gameplayScroll.Find(PUSH_BUTTON_OBJECT_NAME);
            if (existingButton != null)
            {
                RadicalMenuOption existingOpt = existingButton.GetComponent<RadicalMenuOption>();
                if (existingOpt != null && _gameplayMenu.menuOptions != null)
                {
                    _gameplayMenu.menuOptions.Remove(existingOpt);
                }
                Object.DestroyImmediate(existingButton.gameObject);
            }

            Transform uiRoot = API.Rendering.UICamera != null
                ? API.Rendering.UICamera.transform
                : (Manager.camera != null && Manager.camera.uiCamera != null ? Manager.camera.uiCamera.transform : _gameplayMenu.transform.parent);

            RadicalMenuOption pushTemplate = FindPushButtonTemplate();
            RadicalMenuOption toggleTemplate = FindToggleOptionTemplate(_gameplayMenu)
                ?? FindToggleOptionTemplate(Manager.menu.uiOptionsMenu);

            if (pushTemplate == null || toggleTemplate == null)
            {
                Debug.LogWarning($"[{BetterExplosionsMod.MOD_NAME}] Missing UI templates (push={pushTemplate != null}, toggle={toggleTemplate != null}).");
                return;
            }

            GameObject menuObj = Object.Instantiate(Manager.menu.uiOptionsMenuPrefab, uiRoot);
            menuObj.name = "ExplosionsOptionsMenu";
            _explosionsMenu = menuObj.GetComponent<RadicalOptionsMenu>();
            if (_explosionsMenu == null)
            {
                Object.Destroy(menuObj);
                return;
            }

            _explosionsMenu.gameObject.SetActive(false);
            _explosionsMenu.writeSettings = false;

            SetStaticText(_explosionsMenu.transform.Find("Title/Title bigtext"), "Explosions Settings");
            SetStaticText(_explosionsMenu.transform.Find("Title/Title bigtext shadow"), "Explosions Settings");

            Transform modMenuScroll = _explosionsMenu.transform.Find("Options/Scroll");
            if (modMenuScroll == null)
            {
                Object.Destroy(menuObj);
                _explosionsMenu = null;
                return;
            }

            if (_explosionsMenu.menuOptions != null)
            {
                _explosionsMenu.menuOptions.Clear();
            }

            for (int i = modMenuScroll.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(modMenuScroll.GetChild(i).gameObject);
            }

            ActiveOptions.Clear();

            AddToggleOption(
                modMenuScroll,
                toggleTemplate,
                "Self-Damage",
                () => BetterExplosionsOptions.SelfDamage,
                v => BetterExplosionsOptions.SelfDamage = v,
                CanEditCurrentSession);

            AddResetOption(modMenuScroll, pushTemplate, CanEditCurrentSession);

            // Add the "Explosions" button into Settings -> Gameplay Settings.
            GameObject buttonObj = Object.Instantiate(pushTemplate.gameObject, gameplayScroll);
            buttonObj.name = PUSH_BUTTON_OBJECT_NAME;
            _goToExplosionsButton = buttonObj.GetComponent<RadicalOptionsMenuOption_PushMenu>();
            if (_goToExplosionsButton == null)
            {
                Object.Destroy(buttonObj);
                Object.Destroy(menuObj);
                _explosionsMenu = null;
                return;
            }

            _goToExplosionsButton.menuToPush = ExplosionsMenuType;
            _goToExplosionsButton.activeInSPStage = true;
            _goToExplosionsButton.activeInTitle = true;
            _goToExplosionsButton.activeInDebugOnly = false;
            _goToExplosionsButton.forceDeactive = false;
            _goToExplosionsButton.canBeActivated = true;
            _goToExplosionsButton.SetParentMenu(_gameplayMenu);
            SetStaticText(_goToExplosionsButton.labelText, "Explosions");

            if (_gameplayMenu.menuOptions != null && _gameplayMenu.menuOptions.Count > 0)
            {
                // Rebuild menuOptions in exact hierarchy order (same as RadicalMenu.Awake) so Back stays last.
                _gameplayMenu.GetComponentsInChildren<RadicalMenuOption>(true, _gameplayMenu.menuOptions);
            }

            MenusByType[ExplosionsMenuType] = _explosionsMenu;
            Debug.Log($"[{BetterExplosionsMod.MOD_NAME}] Added Explosions menu to Gameplay Settings.");
        }

        private static RadicalMenuOption FindPushButtonTemplate()
        {
            Transform direct = Manager.menu.optionsMenu.transform.Find("Options/Scroll/Go to UI settings");
            if (direct != null)
            {
                RadicalOptionsMenuOption_PushMenu push = direct.GetComponent<RadicalOptionsMenuOption_PushMenu>();
                if (push != null)
                {
                    return push;
                }
            }

            RadicalOptionsMenuOption_PushMenu[] pushes = Manager.menu.optionsMenu.GetComponentsInChildren<RadicalOptionsMenuOption_PushMenu>(true);
            return pushes != null && pushes.Length > 0 ? pushes[0] : null;
        }

        private static RadicalMenuOption FindToggleOptionTemplate(RadicalMenu menu)
        {
            if (menu == null)
            {
                return null;
            }

            RadicalOptionsMenuOption_FishingMiniGameOption fishingOpt = menu.GetComponentInChildren<RadicalOptionsMenuOption_FishingMiniGameOption>(true);
            if (fishingOpt != null && fishingOpt.labelText != null && fishingOpt.valueText != null)
            {
                return fishingOpt;
            }

            RadicalMenuOption[] options = menu.GetComponentsInChildren<RadicalMenuOption>(true);
            if (options == null)
            {
                return null;
            }

            for (int i = 0; i < options.Length; i++)
            {
                if (options[i] != null && options[i].labelText != null && options[i].valueText != null)
                {
                    return options[i];
                }
            }

            return null;
        }

        private static T CreateClonedOption<T>(
            Transform parentScroll,
            RadicalMenuOption template,
            string objectName,
            string label,
            bool isOnOffToggle,
            float extraSpacing = 0f)
            where T : ExplosionsOptionBase
        {
            GameObject obj = Object.Instantiate(template.gameObject, parentScroll);
            obj.name = objectName;

            RadicalMenuOption oldOpt = obj.GetComponent<RadicalMenuOption>();
            PugText labelText = oldOpt != null ? oldOpt.labelText : null;
            PugText valueText = oldOpt != null ? oldOpt.valueText : null;

            if (oldOpt != null)
            {
                Object.DestroyImmediate(oldOpt);
            }

            BoxCollider existingCollider = obj.GetComponent<BoxCollider>();
            if (existingCollider != null)
            {
                Object.DestroyImmediate(existingCollider);
            }

            T newOpt = obj.AddComponent<T>();
            newOpt.labelText = labelText;
            newOpt.valueText = valueText;
            newOpt.activeInSPStage = true;
            newOpt.activeInTitle = true;
            newOpt.activeInDebugOnly = false;
            newOpt.forceDeactive = false;
            newOpt.visibleButNotSelectableWhenInactive = false;
            newOpt.canBeActivated = true;
            newOpt.isOnOffToggle = isOnOffToggle;
            newOpt.extraVerticalSpacing = extraSpacing;
            newOpt.SetParentMenu(_explosionsMenu);

            PugTextEffectMenuOption[] effects = obj.GetComponentsInChildren<PugTextEffectMenuOption>(true);
            if (effects != null)
            {
                for (int i = 0; i < effects.Length; i++)
                {
                    if (effects[i] != null)
                    {
                        effects[i].optionComponent = newOpt;
                    }
                }
            }

            SetStaticText(newOpt.labelText, label);

            if (_explosionsMenu.menuOptions != null)
            {
                _explosionsMenu.menuOptions.Add(newOpt);
            }

            ActiveOptions.Add(newOpt);
            return newOpt;
        }

        private static void AddToggleOption(Transform scroll, RadicalMenuOption template, string label, Func<bool> getter, Action<bool> setter, Func<bool> canEdit)
        {
            ExplosionsToggleOption opt = CreateClonedOption<ExplosionsToggleOption>(scroll, template, "Explosions_" + label, label, isOnOffToggle: true);
            opt.Configure(getter, setter, canEdit);
        }

        private static void AddResetOption(Transform scroll, RadicalMenuOption pushTemplate, Func<bool> canEdit)
        {
            ExplosionsResetOption opt = CreateClonedOption<ExplosionsResetOption>(scroll, pushTemplate, "Explosions_ResetToDefaults", "Reset to Defaults", isOnOffToggle: false, extraSpacing: 0.4f);
            opt.Configure(canEdit);
        }

        private static void SetStaticText(Transform target, string text)
        {
            if (target == null)
            {
                return;
            }
            SetStaticText(target.GetComponent<PugText>(), text);
        }

        private static void SetStaticText(PugText pugText, string text)
        {
            if (pugText == null)
            {
                return;
            }
            pugText.localize = false;
            pugText.Render(text, false, true, true);
        }
    }

    [HarmonyPatch]
    internal static class ExplosionsMenuPatches
    {
        [HarmonyPatch(typeof(MenuManager), "Init")]
        [HarmonyPostfix]
        private static void MenuManagerInitPostfix()
        {
            ExplosionsMenu.TryInitialize();
        }

        [HarmonyPatch(typeof(RadicalMenu), "TypeToMenu")]
        [HarmonyPrefix]
        private static bool RadicalMenuTypeToMenuPrefix(RadicalMenu.MenuType type, ref RadicalMenu __result)
        {
            if (!ExplosionsMenu.TryResolveMenu(type, out RadicalMenu menu))
            {
                return true;
            }

            __result = menu;
            return false;
        }
    }
}
