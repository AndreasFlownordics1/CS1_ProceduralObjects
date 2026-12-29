using System;
using System.Collections;
using System.Globalization;
using ColossalFramework.UI;
using ICities;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>The page in the game's own options. It works both in the main menu and in a city.</summary>
    public static class OptionsPage
    {
        /// <summary>
        /// The game only asks for the page once, before the city is there, and shows the same one every time. By then the panel can have changed
        /// something, so the page is made anew when it no longer tells the truth.
        /// </summary>
        public static void Build(UIHelperBase helper)
        {
            string told = State;
            Fill(helper);
            UIComponent page = (UIComponent)((UIHelper)helper).self;
            page.eventVisibilityChanged += delegate(UIComponent c, bool visible)
            {
                if (!visible || told == State) return;
                told = State;
                page.StartCoroutine(Again(page));
            };
        }

        private static string State
        {
            get
            {
                Controller c = Controller.Current;
                return Now.Whole() + (c == null ? "" : c.Missing == null ? "city" : "missing");
            }
        }

        private static IEnumerator Again(UIComponent page)
        {
            // Its parts are being told just now that they can be seen, so none of them can go away before that is over.
            yield return null;
            for (int i = page.components.Count - 1; i >= 0; i--)
            {
                UIComponent c = page.components[i];
                page.RemoveUIComponent(c);
                UnityEngine.Object.Destroy(c.gameObject);
            }
            Fill(new UIHelper(page));
        }

        private static void Fill(UIHelperBase helper)
        {
            Settings now = Now;
            Units.Use(now);

            UIHelperBase open = helper.AddGroup(Text.OptionsOpen);
            open.AddCheckbox(Text.OptionsButton, now.ShowButton, delegate(bool on) { Edit(delegate(Settings s) { s.ShowButton = on; }); });

            UIHelperBase functions = helper.AddGroup(Text.OptionsFunctions);
            for (int i = 0; i < Text.FunctionNames.Length; i++)
            {
                Function f = (Function)i;
                UIComponent box = functions.AddCheckbox(Text.FunctionNames[i], now.Has(f), delegate(bool on) { Edit(delegate(Settings s) { s.Turn(f, on); }); }) as UIComponent;
                if (f == Function.Ties && box != null) box.tooltip = Text.TiesOptionHelp;
            }

            UIHelperBase take = helper.AddGroup(Text.OptionsTake);
            take.AddCheckbox(Text.OptionsProps, now.TakeProps, delegate(bool on) { Edit(delegate(Settings s) { s.TakeProps = on; }); });
            take.AddCheckbox(Text.OptionsBuildings, now.TakeBuildings, delegate(bool on) { Edit(delegate(Settings s) { s.TakeBuildings = on; }); });

            helper.AddGroup(Text.OptionsOthers).AddCheckbox(Text.OptionsForOthers, now.ForOthers, delegate(bool on) { Edit(delegate(Settings s) { s.ForOthers = on; }); });

            UIHelperBase made = helper.AddGroup(Text.OptionsNew);
            string[] fars = Array.ConvertAll(Settings.NewFars, delegate(int f) { return f == 0 ? Text.NewFarBySize : Units.Far(f); });
            made.AddDropdown(Text.OptionsNewFar, fars, Array.IndexOf(Settings.NewFars, now.NewFar), delegate(int i) { Edit(delegate(Settings s) { s.NewFar = Settings.NewFars[i]; }); });
            made.AddCheckbox(Text.OptionsKeepColor, now.KeepColor, delegate(bool on) { Edit(delegate(Settings s) { s.KeepColor = on; }); });
            made.AddCheckbox(Text.OptionsFlat, now.FlatDecals, delegate(bool on) { Edit(delegate(Settings s) { s.FlatDecals = on; }); });

            UIHelperBase show = helper.AddGroup(Text.OptionsShow);
            AddSlider(show, Text.OptionsFar, Settings.NearestFar, Settings.FurthestFar, 0.25f, now.Far, delegate(Settings s, float v) { s.Far = v; });
            string[] sizes = Array.ConvertAll(Settings.Sizes, delegate(int s) { return s.ToString(CultureInfo.InvariantCulture); });
            UIComponent largest = show.AddDropdown(Text.OptionsLargest, sizes, Array.IndexOf(Settings.Sizes, now.LargestPicture), delegate(int i) { Edit(delegate(Settings s) { s.LargestPicture = Settings.Sizes[i]; }); }) as UIComponent;
            if (largest != null) largest.tooltip = Text.OptionsLargestHelp;

            UIHelperBase panel = helper.AddGroup(Text.OptionsPanel);
            panel.AddDropdown(Text.OptionsLengths, Text.LengthNames, now.Lengths, delegate(int i) { Edit(delegate(Settings s) { s.Lengths = i; }); });
            panel.AddCheckbox(Text.OptionsRadians, now.Radians, delegate(bool on) { Edit(delegate(Settings s) { s.Radians = on; }); });
            panel.AddCheckbox(Text.OptionsHelp, now.ShowHelp, delegate(bool on) { Edit(delegate(Settings s) { s.ShowHelp = on; }); });
            string[] asks = Array.ConvertAll(Settings.Asks, delegate(int n) { return n == 0 ? Text.AskNever : n == 1 ? Text.AskAlways : string.Format(Text.AskMany, n); });
            panel.AddDropdown(Text.OptionsAsk, asks, Array.IndexOf(Settings.Asks, now.AskFrom), delegate(int i) { Edit(delegate(Settings s) { s.AskFrom = Settings.Asks[i]; }); });
            AddSlider(panel, Text.OptionsArrowSize, Settings.SmallestArrows, Settings.LargestArrows, 0.1f, now.ArrowSize, delegate(Settings s, float v) { s.ArrowSize = v; });
            AddSlider(panel, Text.OptionsArrowStrength, Settings.WeakestArrows, 1f, 0.05f, now.ArrowStrength, delegate(Settings s, float v) { s.ArrowStrength = v; });

            // The rows are the game's own. Without them everything else on the page still works.
            try { new KeyRows(helper.AddGroup(Text.OptionsKeys)); }
            catch (Exception e) { Log.Write("The keys cannot be chosen. " + e); }

            UIHelperBase city = helper.AddGroup(Text.OptionsCity);
            city.AddCheckbox(Text.OptionsTell, now.TellMissing, delegate(bool on) { Edit(delegate(Settings s) { s.TellMissing = on; }); });
            UIButton missing = city.AddButton(Text.OptionsMissing, delegate
            {
                Controller c = Controller.Current;
                if (c == null || c.Missing == null) return;
                // The options lie over everything else.
                UIView.library.Hide("OptionsPanel");
                UIView.library.Hide("PauseMenu");
                c.TellMissing();
            }) as UIButton;
            if (missing != null && (Controller.Current == null || Controller.Current.Missing == null))
            {
                missing.isEnabled = false;
                missing.tooltip = Text.OptionsMissingHelp;
            }

            UIHelperBase folders = helper.AddGroup(Text.OptionsFolders);
            folders.AddButton(Text.OptionsPictures, delegate { MissingList.OpenFolder(Library.Textures); });
            folders.AddButton(Text.OptionsCopies, delegate { MissingList.OpenFolder(City.Copies); });
        }

        private static string Percent(string words, float v) { return string.Format(words, (int)Math.Round(v * 100f)); }

        /// <summary>A slider with its number in the words above it.</summary>
        private static void AddSlider(UIHelperBase group, string text, float least, float most, float step, float now, Action<Settings, float> write)
        {
            UILabel words = null;
            UISlider slider = group.AddSlider(Percent(text, now), least, most, step, now, delegate(float v)
            {
                Edit(delegate(Settings s) { write(s, v); });
                if (words != null) words.text = Percent(text, v);
            }) as UISlider;
            if (slider == null) return;
            slider.width = 400;
            words = slider.parent.Find<UILabel>("Label");
            if (words != null) { words.autoSize = true; words.wordWrap = false; }
        }

        /// <summary>A row for each thing that can have a key, like those on the game's own page.</summary>
        private sealed class KeyRows
        {
            private readonly UIButton[] _buttons = new UIButton[Keys.Count];
            private int _asking = -1;

            public KeyRows(UIHelperBase group)
            {
                UIComponent into = (UIComponent)((UIHelper)group).self;
                UILabel help = into.AddUIComponent<UILabel>();
                help.autoSize = false;
                help.autoHeight = true;
                help.wordWrap = true;
                help.width = 700f;
                help.textScale = 0.9f;
                help.text = Text.OptionsKeysHelp;
                for (int i = 0; i < _buttons.Length; i++) _buttons[i] = AddRow(into, i);
                group.AddButton(Text.OptionsUsualKeys, delegate { Edit(delegate(Settings s) { s.Keys = new Settings.KeyOf[0]; }); Show(); });
                Show();
            }

            private UIButton AddRow(UIComponent into, int which)
            {
                UIPanel row = (UIPanel)into.AttachUIComponent(UITemplateManager.GetAsGameObject("KeyBindingTemplate"));
                if (which % 2 == 1) row.backgroundSprite = "";
                row.Find<UILabel>("Name").text = Text.CommandNames[which];
                UIButton b = row.Find<UIButton>("Binding");
                b.eventMouseDown += delegate(UIComponent c, UIMouseEventParameter p)
                {
                    p.Use();
                    // Another click lets go again.
                    if (_asking >= 0) { Stop(); return; }
                    _asking = which;
                    b.text = Text.OptionsPress;
                    b.Focus();
                    UIView.PushModal(b);
                };
                b.eventKeyDown += delegate(UIComponent c, UIKeyEventParameter p)
                {
                    if (_asking != which || p.keycode == KeyCode.None || Press.IsHeld(p.keycode)) return;
                    p.Use();
                    Press key = p.keycode == KeyCode.Backspace ? new Press() : new Press(p.keycode, p.control, p.shift, p.alt);
                    if (key.IsNone || Press.Can(key.Key)) Edit(delegate(Settings s) { Keys.Set(s, (Command)which, key); });
                    Stop();
                };
                return b;
            }

            private void Stop()
            {
                _asking = -1;
                UIView.PopModal();
                Show();
            }

            /// <summary>All of them, because a key that is given to one thing is taken from another.</summary>
            private void Show()
            {
                Keys keys = new Keys(Now);
                for (int i = 0; i < _buttons.Length; i++) _buttons[i].text = keys.Name((Command)i) ?? Text.OptionsNoKey;
            }
        }

        private static Settings Now { get { return Controller.Current != null ? Controller.Current.Settings : Settings.Load(Controller.FilePath, Log.Write); } }

        private static void Edit(Action<Settings> change)
        {
            if (Controller.Current != null) { Controller.Current.Change(change); return; }
            Settings s = Settings.Load(Controller.FilePath, Log.Write);
            change(s);
            try { s.Save(Controller.FilePath); }
            catch (Exception e) { Log.Write("The settings could not be saved. " + e.Message); }
            if (Maker.Current != null) Maker.Current.Use(s);
        }
    }
}
