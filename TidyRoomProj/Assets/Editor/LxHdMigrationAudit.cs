using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Google.Protobuf;
using Google.Protobuf.Reflection;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LxHdCode.EditorTools
{
    // Kept stable as the batch-mode entry point for the migration verification.
    public static class LxHdMigrationAudit
    {
        static readonly string Output = Path.GetFullPath("../Analysis/CodeMigration");

        public static void Baseline() { Record("baseline"); }
        public static void Verify() { Record("after"); }

        public static void CompileAndroid()
        {
            string folder = Path.Combine(Output, "AndroidScripts");
            Directory.CreateDirectory(folder);
            var settings = new UnityEditor.Build.Player.ScriptCompilationSettings {
                target = BuildTarget.Android, group = BuildTargetGroup.Android,
                options = UnityEditor.Build.Player.ScriptCompilationOptions.None
            };
            var result = UnityEditor.Build.Player.PlayerBuildInterface.CompilePlayerScripts(settings, folder);
            if (result.assemblies == null || result.assemblies.Count == 0)
                throw new InvalidOperationException("Android player script compilation produced no assemblies");
            File.WriteAllText(Path.Combine(Output, "android-compilation.json"), new JObject {
                ["unity"] = Application.unityVersion, ["target"] = "Android",
                ["assemblies"] = JArray.FromObject(result.assemblies), ["success"] = true
            }.ToString());
            Debug.Log("Android player scripts compiled successfully: " + result.assemblies.Count + " assemblies");
        }

        [MenuItem("LxHdCode/Verify Migration References")]
        public static void VerifyFromMenu() { Record("after"); }

        static void Record(string phase)
        {
            Directory.CreateDirectory(Output);
            var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var errors = new List<string>();
            int prefabs = 0, scenes = 0, components = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!root) { errors.Add("Cannot load prefab: " + path); continue; }
                Inspect(root, path, bindings, errors, ref components);
                prefabs++;
            }
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    foreach (var root in scene.GetRootGameObjects())
                        Inspect(root, path, bindings, errors, ref components);
                    scenes++;
                }
            }
            finally
            {
                if (setup.Any(s => s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup);
                else EditorSceneManager.OpenScene("Assets/Scenes/TidyRoom.unity", OpenSceneMode.Single);
            }

            var report = new JObject {
                ["phase"] = phase, ["unity"] = Application.unityVersion,
                ["utc"] = DateTimeOffset.UtcNow.ToString("o"),
                ["prefabs"] = prefabs, ["scenes"] = scenes,
                ["components"] = components, ["bindings"] = JObject.FromObject(bindings),
                ["protocols"] = Protocols(),
                ["errors"] = JArray.FromObject(errors)
            };
            if (phase == "after")
            {
                var before = JObject.Parse(File.ReadAllText(Path.Combine(Output, "baseline.json")));
                var oldBindings = (JObject)before["bindings"];
                var changed = new JArray();
                var migration = JObject.Parse(File.ReadAllText(Path.Combine(Output, "mapping.json")));
                var vocabulary = ((JObject)migration["types"]).Properties()
                    .GroupBy(p => p.Name.Substring(p.Name.LastIndexOf('.') + 1)).ToDictionary(
                    g => g.Key,
                    g => g.First().Value.Value<string>().Substring(g.First().Value.Value<string>().LastIndexOf('.') + 1),
                    StringComparer.Ordinal);
                int migratedSceneTypes = 0;
                foreach (var entry in oldBindings.Properties())
                {
                    string expected = entry.Value.Value<string>();
                    int slash = expected.LastIndexOf('/');
                    string tail = expected.Substring(slash + 1);
                    bool componentReference = tail.Count(c => c == ':') >= (slash >= 0 ? 2 : 3);
                    if (expected.StartsWith("scene:", StringComparison.Ordinal) && componentReference)
                    {
                        int colon = expected.LastIndexOf(':');
                        if (vocabulary.TryGetValue(expected.Substring(colon + 1), out string renamedType))
                        { expected = expected.Substring(0, colon + 1) + renamedType; migratedSceneTypes++; }
                    }
                    if (!bindings.TryGetValue(entry.Name, out string current) || current != expected)
                        changed.Add(new JObject { ["key"] = entry.Name, ["before"] = entry.Value, ["after"] = current });
                }
                report["expectedSceneComponentTypeRenames"] = migratedSceneTypes;
                report["changedBindings"] = changed;
                if (changed.Count != 0) errors.Add("Changed or lost baseline serialized bindings: " + changed.Count);
                if (!JToken.DeepEquals(before["protocols"], report["protocols"])) errors.Add("Protocol wire/JSON round-trip changed");
                report["errors"] = JArray.FromObject(errors);
            }
            File.WriteAllText(Path.Combine(Output, phase + ".json"), report.ToString());
            Debug.Log($"Migration {phase}: {prefabs} prefabs, {scenes} scenes, {components} components, {bindings.Count} bindings, {errors.Count} errors.");
            if (errors.Count != 0) throw new InvalidOperationException(string.Join("\n", errors.Take(30)));
        }

        static JObject Protocols()
        {
            var result = new JObject();
            var assembly = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "Assembly-CSharp");
            foreach (Type type in assembly.GetTypes().Where(t => !t.IsAbstract && typeof(IMessage).IsAssignableFrom(t)).OrderBy(t => t.FullName))
            {
                var empty = (IMessage)Activator.CreateInstance(type);
                MessageDescriptor descriptor = empty.Descriptor;
                JObject sample = Sample(descriptor, 0);
                IMessage parsed = JsonParser.Default.Parse(sample.ToString(), descriptor);
                byte[] wire = parsed.ToByteArray();
                IMessage decoded = descriptor.Parser.ParseFrom(wire);
                string json = JsonFormatter.Default.Format(decoded);
                if (!parsed.Equals(decoded)) throw new InvalidOperationException("Protocol round trip: " + descriptor.FullName);
                result[descriptor.FullName] = new JObject { ["wire"] = Convert.ToBase64String(wire), ["json"] = json };
            }
            return new JObject(result.Properties().OrderBy(p => p.Name, StringComparer.Ordinal));
        }

        static JObject Sample(MessageDescriptor descriptor, int depth)
        {
            var sample = new JObject();
            if (depth > 2 || descriptor.FullName == "google.protobuf.Any") return sample;
            foreach (FieldDescriptor field in descriptor.Fields.InFieldNumberOrder())
            {
                // Any is exercised by the existing client verification with a typed payload.
                if (field.FieldType == FieldType.Message && field.MessageType.FullName == "google.protobuf.Any") continue;
                JToken value;
                if (field.IsMap)
                {
                    FieldDescriptor key = field.MessageType.FindFieldByNumber(1);
                    FieldDescriptor entry = field.MessageType.FindFieldByNumber(2);
                    string label = key.FieldType == FieldType.Bool ? "true" : key.FieldType == FieldType.String ? "sample" : "1";
                    value = new JObject { [label] = SampleValue(entry, depth + 1) };
                }
                else
                {
                    value = SampleValue(field, depth + 1);
                    if (field.IsRepeated) value = new JArray(value);
                }
                sample[field.JsonName] = value;
            }
            return sample;
        }

        static JToken SampleValue(FieldDescriptor field, int depth)
        {
            switch (field.FieldType)
            {
                case FieldType.Message: return Sample(field.MessageType, depth);
                case FieldType.String: return new JValue("migration-中文");
                case FieldType.Bytes: return new JValue("AQID");
                case FieldType.Bool: return new JValue(true);
                case FieldType.Enum: return new JValue(field.EnumType.Values.Last().Name);
                case FieldType.Float: case FieldType.Double: return new JValue(1.25);
                default: return new JValue(7);
            }
        }

        static void Inspect(GameObject root, string asset, SortedDictionary<string, string> bindings,
            List<string> errors, ref int components)
        {
            foreach (var node in root.GetComponentsInChildren<Transform>(true))
            {
                string hierarchy = Hierarchy(node);
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) > 0)
                    errors.Add("Missing script: " + asset + ":" + hierarchy);
                Component[] attached = node.GetComponents<Component>();
                for (int index = 0; index < attached.Length; index++)
                {
                    if (!attached[index]) continue;
                    components++;
                    var serialized = new SerializedObject(attached[index]);
                    var property = serialized.GetIterator();
                    while (property.Next(true))
                    {
                        if (property.name == "m_MethodName" && property.propertyType == SerializedPropertyType.String && property.stringValue.Length > 0)
                        {
                            string prefix = property.propertyPath.Substring(0, property.propertyPath.Length - "m_MethodName".Length);
                            var target = serialized.FindProperty(prefix + "m_Target")?.objectReferenceValue;
                            var mode = serialized.FindProperty(prefix + "m_Mode");
                            if (!target) errors.Add("Event target missing: " + asset + ":" + hierarchy);
                            else if (mode != null && (mode.intValue == 0 || mode.intValue == 1) &&
                                UnityEngine.Events.UnityEventBase.GetValidMethodInfo(target, property.stringValue, Type.EmptyTypes) == null)
                                errors.Add("Event method missing: " + asset + ":" + hierarchy + ":" + property.stringValue);
                        }
                        if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                        Object reference = property.objectReferenceValue;
                        string key = asset + "|" + hierarchy + "|" + index + "|" + property.propertyPath;
                        if (!reference)
                        {
                            bindings[key] = "null";
                            if (property.objectReferenceInstanceIDValue != 0) errors.Add("Missing reference: " + key);
                        }
                        else if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(reference, out string guid, out long local))
                            bindings[key] = guid + ":" + local;
                        else if (reference is Component component)
                            bindings[key] = "scene:" + Hierarchy(component.transform) + ":" + component.GetType().Name;
                        else if (reference is GameObject obj)
                            bindings[key] = "scene:" + Hierarchy(obj.transform);
                        else bindings[key] = reference.GetType().FullName + ":" + reference.name;
                    }
                }
            }
        }

        static string Hierarchy(Transform node)
        {
            var parts = new List<string>();
            while (node) { parts.Add(node.GetSiblingIndex() + ":" + node.name); node = node.parent; }
            parts.Reverse(); return string.Join("/", parts);
        }
    }
}
