using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Klei.CustomSettings;
using UnityEngine;
using UnityEngine.UI;

namespace RePrintFixed
{
    /// <summary>
    /// Printing pod (ImmigrantScreen) changes:
    ///  - every slot can be reshuffled, and duplicant slots keep the vanilla archetype / Standard-vs-Bionic pickers working;
    ///  - each of the 4 slots can be switched between Duplicant and Care Package in game;
    ///  - "Reshuffle All" button; the reject button skips the confirmation dialog (same as the original RePrint).
    /// </summary>
    internal static class PrintingPod
    {
        private static readonly AccessTools.FieldRef<CharacterSelectionController, List<ITelepadDeliverableContainer>> Containers =
            AccessTools.FieldRefAccess<CharacterSelectionController, List<ITelepadDeliverableContainer>>("containers");
        private static readonly AccessTools.FieldRef<CharacterSelectionController, List<ITelepadDeliverable>> SelectedDeliverables =
            AccessTools.FieldRefAccess<CharacterSelectionController, List<ITelepadDeliverable>>("selectedDeliverables");
        private static readonly AccessTools.FieldRef<CharacterSelectionController, CharacterContainer> ContainerPrefab =
            AccessTools.FieldRefAccess<CharacterSelectionController, CharacterContainer>("containerPrefab");
        private static readonly AccessTools.FieldRef<CharacterSelectionController, CarePackageContainer> CarePackagePrefab =
            AccessTools.FieldRefAccess<CharacterSelectionController, CarePackageContainer>("carePackageContainerPrefab");
        private static readonly AccessTools.FieldRef<CharacterSelectionController, GameObject> ContainerParent =
            AccessTools.FieldRefAccess<CharacterSelectionController, GameObject>("containerParent");
        private static readonly AccessTools.FieldRef<CharacterSelectionController, int> NumberOfDuplicantOptions =
            AccessTools.FieldRefAccess<CharacterSelectionController, int>("numberOfDuplicantOptions");
        private static readonly AccessTools.FieldRef<CharacterSelectionController, int> NumberOfCarePackageOptions =
            AccessTools.FieldRefAccess<CharacterSelectionController, int>("numberOfCarePackageOptions");
        private static readonly MethodInfo DisableProceedButton =
            AccessTools.Method(typeof(CharacterSelectionController), "DisableProceedButton");

        private static readonly AccessTools.FieldRef<CharacterContainer, DropDown> ModelDropDown =
            AccessTools.FieldRefAccess<CharacterContainer, DropDown>("modelDropDown");
        private static readonly AccessTools.FieldRef<CharacterContainer, DropDown> ArchetypeDropDown =
            AccessTools.FieldRefAccess<CharacterContainer, DropDown>("archetypeDropDown");
        private static readonly AccessTools.FieldRef<CharacterContainer, Image> SelectedModelIcon =
            AccessTools.FieldRefAccess<CharacterContainer, Image>("selectedModelIcon");
        private static readonly AccessTools.FieldRef<CharacterContainer, KButton> CharacterReshuffleButton =
            AccessTools.FieldRefAccess<CharacterContainer, KButton>("reshuffleButton");
        private static readonly AccessTools.FieldRef<CarePackageContainer, KButton> CarePackageReshuffleButton =
            AccessTools.FieldRefAccess<CarePackageContainer, KButton>("reshuffleButton");
        private static readonly MethodInfo CarePackageReshuffle =
            AccessTools.Method(typeof(CarePackageContainer), "Reshuffle", new[] { typeof(bool) });

        private const string ToggleButtonName = "RePrintFixed_SlotToggle";

        /// <summary>Text button on the ImmigrantScreen used as the style template for our buttons.</summary>
        internal static KButton ButtonTemplate;

        internal static bool CarePackagesEnabled()
        {
            var setting = CustomGameSettings.Instance?.GetCurrentQualitySetting(CustomGameSettingConfigs.CarePackages);
            return setting == null || setting.id == "Enabled";
        }

