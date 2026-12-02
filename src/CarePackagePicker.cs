using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace RePrintFixed
{
    /// <summary>
    /// Adds a dropdown to every Care Package card on the printing pod listing every care package that is currently
    /// available (same filter the game uses for random rolls). Picking one puts exactly that package on the card;
    /// the empty row rolls a random one.
    /// </summary>
    internal static class CarePackagePicker
    {
        private sealed class Option : IListableOption
        {
            public readonly CarePackageInfo Info;
            public readonly string Label;
            public readonly Sprite Icon;
            public readonly Color Tint;

            public Option(CarePackageInfo info, string label, Sprite icon, Color tint)
            {
                Info = info;
                Label = label;
                Icon = icon;
                Tint = tint;
            }

            public string GetProperName() => Label;
        }

        private static readonly AccessTools.FieldRef<Immigration, List<CarePackageInfo>> CarePackages =
            AccessTools.FieldRefAccess<Immigration, List<CarePackageInfo>>("carePackages");
        private static readonly AccessTools.FieldRef<CharacterContainer, DropDown> ArchetypeDropDown =
            AccessTools.FieldRefAccess<CharacterContainer, DropDown>("archetypeDropDown");
        private static readonly AccessTools.FieldRef<CharacterContainer, KButton> CharacterReshuffleButton =
            AccessTools.FieldRefAccess<CharacterContainer, KButton>("reshuffleButton");

        /// <summary>When set, Immigration.RandomCarePackage returns this instead of rolling.</summary>
        internal static CarePackageInfo ForcedPackage;

        internal const string PickerName = "RePrintFixed_PackagePicker";

        private static bool loggedLayout;

        internal static void Attach(ImmigrantScreen screen, CharacterContainer dupePrefab, CarePackageContainer card, KButton cardReshuffle,
            Action<CarePackageContainer> reshuffleRandom)
        {
            try
            {
                DropDown template = dupePrefab != null ? ArchetypeDropDown(dupePrefab) : null;
                if (template == null || cardReshuffle == null)
                    return;

                Transform parent = cardReshuffle.transform.parent;
                GameObject go = Util.KInstantiateUI(template.gameObject, parent.gameObject, true);
                go.name = PickerName;
                DropDown dd = go.GetComponent<DropDown>();
                if (dd == null || dd.openButton == null || dd.scrollRect == null || dd.contentContainer == null || dd.rowEntryPrefab == null
                    || !dd.openButton.transform.IsChildOf(go.transform) || !dd.scrollRect.transform.IsChildOf(go.transform))
                {
                    Debug.LogWarning("[RePrintFixed] Archetype dropdown template is not self-contained; care package picker disabled.");
                    UnityEngine.Object.Destroy(go);
                    return;
                }
                if (dd.dropdownAlignmentTarget == null || !dd.dropdownAlignmentTarget.IsChildOf(go.transform))
                    dd.dropdownAlignmentTarget = go.rectTransform();

                Place(go, template, dupePrefab, cardReshuffle);

                // Popup renders on the screen itself, above every card.
                dd.targetDropDownContainer = screen.gameObject;
                var popupLayout = dd.scrollRect.GetComponent<LayoutElement>();
                if (popupLayout == null)
                    popupLayout = dd.scrollRect.AddComponent<LayoutElement>();
                popupLayout.ignoreLayout = true;

                dd.Initialize(BuildOptions(), (entry, _) => OnPicked(card, entry as Option, reshuffleRandom),
                    (a, b, _) => string.Compare(a.GetProperName(), b.GetProperName(), StringComparison.CurrentCulture),
                    RefreshRow, displaySelectedValueWhenClosed: false);
                dd.CustomizeEmptyRow(STRINGS.UI.IMMIGRANTSCREEN.PACKAGE_PICKER.RANDOM, null);

                // Re-read availability every time the list is opened (new discoveries, cycle-gated packages).
                dd.openButton.ClearOnClick();
                dd.openButton.onClick += () =>
                {
                    if (!dd.open)
                        dd.ChangeContent(BuildOptions());
                    dd.OnClick();
                };

                ToolTip tooltip = dd.openButton.GetComponent<ToolTip>();
                if (tooltip == null)
                    tooltip = go.GetComponent<ToolTip>();
                if (tooltip != null)
                    tooltip.SetSimpleTooltip(STRINGS.UI.IMMIGRANTSCREEN.PACKAGE_PICKER.TOOLTIP);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RePrintFixed] Could not add care package picker: " + e);
            }
        }

        /// <summary>
        /// Put the picker next to the card's reshuffle button, mirroring where the archetype picker sits relative to
        /// the reshuffle button on a duplicant card.
        /// </summary>
        private static void Place(GameObject go, DropDown template, CharacterContainer dupePrefab, KButton cardReshuffle)
        {
            Transform parent = cardReshuffle.transform.parent;
            var group = parent.GetComponent<HorizontalOrVerticalLayoutGroup>();
            var rt = go.rectTransform();
            var reshuffleRt = cardReshuffle.rectTransform();
            KButton dupeReshuffle = CharacterReshuffleButton(dupePrefab);

            var templateRt = template.rectTransform();
            var dupeReshuffleRt = dupeReshuffle != null ? dupeReshuffle.rectTransform() : null;

            if (!loggedLayout)
            {
                loggedLayout = true;
                Debug.Log($"[RePrintFixed] picker layout: cardParent={parent.name} group={(group != null ? group.GetType().Name : "none")} " +
                          $"reshuffle anchors={reshuffleRt.anchorMin}/{reshuffleRt.anchorMax} pivot={reshuffleRt.pivot} pos={reshuffleRt.anchoredPosition} size={reshuffleRt.sizeDelta} | " +
                          $"template parent={templateRt.parent?.name} anchors={templateRt.anchorMin}/{templateRt.anchorMax} pivot={templateRt.pivot} pos={templateRt.anchoredPosition} size={templateRt.sizeDelta} | " +
                          (dupeReshuffleRt != null ? $"dupeReshuffle parent={dupeReshuffleRt.parent?.name} anchors={dupeReshuffleRt.anchorMin}/{dupeReshuffleRt.anchorMax} pivot={dupeReshuffleRt.pivot} pos={dupeReshuffleRt.anchoredPosition} size={dupeReshuffleRt.sizeDelta}" : "dupeReshuffle=null"));
            }

            // The reshuffle button floats above the card (outside the card's layout group); do the same.
            var le = go.GetComponent<LayoutElement>();
            if (le == null)
                le = go.AddComponent<LayoutElement>();
            le.ignoreLayout = true;

            Vector2 size = templateRt.sizeDelta;
            if (size.x <= 1f || size.y <= 1f)
                size = new Vector2(Mathf.Max(reshuffleRt.sizeDelta.y, 32f), Mathf.Max(reshuffleRt.sizeDelta.y, 32f));
            rt.sizeDelta = size;

            if (dupeReshuffleRt != null && dupeReshuffleRt.parent == templateRt.parent
                && dupeReshuffleRt.anchorMin == templateRt.anchorMin && dupeReshuffleRt.anchorMax == templateRt.anchorMax
                && dupeReshuffleRt.anchorMin == reshuffleRt.anchorMin && dupeReshuffleRt.anchorMax == reshuffleRt.anchorMax)
            {
                // Same spot relative to the reshuffle button as the archetype picker on a duplicant card.
                rt.anchorMin = templateRt.anchorMin;
                rt.anchorMax = templateRt.anchorMax;
                rt.pivot = templateRt.pivot;
                rt.anchoredPosition = reshuffleRt.anchoredPosition + (templateRt.anchoredPosition - dupeReshuffleRt.anchoredPosition);
            }
            else
            {
                rt.anchorMin = reshuffleRt.anchorMin;
                rt.anchorMax = reshuffleRt.anchorMax;
                rt.pivot = reshuffleRt.pivot;
                // Fallback: directly to the left of the reshuffle button.
                float px = reshuffleRt.pivot.x;
                float reshuffleLeft = reshuffleRt.anchoredPosition.x - px * reshuffleRt.sizeDelta.x;
                float pickerRight = reshuffleLeft - 4f;
                rt.anchoredPosition = new Vector2(pickerRight - (1f - px) * size.x, reshuffleRt.anchoredPosition.y);
            }
        }

        private static List<IListableOption> BuildOptions()
        {
            var options = new List<IListableOption>();
            var immigration = Immigration.Instance;
            if (immigration == null)
                return options;
            var packages = CarePackages(immigration);
            if (packages == null)
                return options;

            foreach (var info in packages)
            {
                try
                {
                    if (info.requirement != null && !info.requirement())
                        continue;
                    options.Add(MakeOption(info));
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[RePrintFixed] Skipping care package {info?.id}: {e.Message}");
                }
            }
            return options;
        }

        private static Option MakeOption(CarePackageInfo info)
        {
            string name;
            GameObject prefab = Assets.TryGetPrefab(info.id);
            Element element = ElementLoader.GetElement(info.id.ToTag());
            if (prefab != null)
            {
                name = !string.IsNullOrEmpty(info.facadeID) && info.facadeID != "SELECTRANDOM"
                    ? EquippableFacade.GetNameOverride(info.id, info.facadeID)
                    : prefab.GetProperName();
            }
            else if (element != null)
                name = element.substance.name;
            else
                name = info.id;

            string amount;
            if (element != null)
                amount = GameUtil.GetFormattedMass(info.quantity);
            else
            {
                var food = EdiblesManager.GetFoodInfo(info.id);
                amount = food != null && food.CaloriesPerUnit > 0f
                    ? GameUtil.GetFormattedCaloriesForItem(info.id, info.quantity)
                    : info.quantity.ToString();
            }

            Sprite icon = null;
            Color tint = Color.white;
            try
            {
                var sprite = Def.GetUISprite(info.id.ToTag());
                if (sprite != null)
                {
                    icon = sprite.first;
                    tint = sprite.second;
                }
            }
            catch
            {
                // icon is optional
            }

            return new Option(info, $"{(global::STRINGS.UI.StripLinkFormatting(name))}  x {amount}", icon, tint);
        }

        private static void RefreshRow(DropDownEntry entry, object _)
        {
            if (entry == null || entry.image == null)
                return;
            if (entry.entryData is Option option && option.Icon != null)
            {
                entry.image.sprite = option.Icon;
                entry.image.color = option.Tint;
            }
        }

        private static void OnPicked(CarePackageContainer card, Option option, Action<CarePackageContainer> reshuffleRandom)
        {
            if (card == null)
                return;
            ForcedPackage = option?.Info;
            try
            {
                reshuffleRandom(card);
            }
            finally
            {
                ForcedPackage = null;
            }
        }
    }

    [HarmonyPatch(typeof(Immigration), nameof(Immigration.RandomCarePackage))]
    internal static class Immigration_RandomCarePackage_Patch
    {
        private static bool Prefix(ref CarePackageInfo __result)
        {
            if (CarePackagePicker.ForcedPackage == null)
                return true;
            __result = CarePackagePicker.ForcedPackage;
            return false;
        }
    }
}
