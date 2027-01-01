using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Threading;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>
    /// The native part of Unity, as far as the mod needs it: objects with names and components, and meshes, pictures and materials that remember
    /// what they are given. Nothing is drawn. It is as strict as the real one about who asks, and about meshes that do not add up.
    /// </summary>
    internal sealed class LittleUnity : ILogHandler
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly FieldInfo Number = typeof(Object).GetField("m_CachedPtr", Any);

        private sealed class ByItself : IEqualityComparer<object>
        {
            bool IEqualityComparer<object>.Equals(object a, object b) { return ReferenceEquals(a, b); }
            int IEqualityComparer<object>.GetHashCode(object o) { return RuntimeHelpers.GetHashCode(o); }
        }

        /// <summary>What every living object has been given, by name.</summary>
        private readonly Dictionary<object, Dictionary<string, object>> _living = new Dictionary<object, Dictionary<string, object>>(new ByItself());
        private readonly Dictionary<string, object> _shared = new Dictionary<string, object>();
        private readonly Dictionary<string, int> _names = new Dictionary<string, int>();
        private readonly Dictionary<string, Shader> _shaders = new Dictionary<string, Shader>();
        private readonly List<Object> _doomed = new List<Object>();
        private readonly List<Routine> _routines = new List<Routine>();
        private readonly Thread _main = Thread.CurrentThread;
        private int _last;

        /// <summary>Everything in the log, and what is not only a message.</summary>
        public readonly List<string> Log = new List<string>(), Errors = new List<string>();
        /// <summary>Since the game was started.</summary>
        public float Seconds = 60f;
        /// <summary>The player holds the left button of the mouse.</summary>
        public bool Holds;
        /// <summary>Where the game is installed, as far as mods are told.</summary>
        public string Folder;

        /// <summary>Work that a component does bit by bit.</summary>
        private sealed class Routine
        {
            public MonoBehaviour Of;
            public IEnumerator Work;
            public float Until;
        }

        public LittleUnity()
        {
            Quiet.Answer = Answer;
            Debug.logger.logHandler = this;
            // No key is held. Other mods ask here for them.
            typeof(Event).GetField("s_Current", Any).SetValue(null, new Event());
        }

        // For the tests

        /// <summary>What Unity does between two frames.</summary>
        public void Frame()
        {
            Seconds += 0.02f;
            foreach (MonoBehaviour b in All<MonoBehaviour>()) if (Awake(b) && IsNew(b)) Tell(b, "Start");
            foreach (MonoBehaviour b in All<MonoBehaviour>()) if (Awake(b)) Tell(b, "Update");
            Routine[] go;
            lock (_routines)
            {
                go = _routines.FindAll(delegate(Routine r) { return r.Until <= Seconds; }).ToArray();
                foreach (Routine r in go) _routines.Remove(r);
            }
            foreach (Routine r in go) if (r.Of != null) Go(r);
            foreach (MonoBehaviour b in All<MonoBehaviour>()) if (Awake(b)) Tell(b, "LateUpdate");
            Object[] doomed;
            lock (_living)
            {
                doomed = _doomed.ToArray();
                _doomed.Clear();
            }
            foreach (Object o in doomed) Kill(o);
        }

        /// <summary>Another scene takes the place of this one, as when the player goes to the main menu. Everything goes that has not asked to stay.</summary>
        public void NewScene()
        {
            foreach (GameObject o in All<GameObject>())
            {
                bool stays;
                lock (_living) stays = !_living.ContainsKey(o) || _living[o].ContainsKey("stays") || Parts(o).Exists(delegate(Component c) { return _living[c].ContainsKey("asleep"); });
                if (!stays) Kill(o);
            }
        }

        /// <summary>A component that nobody makes or tells anything, such as one of the game's managers. It only answers what it is asked.</summary>
        public Component Asleep(Type type)
        {
            GameObject on = new GameObject(type.Name);
            Component c = (Component)FormatterServices.GetUninitializedObject(type);
            lock (_living)
            {
                Born(c);
                _living[c]["gameObject"] = on;
                _living[c]["asleep"] = true;
                Parts(on).Add(c);
            }
            return c;
        }

        private bool Awake(Object o)
        {
            Dictionary<string, object> its;
            lock (_living) return _living.TryGetValue(o, out its) && !its.ContainsKey("asleep");
        }

        private bool IsNew(Object o)
        {
            lock (_living)
            {
                if (_living[o].ContainsKey("started")) return false;
                _living[o]["started"] = true;
                return true;
            }
        }

        /// <summary>The next bit, on the thread that asks for it. The first one comes at once.</summary>
        private void Go(Routine r)
        {
            try { if (!r.Work.MoveNext()) return; }
            catch (Exception e) { LogException(e, r.Of); return; }
            object wait = r.Work.Current;
            r.Until = Seconds + (wait is WaitForSeconds ? (float)typeof(WaitForSeconds).GetField("m_Seconds", Any).GetValue(wait) : 0f);
            lock (_routines) _routines.Add(r);
        }

        /// <summary>All living objects of a kind.</summary>
        public List<T> All<T>() where T : Object
        {
            List<T> all = new List<T>();
            lock (_living) foreach (object o in _living.Keys) if (o is T) all.Add((T)o);
            return all;
        }

        /// <summary>How many of each kind there are.</summary>
        public string Count()
        {
            SortedDictionary<string, int> kinds = new SortedDictionary<string, int>();
            lock (_living)
                foreach (object o in _living.Keys)
                {
                    int n;
                    kinds.TryGetValue(o.GetType().Name, out n);
                    kinds[o.GetType().Name] = n + 1;
                }
            string text = "";
            foreach (KeyValuePair<string, int> k in kinds) text += (text == "" ? "" : ", ") + k.Value + " " + k.Key;
            return text;
        }

        /// <summary>A mesh as one from a package: flat and with no more than it needs.</summary>
        public static Mesh Square(string name, float side)
        {
            float h = side / 2f;
            Mesh m = new Mesh { name = name };
            m.vertices = new Vector3[] { new Vector3(-h, 0f, -h), new Vector3(h, 0f, -h), new Vector3(h, 0f, h), new Vector3(-h, 0f, h) };
            m.uv = new Vector2[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            m.normals = new Vector3[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.tangents = new Vector4[4];
            m.triangles = new int[] { 0, 2, 1, 0, 3, 2 };
            return m;
        }

        // The log

        public void LogFormat(LogType type, Object context, string format, params object[] args)
        {
            string line = args == null || args.Length == 0 ? format : string.Format(format, args);
            lock (Log)
            {
                Log.Add(line);
                if (type != LogType.Log) Errors.Add(type + ": " + line);
            }
        }

        public void LogException(Exception e, Object context) { lock (Log) { Log.Add(e.ToString()); Errors.Add(e.ToString()); } }

        private void Complain(string about) { LogFormat(LogType.Error, null, "{0}", about); }

        // Being born and dying

        private Object Born(Object o)
        {
            IntPtr there = Marshal.AllocHGlobal(16);
            Marshal.WriteInt32(there, ++_last);
            Number.SetValue(o, there);
            _living[o] = new Dictionary<string, object>();
            return o;
        }

        private Component Give(GameObject to, Type type)
        {
            // It can already ask for its game object while it is made.
            Component c = (Component)Activator.CreateInstance(type, true);
            Born(c);
            _living[c]["gameObject"] = to;
            Parts(to).Add(c);
            return c;
        }

        private List<Component> Parts(object o) { return (List<Component>)_living[o]["parts"]; }

        private void Kill(Object o)
        {
            if (ReferenceEquals(o, null)) return;
            List<Object> with = new List<Object>();
            lock (_living)
            {
                if (!_living.ContainsKey(o)) return;
                if (o is GameObject)
                {
                    object transform = _living[o]["transform"];
                    foreach (KeyValuePair<object, Dictionary<string, object>> l in _living)
                    {
                        object above;
                        if (l.Key is Transform && l.Value.TryGetValue("parentInternal", out above) && ReferenceEquals(above, transform)) with.Add((Object)l.Value["gameObject"]);
                    }
                    foreach (Component c in Parts(o)) with.Add(c);
                }
                else if (o is Component) Parts(_living[o]["gameObject"]).Remove((Component)o);
            }
            if (o is MonoBehaviour) Tell((MonoBehaviour)o, "OnDestroy");
            foreach (Object w in with) Kill(w);
            lock (_living)
            {
                Marshal.FreeHGlobal((IntPtr)Number.GetValue(o));
                Number.SetValue(o, IntPtr.Zero);
                _living.Remove(o);
            }
        }

        /// <summary>When something goes wrong in there, Unity writes it in the log and goes on.</summary>
        private void Tell(MonoBehaviour b, string what)
        {
            for (Type t = b.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
            {
                MethodInfo m = t.GetMethod(what, Any | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                if (m == null) continue;
                try { m.Invoke(b, null); }
                catch (TargetInvocationException e) { LogException(e.InnerException, b); }
                return;
            }
        }

        // What Unity is asked

        /// <summary>What may be asked from other threads than the main one.</summary>
        private static bool Free(string what)
        {
            if (what.StartsWith("Debug") || what.StartsWith("Quaternion") || what.StartsWith("Matrix4x4")) return true;
            // The first ones really are free. Move It uses the others on the thread of the simulation, and the game lets it.
            return Array.IndexOf(new string[] { "MonoBehaviour..ctor", "Object.ToString", "Application.get_platform", "Time.get_time", "GUIUtility.Internal_GetGUIDepth", "MonoBehaviour.StartCoroutine_Auto_Internal" }, what) >= 0;
        }

        private object Answer(object[] a)
        {
            string what = (string)a[0];
            // Unity has classes that are only tools, such as GUIStyle. They let go of things on the thread that cleans up.
            if (Thread.CurrentThread != _main && !Free(what) && (a[1] == null || a[1] is Object)) throw new Exception(what + " can only be called from the main thread.");
            if (Numbers.Work(what, a)) return null;
            if (what == "MonoBehaviour.StartCoroutine_Auto_Internal")
            {
                Go(new Routine { Of = (MonoBehaviour)a[1], Work = (IEnumerator)a[2] });
                return null;
            }
            Component made = null;
            object answer;
            lock (_living) answer = Answer(what, a[1], a, ref made);
            // The new part may ask for something itself.
            if (made is MonoBehaviour) Tell((MonoBehaviour)made, "Awake");
            return answer;
        }

        private object Answer(string what, object self, object[] a, ref Component made)
        {
            if (what.IndexOf(".Internal_Create", StringComparison.Ordinal) > 0)
            {
                Object o = (Object)a[2];
                Born(o);
                Dictionary<string, object> its = _living[o];
                if (o is GameObject)
                {
                    its["name"] = a[3];
                    its["parts"] = new List<Component>();
                    its["activeSelf"] = true;
                    its["transform"] = Give((GameObject)o, typeof(Transform));
                }
                else if (o is Mesh) { its["subMeshCount"] = 1; its["isReadable"] = true; }
                else if (o is Texture2D) { its["width"] = a[3]; its["height"] = a[4]; its["format"] = a[5]; }
                else if (o is Material && a[3] is Shader) its["shader"] = a[3];
                else if (o is Material && a[3] is Material) foreach (KeyValuePair<string, object> k in _living[a[3]]) if (k.Key != "name") its[k.Key] = k.Value;
                return null;
            }
            Dictionary<string, object> own = null;
            if (self != null && !_living.TryGetValue(self, out own) && self is Object && what != "MonoBehaviour..ctor" && what != "Object.ToString") throw new NullReferenceException(what + " was asked of something that is gone: " + self.GetType().Name);
            // A component has the name of what it is on.
            if (self is Component && (what == "Object.get_name" || what == "Object.set_name")) own = _living[own["gameObject"]];
            switch (what)
            {
                case "Application.get_platform": return RuntimePlatform.WindowsPlayer;
                case "Application.get_isPlaying": return true;
                case "Application.get_dataPath": return Folder;
                case "Time.get_time":
                case "Time.get_realtimeSinceStartup": return Seconds;
                case "Input.GetMouseButton": return Holds && (int)a[2] == 0;
                case "GUIUtility.Internal_GetGUIDepth": return 1;
                case "Object.GetOffsetOfInstanceIDInCPlusPlusObject": return 0;
                case "Object.ToString": return self.GetType().Name;
                case "Object.Destroy": if (!ReferenceEquals(a[2], null)) _doomed.Add((Object)a[2]); return null;
                case "Object.DestroyImmediate": Kill((Object)a[2]); return null;
                case "Object.DontDestroyOnLoad":
                    if (a[2] is Component) _living[_living[a[2]]["gameObject"]]["stays"] = true; else if (a[2] is GameObject) _living[a[2]]["stays"] = true;
                    return null;
                case "Object.Internal_CloneSingle": return Clone((Object)a[2]);
                case "Object.FindObjectsOfType": return Found((Type)a[2]);
                case "Resources.FindObjectsOfTypeAll": return Found((Type)a[2]);
                case "ScriptableObject.CreateInstance":
                case "ScriptableObject.CreateInstanceFromType": return Born((Object)Activator.CreateInstance((Type)a[2], true));

                case "GameObject.Internal_AddComponentWithType": return made = Give((GameObject)self, (Type)a[2]);
                case "GameObject.Find":
                    foreach (KeyValuePair<object, Dictionary<string, object>> l in _living) if (l.Key is GameObject && Equals(l.Value["name"], a[2])) return l.Key;
                    return null;
                case "GameObject.GetComponentByName":
                    foreach (Component c in Parts(self)) if (c.GetType().Name == (string)a[2]) return c;
                    return null;
                case "GameObject.GetComponent":
                case "Component.GetComponent":
                    foreach (Component c in Parts(self is Component ? own["gameObject"] : self)) if (((Type)a[2]).IsInstanceOfType(c)) return c;
                    return null;
                case "GameObject.GetComponentsInternal": return Parts(self, (Type)a[2], (bool)a[3], a[7] as IList);
                case "Component.get_transform": return _living[own["gameObject"]]["transform"];
                case "Transform.SetParent": own["parentInternal"] = a[2]; return null;

                case "Mesh.get_canAccess": return own["isReadable"];
                case "Mesh.HasChannel": return own.ContainsKey("channel " + Convert.ToInt32(a[2]));
                case "Mesh.SetArrayForChannelImpl": Fill(own, Convert.ToInt32(a[2]), (Array)a[5], (int)a[6]); return null;
                case "Mesh.GetAllocArrayFromChannelImpl": return ((Array)own["channel " + Convert.ToInt32(a[2])]).Clone();
                case "Mesh.get_vertexCount": return own.ContainsKey("channel 0") ? ((Array)own["channel 0"]).Length : 0;
                case "Mesh.SetTrianglesImpl": Corners(own, (int)a[2], (Array)a[3], (int)a[4]); return null;
                case "Mesh.GetTrianglesImpl": return Corners(own, (int)a[2]);
                case "Mesh.RecalculateBounds": own["bounds"] = Box(own); return null;
                case "Mesh.UploadMeshData": if ((bool)a[2]) own["isReadable"] = false; return null;
                case "Mesh.PrintErrorCantAccessMesh":
                case "Mesh.PrintErrorCantAccessMeshForIndices": Complain("Not allowed to read or change a mesh that was given away: " + (own.ContainsKey("name") ? own["name"] : "")); return null;
                case "Mesh.ExtractArrayFromList": return a[2] == null ? null : a[2].GetType().GetField("_items", Any).GetValue(a[2]);

                case "Texture.Internal_GetWidth": return _living[a[2]]["width"];
                case "Texture.Internal_GetHeight": return _living[a[2]]["height"];
                case "Texture2D.SetAllPixels32": if (((Array)a[2]).Length != (int)own["width"] * (int)own["height"] && (int)a[3] == 0) Complain("The picture has another size."); own["pixels"] = a[2]; return null;
                case "Texture2D.GetPixels32": return own.ContainsKey("pixels") ? own["pixels"] : new Color32[(int)own["width"] * (int)own["height"]];
                // Only the old mod asks for them this way, for pictures of one color.
                case "Texture2D.GetPixels": return new Color[(int)own["width"] * (int)own["height"]];
                // It does not read pictures, and says that all of them are small.
                case "Texture2D.LoadImage": own["width"] = own["height"] = 64; own.Remove("pixels"); return true;
                case "Texture2D.get_whiteTexture": return White();
                case "RenderTexture.GetTemporary":
                case "RenderTexture.INTERNAL_CALL_GetTemporary": return Temporary((int)a[2], (int)a[3]);
                case "RenderTexture.ReleaseTemporary": Kill((Object)a[2]); return null;

                case "Shader.PropertyToID": return Named((string)a[2]);
                case "Shader.Find": return Find((string)a[2]);
                case "Material.HasProperty": return own.ContainsKey("property " + a[2]);
                case "Material.GetTextureImpl": return own.ContainsKey("property " + a[2]) ? own["property " + a[2]] : null;
                case "Material.SetTextureImpl":
                case "Material.SetFloatImpl": own["property " + a[2]] = a[3]; return null;
                case "Material.INTERNAL_CALL_SetColorImpl":
                case "Material.INTERNAL_CALL_SetVectorImpl":
                case "Material.INTERNAL_CALL_SetMatrixImpl": _living[a[2]]["property " + a[3]] = a[4]; return null;
            }
            int dot = what.IndexOf('.');
            string name = what.Substring(dot + 1);
            if (name.StartsWith("INTERNAL_")) name = name.Substring(9);
            // Everything else that can be set is only remembered.
            Dictionary<string, object> memory = own ?? _shared;
            string of = own == null ? what.Substring(0, dot) + "." : "";
            if (name.StartsWith("set_") && a.Length == 3) memory[of + name.Substring(4)] = a[2];
            object v = null;
            if (name.StartsWith("get_") && memory.TryGetValue(of + name.Substring(4), out v) && v != null && a.Length == 3) { a[2] = v; return null; }
            return v;
        }

        private Object Clone(Object o)
        {
            if (!(o is Mesh)) throw new NotSupportedException("Only meshes can be copied here.");
            Mesh m = new Mesh();
            foreach (KeyValuePair<string, object> k in _living[o]) _living[m][k.Key] = k.Value;
            _living[m]["name"] = o.name + "(Clone)";
            return m;
        }

        private Object[] Found(Type type)
        {
            List<Object> all = new List<Object>();
            foreach (object o in _living.Keys) if (type.IsInstanceOfType(o)) all.Add((Object)o);
            Object[] found = (Object[])Array.CreateInstance(type, all.Count);
            for (int i = 0; i < found.Length; i++) found[i] = all[i];
            return found;
        }

        private Array Parts(object self, Type type, bool exactly, IList into)
        {
            List<Component> found = Parts(self).FindAll(delegate(Component c) { return type.IsInstanceOfType(c); });
            if (into != null)
            {
                into.Clear();
                foreach (Component c in found) into.Add(c);
                return null;
            }
            Array all = Array.CreateInstance(exactly ? type : typeof(Component), found.Count);
            for (int i = 0; i < found.Count; i++) all.SetValue(found[i], i);
            return all;
        }

        // Meshes

        private void Fill(Dictionary<string, object> mesh, int channel, Array values, int count)
        {
            string name = "channel " + channel;
            if (values == null || count == 0) { mesh.Remove(name); return; }
            if (channel != 0 && (!mesh.ContainsKey("channel 0") || ((Array)mesh["channel 0"]).Length != count)) { Complain("A mesh got " + count + " values for another number of points."); return; }
            if (count > 65000) { Complain("A mesh got more points than Unity 5.6 can have, " + count + "."); return; }
            Array own = Array.CreateInstance(values.GetType().GetElementType(), count);
            Array.Copy(values, own, count);
            mesh[name] = own;
        }

        private void Corners(Dictionary<string, object> mesh, int part, Array values, int count)
        {
            int points = mesh.ContainsKey("channel 0") ? ((Array)mesh["channel 0"]).Length : 0;
            int[] own = new int[count];
            for (int i = 0; i < count; i++)
            {
                own[i] = Convert.ToInt32(values.GetValue(i));
                if (own[i] < 0 || own[i] >= points) { Complain("A triangle of a mesh wants point " + own[i] + " of " + points + "."); return; }
            }
            if (part >= (int)mesh["subMeshCount"]) { Complain("The mesh does not have so many parts."); return; }
            mesh["triangles " + Math.Max(part, 0)] = own;
        }

        private static int[] Corners(Dictionary<string, object> mesh, int part)
        {
            List<int> all = new List<int>();
            for (int i = 0; i < (int)mesh["subMeshCount"]; i++) if ((part < 0 || part == i) && mesh.ContainsKey("triangles " + i)) all.AddRange((int[])mesh["triangles " + i]);
            return all.ToArray();
        }

        private static Bounds Box(Dictionary<string, object> mesh)
        {
            Vector3[] points = mesh.ContainsKey("channel 0") ? (Vector3[])mesh["channel 0"] : new Vector3[1];
            Bounds b = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 p in points) b.Encapsulate(p);
            return b;
        }

        // Pictures and shaders

        private object White()
        {
            object w;
            if (!_shared.TryGetValue("white", out w)) _shared["white"] = w = new Texture2D(4, 4);
            return w;
        }

        private RenderTexture Temporary(int width, int height)
        {
            RenderTexture t = (RenderTexture)FormatterServices.GetUninitializedObject(typeof(RenderTexture));
            Born(t);
            _living[t]["width"] = width;
            _living[t]["height"] = height;
            return t;
        }

        private int Named(string name)
        {
            int n;
            if (!_names.TryGetValue(name, out n)) _names[name] = n = _names.Count + 1;
            return n;
        }

        private Shader Find(string name)
        {
            Shader s;
            if (_shaders.TryGetValue(name, out s)) return s;
            _shaders[name] = s = (Shader)FormatterServices.GetUninitializedObject(typeof(Shader));
            Born(s);
            _living[s]["name"] = name;
            return s;
        }
    }
}