        /// <summary>Replacement for CharacterSelectionController.InitializeContainers on the printing pod.</summary>
        internal static void InitializeContainers(ImmigrantScreen screen)
        {
            DisableProceedButton?.Invoke(screen, null);

            var list = Containers(screen);
            if (list != null && list.Count > 0)
                return;

            // All previous containers were destroyed (proceed / reject); drop their stale handlers like vanilla does.
            screen.OnReplacedEvent = null;
            list = new List<ITelepadDeliverableContainer>();
            Containers(screen) = list;
            SelectedDeliverables(screen) = new List<ITelepadDeliverable>();

            bool packagesAllowed = CarePackagesEnabled();
            for (int i = 0; i < SlotLayout.SlotCount; i++)
            {
                bool dupe = !packagesAllowed || SlotLayout.IsDupe(i);
                list.Add(CreateContainer(screen, dupe));
            }
            UpdateCounts(screen);
        }

        /// <summary>Called after ImmigrantScreen.Initialize (which hides the reshuffle controls) to turn them back on.</summary>
        internal static void EnableReshuffling(ImmigrantScreen screen)
        {
            var list = Containers(screen);
            if (list == null)
                return;
            foreach (var c in list)
            {
                if (c is CharacterContainer cc && cc != null)
                    cc.SetReshufflingState(true);
                else if (c is CarePackageContainer cp && cp != null)
                    cp.SetReshufflingState(true);
            }
        }

        internal static void ReshuffleAll(ImmigrantScreen screen)
        {
            // Every container subscribes its own Reshuffle(bool) to this event in SetController.
            // Duplicant containers keep their chosen model (Standard / Bionic) and archetype.
            // is_starter = true matches the per-card reshuffle button and the dropdowns (vanilla passes true there),
            // so every manual reroll generates duplicants the same way. Care packages ignore the flag.
            screen.OnReshuffleEvent?.Invoke(true);
        }

        private static ITelepadDeliverableContainer CreateContainer(ImmigrantScreen screen, bool dupe)
        {
            GameObject parent = ContainerParent(screen);
            if (dupe)
            {
                var c = Util.KInstantiateUI<CharacterContainer>(ContainerPrefab(screen).gameObject, parent, true);
                c.SetController(screen);
                c.SetReshufflingState(true);
                FixDropDowns(screen, c);
                AddToggleButton(screen, c);
                SetupRow(c, c.gameObject);
                return c;
            }
            else
            {
                var p = Util.KInstantiateUI<CarePackageContainer>(CarePackagePrefab(screen).gameObject, parent, true);
                p.SetController(screen);
                p.SetReshufflingState(true);
                // Vanilla never wires the care package reshuffle button; do it here (once per container).
                KButton reshuffle = CarePackageReshuffleButton(p);
                if (reshuffle != null)
                    reshuffle.onClick += () => ReshuffleCarePackage(p);
                CarePackagePicker.Attach(screen, ContainerPrefab(screen), p, reshuffle, ReshuffleCarePackage);
                AddToggleButton(screen, p);
                SetupRow(p, p.gameObject);
                return p;
            }
        }

        /// <summary>Make the control row above a card fit inside the card's magenta header strip.</summary>
        private static void SetupRow(ITelepadDeliverableContainer container, GameObject host)
        {
            var aligner = host.AddComponent<RowAligner>();
            aligner.card = host.rectTransform();
            float h = RowAligner.TargetHeight;

            // Slot switch: text button, just make it shorter.
            if (host.transform.Find(ToggleButtonName) is RectTransform toggle)
            {
                toggle.sizeDelta = new Vector2(toggle.sizeDelta.x, h);
                aligner.Add(toggle);
            }

            if (container is CharacterContainer c)
            {
                KButton reshuffle = CharacterReshuffleButton(c);
                if (reshuffle != null)
                {
                    var r = reshuffle.rectTransform();
                    r.sizeDelta = new Vector2(r.sizeDelta.x, h); // label already stretched + centered
                    aligner.Add(r);
                }
                DropDown model = ModelDropDown(c);
                RectTransform icon = ModelIconRect(c);
                if (model != null && model.transform.parent is RectTransform group)
                    aligner.Add(group, icon != null ? icon : model.rectTransform(), scale: true);
                DropDown archetype = ArchetypeDropDown(c);
                if (archetype != null)
                {
                    // Positioned by SnapBeside next to the model icon; only shrink it.
                    var a = archetype.rectTransform();
                    float sy = a.sizeDelta.y > 0f ? a.sizeDelta.y : 32f;
                    if (sy > h)
                        a.localScale *= h / sy;
                }
            }
            else if (container is CarePackageContainer p)
            {
                KButton reshuffle = CarePackageReshuffleButton(p);
                if (reshuffle != null)
                    aligner.Add(reshuffle.rectTransform(), scale: true);
                if (host.transform.Find(CarePackagePicker.PickerName) is RectTransform picker)
                {
                    float sy = picker.sizeDelta.y > 0f ? picker.sizeDelta.y : 32f;
                    if (sy > h)
                        picker.localScale *= h / sy;
                    // The reshuffle button shrinks toward its right edge; keep the picker right next to it.
                    if (reshuffle != null)
                    {
                        var snap = picker.gameObject.AddComponent<SnapBeside>();
                        snap.anchor = reshuffle.rectTransform();
                        snap.leftOf = true;
                    }
                }
            }
        }

