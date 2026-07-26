//  ----------------------------------------------------------------------------------
//  Copyright Microsoft Corporation
//  Licensed under the Apache License, Version 2.0 (the "License");
//  you may not use this file except in compliance with the License.
//  You may obtain a copy of the License at
//  http://www.apache.org/licenses/LICENSE-2.0
//  Unless required by applicable law or agreed to in writing, software
//  distributed under the License is distributed on an "AS IS" BASIS,
//  WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
//  See the License for the specific language governing permissions and
//  limitations under the License.
//  ----------------------------------------------------------------------------------

namespace DurableTask.AzureServiceFabric.Service
{
    using System;
    using System.Collections.Generic;

    using DurableTask.Core;
    using DurableTask.Core.Serializing;

    using Newtonsoft.Json;

    /// <summary>
    /// Serialization binder which only resolves the types the proxy service expects in its payloads.
    /// Any other <c>$type</c> value is rejected instead of being loaded and instantiated.
    /// </summary>
    class ProxyServiceSerializationBinder : PackageUpgradeSerializationBinder
    {
        static readonly HashSet<string> AllowedAssemblyNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            typeof(TaskMessage).Assembly.GetName().Name,
            typeof(ProxyServiceSerializationBinder).Assembly.GetName().Name
        };

        static readonly HashSet<Type> AllowedSystemTypes = new HashSet<Type>
        {
            typeof(object),
            typeof(string),
            typeof(decimal),
            typeof(DateTime),
            typeof(DateTimeOffset),
            typeof(TimeSpan),
            typeof(Guid),
            typeof(Uri)
        };

        static readonly HashSet<Type> AllowedGenericTypeDefinitions = new HashSet<Type>
        {
            typeof(Nullable<>),
            typeof(List<>),
            typeof(IList<>),
            typeof(ICollection<>),
            typeof(IEnumerable<>),
            typeof(HashSet<>),
            typeof(Dictionary<,>),
            typeof(IDictionary<,>),
            typeof(KeyValuePair<,>)
        };

        /// <inheritdoc />
        public override Type BindToType(string assemblyName, string typeName)
        {
            Type resolvedType = base.BindToType(assemblyName, typeName);

            if (!IsAllowed(resolvedType))
            {
                throw new JsonSerializationException($"Deserializing type '{typeName}' is not allowed.");
            }

            return resolvedType;
        }

        static bool IsAllowed(Type type)
        {
            if (type == null)
            {
                return false;
            }

            if (type.HasElementType)
            {
                return IsAllowed(type.GetElementType());
            }

            if (type.IsPrimitive || type.IsEnum || AllowedSystemTypes.Contains(type))
            {
                return true;
            }

            if (type.IsGenericType && AllowedGenericTypeDefinitions.Contains(type.GetGenericTypeDefinition()))
            {
                foreach (Type argument in type.GetGenericArguments())
                {
                    if (!IsAllowed(argument))
                    {
                        return false;
                    }
                }

                return true;
            }

            return AllowedAssemblyNames.Contains(type.Assembly.GetName().Name);
        }
    }
}
