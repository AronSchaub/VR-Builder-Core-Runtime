// Copyright (c) 2013-2019 Innoactive GmbH
// Licensed under the Apache License, Version 2.0
// Modifications copyright (c) 2021-2026 MindPort GmbH

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using VRBuilder.Core.IO;
using VRBuilder.Core.UI.Drawers.Metadata;
using VRBuilder.Core.Utils;

namespace VRBuilder.Core.Serialization.NewtonsoftJson
{
    /// <summary>
    /// This serializer uses NewtonsoftJson to serialize data, the outcome is a json file in the UTF-8 encoding.
    /// </summary>
    /// <remarks>
    /// Partial is important to implement engine-based extensions and code generation.
    /// </remarks>
    public partial class NewtonsoftJsonProcessSerializer : IProcessSerializer
    {
        private static readonly List<JsonConverter> CachedJsonConverters = CreateJsonConverters();
        private static readonly JsonSerializerSettings CachedProcessSerializerSettings = CreateSettings(CachedJsonConverters);
        private static readonly JsonSerializerSettings CachedStepSerializerSettings = CreateStepSerializerSettings();

        /// <summary>
        /// The version of the serializer format.
        /// </summary>
        protected virtual int Version { get; } = 1;

        /// <summary>
        /// Returns the json serializer settings used by the process deserialization.
        /// </summary>
        public static JsonSerializerSettings ProcessSerializerSettings
        {
            get { return CachedProcessSerializerSettings; }
        }

        private static JsonSerializerSettings StepSerializerSettings
        {
            get { return CachedStepSerializerSettings; }
        }

        /// <inheritdoc/>
        public virtual string Name { get; } = "Newtonsoft Json Importer";

        /// <inheritdoc/>
        public virtual string FileFormat { get; } = "json";

        /// <inheritdoc/>
        public virtual byte[] ProcessToByteArray(IProcess process)
        {
            return Serialize(process, ProcessSerializerSettings);
        }

        /// <inheritdoc/>
        public virtual IProcess ProcessFromByteArray(byte[] data)
        {
            JObject dataObject = JsonConvert.DeserializeObject<JObject>(new UTF8Encoding().GetString(data), ProcessSerializerSettings);

            // Check if process was serialized with version 1
            int version = dataObject.GetValue("$serializerVersion").ToObject<int>();
            if (version != 1)
            {
                throw new Exception($"The loaded process is serialized with a serializer version {version}, which in compatible with this serializer.");
            }

            return Deserialize<IProcess>(data, ProcessSerializerSettings);
        }

        /// <inheritdoc/>
        public virtual byte[] StepToByteArray(IStep step)
        {
            return Serialize(step, StepSerializerSettings);
        }

        /// <inheritdoc/>
        public virtual IStep StepFromByteArray(byte[] data)
        {
            return Deserialize<IStep>(data, StepSerializerSettings);
        }

        /// <inheritdoc/>
        public virtual byte[] ChapterToByteArray(IChapter chapter)
        {
            return Serialize(chapter, ProcessSerializerSettings);
        }

        /// <inheritdoc/>
        public virtual IChapter ChapterFromByteArray(byte[] data)
        {
            return Deserialize<IChapter>(data, ProcessSerializerSettings);
        }

        /// <inheritdoc/>
        public virtual byte[] ManifestToByteArray(IProcessAssetManifest manifest)
        {
            JObject jObject = JObject.FromObject(manifest, JsonSerializer.Create(ProcessSerializerSettings));
            jObject.Add("$serializerVersion", Version);
            return new UTF8Encoding().GetBytes(jObject.ToString());
        }

        /// <inheritdoc/>
        public virtual IProcessAssetManifest ManifestFromByteArray(byte[] data)
        {
            return Deserialize<IProcessAssetManifest>(data, ProcessSerializerSettings);
        }

        /// <inheritdoc/>
        public virtual byte[] EntityToByteArray(IEntity entity)
        {
            return Serialize(entity, ProcessSerializerSettings);
        }

        /// <inheritdoc/>
        public virtual IEntity EntityFromByteArray(byte[] data)
        {
            return Deserialize<IEntity>(data, ProcessSerializerSettings);
        }

        private static JsonSerializerSettings CreateSettings(IList<JsonConverter> converters)
        {
            return new JsonSerializerSettings
            {
                Converters = converters,
                PreserveReferencesHandling = PreserveReferencesHandling.All,
                Formatting = Formatting.Indented,
                ConstructorHandling = ConstructorHandling.AllowNonPublicDefaultConstructor,
                SerializationBinder = new ProcessSerializationBinder(),
                TypeNameHandling = TypeNameHandling.All
            };
        }

        private static JsonSerializerSettings CreateStepSerializerSettings()
        {
            List<JsonConverter> converters = new List<JsonConverter> { new IndividualStepTransitionConverter() };
            converters.AddRange(CachedJsonConverters);
            return CreateSettings(converters);
        }

        /// <summary>
        /// Creates a list of JsonConverters via reflection. It adds all JsonConverters with the <seealso cref="NewtonsoftConverterAttribute"/>
        /// will be added by default.
        /// </summary>
        /// <returns>A list of all found JsonConverters.</returns>
        private static List<JsonConverter> CreateJsonConverters()
        {
            return ReflectionUtils.GetConcreteImplementationsOf<JsonConverter>()
                .WhichHaveAttribute<NewtonsoftConverterAttribute>()
                .OrderBy(type => type.GetAttribute<NewtonsoftConverterAttribute>().Priority)
                .Select(type => ReflectionUtils.CreateInstanceOfType(type) as JsonConverter)
                .ToList();
        }