        private static void ReshuffleCarePackage(CarePackageContainer p)
        {
            if (p != null)
                CarePackageReshuffle.Invoke(p, new object[] { false });
        }

        /// <summary>
        /// The duplicant card prefab used by the printing pod never expected its dropdowns to be opened
        /// (vanilla hides them there). Parent the popup lists to the screen itself so they render on top
        /// and receive clicks.
        /// </summary>
        private static void FixDropDowns(ImmigrantScreen screen, CharacterContainer c)
        {
            foreach (DropDown dd in new[] { ModelDropDown(c), ArchetypeDropDown(c) })
            {
                if (dd == null)
                    continue;
                dd.targetDropDownContainer = screen.gameObject;
                if (dd.scrollRect != null)
                {
                    var le = dd.scrollRect.GetComponent<LayoutElement>();
                    if (le == null)
                        le = dd.scrollRect.AddComponent<LayoutElement>();
                    le.ignoreLayout = true;
                }
            }

            DropDown archetype = ArchetypeDropDown(c);
            DropDown model = ModelDropDown(c);
            KButton reshuffle = CharacterReshuffleButton(c);
            RectTransform modelIcon = ModelIconRect(c);

            // Narrower reshuffle button pinned to the card's left edge, leaving the middle of the row for the
            // Duplicant/Item switch.
            if (reshuffle != null)
            {
                var r = reshuffle.rectTransform();
                Vector2 pos = r.anchoredPosition, size = r.sizeDelta, pivot = r.pivot;
                r.anchorMin = new Vector2(0f, 1f);
                r.anchorMax = new Vector2(0f, 1f);
                r.pivot = new Vector2(0f, pivot.y);
                r.sizeDelta = new Vector2(Mathf.Min(size.x, 64f), size.y);
                r.anchoredPosition = new Vector2(0f, pos.y);

                // The label was laid out for the 120px button (pinned to its right side); make it fill and center.
                foreach (var label in reshuffle.GetComponentsInChildren<LocText>(true))
                {
                    var lrt = label.rectTransform;
                    lrt.anchorMin = Vector2.zero;
                    lrt.anchorMax = Vector2.one;
                    lrt.pivot = new Vector2(0.5f, 0.5f);
                    lrt.offsetMin = Vector2.zero;
                    lrt.offsetMax = Vector2.zero;
                    label.alignment = TMPro.TextAlignmentOptions.Center;
                    label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                }
            }

            // The printing pod card prefab points both pickers' list alignment at some other element of the card, so
            // the lists opened ~400px below their buttons. Open them right under the button that was clicked.
            if (archetype != null)
                archetype.dropdownAlignmentTarget = archetype.rectTransform();
            if (model != null)
                model.dropdownAlignmentTarget = modelIcon != null ? modelIcon : model.rectTransform();

            // On the printing pod card prefab the archetype picker sits under the reshuffle button's icon, where it
            // can't be clicked. Move it just left of the Standard/Bionic icon (or beside reshuffle if that is hidden).
            // (The model picker's parent group is much wider than what is drawn, so anchor on the icon itself.)
            if (archetype != null)
            {
                var le = archetype.GetComponent<LayoutElement>();
                if (le == null)
                    le = archetype.gameObject.AddComponent<LayoutElement>();
                le.ignoreLayout = true;
                var snap = archetype.gameObject.AddComponent<SnapBeside>();
                snap.anchor = modelIcon != null ? modelIcon : model?.rectTransform();
                snap.fallbackAnchor = reshuffle != null ? reshuffle.rectTransform() : null;
                snap.leftOf = true;
                archetype.transform.SetAsLastSibling();
            }
        }

