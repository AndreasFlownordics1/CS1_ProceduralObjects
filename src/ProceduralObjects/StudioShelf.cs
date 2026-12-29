using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>Keeping things to use in other cities, and putting them in this one.</summary>
    public sealed partial class Studio
    {
        private Shelf _shelf;

        /// <summary>What the player has kept, and what came from the Workshop.</summary>
        public Shelf Shelf { get { return _shelf ?? (_shelf = new Shelf(delegate { return Drawing; }, Path.Combine(City.Folder, "Small"))); } }

        // Keeping

        /// <summary>A name to begin with for what is chosen. Nothing else that was kept has it.</summary>
        public string NameToKeep
        {
            get
            {
                StoredObject main = Editor.Main;
                foreach (StoredObject o in Editor.Chosen) if (o.InGroup && o.Group == StoredObject.Root) main = o;
                string name = NameOf(main), free = name;
                for (int i = 2; Shelf.Named(free) != null; i++) free = name + " " + i;
                return free;
            }
        }

        /// <summary>Keeps a copy of what is chosen under a name. When something else has it, the player is asked first.</summary>
        public void Keep(string name)
        {
            name = name.Trim();
            if (name.Length == 0 || Editor.Main == null || Editor.IsFixed) return;
            Editor.End();
            Kept old = Shelf.Named(name);
            if (old == null) Keep(name, null);
            else _controller.Ask(string.Format(Text.KeepAsk, old.Name), Text.KeepYes, delegate { if (Editor.Main != null) Keep(name, old); });
        }

        private void Keep(string name, Kept over)
        {
            Parcel p = Parcel.Of(name, Editor.Chosen);
            float above = Foot.y - FootingOf(Editor.Chosen).From(Foot).At(Foot);
            if (Mathf.Abs(above) > Footing.Hangs) p.Above = above;
            if (over != null) p.Instead = over.Instead;
            if (!Try(delegate { Shelf.Add(Kept.Write(Library.Things, p, IsSurface, over)); })) return;
            Say(string.Format(Text.KeptAs, name));
        }

        private bool IsSurface(StoredObject o)
        {
            Asset asset = Drawing.Find(o);
            return asset != null && asset.Bent;
        }

        /// <summary>Does something with a file, and tells the player when that cannot be done.</summary>
        private bool Try(Action act)
        {
            try { act(); return true; }
            catch (IOException e) { Say(string.Format(Text.FileFailed, e.Message)); Log.Write(e.ToString()); }
            catch (UnauthorizedAccessException e) { Say(string.Format(Text.FileFailed, e.Message)); Log.Write(e.ToString()); }
            return false;
        }

        // What was kept

        public void Rename(Kept k, string name)
        {
            name = name.Trim();
            if (name.Length > 0 && name != k.Name) Try(delegate { k.Rename(name); });
            Shelf.Look();
        }

        public void AskDelete(Kept k)
        {
            _controller.Ask(string.Format(Text.DeleteKeptAsk, k.Name), Text.DeleteYes, delegate
            {
                Try(k.Delete);
                Shelf.Look();
            });
        }

        /// <summary>Whether something is used each time the player makes an object of the asset that leads it.</summary>
        public void UseInstead(Kept k, bool on)
        {
            Kept other = on ? Shelf.InsteadOf(k.Leader) : null;
            // Only one of them can.
            Try(delegate
            {
                if (other != null && other != k && other.IsOwn) other.Use(null);
                k.Use(on ? k.Leader : null);
            });
            Shelf.Look();
        }

        // Putting it in the city

        /// <summary>Puts something in the city, and chooses it.</summary>
        /// <param name="home">Where it stood in the city it comes from. Otherwise it is put where the player looks.</param>
        public void Fetch(Kept k, bool home)
        {
            Parcel p = null;
            if (!Try(delegate { p = k.Read(); })) return;
            List<StoredObject> here = p.Objects.FindAll(Drawing.CanShow);
            Action put = delegate
            {
                Transform eye = Camera.main.transform;
                Fetch(here, home ? Vector3.zero : FootingOf(here).Put(PlaceOn(new Ray(eye.position, eye.forward), Floats(here)), p.Above) - FootOf(here));
                if (home) FlyTo(_handles.All);
            };
            if (here.Count == p.Objects.Count && here.Count > 0) put();
            else _controller.TellLacks(k.Name, Shelf.Lacks(p.Objects), p.Lost, here.Count == 0 ? null : put);
        }

        private void Fetch(List<StoredObject> objects, Vector3 move)
        {
            Editor.Put(Text.StepFetch, Copies(objects, move), null);
            _panel.Show(Page.Move);
            Measure();
        }

        /// <summary>Where objects stand that do not have to be in the city: under the middle of them, at the height of the lowest.</summary>
        private Vector3 FootOf(List<StoredObject> objects)
        {
            List<Handles.Box> boxes = objects.ConvertAll<Handles.Box>(delegate(StoredObject o) { Asset asset = Drawing.Find(o); return Around(Sizing.Box(o, asset), asset, Editor.At(o), Editor.Facing(o), new Slope()); });
            Vector3 foot = Together(boxes).Middle;
            for (int i = 0; i < objects.Count; i++)
            {
                Vector3 own = Editor.At(objects[i]) + Sizing.Foot(objects[i], Drawing.Find(objects[i]));
                if (objects.Count == 1) return own;
                foot.y = Mathf.Min(foot.y, own.y);
            }
            return foot;
        }

        /// <summary>Takes the camera to a place, as far away as it takes to see all of it.</summary>
        private static void FlyTo(Handles.Box b)
        {
            CameraController camera = ToolsModifierControl.cameraController;
            if (camera == null) return;
            // It would stay with what it follows.
            camera.ClearTarget();
            camera.m_targetPosition = b.Middle;
            // From low down, houses and hills would hide it.
            camera.m_targetAngle.y = Mathf.Max(camera.m_targetAngle.y, LowestFlight);
            camera.m_targetSize = Mathf.Clamp(NearestFlight + 3f * b.Half.magnitude, 2f * NearestFlight, FarthestFlight);
        }

        private const float NearestFlight = 40f, FarthestFlight = 1500f, LowestFlight = 35f;

        /// <summary>Puts what the player uses instead of an asset where the mouse points. The part of it that is made from the asset stands and faces as the asset would.</summary>
        /// <returns>False when nothing is used instead of it, or when that cannot be shown here.</returns>
        private bool FetchInstead(string asset, Quaternion turn)
        {
            if (!Settings.Has(Function.Keep)) return false;
            Kept k = Shelf.InsteadOf(asset);
            Parcel p = null;
            if (k == null || !Try(delegate { p = k.Read(); })) return false;
            List<StoredObject> here = p.Objects.FindAll(Drawing.CanShow);
            if (here.Count == 0) return false;
            StoredObject lead = here.Find(delegate(StoredObject o) { return o.Asset == asset && o.InGroup && o.Group == StoredObject.Root; }) ?? here.Find(delegate(StoredObject o) { return o.Asset == asset; }) ?? here[0];
            Quaternion by = turn * Quaternion.Inverse(Heading(Editor.Facing(lead)));
            Vector3 around = Editor.At(lead);
            foreach (StoredObject o in here)
            {
                Vector3 at = around + by * (Editor.At(o) - around);
                Quaternion q = by * Editor.Facing(o);
                o.Position = new float[] { at.x, at.y, at.z };
                o.Rotation = new float[] { q.x, q.y, q.z, q.w };
            }
            Vector3 foot = FootOf(here);
            Fetch(here, FootingOf(here).Put(Pointed(ArePainted(here), Floats(here)), p.Above) - new Vector3(around.x, foot.y, around.z));
            return true;
        }
    }
}