        /// <summary>
        /// Serializes the entity to a byte array using the given settings.
        /// </summary>
        /// <param name="entity">The entity to serialize.</param>
        /// <param name="settings">The serializer settings to use.</param>
        /// <returns>The serialized entity as a UTF-8 byte array.</returns>
        protected byte[] Serialize(IEntity entity, JsonSerializerSettings settings)
        {
            JObject jObject = JObject.FromObject(entity, JsonSerializer.Create(settings));
            jObject.Add("$serializerVersion", Version);
            return new UTF8Encoding().GetBytes(jObject.ToString());
        }

        /// <summary>
        /// Deserializes the given byte array to an object of type <typeparamref name="T"/> using the given settings.
        /// </summary>
        /// <typeparam name="T">The type to deserialize to.</typeparam>
        /// <param name="data">The serialized data.</param>
        /// <param name="settings">The serializer settings to use.</param>
        /// <returns>The deserialized object.</returns>
        protected T? Deserialize<T>(byte[] data, JsonSerializerSettings settings)
        {
            return JsonConvert.DeserializeObject<T>(new UTF8Encoding().GetString(data), settings);
        }

        // TODO this must be a serializer for each engine like the forward logger
        internal class ProcessSerializationBinder : DefaultSerializationBinder
        {
#nullable enable
            public override void BindToName(Type serializedType, out string? assemblyName, out string? typeName)
            {
                base.BindToName(serializedType, out assemblyName, out typeName);

                // Only types of this assembly get the VR Builder name. Other assemblies keep theirs.
                if (serializedType.Assembly == HostAssembly && serializedType.FullName?.StartsWith("VRBuilder") == true)
                {
                    assemblyName = "VRBuilder.Core";
                }

                // Generic arguments carry their own assembly name, so the whole name is rebuilt.
                if (typeName?.Contains("[VRBuilder.") == true)
                {
                    typeName = BuildTypeName(serializedType);
                }
            }
#nullable restore

            public override Type BindToType(string assemblyName, string typeName)
            {
                if (typeName == "VRBuilder.Core.Editor.UI.Drawers.Metadata.ReorderableElementMetadata")
                {
                    return typeof(ReorderableElementMetadata);
                }

                if (typeName.StartsWith("VRBuilder") || typeName.Contains("[VRBuilder."))
                {
                    return ResolveVRBuilderType(typeName, assemblyName);
                }
                if (typeName.StartsWith("TinkerFlow"))
                {
                    return Type.GetType(typeName);
                }

                typeName = typeName.Replace(", TinkerFlow]]", $", {GetType().Assembly.GetName().Name}]]");

                return base.BindToType(assemblyName, typeName);
            }

#nullable enable
            private static Assembly HostAssembly => typeof(ProcessSerializationBinder).Assembly;

            // Builds the type name with the VR Builder assembly name for every VR Builder type,
            // including generic arguments and array elements. Other assemblies keep their name.
            private static string BuildTypeName(Type type)
            {
                if (type.IsArray)
                {
                    return BuildTypeName(type.GetElementType()!) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
                }

                if (type.IsGenericType)
                {
                    string arguments = string.Join(",", type.GetGenericArguments()
                        .Select(argument => $"[{BuildTypeName(argument)}, {GetAssemblyNameForTypeName(argument)}]"));
                    return $"{type.GetGenericTypeDefinition().FullName}[{arguments}]";
                }

                return type.FullName!;
            }

            private static string GetAssemblyNameForTypeName(Type type)
            {
                if (type.Assembly == HostAssembly && type.FullName?.StartsWith("VRBuilder") == true)
                {
                    return "VRBuilder.Core";
                }

                return type.Assembly.GetName().Name!;
            }

            // Resolves a VR Builder type without loading any assembly. Files from another project
            // name the host project, so the named assembly is used only when it is already loaded.
            // Then the binder's assembly is tried, then all loaded assemblies. Generic arguments use the same rules.
            private static Type? ResolveVRBuilderType(string typeName, string assemblyName)
            {
                return Type.GetType(typeName + ", " + assemblyName, FindLoadedAssembly, FindLoadedType, false);
            }

            private static Assembly? FindLoadedAssembly(AssemblyName name)
            {
                if (name.Name == HostAssembly.GetName().Name)
                {
                    return HostAssembly;
                }

                foreach (Assembly loaded in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (loaded.GetName().Name == name.Name)
                    {
                        return loaded;
                    }
                }

                return HostAssembly;
            }

            private static Type? FindLoadedType(Assembly? assembly, string typeName, bool ignoreCase)
            {
                Type? type = assembly?.GetType(typeName, false, ignoreCase);
                if (type is not null)
                {
                    return type;
                }

                foreach (Assembly loaded in AppDomain.CurrentDomain.GetAssemblies())
                {
                    type = loaded.GetType(typeName, false, ignoreCase);
                    if (type is not null)
                    {
                        return type;
                    }
                }

                return null;
            }
#nullable restore
        }
    }
}