        private static RectTransform ModelIconRect(CharacterContainer c)
        {
            Image icon = SelectedModelIcon(c);
            return icon != null ? icon.rectTransform : null;
        }

        private static void AddToggleButton(ImmigrantScreen screen, ITelepadDeliverableContainer container)
        {
            if (ButtonTemplate == null || !CarePackagesEnabled())
                return;

            GameObject host = container.GetGameObject();
            KButton btn = Util.KInstantiateUI<KButton>(ButtonTemplate.gameObject, host, true);
            btn.name = ToggleButtonName;
            btn.ClearOnClick();

            var le = btn.GetComponent<LayoutElement>();
            if (le == null)
                le = btn.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;

            var fitter = btn.GetComponent<ContentSizeFitter>();
            if (fitter != null)
                fitter.enabled = false;

            // Same row as the card's reshuffle button (which sits above the card's top-right corner), but on the left;
            // TopRowFitter shrinks it so it never runs into the reshuffle button or the pickers next to it.
            bool isDupe = container is CharacterContainer;
            KButton reshuffle = isDupe ? CharacterReshuffleButton((CharacterContainer)container) : CarePackageReshuffleButton((CarePackageContainer)container);
            var rt = btn.rectTransform();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            if (reshuffle != null)
            {
                var r = reshuffle.rectTransform();
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, r.anchoredPosition.y + (0.5f - r.pivot.y) * r.sizeDelta.y);
                rt.sizeDelta = new Vector2(120f, 32f);
            }
            else
            {
                rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(0f, 6f);
                rt.sizeDelta = new Vector2(120f, 32f);
            }

            var rowFitter = btn.gameObject.AddComponent<TopRowFitter>();
            rowFitter.card = host.rectTransform();
            if (reshuffle != null)
                rowFitter.avoid.Add(reshuffle.rectTransform());
            if (container is CharacterContainer cc)
            {
                DropDown archetype = ArchetypeDropDown(cc);
                DropDown model = ModelDropDown(cc);
                if (archetype != null)
                    rowFitter.avoid.Add(archetype.rectTransform());
                if (model != null)
                    rowFitter.avoid.Add(model.rectTransform());
                RectTransform modelIcon = ModelIconRect(cc);
                if (modelIcon != null)
                    rowFitter.avoid.Add(modelIcon);
            }
            else
            {
                var picker = host.transform.Find(CarePackagePicker.PickerName);
                if (picker is RectTransform pickerRt)
                    rowFitter.avoid.Add(pickerRt);
            }

            var label = btn.GetComponentInChildren<LocText>();
            if (label != null)
                SetFixedText(label, isDupe ? STRINGS.UI.IMMIGRANTSCREEN.TOGGLE_TO_ITEM.TEXT : STRINGS.UI.IMMIGRANTSCREEN.TOGGLE_TO_DUPE.TEXT, autoSize: true);
            var tooltip = btn.GetComponent<ToolTip>();
            if (tooltip != null)
                tooltip.SetSimpleTooltip(isDupe ? STRINGS.UI.IMMIGRANTSCREEN.TOGGLE_TO_ITEM.TOOLTIP : STRINGS.UI.IMMIGRANTSCREEN.TOGGLE_TO_DUPE.TOOLTIP);

            btn.onClick += () => SwapSlot(screen, container);
        }

        /// <summary>
        /// Buttons cloned from "Reject All" carry its LocText key; if the clone wakes up later (the screen is still
        /// hidden when the cards are built) LocText.Awake re-applies the key and the label turns back into "Reject All".
        /// </summary>
        private static void SetFixedText(LocText label, string text, bool autoSize)
        {
            label.key = "";
            label.text = text;
            if (autoSize)
            {
                label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                label.fontSizeMax = label.fontSize;
                label.fontSizeMin = Mathf.Min(8f, label.fontSize);
                label.enableAutoSizing = true;
            }
        }

