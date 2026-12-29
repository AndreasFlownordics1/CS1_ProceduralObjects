using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>What the keys do while the panel is open.</summary>
    public sealed partial class Studio
    {
        public Keys Keys { get { return _controller.Keys; } }

        /// <summary>Does what a key is for.</summary>
        /// <returns>False when it is for nothing here, so the game can have it.</returns>
        public bool Do(Press p)
        {
            if (DoOutline(p)) return true;
            Command? found = Keys.Find(p);
            // The keys that open the panel, and that make an object of what is in the hand, work in the whole city, so they have been heard already.
            if (found == null || found == Command.Open || found == Command.Make || !IsOn(found.Value)) return false;
            Command c = found.Value;
            // What is being dragged stays in the hand.
            if (_hand.IsBusy || Pen.IsHeld) return true;
            Say(null);
            if (Outline != null)
            {
                if (c >= Command.Left && c <= Command.Away) return false;
                if (c != Command.Undo && c != Command.Redo) FinishOutline();
            }
            if (DoText(c, p) || DoShape(c)) return true;
            if (c >= Command.Left && c <= Command.Away)
            {
                Press usual = Keys[c];
                return !Shortcuts.MoveCamera(p.Key) && _panel.Step(c - Command.Left, p.Shift && !usual.Shift, p.Alt && !usual.Alt);
            }
            if (c == Command.Measure) { if (Ruler == null) StartMeasuring(); else StopMeasuring(); return true; }
            if (c >= Command.Move && c <= Command.More) { _panel.Show((Page)(c - Command.Move)); return true; }
            switch (c)
            {
                case Command.Undo: Undo(); return true;
                case Command.Redo: Redo(); return true;
                case Command.Copy: Pick(); return true;
                case Command.Put: PutDown(); return true;
                case Command.All: ChooseAll(); return true;
                case Command.Follow:
                    Settings.Follow = (Settings.Follow + 1) % Text.FollowsNow.Length;
                    SaveSoon();
                    Say(Text.FollowsNow[Settings.Follow]);
                    _panel.Refresh();
                    return true;
            }
            // The rest changes what is chosen.
            if (Editor.Main == null || Editor.IsFixed) return true;
            Editor.End();
            if (c == Command.Upright) _panel.StandUp();
            else if (c >= Command.SameHeight && c <= Command.SlopeAndLean) { if (!IsSeveral || !LineUp((Order)(c - Command.SameHeight))) Say(Text.TooFew); }
            else switch (c)
            {
                case Command.Delete: AskDelete(); break;
                case Command.Beside: Copy(); break;
                case Command.Replace: if (HasClip) PutInPlace(); else Say(NothingPicked); break;
                case Command.OnceMore: OnceMore(); break;
                case Command.PutOnGround: PutOnGround(); break;
                case Command.Mirror: Mirror(); break;
                case Command.Shuffle: if (IsSeveral) ThrowAgain(); break;
                case Command.Group: if (IsSeveral) MakeGroup(); break;
                case Command.TakeApart: if (Editor.Main.InGroup) TakeApart(); break;
            }
            Editor.End();
            return true;
        }

        /// <summary>The keys for undo and redo, also while the player writes on something.</summary>
        /// <returns>False when it is another key.</returns>
        public bool TakesBack(Press p)
        {
            Command? found = Keys.Find(p);
            if (found == Command.Undo) Undo(); else if (found == Command.Redo) Redo(); else return false;
            return true;
        }

        /// <summary>A key for something that the player has turned off does nothing.</summary>
        private bool IsOn(Command c)
        {
            Settings s = Settings;
            if (c >= Command.Move && c <= Command.More) return s.Has((Function)(c - Command.Move));
            if (c == Command.Upright) return s.Has(Function.Turn) || s.Has(Function.LineUp);
            if (c >= Command.SameHeight && c <= Command.SlopeAndLean) return s.Has(Function.LineUp);
            switch (c)
            {
                case Command.PutOnGround: case Command.Follow: return s.Has(Function.Move);
                case Command.Mirror: return s.Has(Function.Size);
                case Command.Shuffle: return s.Has(Function.Differ);
                case Command.Group: case Command.TakeApart: return s.Has(Function.Groups);
                case Command.Measure: return s.Has(Function.Measure);
                default: return true;
            }
        }

        /// <summary>Chooses everything the mouse can choose, wherever it is in the city.</summary>
        private void ChooseAll()
        {
            Predicate<StoredObject> wanted = Wanted;
            Dictionary<uint, bool> hidden = new Dictionary<uint, bool>();
            foreach (StoredLayer l in _record.Layers) if (l.Hidden) hidden[l.Id] = true;
            Editor.Choose(Whole(_record.Objects.FindAll(delegate(StoredObject o) { return Drawing.AssetOf(o) != null && !hidden.ContainsKey(o.Layer) && (wanted == null || wanted(o)); })));
        }

        /// <summary>Takes what is chosen out of the city. When it is as much as the player has said in the settings, they are asked first.</summary>
        public void AskDelete()
        {
            int n = Editor.Chosen.Count, from = Settings.AskFrom;
            if (n == 0 || Editor.IsFixed) return;
            if (from == 0 || n < from) { Delete(); return; }
            _controller.Ask(string.Format(Text.DeleteAsk, n == 1 ? NameOf(Editor.Main) : MissingList.Objects(n)), Text.DeleteYes, Delete);
        }

        // Words that name a key

        private string Picked { get { string key = Keys.Name(Command.Put); return key == null ? Text.PickedNoKey : string.Format(Text.Picked, key); } }
        private string NothingPicked { get { string key = Keys.Name(Command.Copy); return key == null ? Text.NothingPickedNoKey : string.Format(Text.NothingPicked, key); } }
    }
}
