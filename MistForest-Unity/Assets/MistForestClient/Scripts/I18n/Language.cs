using System.Text.RegularExpressions;

namespace MistForest.Client.I18n
{
    public enum Language
    {
        Chinese,
        English,
    }

    public static class LanguageExtensions
    {
        public static Language FromCode(string code)
        {
            Match match = new Regex(@"^(?<language>[a-zA-Z]+)([-_][a-zA-Z]+)?$").Match(code);
            if (match.Success)
            {
                return match.Groups["language"].Value switch
                {
                    "zh" => Language.Chinese,
                    _ => Language.English,
                };
            }
            else
            {
                return Language.English;
            }
        }
    }
}