        private static void SwapSlot(ImmigrantScreen screen, ITelepadDeliverableContainer old)
        {
            var list = Containers(screen);
            int slot = list?.IndexOf(old) ?? -1;
            if (slot < 0)
                return;

            bool wasDupe = old is CharacterContainer;
            GameObject oldGo = old.GetGameObject();
            int sibling = oldGo.transform.GetSiblingIndex();

            DeselectIfSelected(screen, old);
            DetachReplacedHandler(screen, old);
            RemoveFromStaticList(old);

            var created = CreateContainer(screen, !wasDupe);
            created.GetGameObject().transform.SetSiblingIndex(sibling);
            list[slot] = created;

            oldGo.SetActive(false);
            UnityEngine.Object.Destroy(oldGo);

            SlotLayout.Set(slot, !wasDupe);
            UpdateCounts(screen);
        }

        private static void DeselectIfSelected(ImmigrantScreen screen, ITelepadDeliverableContainer c)
        {
            ITelepadDeliverable d = null;
            if (c is CharacterContainer cc)
                d = cc.Stats;
            else if (c is CarePackageContainer cp)
                d = cp.carePackageInstanceData;
            if (d != null && screen.IsSelected(d))
                c.DeselectDeliverable();
        }

        /// <summary>Neither container removes its OnReplacedEvent handler on cleanup; do it so a destroyed card is never called.</summary>
        private static void DetachReplacedHandler(ImmigrantScreen screen, ITelepadDeliverableContainer c)
        {
            if (screen.OnReplacedEvent == null)
                return;
            MethodInfo m = AccessTools.Method(c.GetType(), "OnReplacedEvent", new[] { typeof(ITelepadDeliverable) });
            if (m == null)
                return;
            var handler = (Action<ITelepadDeliverable>)Delegate.CreateDelegate(typeof(Action<ITelepadDeliverable>), c, m);
            screen.OnReplacedEvent = (Action<ITelepadDeliverable>)Delegate.Remove(screen.OnReplacedEvent, handler);
        }

        /// <summary>Both container types keep a static list used for duplicate checks; drop the card we are about to destroy.</summary>
        private static void RemoveFromStaticList(ITelepadDeliverableContainer c)
        {
            FieldInfo f = AccessTools.Field(c.GetType(), "containers");
            if (f != null && f.IsStatic && f.GetValue(null) is IList staticList)
                staticList.Remove(c);
        }

        private static void UpdateCounts(ImmigrantScreen screen)
        {
            int dupes = 0, packages = 0;
            foreach (var c in Containers(screen))
            {
                if (c is CharacterContainer)
                    dupes++;
                else
                    packages++;
            }
            NumberOfDuplicantOptions(screen) = dupes;
            NumberOfCarePackageOptions(screen) = packages;
        }

        internal static KButton MakeReshuffleAllButton(KButton rejectButton, KButton proceedButton)
        {
            KButton btn = Util.KInstantiateUI<KButton>(rejectButton.gameObject, proceedButton.transform.parent.gameObject, true);
            btn.name = "RePrintFixed_ReshuffleAll";
            btn.ClearOnClick();
            btn.transform.SetAsFirstSibling();
            var label = btn.GetComponentInChildren<LocText>();
            if (label != null)
                SetFixedText(label, STRINGS.UI.IMMIGRANTSCREEN.RESHUFFLEALLBTN.TEXT, autoSize: false);
            KImage image = btn.GetComponent<KImage>();
            KImage proceedImage = proceedButton.GetComponent<KImage>();
            if (image != null && proceedImage != null)
            {
                image.colorStyleSetting = proceedImage.colorStyleSetting;
                image.ApplyColorStyleSetting();
            }
            return btn;
        }

