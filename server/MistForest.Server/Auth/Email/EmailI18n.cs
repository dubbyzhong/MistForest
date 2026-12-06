using System;
using System.ComponentModel;

namespace MistForest.Server.Auth.Email
{
    public sealed class EmailI18n
    {
        public string RegistrationCode = "Mist Forest Registration Code";

        public Func<string, TimeSpan, string> RegistrationBody = (code, expiredTime) =>
        {
            static string TimeSpanToString(TimeSpan timeSpan)
            {
                string result = "";
                if (timeSpan.Days > 0)
                {
                    if (result != "")
                    {
                        result += " ";
                    }
                    result += $"{timeSpan.Days}d";
                }
                if (timeSpan.Hours > 0)
                {
                    if (result != "")
                    {
                        result += " ";
                    }
                    result += $"{timeSpan.Hours}h";
                }
                if (timeSpan.Minutes > 0)
                {
                    if (result != "")
                    {
                        result += " ";
                    }
                    result += $"{timeSpan.Minutes}m";
                }
                if (result == "" || timeSpan.Seconds > 0)
                {
                    if (result != "")
                    {
                        result += " ";
                    }
                    result += $"{timeSpan.Seconds}s";
                }
                return result;
            }
            return $"Your registration code is: {code}. It expires in {TimeSpanToString(expiredTime)}. If you did not request this registration, please ignore this email.";
        };

        public static EmailI18n Chinese = new()
        {
            RegistrationCode = "雾隐之森注册验证码",
            RegistrationBody = (code, expiredTime) =>
            {
                static string TimeSpanToString(TimeSpan timeSpan)
                {
                    string result = "";
                    if (timeSpan.Days > 0)
                    {
                        result += $"{timeSpan.Days}天";
                    }
                    if (timeSpan.Hours > 0)
                    {
                        result += $"{timeSpan.Hours}小时";
                    }
                    if (timeSpan.Minutes > 0)
                    {
                        result += $"{timeSpan.Minutes}分钟";
                    }
                    if (result == "" || timeSpan.Seconds > 0)
                    {
                        result += $"{timeSpan.Seconds}秒";
                    }
                    return result;
                }
                return $"您的注册验证码是：{code}。有效时间为{TimeSpanToString(expiredTime)}。若不是您发起的注册，请忽略此邮件。";
            },
        };
        public static EmailI18n English = new() { };
    }
}
