using MistForest.Core.Protocol.Wire;
using Newtonsoft.Json;

namespace MistForest.Client.Utils
{
    public sealed class JsonParser : IJsonParser
    {
        public static JsonParser Instance = new();

        public T? Parse<T>(string json)
        {
            return JsonConvert.DeserializeObject<T>(json, JsonSettings.Default);
        }

        public string IntoJson<T>(T obj)
        {
            return JsonConvert.SerializeObject(obj, JsonSettings.Default);
        }
    }
}