        /// <summary>
        /// DropDown.Update closes the list on any mouse press it thinks is outside the list, using the HUD canvas scale.
        /// On the printing pod that test can misfire and close the list before the entry's click lands, so the
        /// Standard/Bionic choice "does nothing". Ask Unity directly whether the press is inside the list.
        /// </summary>
        internal static bool IsPressOnOpenButton(DropDown dd)
        {
            var screen = ImmigrantScreen.instance;
            if (screen == null || dd.openButton == null || !dd.transform.IsChildOf(screen.transform))
                return false;
            var rt = dd.openButton.rectTransform();
            Canvas canvas = rt.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            return RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, cam);
        }

        internal static bool IsPressInsideOpenList(DropDown dd)
        {
            var screen = ImmigrantScreen.instance;
            if (screen == null || dd.scrollRect == null || !dd.transform.IsChildOf(screen.transform))
                return false;
            var rt = dd.scrollRect.GetComponent<RectTransform>();
            if (rt == null)
                return false;
            Canvas canvas = rt.GetComponentInParent<Canvas>();
            Camera cam = null;
            if (canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                cam = canvas.rootCanvas.worldCamera;
            Vector2 mouse = Input.mousePosition;
            if (RectTransformUtility.RectangleContainsScreenPoint(rt, mouse, cam))
                return true;

            // Rows can be taller than the list frame (the Standard/Bionic rows are), so rows near the bottom stick out
            // of it. A press on any row counts as inside.
            Transform content = dd.contentContainer;
            if (content == null)
                return false;
            if (content is RectTransform contentRt && RectTransformUtility.RectangleContainsScreenPoint(contentRt, mouse, cam))
                return true;
            for (int i = 0; i < content.childCount; i++)
            {
                if (content.GetChild(i) is RectTransform row && row.gameObject.activeInHierarchy
                    && RectTransformUtility.RectangleContainsScreenPoint(row, mouse, cam))
                    return true;
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(ImmigrantScreen), "OnPrefabInit")]
    internal static class ImmigrantScreen_OnPrefabInit_Patch
    {
        private static void Postfix(ImmigrantScreen __instance, KButton ___rejectButton, KButton ___proceedButton)
        {
            PrintingPod.ButtonTemplate = ___rejectButton;
            PrintingPod.MakeReshuffleAllButton(___rejectButton, ___proceedButton).onClick += () => PrintingPod.ReshuffleAll(__instance);
        }
    }

    /// <summary>Reject skips the "are you sure" dialog (original RePrint behaviour).</summary>
    [HarmonyPatch(typeof(ImmigrantScreen), "OnSpawn")]
    internal static class ImmigrantScreen_OnSpawn_Patch
    {
        private static void Postfix(ImmigrantScreen __instance)
        {
            object confirm = Traverse.Create(__instance).Field("confirmRejectionBtn").Field("onClick").GetValue();
            Traverse.Create(__instance).Field("rejectButton").Field("onClick").SetValue(confirm);
        }
    }

    [HarmonyPatch(typeof(CharacterSelectionController), "InitializeContainers")]
    internal static class CharacterSelectionController_InitializeContainers_Patch
    {
        private static bool Prefix(CharacterSelectionController __instance)
        {
            if (!(__instance is ImmigrantScreen screen))
                return true;
            PrintingPod.InitializeContainers(screen);
            return false;
        }
    }

    [HarmonyPatch(typeof(ImmigrantScreen), "Initialize")]
    internal static class ImmigrantScreen_Initialize_Patch
    {
        private static void Postfix(ImmigrantScreen __instance) => PrintingPod.EnableReshuffling(__instance);
    }

    [HarmonyPatch(typeof(ImmigrantScreen), nameof(ImmigrantScreen.DebugShuffleOptionsInstant))]
    internal static class ImmigrantScreen_DebugShuffleOptionsInstant_Patch
    {
        private static void Postfix(ImmigrantScreen __instance) => PrintingPod.EnableReshuffling(__instance);
    }

    [HarmonyPatch(typeof(DropDown), "Update")]
    internal static class DropDown_Update_Patch
    {
        private static bool Prefix(DropDown __instance)
        {
            // A press on the list, or on the dropdown's own button (whose click then closes it), must not be treated
            // as a press outside: otherwise the list closes on press and the button's click reopens it.
            if (__instance.open && Input.GetMouseButtonDown(0)
                && (PrintingPod.IsPressInsideOpenList(__instance) || PrintingPod.IsPressOnOpenButton(__instance)))
                return false;
            return true;
        }
    }
}

