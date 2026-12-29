using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>The page with everything that is needed less often. Its lines show how it is now, and fold out when they are clicked.</summary>
    public sealed partial class Panel
    {
        private const float Tuck = 12, FoldGap = 8;
        /// <summary>The lines that fold out. Only one is open at a time, or the panel would be taller than the screen.</summary>
        private const int FarFold = 0, LayerFold = 1, GroupFold = 2, LineFold = 3, RowFold = 4, DifferFold = 5, TakeFold = 6, CityFold = 7, MovementFold = 8;
        /// <summary>The line that is folded out, or -1.</summary>
        private int _open = -1;

        private void BuildMore(View v)
        {
            AddChoices(v, 0, Text.SeenWhen, Text.Times, Text.TimesHelp, delegate { return E.Main.Visibility; }, delegate(int i) { E.Do(Text.StepLook, delegate(StoredObject o) { o.Visibility = i; }); E.End(); }, null);
            AddSwitch(v, FoldGap, Text.Shadow, Text.ShadowHelp, delegate { return !E.Main.NoShadow; }, delegate(bool on) { E.Do(Text.StepLook, delegate(StoredObject o) { o.NoShadow = !on; }); E.End(); }, delegate { return !IsDecal; });
            AddSwitch(v, FoldGap, Text.Glow, Text.GlowHelp, delegate { return E.Main.Glow; }, _studio.SetGlow, delegate { return _studio.CanGlow; });
            AddSwitch(v, FoldGap, Text.OnSlopes, Text.OnSlopesHelp, delegate { return E.Main.Follows; }, _studio.SetFollows, delegate { return _studio.CanFollow; });
            AddSwitch(v, FoldGap, Text.Foundation, Text.FoundationHelp, delegate { return E.Main.Follows; }, _studio.SetFollows, delegate { return _studio.HasFoundation; });
            AddSwitch(v, FoldGap, Text.OnWaves, Text.OnWavesHelp, delegate { return E.Main.Follows; }, _studio.SetFollows, delegate { return _studio.CanSail; });
            AddSwitch(v, FoldGap, Text.OnlyGround, Text.OnlyGroundHelp, delegate { return IsDecal && Sizing.IsFlat(E.Main, _studio.Drawing.AssetOf(E.Main)); }, _studio.SetFlat, delegate { return IsDecal && CanSize(); });
            AddRule(v);

            AddFold(v, FoldGap, FarFold, Text.SeenFrom, Text.SeenFromHelp, delegate { return Distance(E.Main); });
            AddRow(v, FoldGap, new Number
            {
                Name = Text.SeenFrom, Help = Text.SeenFromHelp, Measure = Measure.Length, Way = Number.Ways.Growing, From = 50f, To = 16000f, Least = 10f, Most = 16000f, Step = 10f, Decimals = 0,
                Read = delegate { return Mathf.Min(16000f, E.Main.RenderDistance); },
                Write = delegate(float d) { E.Do(Text.StepLook, delegate(StoredObject o) { o.RenderDistance = d; o.FixedRenderDistance = true; }); }
            }, IsOpened(FarFold));
            AddButtons(v, FoldGap, IsOpened(FarFold), new string[] { Text.BySize, Text.FromEverywhere }, new string[] { Text.BySizeHelp, Text.FromEverywhereHelp }, _studio.SeenBySize,
                delegate { E.Do(Text.StepLook, delegate(StoredObject o) { o.RenderDistance = Drawing.Always; o.FixedRenderDistance = true; }); E.End(); });

            if (S.Has(Function.Layers))
            {
                AddFold(v, FoldGap, LayerFold, Text.Layer, Text.LayerHelp, delegate { return _studio.LayerNow; });
                BuildLayerChoice(v, IsOpened(LayerFold));
            }
            if (S.Has(Function.Groups)) BuildGroup(v);
            int before = v.Parts.Count;
            if (S.Has(Function.Movement)) BuildMovement(v);
            int after = v.Parts.Count;
            AddRule(v);

            Func<bool> light = delegate { Asset a = _studio.Drawing.AssetOf(E.Main); return a != null && a.Form != null && !a.Bent && !a.Decal; };
            AddChoices(v, Between, Text.Edges, Text.EdgeNames, Text.EdgesHelp, delegate { return _studio.EdgesNow; }, _studio.SetEdges, light);
            AddSwitch(v, FoldGap, Text.InsideOut, Text.InsideOutHelp, delegate { return E.Main.Flipped; }, delegate(bool on) { E.Do(Text.StepShape, delegate(StoredObject o) { o.Flipped = on; }); E.End(); }, light);
            BuildBlender(v);
            AddButtons(v, Between, delegate { return _studio.HasClip; }, new string[] { Text.Replace }, new string[] { Text.ReplaceHelp }, _studio.PutInPlace);
            BuildKeep(v);
            // There is much to choose for how something moves, so everything else makes room for it.
            for (int i = 0; i < v.Parts.Count; i++)
            {
                if (i >= before && i < after) continue;
                Func<bool> needed = v.Parts[i].Needed;
                v.Parts[i].Needed = delegate { return _open != MovementFold && (needed == null || needed()); };
            }
        }

        private void BuildGroup(View v)
        {
            AddFold(v, FoldGap, GroupFold, Text.Group, Text.GroupHelp, delegate { return _studio.GroupNow; });
            Func<bool> grouped = delegate { return _open == GroupFold && E.Main.InGroup; };
            AddButtons(v, FoldGap, delegate { return _open == GroupFold && _studio.IsSeveral; }, new string[] { Text.MakeGroup }, new string[] { Text.MakeGroupHelp }, _studio.MakeGroup);
            AddButtons(v, FoldGap, delegate { return grouped() && _studio.IsWholeGroup; }, new string[] { Text.TakeApart }, new string[] { Text.TakeApartHelp }, _studio.TakeApart);
            AddButtons(v, FoldGap, delegate { return grouped() && !_studio.IsWholeGroup; }, new string[] { Text.TakeOut }, new string[] { Text.TakeOutHelp }, _studio.TakeApart);
            AddButtons(v, FoldGap, delegate { return grouped() && E.Chosen.Count == 1 && E.Main.Group != StoredObject.Root; }, new string[] { Text.Lead }, new string[] { Text.LeadHelp }, _studio.Lead);
        }

        private Func<bool> IsOpened(int fold) { return delegate { return _open == fold; }; }

        /// <summary>A line that shows how something is now, and folds out what can change it.</summary>
        private Part AddFold(View v, float gap, int fold, string name, string help, Func<string> value)
        {
            return AddLine(v, gap, name, help, value, delegate { return _open == fold ? UiKit.Down : UiKit.Next; }, delegate { _open = _open == fold ? -1 : fold; Refresh(); }, null);
        }

        private static string Distance(StoredObject o)
        {
            if (o.RenderDistance >= Drawing.Always) return Text.Unlimited;
            string far = Units.Far(o.RenderDistance);
            return o.FixedRenderDistance ? far : far + ", " + Text.BySize.ToLowerInvariant();
        }

        /// <summary>All layers of the city to choose from, and a button for a new one.</summary>
        private void BuildLayerChoice(View v, Func<bool> needed)
        {
            List<StoredLayer> layers = _studio.Record.Layers;
            Part part = AddPart(v, FoldGap, MostLayers * LineHigh, delegate { return needed() && layers.Count > 0; });
            UIButton[] rows = new UIButton[MostLayers];
            Scroller scroller = null;
            // The first one is for no layer at all.
            Action fill = delegate
            {
                for (int i = 0; i < MostLayers; i++)
                {
                    int at = scroller.First + i - 1;
                    rows[i].isVisible = at < layers.Count;
                    if (at >= layers.Count) continue;
                    rows[i].text = at < 0 ? Text.NoLayer : _kit.Fit(layers[at].Name ?? "", 13, false, Inner - 2 * Tuck - 10);
                    UiKit.Choose(rows[i], _studio.IsInLayer(at < 0 ? 0u : layers[at].Id));
                }
            };
            for (int i = 0; i < MostLayers; i++)
            {
                int row = i;
                rows[i] = _kit.Button(part.Panel, "", 13, Tuck - 8, i * LineHigh, Inner - 2 * Tuck + 16, LineHigh, delegate { int at = scroller.First + row - 1; _studio.PutInLayer(at < 0 ? 0u : layers[at].Id); });
                rows[i].textHorizontalAlignment = UIHorizontalAlignment.Left;
                _kit.Inset(rows[i], 8, 8);
            }
            scroller = new Scroller(_kit, part.Panel, Inner, LineHigh, MostLayers, 1, fill);
            v.Refresh.Add(delegate
            {
                int many = Math.Min(MostLayers, layers.Count + 1);
                part.High = many * LineHigh;
                if (_open == LayerFold) scroller.Show(layers.Count + 1, many, false);
            });
            v.Tick += scroller.Tick;
            // The row of a layer, counted with the one for no layer at all.
            Action<int> name = delegate(int at)
            {
                Refresh();
                scroller.See(at + 1);
                uint id = layers[at].Id;
                Name(rows[at + 1 - scroller.First], layers[at].Name, delegate(string n) { _studio.NameLayer(id, n); });
            };
            Func<bool> inside = delegate { return E.Main.Layer != 0 && _studio.IsInLayer(E.Main.Layer); };
            Action add = delegate { name(_studio.NewLayer()); };
            AddButtons(v, FoldGap, delegate { return needed() && !inside(); }, new string[] { Text.NewLayer }, new string[] { Text.NewLayerHelp }, add);
            AddButtons(v, FoldGap, delegate { return needed() && inside(); }, new string[] { Text.NewLayer, Text.Rename }, new string[] { Text.NewLayerHelp, Text.RenameHelp }, add,
                delegate { name(layers.FindIndex(delegate(StoredLayer l) { return l.Id == E.Main.Layer; })); });
        }
    }
}
