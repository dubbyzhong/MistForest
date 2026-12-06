using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace MistForest.Client.Utils
{
    public class PropertiesOnlyContractResolver : DefaultContractResolver
    {
        protected override JsonProperty CreateProperty(
            MemberInfo member,
            MemberSerialization memberSerialization
        )
        {
            JsonProperty property = base.CreateProperty(member, memberSerialization);
            if (member.MemberType is MemberTypes.Field)
            {
                property.ShouldSerialize = _ => false;
                property.ShouldDeserialize = _ => false;
            }

            return property;
        }
    }

    public static class JsonSettings
    {
        public static readonly JsonSerializerSettings Default = new()
        {
            ContractResolver = new PropertiesOnlyContractResolver()
            {
                NamingStrategy = new CamelCaseNamingStrategy(),
            },
            NullValueHandling = NullValueHandling.Ignore,
            TypeNameHandling = TypeNameHandling.None,
            Formatting = Formatting.None,
            DateParseHandling = DateParseHandling.DateTimeOffset,
        };
    }
}