namespace RePrintFixed
{
    /// <summary>Diagnostics for printing pod dropdowns (written to Player.log).</summary>
    [HarmonyPatch(typeof(DropDown), nameof(DropDown.Open))]
    internal static class DropDown_Open_Patch
    {
        private static void Postfix(DropDown __instance)
        {
            var screen = ImmigrantScreen.instance;
            if (screen == null || !__instance.transform.IsChildOf(screen.transform))
                return;
            var sr = __instance.scrollRect;
            if (sr == null)
                return;

            // Collect what could hide the list before forcing it visible (for the log).
            var info = new System.Text.StringBuilder();
            Transform t = sr.transform;
            info.Append($"localPos={t.localPosition} lossyScale={t.lossyScale}");
            foreach (var cv in sr.GetComponentsInChildren<Canvas>(true))
                info.Append($" canvas[{cv.name} override={cv.overrideSorting} order={cv.sortingOrder} layer={cv.sortingLayerName}]");
            foreach (var cg in sr.GetComponentsInParent<CanvasGroup>(true))
                info.Append($" groupUp[{cg.name} a={cg.alpha}]");
            foreach (var cg in sr.GetComponentsInChildren<CanvasGroup>(true))
                info.Append($" group[{cg.name} a={cg.alpha}]");

            // Force the list to draw on top of the printing pod, fully opaque.
            t.SetAsLastSibling();
            Vector3 lp = t.localPosition;
            if (lp.z != 0f)
                t.localPosition = new Vector3(lp.x, lp.y, 0f);
            foreach (var cv in sr.GetComponentsInChildren<Canvas>(true))
                cv.overrideSorting = false;
            foreach (var cg in sr.GetComponentsInChildren<CanvasGroup>(true))
            {
                cg.alpha = 1f;
                cg.blocksRaycasts = true;
                cg.interactable = true;
            }

            // Like Unity's own Dropdown: give the list its own canvas sorted above everything on the printing pod
            // (duplicant portraits are drawn on override-sorted canvases that would otherwise cover it).
            int top = 0;
            Canvas root = screen.GetComponentInParent<Canvas>()?.rootCanvas;
            if (root != null)
                top = root.sortingOrder;
            foreach (var cv in screen.GetComponentsInChildren<Canvas>(true))
                if (cv.overrideSorting && cv.gameObject != sr)
                    top = Mathf.Max(top, cv.sortingOrder);
            Canvas listCanvas = sr.GetComponent<Canvas>();
            if (listCanvas == null)
                listCanvas = sr.AddComponent<Canvas>();
            listCanvas.overrideSorting = true;
            if (root != null)
                listCanvas.sortingLayerID = root.sortingLayerID;
            listCanvas.sortingOrder = top + 10;
            if (sr.GetComponent<GraphicRaycaster>() == null)
                sr.AddComponent<GraphicRaycaster>();
            info.Append($" -> listOrder={listCanvas.sortingOrder}");

            Debug.Log($"[RePrintFixed] dropdown open: {__instance.name} popupParent={t.parent?.name} popupActive={sr.activeInHierarchy} " +
                      $"popupPos={t.position} rows={__instance.contentContainer?.childCount} {info}");
        }
    }

    [HarmonyPatch(typeof(DropDown), nameof(DropDown.Close))]
    internal static class DropDown_Close_Patch
    {
        private static void Prefix(DropDown __instance)
        {
            var screen = ImmigrantScreen.instance;
            if (!__instance.open || screen == null || !__instance.transform.IsChildOf(screen.transform))
                return;
            var c = new Vector3[4];
            string frame = "?", content = "?";
            if (__instance.scrollRect != null)
            {
                __instance.scrollRect.rectTransform().GetWorldCorners(c);
                frame = $"{c[0]}..{c[2]}";
            }
            if (__instance.contentContainer is RectTransform crt)
            {
                crt.GetWorldCorners(c);
                content = $"{c[0]}..{c[2]}";
            }
            Debug.Log($"[RePrintFixed] dropdown close: {__instance.name} frame={Time.frameCount} mouseDown={Input.GetMouseButtonDown(0)} " +
                      $"mouse={Input.mousePosition} listFrame={frame} rows={content}");
        }
    }
}
