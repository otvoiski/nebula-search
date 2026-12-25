using IniParser.Model;
using IniParser.Parser;
using System;
using Assets.Data.Enum;
using UnityEngine;

namespace Assets.Data.Util
{
    public class Locale : MonoBehaviour
    {
        public static IniData Translate { get; private set; }
        private const string LocalePath = "Locale/";

        public static void LoadLocate(Language language)
        {
            try
            {
                string path;
                switch (language)
                {
                    case Language.BR:
                        path = @"pt-br";
                        break;

                    case Language.EN:
                        path = @"en-us";
                        break;

                    default:
                        path = @"pt-br";
                        break;
                }

                Translate = ReadIni(path);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                throw;
            }
        }

        private static IniData ReadIni(string path)
        {
            // Resources only includes text files with known extensions (.txt) in the build
            var file = Resources.Load<TextAsset>($"{LocalePath}{path}");
            return new IniDataParser().Parse(file.text.TrimStart('\uFEFF'));
        }
    }
}